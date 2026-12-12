// the sizes of the landing window and its card, so a form never needs a scroll bar (owner: divyesh)
// the card is made as tall as its form needs. the window is made big enough for the tallest form (the sign up form),
// but never taller than the screen has room for: on a small screen or at a large Windows scale the card is cut to fit
// the window and the form gets a scroll bar, so the buttons stay reachable
using System;

namespace CinemaBooking.UI
{
    public static class LandingLayout
    {
        public const int WINDOW_WIDTH = 1000;
        public const int WINDOW_HEIGHT = 800;

        // the card of the first view (logo, one line and the buttons)
        public const int HOME_CARD_HEIGHT = 440;

        // a form starts under the logo and keeps a little space at the bottom of the card
        public const int FORM_TOP = 96;
        public const int FORM_BOTTOM_PADDING = 16;

        // the free space the window keeps above and below the card
        public const int WINDOW_MARGIN = 24;

        // the height the form itself needs: its title, rows, button and the room under them (FormParts works it out)
        public static int FormHeight(int row_count)
        {
            return FormParts.HeightForRows(row_count);
        }

        // the height of the card for a form with this many box rows
        public static int CardHeightForForm(int row_count)
        {
            return FORM_TOP + FormHeight(row_count) + FORM_BOTTOM_PADDING;
        }

        // the smallest window: the first view of the card and the free space above and below it
        public const int MIN_WINDOW_HEIGHT = HOME_CARD_HEIGHT + (2 * WINDOW_MARGIN);

        // the window height for a screen with this much room (in the same units as WINDOW_HEIGHT): the normal height,
        // or less on a short screen, but never below the first view of the card
        public static int WindowHeightFor(int available_height)
        {
            return Math.Max(MIN_WINDOW_HEIGHT, Math.Min(WINDOW_HEIGHT, available_height));
        }

        // the card height for a form in a window of this height: what the form needs, or less when the window is short
        public static int CardHeightFitted(int row_count, int window_height)
        {
            return Math.Min(CardHeightForForm(row_count), window_height - (2 * WINDOW_MARGIN));
        }

        // true when the form needs more than the card can have in this window, so the form must scroll
        public static bool FormIsCut(int row_count, int window_height)
        {
            return CardHeightForForm(row_count) > window_height - (2 * WINDOW_MARGIN);
        }

        // true when the card for this many rows fits inside the window, so the form needs no scroll bar
        public static bool FormFitsWithoutScrolling(int row_count)
        {
            return CardHeightForForm(row_count) + (2 * WINDOW_MARGIN) <= WINDOW_HEIGHT;
        }
    }
}
