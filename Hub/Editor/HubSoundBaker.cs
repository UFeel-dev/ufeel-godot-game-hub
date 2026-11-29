#if TOOLS
using GameHub.Common.Editor;
using Godot;

namespace GameHub.Hub.Editor
{
    public static class HubSoundBaker
    {
        public static void Bake()
        {
            GameSoundBaker.Write("res://Hub/Audio/HubCarouselHum.wav", HubSynth.CarouselHum());
            EditorInterface.Singleton.GetResourceFilesystem().Scan();
        }
    }
}
#endif
