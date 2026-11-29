using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class DoorIdentifier : Node3D
    {
        [Export] private int doorId;
        [Export] private string doorName = string.Empty;
        [Export] private DoorTrigger trigger = null!;
        [Export] private DoorController controller = null!;
        [Export] private DoorChainController chain = null!;
        [Export] private Light3D doorLight = null!;

        public int DoorId => doorId;

        public int Number => doorId + 1;

        public string DoorName => doorName;

        public DoorTrigger Trigger => trigger;

        public DoorController Controller => controller;

        public DoorChainController Chain => chain;

        public void Setup(int id, string name)
        {
            doorId = id;
            doorName = name;
        }

        public void SetLight(Color color)
        {
            doorLight.LightColor = color;
            NodeState.SetActive(doorLight, true);
        }
    }
}
