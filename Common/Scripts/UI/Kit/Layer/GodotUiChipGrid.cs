using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiChipGrid : GodotUiNode, IUiChipGrid
    {
        private readonly UiChipGrid grid;

        public GodotUiChipGrid(UiChipGrid grid, UiRect rect)
            : base(grid.Root, rect)
        {
            this.grid = grid;
        }

        public int Count => grid.Count;

        public int Selected => grid.Selected;

        public bool HasFocus { get => grid.HasFocus; set => grid.HasFocus = value; }

        public int? Marked { get => grid.Marked; set => grid.Marked = value; }

        public TableEvent HandleInput(float deltaTime, IPointer mouse) => grid.HandleInput(deltaTime, (PointerInput)mouse);

        public void Paint() => grid.Paint();

        public void Tick(float deltaTime) => grid.Tick(deltaTime);
    }
}
