using System;
using System.Collections.Generic;
using System.Globalization;
using GameHub.Common;
using Godot;

namespace GameHub.Hub
{
    public partial class DoorSelectionManager : Node
    {
        private const int MaxDigits = 3;
        private const string CategorySeparator = " - ";
        private const string OtherCategory = "Other";
        private const string RootTitle = "Rooms";
        private const string BackLabel = "Back";
        private const string InProgressCaption = "In progress";
        private const string RoomSeparator = "      ";
        private const float InProgressPlateAlpha = 0.4f;

        private static readonly Key[] DigitKeys = { Key.Key0, Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Key5, Key.Key6, Key.Key7, Key.Key8, Key.Key9 };
        private static readonly Key[] KeypadKeys = { Key.Kp0, Key.Kp1, Key.Kp2, Key.Kp3, Key.Kp4, Key.Kp5, Key.Kp6, Key.Kp7, Key.Kp8, Key.Kp9 };

        [Export] private CarouselRotator carouselRotator = null!;
        [Export] private Node3D doorHoldersParent = null!;
        [Export] private Node3D? stairsRoot;

        private readonly List<DoorCategory<DoorIdentifier>> categories = new();
        private readonly List<MenuEntry> entries = new();
        private readonly PointerInput mouse = new();
        private readonly GazeMenuInput gaze = new();

        private DoorPicker picker = null!;
        private HubStairs? stairs;
        private FirstPersonController? rider;
        private DoorCategory<DoorIdentifier>? openCategory;
        private DoorChainController? loweredChain;
        private int selection;
        private string typed = string.Empty;
        private string? notice;
        private DoorTrigger? labelledTrigger;
        private string? enterLabel;

        private static (string Category, string Room) SplitName(string doorName)
        {
            int separator = doorName.IndexOf(CategorySeparator, StringComparison.Ordinal);
            return separator < 0
                ? (OtherCategory, doorName)
                : (doorName[..separator], doorName[(separator + CategorySeparator.Length)..]);
        }

        private static bool IsInProgress(DoorIdentifier door)
        {
            return door.Trigger.IsInProgress;
        }

        private static string? EnterLabel(DoorTrigger? trigger)
        {
            if (trigger == null || trigger.IsInProgress)
                return null;

            DoorIdentifier? door = FindDoorOf(trigger);
            return door != null && !string.IsNullOrEmpty(door.DoorName) ? $"Enter {SplitName(door.DoorName).Room}" : "Enter";
        }

        public override void _Ready()
        {
            BuildCategories();
            int rows = categories.Count;
            foreach (DoorCategory<DoorIdentifier> category in categories)
                rows = Math.Max(rows, category.Doors.Count + 1);

            picker = new DoorPicker(UiKit.Shared, this, rows);
            ShowRoot(0);
            if (stairsRoot != null)
                stairs = new HubStairs(stairsRoot);
        }

        public override void _Process(double delta)
        {
            stairs?.Tick((float)delta, Rider());
            bool visible = SceneLoader.IsHubActive;
            picker.SetVisible(visible);
            if (!visible)
                return;

            float deltaTime = GameTime.UnscaledDelta;
            if (UiFocus.IsFree)
                HandControl.Listen();

            mouse.Tick();
            bool usingMenu = Input.MouseMode != Input.MouseModeEnum.Captured;
            picker.List.UseVerticalKeys = usingMenu;
            picker.Tick(deltaTime, usingMenu || gaze.IsOn || HandControl.IsAwake);
            picker.SetHints(usingMenu, openCategory != null, gaze.IsOn, GameSettings.HandControl, CurrentEnterLabel());
            picker.SetGaze(gaze.IsOn ? gaze : null, UiFocus.IsFree, deltaTime);

            if (!UiFocus.IsFree)
                return;

            if (KeyBinds.Down(KeyAction.EyeControl))
                gaze.Toggle();
            if (KeyBinds.Down(KeyAction.HandControl))
                GameSettings.ToggleHandControl();

            picker.List.AllowBack = openCategory != null || typed.Length > 0;
            HandleDigits();
            HandleGaze(deltaTime);

            if (usingMenu)
                HandleMenu(picker.List.HandleInput(deltaTime, mouse));
            else if (HandControl.IsAwake)
                HandleMenu(picker.List.HandlePointerInput(deltaTime, mouse));
            else if (typed.Length > 0 && MenuKeys.Confirm())
                GoToTyped();
            else if (typed.Length > 0 && MenuKeys.Back())
                SetTyped(string.Empty);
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
                enterLabel = EnterLabel(labelledTrigger);
            }

            return enterLabel;
        }

        private void HandleGaze(float deltaTime)
        {
            switch (gaze.Tick(deltaTime))
            {
                case GazeAction.Previous:
                    StepAround(-1);
                    break;
                case GazeAction.Next:
                    StepAround(1);
                    break;
                case GazeAction.Open:
                    GameSounds.Play(SoundCue.MenuConfirm);
                    ConfirmSelection();
                    break;
            }
        }

        private void StepAround(int step)
        {
            if (entries.Count < 2)
                return;

            GameSounds.Play(SoundCue.MenuMove);
            picker.List.Select((picker.List.Selected + step + entries.Count) % entries.Count);
        }

        private void HandleMenu(MenuAction action)
        {
            switch (action)
            {
                case MenuAction.Confirmed when typed.Length > 0:
                    GoToTyped();
                    break;
                case MenuAction.Confirmed:
                case MenuAction.Increase when openCategory == null:
                    ConfirmSelection();
                    break;
                case MenuAction.Back when typed.Length > 0:
                    SetTyped(string.Empty);
                    break;
                case MenuAction.Back:
                case MenuAction.Decrease:
                    CloseCategory();
                    break;
            }
        }

