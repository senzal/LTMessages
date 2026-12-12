using System;
using Blish_HUD;
using Blish_HUD.Content;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using LTMessages.Data;
using Microsoft.Xna.Framework;

namespace LTMessages.UI
{
    internal sealed class EditorWindow : IDisposable
    {
        private readonly MessageStore _store;
        private readonly TabbedWindow2 _window;
        private readonly Tab _messagesTab;
        private readonly Tab _helpTab;
        private MessagesView _messagesView;

        public EditorWindow(MessageStore store, Dialogs dialogs, Func<IView> settingsView, string version)
        {
            _store = store;

            _window = new TabbedWindow2(AsyncTexture2D.FromAssetId(155985),
                                        new Rectangle(40, 26, 913, 691),
                                        new Rectangle(100, 71, 809, 605),  // leaves a margin inside the right edge
                                        new Point(720, 640))
            {
                Title = "LT Messages",
                Id = "bh.lt.messages_editor",
                SavesPosition = true,
                Visible = false,
                Parent = GameService.Graphics.SpriteScreen
            };

            _messagesTab = new Tab(AsyncTexture2D.FromAssetId(156736), () => _messagesView = new MessagesView(store, dialogs), "Messages");
            var settingsTab = new Tab(AsyncTexture2D.FromAssetId(155052), settingsView, "Settings");
            _helpTab = new Tab(AsyncTexture2D.FromAssetId(440023), () => new HelpView(version), "Help and About");
            _window.Tabs.Add(_messagesTab);
            _window.Tabs.Add(settingsTab);
            _window.Tabs.Add(_helpTab);
            _window.TabChanged += (s, e) => _window.Subtitle = e.NewValue?.Name;
            _window.SelectedTab = _messagesTab;
            _window.Subtitle = _messagesTab.Name;

            _store.Changed += OnStoreChanged;
        }

        public void Show(bool help = false)
        {
            _window.SelectedTab = help ? _helpTab : _messagesTab;
            _window.Show();
            if (!help) Refresh();
        }

        public void Refresh()
        {
            if (_window.Visible && _window.SelectedTab == _messagesTab) _messagesView?.Refresh();
        }

        public void Dispose()
        {
            _store.Changed -= OnStoreChanged;
            _window.Dispose();
        }

        private void OnStoreChanged(object sender, EventArgs e) => Refresh();
    }
}
