// starts the web project: the same services and the same database as the desktop app, offered as an api (owner: divyesh)
using CinemaBooking.Agent;
using CinemaBooking.Data;
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using CinemaBooking.Services;
using CinemaBooking.Web;
using CinemaBooking.Web.Chat;
using Microsoft.AspNetCore.Authentication.Cookies;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// the sign in cookie: javascript cannot read it, other sites cannot send it, it ends after 8 hours.
// a page the visitor may not open answers 401 instead of sending them to a login page
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "ile_cinema";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// the connection string is read when the first service is asked for, so a test can give its own
// the real one comes from appsettings.json (ConnectionStrings:CinemaDb), the same name the desktop app uses
builder.Services.AddSingleton<IDatabase>(provider => DatabaseFactory.Create(GetDataAccess(provider), GetConnectionString(provider)));
builder.Services.AddSingleton<IUserRepository>(provider => new UserRepository(GetConnectionString(provider)));

// one film table and one showing table for the whole web app, every request shares them
// (the desktop app makes new ones each time its main window opens, a server must not)
builder.Services.AddSingleton<HashTable<int, Film>>(provider => new HashTable<int, Film>());
builder.Services.AddSingleton<ShowingTable>(provider => new ShowingTable());

builder.Services.AddSingleton<MemberService>(provider =>
    new MemberService(provider.GetRequiredService<IDatabase>()));

builder.Services.AddSingleton<AuthService>(provider =>
    new AuthService(provider.GetRequiredService<IUserRepository>(), provider.GetRequiredService<MemberService>()));

builder.Services.AddSingleton<FilmService>(provider =>
    new FilmService(provider.GetRequiredService<HashTable<int, Film>>()));

builder.Services.AddSingleton<CatalogStore>(provider =>
    new CatalogStore(
        provider.GetRequiredService<IDatabase>(),
        provider.GetRequiredService<HashTable<int, Film>>(),
        provider.GetRequiredService<ShowingTable>(),
        provider.GetRequiredService<FilmService>()));

builder.Services.AddSingleton<ShowingService>(provider =>
    new ShowingService(provider.GetRequiredService<ShowingTable>()));

builder.Services.AddSingleton<ShowingAdminService>(provider =>
{
    FilmService film_service = provider.GetRequiredService<FilmService>();
    return new ShowingAdminService(provider.GetRequiredService<ShowingTable>(), film_id => film_service.FindById(film_id) != null);
});

builder.Services.AddSingleton<ShowingStore>(provider =>
    new ShowingStore(
        provider.GetRequiredService<IDatabase>(),
        provider.GetRequiredService<ShowingAdminService>(),
        provider.GetRequiredService<ShowingTable>()));

// one booking service, so its seat lock is shared by every request
builder.Services.AddSingleton<BookingService>(provider =>
    new BookingService(provider.GetRequiredService<IDatabase>(), provider.GetRequiredService<ShowingTable>()));

// the admin overview and the staff desk read the same tables and services as the rest of the site (card 453)
builder.Services.AddSingleton<AdminOverviewService>(provider =>
    new AdminOverviewService(
        provider.GetRequiredService<IDatabase>(),
        provider.GetRequiredService<ShowingAdminService>(),
        provider.GetRequiredService<FilmService>(),
        provider.GetRequiredService<MemberService>(),
        () => DateTime.Now));

// the chat assistant (card 508): one ai client for the site, the switch the admin controls, and the memory of each visit.
// with no key in appsettings.json the assistant is simply off and the rest of the site works
builder.Services.AddSingleton<IAiClient>(provider =>
{
    IConfiguration configuration = provider.GetRequiredService<IConfiguration>();
    return new AiClient(configuration["Ai:Endpoint"] ?? "", configuration["Ai:Model"] ?? "",
        configuration["Ai:ApiKey"] ?? "", new HttpClientHandler());
});
builder.Services.AddSingleton<AssistantSwitch>(provider => new AssistantSwitch());
builder.Services.AddSingleton<AgentMemoryStore>(provider => new AgentMemoryStore());

builder.Services.AddSingleton<ScreenService>(provider =>
    new ScreenService(provider.GetRequiredService<IDatabase>()));

// the admin button that adds the films now playing from TMDB (card 485),
// with no Tmdb:ApiKey in appsettings.json the holder is empty and the button says the key is missing
builder.Services.AddSingleton<TmdbRefreshHolder>(provider =>
{
    IConfiguration configuration = provider.GetRequiredService<IConfiguration>();
    IWebHostEnvironment environment = provider.GetRequiredService<IWebHostEnvironment>();
    string posters_folder = Path.Combine(environment.WebRootPath ?? AppContext.BaseDirectory, "posters");
    return new TmdbRefreshHolder(TmdbSetup.Create(configuration["Tmdb:ApiKey"] ?? "",
        provider.GetRequiredService<IDatabase>(), provider.GetRequiredService<FilmService>(), posters_folder));
});

WebApplication app = builder.Build();

// fill the film and showing tables from the database once, at start-up
// if the database is down the app still starts, with empty tables, like the desktop app
string load_message;
app.Services.GetRequiredService<CatalogStore>().LoadAll(out load_message);

// the pages, css and javascript are plain files in wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// reads the sql server connection string from the settings
static string GetConnectionString(IServiceProvider provider)
{
    IConfiguration configuration = provider.GetRequiredService<IConfiguration>();
    string? connection_string = configuration.GetConnectionString("CinemaDb");

    if (string.IsNullOrWhiteSpace(connection_string))
    {
        throw new InvalidOperationException("ConnectionStrings:CinemaDb is missing. Copy appsettings.example.json to appsettings.json and fill it in.");
    }

    return connection_string;
}

// reads the DataAccess setting: Ado or Ef, in any case. a missing or blank setting gives Ado, any other value is an error
static DataAccessKind GetDataAccess(IServiceProvider provider)
{
    IConfiguration configuration = provider.GetRequiredService<IConfiguration>();
    string text = (configuration["DataAccess"] ?? "").Trim();

    if (text == "" || string.Equals(text, "Ado", StringComparison.OrdinalIgnoreCase))
    {
        return DataAccessKind.Ado;
    }

    if (string.Equals(text, "Ef", StringComparison.OrdinalIgnoreCase))
    {
        return DataAccessKind.Ef;
    }

    throw new InvalidOperationException("DataAccess must be Ado or Ef in appsettings.json.");
}
// the tests start the web app, so the program class must be public
public partial class Program { }
