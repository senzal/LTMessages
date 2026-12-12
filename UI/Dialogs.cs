using System;
using System.Collections.Generic;
using System.Linq;
using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using LTMessages.Data;
using Microsoft.Xna.Framework;

namespace LTMessages.UI
{
    /// <summary>Small windows for editing and confirming. All of them are tracked so unload can dispose them.</summary>
    internal sealed class Dialogs : IDisposable
    {
        private readonly List<StandardWindow> _open = new List<StandardWindow>();
        private StandardWindow _editor;

        public void Confirm(string title, string text, string confirmText, Action confirmed)
        {
            var window = Create(title, new Point(480, 310));

            new Label
            {
                Text = text,
                Size = new Point(400, 120),
                WrapText = true,
                VerticalAlignment = VerticalAlignment.Top,
                Parent = window
            };

            AddButtons(window, 130, confirmText, () =>
            {
                window.Hide();
                confirmed();
            });

            window.Show();
        }

        public void Prompt(string title, string label, string value, int maxLength, Func<string, bool> accept)
        {
            var window = Create(title, new Point(480, 270));

            new Label { Text = label, AutoSizeWidth = true, Parent = window };
            var box = new TextBox { Text = value, MaxLength = maxLength, Location = new Point(0, 25), Width = 400, Parent = window };

            Action submit = () => { if (accept(box.Text)) window.Hide(); };
            box.EnterPressed += (s, e) => submit();
            AddButtons(window, 70, "Save", submit);

            window.Show();
            box.Focused = true;
        }

        /// <summary>Edits one message. <paramref name="save"/> returns true when the dialog may close.</summary>
        public void EditMessage(string listName, MessageEntry original, Func<string, string, bool> save)
        {
            // Hide rather than dispose so the previous window cleans itself up once it has faded out.
            _editor?.Hide();

            var window = Create((original == null ? "Add to " : "Edit in ") + listName, new Point(520, 350));
            _editor = window;

            new Label { Text = $"Title (max {MessageEntry.MaxTitleLength} characters)", AutoSizeWidth = true, Parent = window };
            var titleBox = new TextBox
            {
                Text = original?.Title ?? string.Empty,
                MaxLength = MessageEntry.MaxTitleLength,
                Location = new Point(0, 22),
                Width = 440,
                Parent = window
            };

            new Label { Text = $"Message (max {MessageFile.MaxMessageLength} characters)", AutoSizeWidth = true, Location = new Point(0, 60), Parent = window };
            var messageBox = new TextBox
            {
                Text = original?.Message ?? string.Empty,
                MaxLength = MessageFile.MaxMessageLength,
                Location = new Point(0, 82),
                Width = 440,
                Parent = window
            };

            var count = new Label { AutoSizeWidth = true, TextColor = Theme.Muted, Location = new Point(0, 112), Parent = window };
            Action updateCount = () => count.Text = $"{messageBox.Text.Length} / {MessageFile.MaxMessageLength}";
            messageBox.TextChanged += (s, e) => updateCount();
            updateCount();

            Action submit = () => { if (save(titleBox.Text, messageBox.Text)) window.Hide(); };
            titleBox.EnterPressed += (s, e) => submit();
            messageBox.EnterPressed += (s, e) => submit();
            AddButtons(window, 150, "Save", submit);

            window.Show();
            titleBox.Focused = true;
        }

        public void Dispose()
        {
            foreach (var window in _open.ToList()) window.Dispose();
            _open.Clear();
            _editor = null;
        }

        private StandardWindow Create(string title, Point size)
        {
            var window = new StandardWindow(AsyncTexture2D.FromAssetId(155985),
                                            new Rectangle(40, 26, 913, 691),
                                            new Rectangle(70, 71, 839, 605),
                                            size)
            {
                Title = title,
                TopMost = true,
                Parent = GameService.Graphics.SpriteScreen
            };

            window.Location = new Point((GameService.Graphics.SpriteScreen.Width - size.X) / 2,
                                        (GameService.Graphics.SpriteScreen.Height - size.Y) / 2);
            window.Hidden += (s, e) =>
            {
                _open.Remove(window);
                window.Dispose();
            };

            _open.Add(window);
            return window;
        }

        private static void AddButtons(StandardWindow window, int y, string confirmText, Action confirm)
        {
            var ok = new StandardButton { Text = confirmText, Width = 160, Location = new Point(0, y), Parent = window };
            ok.Click += (s, e) => confirm();

            var cancel = new StandardButton { Text = "Cancel", Width = 100, Location = new Point(170, y), Parent = window };
            cancel.Click += (s, e) => window.Hide();
        }
    }
}
