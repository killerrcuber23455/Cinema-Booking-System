// all sql server code for films, members, bookings, showings and seats (owner: kushal)
using CinemaBooking.DataStructures;
using CinemaBooking.Models;
using Microsoft.Data.SqlClient;
using System;

namespace CinemaBooking.Data
{
    // the only class that talks to sql server. every query uses parameters, never text joining.
    public class Database : IDatabase
    {

        // the name of the unique rule that stops a seat being booked twice
        private const string SEAT_RULE_NAME = "uq_booked_seats_showing_seat";

        // what the person sees when sql server cannot be reached
        private const string DATABASE_DOWN_TEXT =
            "The database could not be reached. Check that SQL Server is running and appsettings.json is correct.";

        // the sql that both the plain and the async versions run (card 479), so they cannot drift apart
        private const string INSERT_BOOKING_SQL =
            "INSERT INTO bookings (reference, showing_id, member_id, guest_name, guest_email, guest_phone, " +
            "total, points_earned, points_used, status, created_at) " +
            "OUTPUT INSERTED.id " +
            "VALUES (@reference, @showing_id, @member_id, @guest_name, @guest_email, @guest_phone, " +
            "@total, @points_earned, @points_used, @status, @created_at)";
        private const string INSERT_SEAT_SQL =
            "INSERT INTO booked_seats (booking_id, showing_id, seat_code) VALUES (@booking_id, @showing_id, @seat_code)";
        private const string CHANGE_POINTS_SQL =
            "UPDATE members SET " +
            "points = CASE WHEN points + @points_change < 0 THEN 0 ELSE points + @points_change END, " +
            "lifetime_points = CASE WHEN lifetime_points + @lifetime_change < 0 THEN 0 ELSE lifetime_points + @lifetime_change END " +
            "OUTPUT INSERTED.lifetime_points WHERE id = @member_id";
        private const string CHANGE_TIER_SQL = "UPDATE members SET tier = @tier WHERE id = @member_id";
        private const string TAKEN_SEATS_SQL =
            "SELECT bs.seat_code FROM booked_seats bs " +
            "INNER JOIN bookings b ON b.id = bs.booking_id " +
            "WHERE bs.showing_id = @showing_id AND b.status = 'Confirmed' " +
            "ORDER BY bs.seat_code";
        private const string MEMBER_SEATS_SQL =
            "SELECT bs.booking_id, bs.seat_code FROM booked_seats bs " +
            "JOIN bookings b ON b.id = bs.booking_id " +
            "WHERE b.member_id = @member_id ORDER BY bs.booking_id, bs.seat_code";

        // the connection string read from appsettings.json
        private readonly string _connection_string;

        // reads the connection string from the config file
        public Database(AppConfig config)
        {
            _connection_string = config.GetConnectionString();
        }

        // uses a given connection string, so a test can use its own database
        public Database(string connection_string)
        {
            _connection_string = connection_string;
        }

        // opens a connection, or throws a clear message if the database is down
        private SqlConnection OpenConnection()
        {
            SqlConnection connection = new SqlConnection(_connection_string);

            try
            {
                connection.Open();
            }
            catch (SqlException)
            {
                connection.Dispose();
                throw new InvalidOperationException(DATABASE_DOWN_TEXT);
            }

            return connection;
        }

        // checks whether a sql error means a unique rule was broken
        private static bool IsUniqueError(SqlException error)
        {
            return SqlErrors.IsUniqueError(error);
        }

        // makes a bigger array and copies the old items into it
        private static T[] Grow<T>(T[] old_items)
        {
            T[] new_items = new T[old_items.Length * 2];

            for (int i = 0; i < old_items.Length; i++)
            {
                new_items[i] = old_items[i];
            }

            return new_items;
        }

        // makes an array with exactly count items
        private static T[] Trim<T>(T[] items, int count)
        {
            T[] result = new T[count];

            for (int i = 0; i < count; i++)
            {
                result[i] = items[i];
            }

            return result;
        }

        // turns the tier text from the database back into the Tier enum
        private static Tier ReadTier(string tier_text)
        {
            Tier tier;

            if (!Enum.TryParse<Tier>(tier_text, out tier))
            {
                tier = Tier.Standard;
            }

            return tier;
        }

        // reads every film from the database and adds it to the hash table.
        // returns how many films were added.
        public int LoadFilms(HashTable<int, Film> film_table)
        {
            int loaded = 0;

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url, tmdb_id FROM films",
                connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    int id = reader.GetInt32(0);
                    string title = reader.GetString(1);
                    string genre = reader.GetString(2);
                    int year = reader.GetInt32(3);
                    int duration_minutes = reader.GetInt32(4);
                    int age_rating = reader.GetInt32(5);
                    string description = reader.IsDBNull(6) ? "" : reader.GetString(6);
                    string poster_file = reader.IsDBNull(7) ? "" : reader.GetString(7);
                    string trailer_url = reader.IsDBNull(8) ? "" : reader.GetString(8);
                    int? tmdb_id = reader.IsDBNull(9) ? (int?)null : reader.GetInt32(9);

                    Film film = new Film(id, title, genre, year, duration_minutes, age_rating, description, poster_file);
                    film.TrailerUrl = trailer_url;
                    film.TmdbId = tmdb_id;

                    if (film_table.Add(id, film))
                    {
                        loaded++;
                    }
                }
            }

