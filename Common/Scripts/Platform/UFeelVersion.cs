using Godot;
using UFeel;

namespace GameHub.Common
{
    public sealed partial class UFeelVersion : Node
    {
        public const string Required = "2.3.0";

        public override void _EnterTree() => UFeelAPI.RequireVersion(Required);
    }
}