        private void ConfirmSelection()
        {
            if (entries.Count == 0)
                return;

            int index = picker.List.Selected;
            if (openCategory == null)
                ShowCategory(categories[index], 0);
            else if (index < openCategory.Doors.Count)
                GoTo(openCategory.Doors[index]);
            else
                CloseCategory();
        }

        private void BuildCategories()
        {
            List<DoorIdentifier> doors = new();
            foreach (Node child in doorHoldersParent.GetChildren())
            {
                if (child is DoorIdentifier identifier && !string.IsNullOrEmpty(identifier.DoorName))
                    doors.Add(identifier);
            }

            doors.Sort((left, right) => left.DoorId.CompareTo(right.DoorId));
            foreach (DoorIdentifier door in doors)
            {
                string name = SplitName(door.DoorName).Category;
                DoorCategory<DoorIdentifier>? category = categories.Find(existing => existing.Name == name);
                if (category == null)
                {
                    category = new DoorCategory<DoorIdentifier>(name);
                    categories.Add(category);
                }

                category.Doors.Add(door);
            }
        }

        private void ShowRoot(int selected)
        {
            openCategory = null;
            entries.Clear();
            foreach (DoorCategory<DoorIdentifier> category in categories)
            {
                List<string> rooms = category.Doors.ConvertAll(door => SplitName(door.DoorName).Room);
                entries.Add(new MenuEntry(category.Name, string.Empty, string.Join(RoomSeparator, rooms)));
            }

            picker.Show(RootTitle, entries, selected);
        }

        private void ShowCategory(DoorCategory<DoorIdentifier> category, int selected)
        {
            openCategory = category;
            entries.Clear();
            foreach (DoorIdentifier door in category.Doors)
            {
                bool inProgress = IsInProgress(door);
                Color color = door.Controller.DoorColor;
                Rgba plate = new(color.R, color.G, color.B, inProgress ? InProgressPlateAlpha : 1f);
                string caption = inProgress ? InProgressCaption : string.Empty;
                entries.Add(new MenuEntry(SplitName(door.DoorName).Room, door.Number.ToString(CultureInfo.InvariantCulture), caption, plate: plate));
            }

            entries.Add(new MenuEntry(BackLabel));
            picker.Show(category.Name, entries, selected);
        }

        private void CloseCategory()
        {
            if (openCategory != null)
                ShowRoot(categories.IndexOf(openCategory));
        }

        private void HandleDigits()
        {
            for (int digit = 0; digit <= 9; digit++)
            {
                bool pressed = FrameInput.KeyDown(DigitKeys[digit]) || FrameInput.KeyDown(KeypadKeys[digit]);
                if (pressed && typed.Length < MaxDigits)
                    SetTyped(typed + digit.ToString(CultureInfo.InvariantCulture));
            }

            if (typed.Length > 0 && FrameInput.KeyDown(Key.Backspace))
                SetTyped(typed[..^1]);
        }

        private void SetTyped(string value)
        {
            typed = value;
            notice = null;
            if (int.TryParse(typed, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
                Reveal(number);

            RefreshFooter();
        }

        private void Reveal(int number)
        {
            foreach (DoorCategory<DoorIdentifier> category in categories)
            {
                int index = category.Doors.FindIndex(door => door.Number == number);
                if (index < 0)
                    continue;

                if (category == openCategory)
                    picker.List.Select(index);
                else
                    ShowCategory(category, index);
                return;
            }
        }

        private void GoToTyped()
        {
            int number = int.Parse(typed, NumberStyles.None, CultureInfo.InvariantCulture);
            typed = string.Empty;
            DoorIdentifier? door = FindDoor(number);
            if (door != null)
                GoTo(door);
            else
                notice = $"[color=#{UiTheme.Hex(UiTheme.Danger)}]No door {number}[/color]";

            RefreshFooter();
        }

        private void RefreshFooter()
        {
            picker.SetFooter(typed.Length > 0 ? $"Door [b]{typed}[/b]" : notice ?? string.Empty);
        }

        private DoorIdentifier? FindDoor(int number)
        {
            foreach (Node child in doorHoldersParent.GetChildren())
            {
                if (child is DoorIdentifier identifier && identifier.Number == number)
                    return identifier;
            }

            return null;
        }

        private void GoTo(DoorIdentifier door)
        {
            Select(door, door.Chain);
        }

        private async void Select(DoorIdentifier door, DoorChainController? chain)
        {
            int run = ++selection;
            if (!door.Trigger.IsInProgress)
                SceneLoader.Instance?.Prefetch(door.Trigger.TargetScene);

            if (loweredChain != null && loweredChain != chain)
            {
                loweredChain.Retract();
                loweredChain = null;
                SceneLoader.Instance?.UnloadPendingRoom();

                if (stairs != null)
                {
                    stairs.Sink();
                    while (!stairs.IsHidden)
                    {
                        await Wait.Frame();
                        if (run != selection || !IsInstanceValid(this))
                            return;
                    }
                }
            }

            carouselRotator.RotateToDoor(door.DoorId);
            do
            {
                await Wait.Frame();
                if (run != selection || !IsInstanceValid(this))
                    return;
            }
            while (carouselRotator.IsRotatingToTarget);

            if (chain == null)
                return;

            chain.Extend();
            loweredChain = chain;
            stairs?.Rise();
        }
    }
}