            return loaded;
        }

        // saves a film with the id it already has (FilmService makes the next free id).
        // returns false if the id is already used.
        public bool SaveFilm(Film film)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "INSERT INTO films (id, title, genre, [year], duration_minutes, age_rating, description, poster_file, trailer_url, tmdb_id) " +
                "VALUES (@id, @title, @genre, @year, @duration_minutes, @age_rating, @description, @poster_file, @trailer_url, @tmdb_id)",
                connection))
            {
                command.Parameters.AddWithValue("@id", film.Id);
                command.Parameters.AddWithValue("@title", film.Title);
                command.Parameters.AddWithValue("@genre", film.Genre);
                command.Parameters.AddWithValue("@year", film.Year);
                command.Parameters.AddWithValue("@duration_minutes", film.DurationMinutes);
                command.Parameters.AddWithValue("@age_rating", film.AgeRating);
                command.Parameters.AddWithValue("@description", film.Description ?? "");
                command.Parameters.AddWithValue("@poster_file", film.PosterFile ?? "");
                command.Parameters.AddWithValue("@trailer_url", film.TrailerUrl ?? "");
                command.Parameters.AddWithValue("@tmdb_id", (object?)film.TmdbId ?? DBNull.Value);

                try
                {
                    command.ExecuteNonQuery();
                    return true;
                }
                catch (SqlException error)
                {
                    if (IsUniqueError(error))
                    {
                        return false;
                    }

                    throw;
                }
            }
        }



        // updates an existing film, false if the id is not found
        public bool UpdateFilm(Film film)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "UPDATE films SET title = @title, genre = @genre, [year] = @year, " +
                "duration_minutes = @duration_minutes, age_rating = @age_rating, " +
                "description = @description, poster_file = @poster_file, trailer_url = @trailer_url, tmdb_id = @tmdb_id WHERE id = @id",
                connection))
            {
                command.Parameters.AddWithValue("@id", film.Id);
                command.Parameters.AddWithValue("@title", film.Title);
                command.Parameters.AddWithValue("@genre", film.Genre);
                command.Parameters.AddWithValue("@year", film.Year);
                command.Parameters.AddWithValue("@duration_minutes", film.DurationMinutes);
                command.Parameters.AddWithValue("@age_rating", film.AgeRating);
                command.Parameters.AddWithValue("@description", film.Description ?? "");
                command.Parameters.AddWithValue("@poster_file", film.PosterFile ?? "");
                command.Parameters.AddWithValue("@trailer_url", film.TrailerUrl ?? "");
                command.Parameters.AddWithValue("@tmdb_id", (object?)film.TmdbId ?? DBNull.Value);

                try
                {
                    return command.ExecuteNonQuery() > 0;
                }
                catch (SqlException error)
                {
                    if (SqlErrors.IsRuleError(error))
                    {
                        return false;
                    }

                    throw;
                }
            }
        }

        // deletes a film by id, false if it is not found or a showing still uses it
        public bool DeleteFilm(int film_id)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "DELETE FROM films WHERE id = @id", connection))
            {
                command.Parameters.AddWithValue("@id", film_id);

                try
                {
                    return command.ExecuteNonQuery() > 0;
                }
                catch (SqlException error)
                {
                    // the foreign key from showings refuses the delete: a normal problem, not a crash
                    if (SqlErrors.IsRuleError(error))
                    {
                        return false;
                    }

                    throw;
                }
            }
        }

        // saves a member and returns the new id, or -1 if the email already exists
        public int SaveMember(Member member)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "INSERT INTO members (name, email, phone, tier, points, lifetime_points, joined_at, date_of_birth) " +
                "OUTPUT INSERTED.id " +
                "VALUES (@name, @email, @phone, @tier, @points, @lifetime_points, @joined_at, @date_of_birth)",
                connection))
            {
                command.Parameters.AddWithValue("@name", member.Name);
                command.Parameters.AddWithValue("@email", member.Email);
                command.Parameters.AddWithValue("@phone", member.Phone);
                command.Parameters.AddWithValue("@tier", member.Tier.ToString());
                command.Parameters.AddWithValue("@points", member.Points);
                command.Parameters.AddWithValue("@lifetime_points", member.LifetimePoints);
                command.Parameters.AddWithValue("@joined_at", member.JoinedAt);
                command.Parameters.AddWithValue("@date_of_birth", member.DateOfBirth.HasValue ? member.DateOfBirth.Value : DBNull.Value);

                try
                {
                    object? result = command.ExecuteScalar();
                    return Convert.ToInt32(result);
                }
                catch (SqlException error)
                {
                    if (IsUniqueError(error))
                    {
                        return -1;
                    }

                    throw;
                }
            }
        }

        // the occupancy report (card 509): every showing that starts from from_time up to (not including) to_time,
        // with its confirmed seats and the size of its screen. read only, parameterised
        public ShowingOccupancy[] GetShowingOccupancy(DateTime from_time, DateTime to_time)
        {
            ShowingOccupancy[] rows = new ShowingOccupancy[16];
            int count = 0;

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT s.id, s.film_id, s.screen_id, s.starts_at, " +
                "(SELECT COUNT(*) FROM booked_seats bs JOIN bookings b ON b.id = bs.booking_id " +
                "WHERE b.showing_id = s.id AND b.status = 'Confirmed'), " +
                "sc.row_count * sc.seats_per_row " +
                "FROM showings s JOIN screens sc ON sc.id = s.screen_id " +
                "WHERE s.starts_at >= @from_time AND s.starts_at < @to_time ORDER BY s.starts_at",
                connection))
            {
                command.Parameters.AddWithValue("@from_time", from_time);
                command.Parameters.AddWithValue("@to_time", to_time);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (count == rows.Length)
                        {
                            ShowingOccupancy[] bigger = new ShowingOccupancy[rows.Length * 2];
                            for (int copy = 0; copy < count; copy++)
                            {
                                bigger[copy] = rows[copy];
                            }
                            rows = bigger;
                        }

                        rows[count] = new ShowingOccupancy(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2),
                            reader.GetDateTime(3), reader.GetInt32(4), reader.GetInt32(5));
                        count++;
                    }
                }
            }

            ShowingOccupancy[] result = new ShowingOccupancy[count];
            for (int index = 0; index < count; index++)
            {
                result[index] = rows[index];
            }
            return result;
        }

        // the sales report (card 509): confirmed seats and money per film for bookings made from from_time
        // up to (not including) to_time. cancelled bookings are left out. read only, parameterised
        public FilmSales[] GetFilmSales(DateTime from_time, DateTime to_time)
        {
            FilmSales[] rows = new FilmSales[16];
            int count = 0;

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT t.film_id, SUM(t.seats), SUM(t.total) FROM (" +
                "SELECT s.film_id, b.total, (SELECT COUNT(*) FROM booked_seats bs WHERE bs.booking_id = b.id) AS seats " +
                "FROM bookings b JOIN showings s ON s.id = b.showing_id " +
                "WHERE b.status = 'Confirmed' AND b.created_at >= @from_time AND b.created_at < @to_time) t " +
                "GROUP BY t.film_id",
                connection))
            {
                command.Parameters.AddWithValue("@from_time", from_time);
                command.Parameters.AddWithValue("@to_time", to_time);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (count == rows.Length)
                        {
                            FilmSales[] bigger = new FilmSales[rows.Length * 2];
                            for (int copy = 0; copy < count; copy++)
                            {
                                bigger[copy] = rows[copy];
                            }
                            rows = bigger;
                        }

                        rows[count] = new FilmSales(reader.GetInt32(0), reader.GetInt32(1), reader.GetDecimal(2));
                        count++;
                    }
                }
            }

            FilmSales[] result = new FilmSales[count];
            for (int index = 0; index < count; index++)
            {
                result[index] = rows[index];
            }
            return result;
        }
        // how many bookings made from from_time up to (not including) to_time are cancelled (card 520).
        // there is no cancel date, so a cancelled booking counts in the week it was made. read only, parameterised
        public int GetCancelledCount(DateTime from_time, DateTime to_time)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT COUNT(*) FROM bookings WHERE status = 'Cancelled' AND created_at >= @from_time AND created_at < @to_time",
                connection))
            {
                command.Parameters.AddWithValue("@from_time", from_time);
                command.Parameters.AddWithValue("@to_time", to_time);
                return (int)command.ExecuteScalar();
            }
        }
        // returns every member, with tier, points, lifetime points and join date
        public Member[] GetAllMembers()
        {
            Member[] members = new Member[16];
            int count = 0;

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT id, name, email, phone, tier, points, lifetime_points, joined_at, date_of_birth FROM members",
                connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (count == members.Length)
                    {
                        members = Grow(members);
                    }

                    members[count] = new Member(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetString(3),
                        ReadTier(reader.GetString(4)),
                        reader.GetInt32(5),
                        reader.GetInt32(6),
                        reader.GetDateTime(7));
                    members[count].DateOfBirth = ReadDateOfBirth(reader);
                    count++;
                }
            }

            return Trim(members, count);
        }

        // returns one member by id, null if there is none
        public Member? GetMemberById(int member_id)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT id, name, email, phone, tier, points, lifetime_points, joined_at, date_of_birth FROM members WHERE id = @id",
                connection))
            {
                command.Parameters.AddWithValue("@id", member_id);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return null;
                    }

                    Member member = new Member(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetString(2),
                        reader.GetString(3),
                        ReadTier(reader.GetString(4)),
                        reader.GetInt32(5),
                        reader.GetInt32(6),
                        reader.GetDateTime(7));
                    member.DateOfBirth = ReadDateOfBirth(reader);
                    return member;
                }
            }
        }

        // sets or clears the date of birth of a member. returns true if the member was found.
        public bool UpdateMemberDateOfBirth(int member_id, DateTime? date_of_birth)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "UPDATE members SET date_of_birth = @date_of_birth WHERE id = @id",
                connection))
            {
                command.Parameters.AddWithValue("@date_of_birth", date_of_birth.HasValue ? date_of_birth.Value : DBNull.Value);
                command.Parameters.AddWithValue("@id", member_id);

                return command.ExecuteNonQuery() > 0;
            }
        }

        // card 501: one fact the agent remembers about a member
        public void SaveAgentFact(int member_id, string fact, DateTime created_at)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "INSERT INTO agent_memory (member_id, fact, created_at) VALUES (@member_id, @fact, @created_at)",
                connection))
            {
                command.Parameters.AddWithValue("@member_id", member_id);
                command.Parameters.AddWithValue("@fact", fact);
                command.Parameters.AddWithValue("@created_at", created_at);
                command.ExecuteNonQuery();
            }
        }

        // the newest facts of a member first, at most count
        public string[] GetLastAgentFacts(int member_id, int count)
        {
            if (count <= 0)
            {
                return new string[0];
            }

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT TOP (@count) fact FROM agent_memory WHERE member_id = @member_id ORDER BY created_at DESC, id DESC",
                connection))
            {
                command.Parameters.AddWithValue("@count", count);
                command.Parameters.AddWithValue("@member_id", member_id);

                string[] found = new string[count];
                int found_count = 0;
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (found_count < found.Length && reader.Read())
                    {
                        found[found_count] = reader.GetString(0);
                        found_count++;
                    }
                }

                string[] facts = new string[found_count];
                for (int index = 0; index < found_count; index++)
                {
                    facts[index] = found[index];
                }
                return facts;
            }
        }

        // the age rating of a film, -1 if there is no such film
        public int GetFilmAgeRating(int film_id)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT age_rating FROM films WHERE id = @id",
                connection))
            {
                command.Parameters.AddWithValue("@id", film_id);

                object? result = command.ExecuteScalar();
                return result == null ? -1 : Convert.ToInt32(result);
            }
        }

        // the date of birth is the 9th column of the member queries, empty for members without one
        private static DateTime? ReadDateOfBirth(SqlDataReader reader)
        {
            return reader.IsDBNull(8) ? (DateTime?)null : reader.GetDateTime(8);
        }

        // updates a member's points, lifetime points and tier. returns true if the member was found.
        public bool UpdateMemberPoints(int member_id, int points, int lifetime_points, Tier tier)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "UPDATE members SET points = @points, lifetime_points = @lifetime_points, tier = @tier WHERE id = @id",
                connection))
            {
                command.Parameters.AddWithValue("@points", points);
                command.Parameters.AddWithValue("@lifetime_points", lifetime_points);
                command.Parameters.AddWithValue("@tier", tier.ToString());
                command.Parameters.AddWithValue("@id", member_id);

                return command.ExecuteNonQuery() > 0;
            }
        }

        // changes the points of a member inside the open transaction, relative to what is stored (never below 0),
        // then sets the tier from the new lifetime points
        private static void ChangeMemberPoints(SqlConnection connection, SqlTransaction transaction,
            int member_id, int points_change, int lifetime_change)
        {
            int new_lifetime_points;

            using (SqlCommand command = new SqlCommand(CHANGE_POINTS_SQL, connection, transaction))
            {
                command.Parameters.AddWithValue("@points_change", points_change);
                command.Parameters.AddWithValue("@lifetime_change", lifetime_change);
                command.Parameters.AddWithValue("@member_id", member_id);

                object? result = command.ExecuteScalar();
                if (result == null)
                {
                    // no member row, so the whole transaction is undone
                    throw new InvalidOperationException("member not found, the points were not changed");
                }
                new_lifetime_points = Convert.ToInt32(result);
            }

            Tier new_tier = CinemaBooking.Services.LoyaltyService.TierForLifetimePoints(new_lifetime_points);

            using (SqlCommand tier_command = new SqlCommand(CHANGE_TIER_SQL, connection, transaction))
            {
                tier_command.Parameters.AddWithValue("@tier", new_tier.ToString());
                tier_command.Parameters.AddWithValue("@member_id", member_id);
                tier_command.ExecuteNonQuery();
            }
        }

        // saves a booking and its seats in one transaction and returns the new id.
        // a member booking also adds its points in the same transaction.
        // if a seat is already taken, nothing is saved and -1 is returned.
        public int SaveBooking(Booking booking)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int new_id;

                    using (SqlCommand command = new SqlCommand(INSERT_BOOKING_SQL, connection, transaction))
                    {
                        AddBookingParameters(command, booking);

                        new_id = Convert.ToInt32(command.ExecuteScalar());
                    }

                    for (int i = 0; i < booking.Seats.Length; i++)
                    {
                        using (SqlCommand seat_command = new SqlCommand(INSERT_SEAT_SQL, connection, transaction))
                        {
                            seat_command.Parameters.AddWithValue("@booking_id", new_id);
                            seat_command.Parameters.AddWithValue("@showing_id", booking.ShowingId);
                            seat_command.Parameters.AddWithValue("@seat_code", booking.Seats[i]);
                            seat_command.ExecuteNonQuery();
                        }
                    }

                    // a member booking changes the points in this same transaction, so they cannot be lost or overwritten
                    if (booking.MemberId.HasValue)
                    {
                        ChangeMemberPoints(connection, transaction, booking.MemberId.Value,
                            booking.PointsEarned - booking.PointsUsed, booking.PointsEarned);
                    }

                    transaction.Commit();
                    return new_id;
                }
                catch (SqlException error)
                {
                    transaction.Rollback();

                    // only a taken seat returns -1. any other error is passed on.
                    if (IsUniqueError(error) && error.Message.Contains(SEAT_RULE_NAME))
                    {
                        return -1;
                    }

                    throw;
                }
            }
        }

        // checks whether a booking reference is already used
        public bool ReferenceExists(string reference)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT COUNT(*) FROM bookings WHERE reference = @reference", connection))
            {
                command.Parameters.AddWithValue("@reference", reference);

                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        // returns the seat codes of one booking
        private string[] GetSeats(SqlConnection connection, int booking_id)
        {
            string[] seats = new string[8];
            int count = 0;

            using (SqlCommand command = new SqlCommand(
                "SELECT seat_code FROM booked_seats WHERE booking_id = @booking_id ORDER BY seat_code", connection))
            {
                command.Parameters.AddWithValue("@booking_id", booking_id);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (count == seats.Length)
                        {
                            seats = Grow(seats);
                        }

                        seats[count] = reader.GetString(0);
                        count++;
                    }
                }
            }

            return Trim(seats, count);
        }

        // returns the seat codes of all the bookings of one member in one query.
        // the key is the booking id, the value is the list of seat codes of that booking
        private HashTable<int, ChainList<string>> GetSeatsOfMember(SqlConnection connection, int member_id, int booking_count)
        {
            HashTable<int, ChainList<string>> seats_by_booking = HashTable<int, ChainList<string>>.ForItemCount(booking_count);

            using (SqlCommand command = new SqlCommand(MEMBER_SEATS_SQL, connection))
            {
                command.Parameters.AddWithValue("@member_id", member_id);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        AddSeatOfBooking(seats_by_booking, reader.GetInt32(0), reader.GetString(1));
                    }
                }
            }

            return seats_by_booking;
        }

        // gives each booking the seats found for it, in the order of the query
        private static void AttachSeats(Booking[] bookings, int count, HashTable<int, ChainList<string>> seats_by_booking)
        {
            for (int i = 0; i < count; i++)
            {
                ChainList<string>? seats = seats_by_booking.Find(bookings[i].Id);
                if (seats == null)
                {
                    bookings[i].Seats = new string[0];
                }
                else
                {
                    // ListAll gives the newest seat first, so they are turned back into the order of the query
                    string[] listed = seats.ListAll();
                    string[] in_order = new string[listed.Length];

                    for (int j = 0; j < listed.Length; j++)
                    {
                        in_order[j] = listed[listed.Length - 1 - j];
                    }

                    bookings[i].Seats = in_order;
                }
            }
        }

        // puts one seat code under its booking id
        private static void AddSeatOfBooking(HashTable<int, ChainList<string>> seats_by_booking, int booking_id, string seat_code)
        {
            ChainList<string>? seats = seats_by_booking.Find(booking_id);

            if (seats == null)
            {
                seats = new ChainList<string>();
                seats_by_booking.Add(booking_id, seats);
            }

            seats.Add(seat_code);
        }

        // fills in the parameters of INSERT_BOOKING_SQL. a member booking keeps no guest details
        private static void AddBookingParameters(SqlCommand command, Booking booking)
        {
            command.Parameters.AddWithValue("@reference", booking.Reference);
            command.Parameters.AddWithValue("@showing_id", booking.ShowingId);
            command.Parameters.AddWithValue("@member_id", booking.MemberId.HasValue ? booking.MemberId.Value : DBNull.Value);
            command.Parameters.AddWithValue("@guest_name", booking.MemberId.HasValue ? DBNull.Value : booking.GuestName);
            command.Parameters.AddWithValue("@guest_email", booking.MemberId.HasValue ? DBNull.Value : booking.GuestEmail);
            command.Parameters.AddWithValue("@guest_phone", booking.MemberId.HasValue ? DBNull.Value : booking.GuestPhone);
            command.Parameters.AddWithValue("@total", booking.Total);
            command.Parameters.AddWithValue("@points_earned", booking.PointsEarned);
            command.Parameters.AddWithValue("@points_used", booking.PointsUsed);
            command.Parameters.AddWithValue("@status", booking.Status.ToString());
            command.Parameters.AddWithValue("@created_at", booking.CreatedAt);
        }

        // ---------- async versions (card 479) (owner: divyesh) ----------
        // the website awaits these, so a request does not hold a thread while sql server works.
        // they run the same sql as the plain methods, which stay for the console app

        // opens a connection without blocking, or throws the same clear message as OpenConnection
        private async Task<SqlConnection> OpenConnectionAsync()
        {
            SqlConnection connection = new SqlConnection(_connection_string);

            try
            {
                await connection.OpenAsync();
            }
            catch (SqlException)
            {
                await connection.DisposeAsync();
                throw new InvalidOperationException(DATABASE_DOWN_TEXT);
            }

            return connection;
        }

        // the async version of GetTakenSeats, for the seat map
        public async Task<string[]> GetTakenSeatsAsync(int showing_id)
        {
            string[] seats = new string[16];
            int count = 0;

            using (SqlConnection connection = await OpenConnectionAsync())
            using (SqlCommand command = new SqlCommand(TAKEN_SEATS_SQL, connection))
            {
                command.Parameters.AddWithValue("@showing_id", showing_id);

                using (SqlDataReader reader = await command.ExecuteReaderAsync())
                {
                    while (await reader.ReadAsync())
                    {
                        if (count == seats.Length)
                        {
                            seats = Grow(seats);
                        }

                        seats[count] = reader.GetString(0);
                        count++;
                    }
                }
            }

            return Trim(seats, count);
        }

        // the async version of SaveBooking: the booking, its seats and the member points in one transaction.
        // a taken seat saves nothing and gives -1, any other error is passed on
        public async Task<int> SaveBookingAsync(Booking booking)
        {
            using (SqlConnection connection = await OpenConnectionAsync())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int new_id;

                    using (SqlCommand command = new SqlCommand(INSERT_BOOKING_SQL, connection, transaction))
                    {
                        AddBookingParameters(command, booking);
                        new_id = Convert.ToInt32(await command.ExecuteScalarAsync());
                    }

                    for (int i = 0; i < booking.Seats.Length; i++)
                    {
                        using (SqlCommand seat_command = new SqlCommand(INSERT_SEAT_SQL, connection, transaction))
                        {
                            seat_command.Parameters.AddWithValue("@booking_id", new_id);
                            seat_command.Parameters.AddWithValue("@showing_id", booking.ShowingId);
                            seat_command.Parameters.AddWithValue("@seat_code", booking.Seats[i]);
                            await seat_command.ExecuteNonQueryAsync();
                        }
                    }

                    if (booking.MemberId.HasValue)
                    {
                        await ChangeMemberPointsAsync(connection, transaction, booking.MemberId.Value,
                            booking.PointsEarned - booking.PointsUsed, booking.PointsEarned);
                    }

                    await transaction.CommitAsync();
                    return new_id;
                }
                catch (SqlException error)
                {
                    await transaction.RollbackAsync();

                    if (IsUniqueError(error) && error.Message.Contains(SEAT_RULE_NAME))
                    {
                        return -1;
                    }

                    throw;
                }
            }
        }

        // the async version of ChangeMemberPoints, inside the booking transaction
        private static async Task ChangeMemberPointsAsync(SqlConnection connection, SqlTransaction transaction,
            int member_id, int points_change, int lifetime_change)
        {
            int new_lifetime_points;

            using (SqlCommand command = new SqlCommand(CHANGE_POINTS_SQL, connection, transaction))
            {
                command.Parameters.AddWithValue("@points_change", points_change);
                command.Parameters.AddWithValue("@lifetime_change", lifetime_change);
                command.Parameters.AddWithValue("@member_id", member_id);

                object? result = await command.ExecuteScalarAsync();
                if (result == null)
                {
                    // no member row, so the whole transaction is undone
                    throw new InvalidOperationException("member not found, the points were not changed");
                }
                new_lifetime_points = Convert.ToInt32(result);
            }

            Tier new_tier = CinemaBooking.Services.LoyaltyService.TierForLifetimePoints(new_lifetime_points);

            using (SqlCommand tier_command = new SqlCommand(CHANGE_TIER_SQL, connection, transaction))
            {
                tier_command.Parameters.AddWithValue("@tier", new_tier.ToString());
                tier_command.Parameters.AddWithValue("@member_id", member_id);
                await tier_command.ExecuteNonQueryAsync();
            }
        }

        // the async version of GetBookingsForMember, for My bookings. newest first, each with its seats
        public async Task<Booking[]> GetBookingsForMemberAsync(int member_id)
        {
            Booking[] bookings = new Booking[8];
            int count = 0;

            using (SqlConnection connection = await OpenConnectionAsync())
            {
                using (SqlCommand command = new SqlCommand(
                    "SELECT " + BOOKING_COLUMNS + " FROM bookings WHERE member_id = @member_id ORDER BY created_at DESC",
                    connection))
                {
                    command.Parameters.AddWithValue("@member_id", member_id);

                    using (SqlDataReader reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            if (count == bookings.Length)
                            {
                                bookings = Grow(bookings);
                            }

                            bookings[count] = ReadBooking(reader);
                            count++;
                        }
                    }
                }

                // the reader is closed now, so the seats of all the bookings are read in one query
                HashTable<int, ChainList<string>> seats_by_booking = HashTable<int, ChainList<string>>.ForItemCount(count);

                using (SqlCommand seat_command = new SqlCommand(MEMBER_SEATS_SQL, connection))
                {
                    seat_command.Parameters.AddWithValue("@member_id", member_id);

                    using (SqlDataReader reader = await seat_command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            AddSeatOfBooking(seats_by_booking, reader.GetInt32(0), reader.GetString(1));
                        }
                    }
                }

                AttachSeats(bookings, count, seats_by_booking);
            }

            return Trim(bookings, count);
        }

        // the columns that every booking query reads, in this order
        private const string BOOKING_COLUMNS =
            "id, reference, showing_id, member_id, guest_name, guest_email, guest_phone, " +
            "total, points_earned, points_used, status, created_at";

        // turns the current row of a reader into a booking (seats are added later)
        private Booking ReadBooking(SqlDataReader reader)
        {
            BookingStatus status;

            if (!Enum.TryParse<BookingStatus>(reader.GetString(10), out status))
            {
                status = BookingStatus.Confirmed;
            }

            int? member_id = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3);
            string guest_name = reader.IsDBNull(4) ? "" : reader.GetString(4);
            string guest_email = reader.IsDBNull(5) ? "" : reader.GetString(5);
            string guest_phone = reader.IsDBNull(6) ? "" : reader.GetString(6);

            return new Booking(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt32(2),
                member_id,
                guest_name,
                guest_email,
                guest_phone,
                new string[0],
                reader.GetDecimal(7),
                reader.GetInt32(8),
                reader.GetInt32(9),
                status,
                reader.GetDateTime(11));
        }

        // returns every booking of one member, newest first
        public Booking[] GetBookingsForMember(int member_id)
        {
            Booking[] bookings = new Booking[8];
            int count = 0;

            using (SqlConnection connection = OpenConnection())
            {
                using (SqlCommand command = new SqlCommand(
                    "SELECT " + BOOKING_COLUMNS + " FROM bookings WHERE member_id = @member_id ORDER BY created_at DESC",
                    connection))
                {
                    command.Parameters.AddWithValue("@member_id", member_id);

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (count == bookings.Length)
                            {
                                bookings = Grow(bookings);
                            }

                            bookings[count] = ReadBooking(reader);
                            count++;
                        }
                    }
                }

                // the reader is closed now, so the seats of all the bookings are read in one query
                HashTable<int, ChainList<string>> seats_by_booking = GetSeatsOfMember(connection, member_id, count);
                AttachSeats(bookings, count, seats_by_booking);
            }

            return Trim(bookings, count);
        }

        // finds one booking by its reference. returns null if there is none.
        // every booking made at or after from_time, newest first, each with its seats (card 453)
        public Booking[] GetBookingsSince(DateTime from_time)
        {
            Booking[] bookings = new Booking[8];
            int count = 0;

            using (SqlConnection connection = OpenConnection())
            {
                using (SqlCommand command = new SqlCommand(
                    "SELECT " + BOOKING_COLUMNS + " FROM bookings WHERE created_at >= @from_time ORDER BY created_at DESC",
                    connection))
                {
                    command.Parameters.AddWithValue("@from_time", from_time);

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            if (count == bookings.Length)
                            {
                                bookings = Grow(bookings);
                            }

                            bookings[count] = ReadBooking(reader);
                            count++;
                        }
                    }
                }

                // the reader is closed now, so each booking's seats can be read on the same connection
                for (int i = 0; i < count; i++)
                {
                    bookings[i].Seats = GetSeats(connection, bookings[i].Id);
                }
            }

            Booking[] found = new Booking[count];
            for (int i = 0; i < count; i++)
            {
                found[i] = bookings[i];
            }
            return found;
        }

        public Booking? FindBooking(string reference)
        {
            Booking? booking = null;

            using (SqlConnection connection = OpenConnection())
            {
                using (SqlCommand command = new SqlCommand(
                    "SELECT " + BOOKING_COLUMNS + " FROM bookings WHERE reference = @reference", connection))
                {
                    command.Parameters.AddWithValue("@reference", reference);

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            booking = ReadBooking(reader);
                        }
                    }
                }

                if (booking != null)
                {
                    booking.Seats = GetSeats(connection, booking.Id);
                }
            }

            return booking;
        }

        // cancels a booking: sets the status to Cancelled and deletes its seats, in one transaction.
        // returns false if the booking does not exist or is already cancelled.
        public bool CancelBooking(int booking_id)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlTransaction transaction = connection.BeginTransaction())
            {
                try
                {
                    int changed;

                    using (SqlCommand command = new SqlCommand(
                        "UPDATE bookings SET status = 'Cancelled' WHERE id = @id AND status = 'Confirmed'",
                        connection, transaction))
                    {
                        command.Parameters.AddWithValue("@id", booking_id);
                        changed = command.ExecuteNonQuery();
                    }

                    if (changed == 0)
                    {
                        transaction.Rollback();
                        return false;
                    }

                    using (SqlCommand seat_command = new SqlCommand(
                        "DELETE FROM booked_seats WHERE booking_id = @id", connection, transaction))
                    {
                        seat_command.Parameters.AddWithValue("@id", booking_id);
                        seat_command.ExecuteNonQuery();
                    }

                    // a member booking gives the points back in this same transaction
                    int? member_id = null;
                    int points_earned = 0;
                    int points_used = 0;
                    using (SqlCommand read_command = new SqlCommand(
                        "SELECT member_id, points_earned, points_used FROM bookings WHERE id = @id",
                        connection, transaction))
                    {
                        read_command.Parameters.AddWithValue("@id", booking_id);

                        using (SqlDataReader reader = read_command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                if (!reader.IsDBNull(0))
                                {
                                    member_id = reader.GetInt32(0);
                                }
                                points_earned = reader.GetInt32(1);
                                points_used = reader.GetInt32(2);
                            }
                        }
                    }

                    if (member_id.HasValue)
                    {
                        ChangeMemberPoints(connection, transaction, member_id.Value, points_used - points_earned, -points_earned);
                    }

                    transaction.Commit();
                    return true;
                }
                catch (SqlException)
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }
        // returns the seat codes of the confirmed bookings of one showing
        public string[] GetTakenSeats(int showing_id)
        {
            using (SqlConnection connection = OpenConnection())
            {
                return ReadTakenSeats(connection, showing_id);
            }
        }

        // reads the taken seats using a connection that is already open
        private string[] ReadTakenSeats(SqlConnection connection, int showing_id)
        {
            string[] seats = new string[16];
            int count = 0;

            using (SqlCommand command = new SqlCommand(TAKEN_SEATS_SQL, connection))
            {
                command.Parameters.AddWithValue("@showing_id", showing_id);

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        if (count == seats.Length)
                        {
                            seats = Grow(seats);
                        }

                        seats[count] = reader.GetString(0);
                        count++;
                    }
                }
            }

            return Trim(seats, count);
        }

        // the highest showing id in the table, past showings included, 0 if there is none (BUG-18)
        public int GetHighestShowingId()
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand("SELECT ISNULL(MAX(id), 0) FROM showings", connection))
            {
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        // saves a showing. returns false if the id already exists or the screen is already
        // used at that time. the film and screen must exist.
        public bool SaveShowing(Showing showing)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "INSERT INTO showings (id, film_id, screen_id, starts_at, price) " +
                "VALUES (@id, @film_id, @screen_id, @starts_at, @price)",
                connection))
            {
                command.Parameters.AddWithValue("@id", showing.Id);
                command.Parameters.AddWithValue("@film_id", showing.FilmId);
                command.Parameters.AddWithValue("@screen_id", showing.ScreenId);
                command.Parameters.AddWithValue("@starts_at", showing.StartsAt);
                command.Parameters.AddWithValue("@price", showing.Price);

                try
                {
                    command.ExecuteNonQuery();
                    return true;
                }
                catch (SqlException error)
                {
                    if (IsUniqueError(error))
                    {
                        return false;
                    }

                    throw;
                }
            }
        }

        // loads every showing into the table, each with a seat grid that already
        // has its booked seats marked as taken. returns how many showings were added.
        public int LoadShowings(ShowingTable showing_table)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(SHOWING_SELECT, connection))
            {
                // read all the showings first, because one connection cannot run a second query while a reader is open
                int count;
                Showing[] showings = ReadShowings(command, out count);

                return AddWithTakenSeats(connection, showings, count, showing_table);
            }
        }

        // loads only the showings that start after from_time, each with a seat grid that already
        // has its booked seats marked as taken. returns how many showings were added.
        // showings that have started stay in the database, so the start-up reads and builds less
        public int LoadFutureShowings(ShowingTable showing_table, DateTime from_time)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(SHOWING_SELECT + " WHERE s.starts_at > @from_time", connection))
            {
                command.Parameters.AddWithValue("@from_time", from_time);

                int count;
                Showing[] showings = ReadShowings(command, out count);

                return AddWithTakenSeats(connection, showings, count, showing_table);
            }
        }

        // finds one showing by id, to show its film and time on a booking card. null if there is none.
        // the taken seats are not read and the showing is never put in the table, so nobody can book on it
        public Showing? FindShowingForDisplay(int showing_id)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(SHOWING_SELECT + " WHERE s.id = @showing_id", connection))
            {
                command.Parameters.AddWithValue("@showing_id", showing_id);

                int count;
                Showing[] found = ReadShowings(command, out count);

                if (count == 0)
                {
                    return null;
                }

                return found[0];
            }
        }

        // the columns and tables every showing query reads, the query adds its own WHERE if it needs one
        private const string SHOWING_SELECT =
            "SELECT s.id, s.film_id, s.screen_id, s.starts_at, s.price, sc.row_count, sc.seats_per_row " +
            "FROM showings s INNER JOIN screens sc ON sc.id = s.screen_id";

        // runs a showing query and gives back every row as a showing with an empty seat grid
        private Showing[] ReadShowings(SqlCommand command, out int count)
        {
            Showing[] showings = new Showing[8];
            count = 0;

            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    if (count == showings.Length)
                    {
                        showings = Grow(showings);
                    }

                    SeatGrid grid = new SeatGrid(reader.GetInt32(5), reader.GetInt32(6));

                    showings[count] = new Showing(
                        reader.GetInt32(0),
                        reader.GetInt32(1),
                        reader.GetInt32(2),
                        reader.GetDateTime(3),
                        reader.GetDecimal(4),
                        grid);
                    count++;
                }
            }

            return showings;
        }

        // marks the taken seats in each grid and adds the showings to the table. returns how many were added
        private int AddWithTakenSeats(SqlConnection connection, Showing[] showings, int count, ShowingTable showing_table)
        {
            int added = 0;

            for (int i = 0; i < count; i++)
            {
                string[] taken = ReadTakenSeats(connection, showings[i].Id);

                if (taken.Length > 0)
                {
                    showings[i].SeatGrid.BookSeats(taken);
                }

                if (showing_table.AddShowing(showings[i]))
                {
                    added++;
                }
            }

            return added;
        }


        // saves a screen with the id it already has. returns false if the screen is not valid,
        // or the id or the name is already used. never throws for those.
        public bool SaveScreen(CinemaScreen screen)
        {
            string errors;
            if (!screen.IsValid(out errors))
            {
                return false;
            }

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "INSERT INTO screens (id, name, row_count, seats_per_row) " +
                "VALUES (@id, @name, @row_count, @seats_per_row)",
                connection))
            {
                command.Parameters.AddWithValue("@id", screen.Id);
                command.Parameters.AddWithValue("@name", screen.Name);
                command.Parameters.AddWithValue("@row_count", screen.RowCount);
                command.Parameters.AddWithValue("@seats_per_row", screen.SeatsPerRow);

                try
                {
                    command.ExecuteNonQuery();
                    return true;
                }
                catch (SqlException error)
                {
                    // a used id or name, a size the table refuses or a name that is too long: a normal problem, not a crash
                    if (SqlErrors.IsRuleError(error))
                    {
                        return false;
                    }

                    throw;
                }
            }
        }

        // reads every screen from the database and adds it to the hash table.
        // returns how many screens were added.
        public int LoadScreens(HashTable<int, CinemaScreen> screen_table)
        {
            int loaded = 0;

            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "SELECT id, name, row_count, seats_per_row FROM screens", connection))
            using (SqlDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    CinemaScreen screen = new CinemaScreen(
                        reader.GetInt32(0),
                        reader.GetString(1),
                        reader.GetInt32(2),
                        reader.GetInt32(3));

                    if (screen_table.Add(screen.Id, screen))
                    {
                        loaded++;
                    }
                }
            }

            return loaded;
        }
        // deletes a showing by id. returns false if it is not found or it has bookings, never throws for those.
        public bool DeleteShowing(int showing_id)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "DELETE FROM showings WHERE id = @id", connection))
            {
                command.Parameters.AddWithValue("@id", showing_id);

                try
                {
                    return command.ExecuteNonQuery() > 0;
                }
                catch (SqlException error)
                {
                    // the foreign key from bookings refuses the delete: a normal problem, not a crash
                    if (SqlErrors.IsRuleError(error))
                    {
                        return false;
                    }

                    throw;
                }
            }
        }

        // changes the price of one showing, the booked seats keep the price they were sold at (card 510)
        public bool UpdateShowingPrice(int showing_id, decimal price)
        {
            using (SqlConnection connection = OpenConnection())
            using (SqlCommand command = new SqlCommand(
                "UPDATE showings SET price = @price WHERE id = @id", connection))
            {
                command.Parameters.AddWithValue("@id", showing_id);
                command.Parameters.AddWithValue("@price", price);
                return command.ExecuteNonQuery() > 0;
            }
        }
    }
}