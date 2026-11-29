using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class HubAtmosphere : Node
    {
        [Export] private HubSoundSet sounds = null!;
        [Export] private CarouselRotator carousel = null!;

        private HubWelcome? welcome;

        public HubAudio Audio { get; private set; } = null!;

        public override void _Ready()
        {
            Audio = new HubAudio(this, sounds);
            welcome = HubWelcome.ShowOnFirstVisit(UiKit.Shared, this);
        }

        public override void _ExitTree()
        {
            welcome?.Close();
            Audio.Stop();
        }

        public override void _Process(double delta)
        {
            bool hubActive = SceneLoader.IsHubActive;
            Audio.Tick((float)delta, hubActive, carousel.IsRotatingToTarget);

            if (welcome != null && welcome.Tick(GameTime.UnscaledDelta))
                welcome = null;
        }
    }
}
