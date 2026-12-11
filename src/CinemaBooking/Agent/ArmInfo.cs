// one arm as the AI is told about it: name, short description and input names (owner: shankar)
namespace CinemaBooking.Agent
{
    public class ArmInfo
    {
        public string Name { get; }
        public string Description { get; }
        public string[] InputNames { get; }

        public ArmInfo(string name, string description, string[] input_names)
        {
            Name = name;
            Description = description;
            InputNames = input_names;
        }
    }
}
