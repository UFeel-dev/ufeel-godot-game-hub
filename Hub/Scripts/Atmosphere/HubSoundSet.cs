using Godot;

namespace GameHub.Hub
{
    [GlobalClass]
    public partial class HubSoundSet : Resource
    {
        [Export] public AudioStream? CarouselHum { get; set; }
    }
}
