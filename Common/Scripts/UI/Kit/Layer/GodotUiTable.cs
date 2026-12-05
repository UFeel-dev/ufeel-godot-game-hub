using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiTable : GodotUiNode, IUiTable
    {
        private readonly UiTable table;

        public GodotUiTable(UiTable table, UiRect rect)
            : base(table.Root, rect)
        {
            this.table = table;
        }

        public int Count => table.Count;

        public int Selected => table.Selected;

        public int VisibleRows => table.VisibleRows;

        public bool Interactive { get => table.Interactive; set => table.Interactive = value; }

        public bool HasFocus { get => table.HasFocus; set => table.HasFocus = value; }

        public bool AllowBack { get => table.AllowBack; set => table.AllowBack = value; }

        public bool Wraps { get => table.Wraps; set => table.Wraps = value; }

        public bool PlaysSounds { get => table.PlaysSounds; set => table.PlaysSounds = value; }

        public void SetRows(IReadOnlyList<TableRow> rows, int selected) => table.SetRows(rows, selected);

        public void SetRow(int index, TableRow row) => table.SetRow(index, row);

        public void SelectRow(int index) => table.Select(index);

        public TableEvent HandleInput(float deltaTime, IPointer mouse) => table.HandleInput(deltaTime, (PointerInput)mouse);

        public void Tick(float deltaTime) => table.Tick(deltaTime);
    }
}
