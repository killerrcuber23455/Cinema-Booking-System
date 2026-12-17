// why an ai call failed, so a screen can show the right short line without matching on text (owner: shankar)
namespace CinemaBooking.Agent
{
    public enum AiFailureKind
    {
        None,
        Busy,
        KeyRefused,
        Timeout,
        Other
    }
}