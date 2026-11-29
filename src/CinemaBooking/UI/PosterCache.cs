// keeps the loaded posters and their small copies alive while the user moves between pages (card 445)
// this is the empty first version, every method fails until the tests are green
using System;
using System.Drawing;

namespace CinemaBooking.UI
{
    public class PosterCache : IDisposable
    {
        public PosterCache(Func<string, Image?> loader)
        {
        }

        public int PosterCount => throw new NotImplementedException();

        public int ThumbCount => throw new NotImplementedException();

        public Image? Poster(string poster_file) => throw new NotImplementedException();

        public Bitmap? Thumb(string poster_file, int width, int height, Func<Image, int, int, Bitmap> make)
            => throw new NotImplementedException();

        public void ForgetThumbs() => throw new NotImplementedException();

        public void Dispose() => throw new NotImplementedException();
    }
}
