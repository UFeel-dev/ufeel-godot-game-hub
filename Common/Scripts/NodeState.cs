using Godot;

namespace GameHub.Common
{
    public static class NodeState
    {
        public static void SetActive(Node node, bool active)
        {
            if (node is Node3D spatial)
                spatial.Visible = active;
            else if (node is CanvasItem item)
                item.Visible = active;
            node.ProcessMode = active ? Node.ProcessModeEnum.Inherit : Node.ProcessModeEnum.Disabled;
        }

        public static bool IsActive(Node node)
        {
            return node.ProcessMode != Node.ProcessModeEnum.Disabled && (node is not Node3D spatial || spatial.Visible);
        }
    }
}
