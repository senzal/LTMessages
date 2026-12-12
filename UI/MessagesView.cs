using System;
using System.Collections.Generic;
using System.Linq;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using LTMessages.Data;
using Microsoft.Xna.Framework;

namespace LTMessages.UI
{
    /// <summary>The editor tab: choose a list, then add, edit, reorder and delete its messages.</summary>
    internal sealed class MessagesView : View
    {
        private const int HeaderHeight = 72;

        private readonly MessageStore _store;
        private readonly Dialogs _dialogs;

        private Dropdown _lists;
        private FlowPanel _rows;
        private bool _refreshing;

        public MessagesView(MessageStore store, Dialogs dialogs)
        {
            _store = store;
            _dialogs = dialogs;
        }

        protected override void Build(Container panel)
        {
            _lists = new Dropdown { Location = new Point(0, 4), Width = 220, Parent = panel };
            _lists.ValueChanged += (s, e) =>
            {
                if (_refreshing) return;

                int index = Enumerable.Range(0, MessageStore.ListCount).FirstOrDefault(i => _store.NameOf(i) == _lists.SelectedItem);
                Guard("switch lists", () => _store.SelectList(index));
            };

            AddButton(panel, "Rename list", 230, 2, 110, Rename);
            AddButton(panel, "Add message", 350, 2, 120, Add);

            AddButton(panel, "Restore defaults", 0, 36, 140, () => _dialogs.Confirm(
                "Restore defaults",
                $"Replace every message in {_store.NameOf(_store.ActiveIndex)} with the defaults?",
                "Restore defaults",
                () => Guard("restore the defaults", () => _store.RestoreDefaults(_store.ActiveIndex))));

            AddButton(panel, "Reset all lists", 150, 36, 130, () => _dialogs.Confirm(
                "Reset all lists",
                $"Replace the messages in all {MessageStore.ListCount} lists with the defaults? Your custom messages will be lost.",
                "Reset all lists",
                () => Guard("reset the lists", _store.RestoreAllDefaults)));

            _rows = new FlowPanel
            {
                FlowDirection = ControlFlowDirection.SingleTopToBottom,
                ControlPadding = new Vector2(0, 4),
                Location = new Point(0, HeaderHeight),
                Size = new Point(panel.ContentRegion.Width, panel.ContentRegion.Height - HeaderHeight),
                CanScroll = true,
                Parent = panel
            };

            Refresh();
        }

        public void Refresh()
        {
            if (_rows == null) return;

            _refreshing = true;
            _lists.Items.Clear();
            for (int i = 0; i < MessageStore.ListCount; i++) _lists.Items.Add(_store.NameOf(i));
            _lists.SelectedItem = _store.NameOf(_store.ActiveIndex);
            _refreshing = false;

            var messages = new List<MessageEntry>();
            Guard("read the message list", () => messages = _store.GetMessages(_store.ActiveIndex));

            _rows.ClearChildren();
            for (int i = 0; i < messages.Count; i++) AddRow(messages[i], i > 0, i < messages.Count - 1);
        }

        private void AddRow(MessageEntry entry, bool canMoveUp, bool canMoveDown)
        {
            int list = _store.ActiveIndex;
            int width = _rows.Width - 20;
            var row = new Panel { Size = new Point(width, 56), BackgroundColor = Theme.Row, Parent = _rows };

            new Label
            {
                Text = entry.Title,
                Font = GameService.Content.DefaultFont16,
                TextColor = Theme.Gold,
                Location = new Point(8, 6),
                Width = width - 225,
                Parent = row
            };

            new Label
            {
                Text = entry.Message,
                BasicTooltipText = entry.Message,
                Location = new Point(8, 30),
                Width = width - 225,
                Parent = row
            };

            AddButton(row, "Up", width - 212, 15, 36, () => Guard("move the message", () => _store.Move(list, entry, -1))).Enabled = canMoveUp;
            AddButton(row, "Down", width - 174, 15, 50, () => Guard("move the message", () => _store.Move(list, entry, 1))).Enabled = canMoveDown;
            AddButton(row, "Edit", width - 122, 15, 50, () => Edit(list, entry));
            AddButton(row, "Delete", width - 70, 15, 64, () => _dialogs.Confirm(
                "Delete message",
                $"Delete '{entry.Title}' from {_store.NameOf(list)}?",
                "Delete",
                () => Guard("delete the message", () => _store.Remove(list, entry))));
        }

        private void Add() => Edit(_store.ActiveIndex, null);

        // The dialog remembers its list, so switching lists or closing the editor cannot lose or misplace the text.
        private void Edit(int list, MessageEntry original)
        {
            _dialogs.EditMessage(_store.NameOf(list), original, (title, message) =>
            {
                if (!MessageFile.TryCreate(title, message, out MessageEntry entry, out string error))
                {
                    ShowError(error);
                    return false;
                }

                return Guard("save the message", () =>
                {
                    if (original == null) _store.Add(list, entry);
                    else _store.Update(list, original, entry);
                });
            });
        }

        private void Rename()
        {
            int list = _store.ActiveIndex;
            _dialogs.Prompt("Rename list", "List name", _store.NameOf(list), MessageStore.MaxListNameLength, name =>
            {
                string error = null;
                if (!Guard("rename the list", () => _store.TryRename(list, name, out error))) return false;
                if (error != null) ShowError(error);
                return error == null;
            });
        }

        private bool Guard(string action, Action operation) => StoreGuard.Try(_store.DirectoryPath, action, operation);

        private static void ShowError(string error) =>
            ScreenNotification.ShowNotification("LT Messages: " + error, ScreenNotification.NotificationType.Error);

        private static StandardButton AddButton(Container parent, string text, int x, int y, int width, Action clicked)
        {
            var button = new StandardButton { Text = text, Location = new Point(x, y), Width = width, Parent = parent };
            button.Click += (s, e) => clicked();
            return button;
        }
    }
}
