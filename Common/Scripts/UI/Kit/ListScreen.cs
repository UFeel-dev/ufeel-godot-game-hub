using System.Collections.Generic;
using Godot;

namespace GameHub.Common
{
    public sealed class ListScreen : IListScreen
    {
        public const float DefaultWidth = 640f;

        public const float DefaultRowHeight = 60f;

        private const float TitleHeight = 80f;
        private const float FooterGap = 12f;
        private const float FooterHeight = 32f;
        private const float TextInset = 22f;

        private readonly Control root;
        private readonly Label title;
        private readonly RichTextLabel footer;
        private readonly UiKit kit;

        private Label? headerText;

        public ListScreen(UiKit kit, Node parent, string name, int rows)
            : this(kit, parent, name, rows, new Vector2(0.5f, 0.5f), Vector2.Zero, DefaultWidth, DefaultRowHeight)
        {
        }

        public ListScreen(UiKit kit, Node parent, string name, int rows, Vector2 anchor, Vector2 position, float width, float rowHeight, float headerHeight = 0f)
        {
            this.kit = kit;
            root = UiKit.NewRect(name, parent);
            UiLayout.Stretch(root);

            Column = UiKit.NewRect("Column", root);
            float listHeight = rows * rowHeight;
            UiLayout.Place(Column, anchor, anchor, position, new Vector2(width, TitleHeight + headerHeight + listHeight));

            title = kit.NewText("Title", Column, UiTheme.Title, true, TextAlign.BottomLeft, UiTheme.Text);
            UiLayout.Row(title, 0f, TitleHeight - 20f);
            title.OffsetLeft += TextInset;

            Header = UiKit.NewRect("Header", Column);
            UiLayout.Row(Header, TitleHeight, headerHeight);

            Control list = UiKit.NewRect("List", Column);
            UiLayout.Row(list, TitleHeight + headerHeight, listHeight);
            List = new MenuList(kit, list, rows, rowHeight, UiTheme.Heading);

            footer = kit.NewRichText("Footer", Column, UiTheme.Small, false, TextAlign.TopLeft, UiTheme.TextDim);
            UiLayout.Row(footer, TitleHeight + headerHeight + listHeight + FooterGap, FooterHeight);
            footer.OffsetLeft += TextInset;

            root.Visible = false;
        }

        public MenuList List { get; }

        IMenuList IListScreen.List => List;

        public Control Column { get; }

        public Control Header { get; }

        public void Show(string heading, IReadOnlyList<MenuEntry> entries, int selected)
        {
            title.Text = heading;
            List.SetItems(entries, selected);
            root.Visible = true;
        }

        public void SetVisible(bool visible)
        {
            root.Visible = visible;
        }

        public void SetFooter(string text)
        {
            footer.Text = text;
        }

        public void SetHeaderText(string text)
        {
            if (headerText == null)
            {
                headerText = kit.NewText("HeaderText", Header, UiTheme.Body, false, TextAlign.TopLeft, UiTheme.TextDim);
                UiLayout.Stretch(headerText, TextInset);
                headerText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            }

            headerText.Text = text;
        }

        public void Hide()
        {
            SetVisible(false);
        }

        public void Tick(float deltaTime)
        {
            if (root.Visible)
                List.Tick(deltaTime);
        }
    }
}
