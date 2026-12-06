using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiGazeMarker : IUiGazeMarker
    {
        private readonly GazeMarker marker;

        public GodotUiGazeMarker(GazeMarker marker)
        {
            this.marker = marker;
        }

        public void Show((float X, float Y)? point, float progress, float deltaTime) => marker.Set(point, progress, deltaTime);
    }
}
