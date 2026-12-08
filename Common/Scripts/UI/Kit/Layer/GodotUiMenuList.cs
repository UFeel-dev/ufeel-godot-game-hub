using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class GodotUiMenuList : IUiMenuList
    {
        private readonly MenuList list;

        public GodotUiMenuList(MenuList list)
        {
            this.list = list;
        }

        public int Selected => list.Selected;

        public bool AllowBack { get => list.AllowBack; set => list.AllowBack = value; }

        public void SetItem(int index, MenuEntry item) => list.SetItem(index, item);

        public void SetItems(IReadOnlyList<MenuEntry> items, int selected) => list.SetItems(items, selected);

        public void SelectItem(int index) => list.Select(index);

        public MenuAction HandleInput(float deltaTime, IPointer mouse) => list.HandleInput(deltaTime, (PointerInput)mouse);

        public void Tick(float deltaTime) => list.Tick(deltaTime);
    }
}
