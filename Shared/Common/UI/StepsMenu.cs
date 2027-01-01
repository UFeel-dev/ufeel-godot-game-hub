using System;
using System.Collections.Generic;
using System.Numerics;

namespace GameHub.Common
{
    public enum StepsMenuChoice
    {
        None,
        Play,
        Lobby,
        OptionChanged,
    }

    public sealed class StepsMenu
    {
        public const float StepWidth = 240f;
        public const float StepHeight = 170f;

        private const float Width = 760f;
        private const float ListWidth = 360f;
        private const float OptionListWidth = 440f;
        private const float RowHeight = 60f;
        private const float StepLabel = 40f;
        private const float StepSeconds = 2.4f;
        private const int OptionRow = 1;

        private static readonly KeyHint[] OptionHints = { new("Change", 0, KeyHint.Left, KeyHint.Right) };

        private readonly IUiLayer layer;
        private readonly IUiMenuList list;
        private readonly (string Label, Action<UiMeshCanvas, Vector2, float> Draw)[] steps;
        private readonly IUiDrawing? drawing;
        private readonly IUiText title;
        private readonly IUiText caption;
        private readonly IUiText[] labels;
        private readonly StepsMenuOption? option;
        private readonly IKeyBar? optionKeys;
        private readonly int rows;
        private Vector2 laidOut;
        private float time;

        public StepsMenu(IUiLayers layers, string heading, string detail, string play, StepsMenuOption? option, params (string Label, Action<UiMeshCanvas, Vector2, float> Draw)[] steps)
        {
            this.steps = steps;
            this.option = option;
            layer = layers.Layer(nameof(StepsMenu), UiLayerOrder.Screen);
            layer.Scrim(0.55f).Show(true);
            title = layer.Text(default, UiType.Display, true, TextAlign.Center, UiSkin.Current.Ink);
            title.Text = heading;
            caption = layer.Text(default, UiType.Body, false, TextAlign.Center, UiSkin.Current.InkDim);
            caption.Text = detail;

            if (steps.Length > 0)
                drawing = layer.Drawing(new UiRect(0f, 0f, StepWidth * steps.Length, StepHeight));
            labels = new IUiText[steps.Length];
            for (int i = 0; i < steps.Length; i++)
            {
                labels[i] = layer.Text(default, UiType.Small, false, TextAlign.Center, UiSkin.Current.Ink);
                labels[i].Text = steps[i].Label;
            }

            List<MenuEntry> entries = new() { new(play) };
            if (option != null)
            {
                entries.Add(option.Entry);
                optionKeys = layer.KeyBar();
                optionKeys.SetHints(OptionHints);
                optionKeys.SetVisible(false);
            }

            entries.Add(new MenuEntry("Lobby"));
            rows = entries.Count;
            list = layer.MenuList(new UiRect(0f, 0f, ListWidth, rows * RowHeight), rows, RowHeight, UiType.Heading);
            list.AllowBack = false;
            list.SetItems(entries, 0);
            Arrange();
        }

        public int OptionSelected => option?.Selected ?? 0;

        public void ShowDetail(string detail) => caption.Text = detail;

        public StepsMenuChoice Tick(float deltaTime)
        {
            time += deltaTime;
            if (layer.Size != laidOut)
                Arrange();

            layer.Mouse.Tick();
            list.Tick(deltaTime);
            if (drawing != null)
                DrawSteps(drawing.Canvas);

            MenuAction action = UiFocus.IsFree ? list.HandleInput(deltaTime, layer.Mouse) : MenuAction.None;
            bool onOption = option != null && list.Selected == OptionRow;
            optionKeys?.SetVisible(onOption && UiFocus.IsFree);
            if (onOption)
                return ChangeOption(action);
            if (action != MenuAction.Confirmed)
                return StepsMenuChoice.None;

            return list.Selected == 0 ? StepsMenuChoice.Play : StepsMenuChoice.Lobby;
        }

        public void Close() => layer.Close();

        private StepsMenuChoice ChangeOption(MenuAction action)
        {
            if (action is not (MenuAction.Confirmed or MenuAction.Increase or MenuAction.Decrease))
                return StepsMenuChoice.None;

            option!.Change(action == MenuAction.Decrease ? -1 : 1);
            list.SetItem(OptionRow, option.Entry);
            return StepsMenuChoice.OptionChanged;
        }

        private void Arrange()
        {
            laidOut = layer.Size;
            float stepsHeight = steps.Length > 0 ? StepHeight + StepLabel + 48f : 0f;
            float left = (laidOut.X - Width) / 2f;
            float top = (laidOut.Y - (150f + stepsHeight + (rows * RowHeight))) / 2f;
            title.Rect = new UiRect(left, top, Width, 84f);
            caption.Rect = new UiRect(left, top + 88f, Width, 40f);
            float stepsLeft = (laidOut.X - (StepWidth * steps.Length)) / 2f;
            if (drawing != null)
                drawing.Rect = new UiRect(stepsLeft, top + 150f, StepWidth * steps.Length, StepHeight);
            for (int i = 0; i < labels.Length; i++)
                labels[i].Rect = new UiRect(stepsLeft + (i * StepWidth), top + 150f + StepHeight, StepWidth, StepLabel);
            float listWidth = option != null ? OptionListWidth : ListWidth;
            list.Place(new UiRect((laidOut.X - listWidth) / 2f, top + 150f + stepsHeight, listWidth, rows * RowHeight));
        }

        private void DrawSteps(UiMeshCanvas canvas)
        {
            float phase = (time % StepSeconds) / StepSeconds;
            canvas.View = new UiRect(0f, 0f, StepWidth * steps.Length, StepHeight);
            canvas.Begin();
            for (int i = 0; i < steps.Length; i++)
                steps[i].Draw(canvas, new Vector2(StepWidth * (i + 0.5f), StepHeight * 0.5f), phase);
            canvas.End();
        }
    }
}
