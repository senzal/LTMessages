using System;
using System.Collections.Generic;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Input;
using LTMessages.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace LTMessages.UI
{
    /// <summary>The message menu that opens at the cursor.</summary>
    internal sealed class MessagePopup : IDisposable
    {
        private const int Width = 240;
        private const int RowHeight = 28;
        private const int RowSpacing = 3;
        private const int MaxVisibleRows = 15;
        private const int HeaderHeight = 40;
        private const int FooterHeight = 36;

        private readonly MessageStore _store;
        private readonly Action<MessageEntry> _selected;
        private readonly Panel _panel;
        private readonly StandardButton _listButton;
        private readonly FlowPanel _rows;
        private readonly StandardButton _editButton;
        private ContextMenuStrip _listMenu;

        public MessagePopup(MessageStore store, Action<MessageEntry> selected, Action edit)
        {
            _store = store;
            _selected = selected;

            _panel = new Panel
            {
                Width = Width,
                ZIndex = 9999,
                Visible = false,
                BackgroundColor = Theme.Background,
                ShowBorder = true,
                Parent = GameService.Graphics.SpriteScreen
            };

            _listButton = new StandardButton
            {
                Location = new Point(6, 7),
                Width = Width - 46,
                BasicTooltipText = "Switch message list",
                Parent = _panel
            };
            _listButton.Click += (s, e) => ShowListMenu();

            var close = new StandardButton { Text = "X", Width = 28, Location = new Point(Width - 34, 7), Parent = _panel };
            close.Click += (s, e) => Hide();

            _rows = new FlowPanel
            {
                FlowDirection = ControlFlowDirection.SingleTopToBottom,
                ControlPadding = new Vector2(0, RowSpacing),
                Location = new Point(6, HeaderHeight),
                Width = Width - 12,
                CanScroll = true,
                Parent = _panel
            };

            _editButton = new StandardButton { Text = "Edit messages", Width = Width - 12, Parent = _panel };
            _editButton.Click += (s, e) =>
            {
                Hide();
                edit();
            };

            GameService.Input.Mouse.LeftMouseButtonPressed += OnMousePressed;
            GameService.Input.Keyboard.KeyPressed += OnKeyPressed;
            _store.Changed += OnStoreChanged;
        }

        public bool Visible => _panel.Visible;

        public void ShowAtCursor()
        {
            Refresh();

            Point mouse = GameService.Input.Mouse.Position;
            var screen = GameService.Graphics.SpriteScreen;
            _panel.Location = new Point(Math.Max(0, Math.Min(mouse.X, screen.Width - _panel.Width)),
                                        Math.Max(0, Math.Min(mouse.Y, screen.Height - _panel.Height)));
            _panel.Show();
        }

        public void Hide() => _panel.Hide();

        public void Refresh()
        {
            var messages = new List<MessageEntry>();
            StoreGuard.Try(_store.DirectoryPath, "read the message list", () => messages = _store.GetMessages(_store.ActiveIndex));

            _listButton.Text = _store.NameOf(_store.ActiveIndex);
            _rows.ClearChildren();

            foreach (MessageEntry entry in messages) AddRow(entry.Title, entry.Message, () => _selected(entry));
            if (messages.Count == 0) AddRow("No messages", "Use Edit messages to add one", null);

            int rowCount = Math.Max(1, Math.Min(messages.Count, MaxVisibleRows));
            int available = GameService.Graphics.SpriteScreen.Height - HeaderHeight - FooterHeight - 10;
            _rows.Height = Math.Max(RowHeight, Math.Min(rowCount * (RowHeight + RowSpacing), available));
            _editButton.Location = new Point(6, _rows.Bottom + 5);
            _panel.Height = _rows.Bottom + FooterHeight + 5;
        }

        public void Dispose()
        {
            GameService.Input.Mouse.LeftMouseButtonPressed -= OnMousePressed;
            GameService.Input.Keyboard.KeyPressed -= OnKeyPressed;
            _store.Changed -= OnStoreChanged;
            _listMenu?.Dispose();
            _panel.Dispose();
        }

        private void AddRow(string title, string tooltip, Action clicked)
        {
            var label = new Label
            {
                Text = "  " + title,
                BasicTooltipText = tooltip,
                Size = new Point(_rows.Width - 14, RowHeight),
                Font = GameService.Content.DefaultFont16,
                TextColor = Theme.Gold,
                BackgroundColor = Theme.Row,
                ShowShadow = true,
                Parent = _rows
            };

            if (clicked == null) return;

            label.Click += (s, e) =>
            {
                Hide();
                clicked();
            };
            label.MouseEntered += (s, e) => label.BackgroundColor = Theme.RowHover;
            label.MouseLeft += (s, e) => label.BackgroundColor = Theme.Row;
        }

        private void ShowListMenu()
        {
            _listMenu?.Dispose();
            _listMenu = new ContextMenuStrip();

            for (int i = 0; i < MessageStore.ListCount; i++)
            {
                int index = i;
                _listMenu.AddMenuItem(_store.NameOf(i)).Click +=
                    (s, e) => StoreGuard.Try(_store.DirectoryPath, "switch lists", () => _store.SelectList(index));
            }

            _listMenu.Show(_listButton);
        }

        private void OnStoreChanged(object sender, EventArgs e)
        {
            if (Visible) Refresh();
        }

        private void OnMousePressed(object sender, MouseEventArgs e)
        {
            Point mouse = GameService.Input.Mouse.Position;
            bool overMenu = _listMenu != null && _listMenu.Visible && _listMenu.AbsoluteBounds.Contains(mouse);

            if (Visible && !overMenu && !_panel.AbsoluteBounds.Contains(mouse)) Hide();
        }

        private void OnKeyPressed(object sender, KeyboardEventArgs e)
        {
            if (Visible && e.Key == Keys.Escape) Hide();
        }
    }
}
