using System.Collections.Generic;
using System.Linq;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public sealed partial class DoorSelectionManager : Node, IDoorMenuView, IDoorStage
    {
        private static readonly Key[] DigitKeys = { Key.Key0, Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Key5, Key.Key6, Key.Key7, Key.Key8, Key.Key9 };
        private static readonly Key[] KeypadKeys = { Key.Kp0, Key.Kp1, Key.Kp2, Key.Kp3, Key.Kp4, Key.Kp5, Key.Kp6, Key.Kp7, Key.Kp8, Key.Kp9 };

        [Export] private CarouselRotator carouselRotator = null!;
        [Export] private Node3D doorHoldersParent = null!;
        [Export] private Node3D? stairsRoot;
        [Export] private ConsoleStand console = null!;

        private readonly Dictionary<int, DoorIdentifier> holders = new();
        private readonly Dictionary<int, HubDoor> doors = new();
        private readonly PointerInput mouse = new();

        private DoorPicker picker = null!;
        private DoorMenu menu = null!;
        private DoorSelection selection = null!;
        private HubStairs? stairs;
        private FirstPersonController? rider;
        private DoorTrigger? labelledTrigger;
        private string? enterLabel;
        private bool typedAway;
        private bool usingMenu;
        private bool menuShown;

        int IDoorMenuView.Selected => picker.List.Selected;

        bool IDoorStage.IsRotating => carouselRotator.IsRotatingToTarget;

        bool IDoorStage.AreStairsHidden => stairs is not { IsHidden: false };

        bool IDoorStage.AreStairsRaised => stairs is not { IsRaised: false };

        public override void _Ready()
        {
            foreach (DoorIdentifier door in doorHoldersParent.GetChildren().OfType<DoorIdentifier>())
            {
                Color color = door.Controller.DoorColor;
                holders.Add(door.DoorId, door);
                doors.Add(door.DoorId, new HubDoor(door.DoorId, door.Number, door.DoorName ?? string.Empty, new Rgba(color.R, color.G, color.B), door.Trigger.IsInProgress));
            }

            List<HubDoor> all = doors.Values.ToList();
            picker = new DoorPicker(UiKit.Shared, this, DoorMenu.RowsFor(all));
            menu = new DoorMenu(this, all, GoTo, EnterNow);
            console.Setup(menu);
            selection = new DoorSelection(this);
            if (stairsRoot != null)
                stairs = new HubStairs(stairsRoot);
        }

        public override void _Process(double delta)
        {
            stairs?.Tick((float)delta, Rider());
            selection.Tick();
            bool visible = SceneLoader.IsHubActive;
            picker.SetVisible(visible);
            if (!visible)
            {
                console.Tick(false);
                return;
            }

            float deltaTime = GameTime.UnscaledDelta;
            if (UiFocus.IsFree)
                HandControl.Listen();

            mouse.Tick();
            bool skipping = SceneLoader.Instance?.IsEntering == true;
            bool walking = skipping || SceneLoader.Instance?.IsWalkingIn == true;
            if (!UiFocus.IsCaptured)
            {
                usingMenu = CursorState.Current != Input.MouseModeEnum.Captured;
                menuShown = usingMenu || EyeControl.IsOn || HandControl.IsAwake || typedAway;
            }

            console.Tick(UiFocus.IsFree && !walking && !usingMenu && !EyeControl.IsOn && !HandControl.IsAwake);
            HubDoor? target = walking ? null : (usingMenu ? menu.Highlighted : null) ?? menu.Target;
            picker.List.UseVerticalKeys = usingMenu;
            picker.List.UseGaze = !walking;
            picker.Tick(deltaTime, menuShown);
            picker.SetHints(usingMenu, menu.IsInCategory, EyeControl.IsOn, GameSettings.HandControl, console.Hint ?? CurrentEnterLabel(), console.Hint == target?.SkipLabel ? null : target?.SkipLabel);
            picker.SetGaze(EyeControl.IsOn, walking);

            if (!UiFocus.IsFree || skipping)
                return;

            if (KeyBinds.Down(KeyAction.EnterRoom))
                menu.Enter(target);

            if (KeyBinds.Down(KeyAction.EyeControl))
                GameSettings.ToggleEyeControl();
            if (KeyBinds.Down(KeyAction.HandControl))
                GameSettings.ToggleHandControl();

            picker.List.AllowBack = menu.CanGoBack;
            HandleDigits();
            typedAway &= menu.IsTyping;
            if (!walking)
                menu.Handle(picker.List.HandleGazeInput(), true);

            if (usingMenu)
                menu.Handle(picker.List.HandleInput(deltaTime, mouse), HandControl.Pressed);
            else if (HandControl.IsAwake)
                menu.Handle(picker.List.HandlePointerInput(deltaTime, mouse), HandControl.Pressed);
            else if (menu.IsTyping && MenuKeys.Confirm())
                menu.Handle(MenuAction.Confirmed, false);
            else if (menu.IsTyping && MenuKeys.Back())
                menu.Handle(MenuAction.Back, false);
        }

        private static DoorIdentifier? FindDoorOf(Node trigger)
        {
            Node? node = trigger;
            while (node != null && node is not DoorIdentifier)
                node = node.GetParent();
            return node as DoorIdentifier;
        }

        private FirstPersonController? Rider()
        {
            if (rider == null || !IsInstanceValid(rider))
                rider = GetTree().GetFirstNodeInGroup(Groups.Player) as FirstPersonController;

            return rider;
        }

        private string? CurrentEnterLabel()
        {
            if (DoorTrigger.InRange != labelledTrigger)
            {
                labelledTrigger = DoorTrigger.InRange;
                DoorIdentifier? door = labelledTrigger != null ? FindDoorOf(labelledTrigger) : null;
                enterLabel = door != null ? doors[door.DoorId].EnterLabel : null;
            }

            return enterLabel;
        }

        private void HandleDigits()
        {
            for (int digit = 0; digit <= 9; digit++)
            {
                if (FrameInput.KeyDown(DigitKeys[digit]) || FrameInput.KeyDown(KeypadKeys[digit]))
                {
                    menu.Type(digit);
                    typedAway = console.Hint == null;
                }
            }

            if (FrameInput.KeyDown(Key.Backspace))
                menu.Erase();
        }

        private void GoTo(HubDoor door, bool walkIn)
        {
            DoorTrigger trigger = holders[door.Id].Trigger;
            if (!door.IsInProgress)
                SceneLoader.Instance?.Prefetch(trigger.TargetScene);

            selection.Select(door.Id);
            SceneLoader.Instance?.StopWalking();
            if (walkIn && !door.IsInProgress && Rider() is { } player)
                SceneLoader.Instance?.WalkIn(player, trigger, () => selection.IsReady(door.Id));
        }

        private void EnterNow(HubDoor door)
        {
            if (Rider() is not { } player)
                return;

            SceneLoader.Instance?.StopWalking();
            SceneLoader.Instance?.EnterNow(player, holders[door.Id].Trigger, () => selection.Place(door.Id));
        }

        void IDoorMenuView.Show(string title, IReadOnlyList<MenuEntry> entries, int selected) => picker.Show(title, entries, selected);

        void IDoorMenuView.SelectRow(int index) => picker.List.Select(index);

        void IDoorMenuView.ShowNumber(string number, bool isMissing)
        {
            string footer = isMissing ? $"[color=#{UiTheme.Hex(UiTheme.Danger)}]No door {number}[/color]" : $"Door [b]{number}[/b]";
            picker.SetFooter(number.Length > 0 ? footer : string.Empty);
        }

        void IDoorStage.RotateTo(int door) => carouselRotator.RotateToDoor(door);

        void IDoorStage.Lower(int door) => holders[door].Chain?.Extend();

        void IDoorStage.Lift(int door) => holders[door].Chain?.Retract();

        void IDoorStage.MoveStairs(bool up)
        {
            if (up)
                stairs?.Rise();
            else
                stairs?.Sink();
        }

        void IDoorStage.Place(int door)
        {
            carouselRotator.PlaceDoor(door);
            holders[door].Chain?.Place();
            stairs?.Place();
        }

        void IDoorStage.UnloadRoom() => SceneLoader.Instance?.UnloadPendingRoom();
    }
}
