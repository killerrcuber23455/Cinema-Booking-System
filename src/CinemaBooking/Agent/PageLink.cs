// a page of the site the agent opens for the person, only built by open_page from a fixed list (card 523) (owner: divyesh)
namespace CinemaBooking.Agent
{
    public class PageLink
    {
        // the address inside the site, for example /film.html?id=3
        public string Url { get; }

        // the name of the page the person sees, for example What's on
        public string Label { get; }

        public PageLink(string url, string label)
        {
            Url = url;
            Label = label;
        }
    }
}
