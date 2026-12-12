// builds the real TMDB refresh service from the api key in appsettings.json, or nothing when no key is set (owner: kushal, card 485)
using System;
using System.Net.Http;
using CinemaBooking.Data;
using CinemaBooking.Models;

namespace CinemaBooking.Services
{
    public static class TmdbSetup
    {
        // the refresh service for the button and the daily check, or null when there is no key or no config file
        // the handler is a parameter so the tests can give a fake one and never use the network
        public static TmdbRefreshService? Create(AppConfig config, IDatabase database, FilmService film_service, string posters_folder, HttpMessageHandler? handler = null)
        {
            throw new NotImplementedException();
        }
    }
}