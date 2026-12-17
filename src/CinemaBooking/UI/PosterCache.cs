// keeps the loaded posters and their small copies alive while the user moves between pages (card 445)
// the main window owns one cache, so going from Films to Members and back does not read the files again.
// the lookups use our own HashTable, the images are freed here and nowhere else
using System;
using System.Drawing;
using CinemaBooking.DataStructures;

namespace CinemaBooking.UI
{
    public class PosterCache : IDisposable
    {
        // a poster that has no file is remembered as null, so the disk is not asked again
        private class PosterSlot
        {
            public Image? Picture;

            public PosterSlot(Image? picture)
            {
                Picture = picture;
            }
        }

        private readonly Func<string, Image?> _loader;
        private HashTable<string, PosterSlot> _posters = new HashTable<string, PosterSlot>();
        private HashTable<string, Bitmap> _thumbs = new HashTable<string, Bitmap>();

        public PosterCache(Func<string, Image?> loader)
        {
            _loader = loader;
        }

        public int PosterCount => _posters.Count;

        public int ThumbCount => _thumbs.Count;

        // the poster of a file, read from disk the first time only
        public Image? Poster(string poster_file)
        {
            PosterSlot? slot = _posters.Find(poster_file);

            if (slot == null)
            {
                slot = new PosterSlot(_loader(poster_file));
                _posters.Add(poster_file, slot);
            }

            return slot.Picture;
        }

        // the small copy of a poster at one size, made by make() the first time that size is asked for
        public Bitmap? Thumb(string poster_file, int width, int height, Func<Image, int, int, Bitmap> make)
        {
            string key = poster_file + "|" + width + "x" + height;
            Bitmap? found = _thumbs.Find(key);

            if (found != null)
            {
                return found;
            }

            Image? poster = Poster(poster_file);

            if (poster == null)
            {
                return null;
            }

            Bitmap thumb = make(poster, width, height);
            _thumbs.Add(key, thumb);
            return thumb;
        }

        // frees every small copy, used when the cards change size so old sizes do not pile up
        public void ForgetThumbs()
        {
            foreach (Bitmap thumb in _thumbs.ListAll())
            {
                thumb.Dispose();
            }

            _thumbs = new HashTable<string, Bitmap>();
        }

        public void Dispose()
        {
            ForgetThumbs();

            foreach (PosterSlot slot in _posters.ListAll())
            {
                slot.Picture?.Dispose();
            }

            _posters = new HashTable<string, PosterSlot>();
        }
    }
}
