using System;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using Blish_HUD.Settings;
using Blish_HUD.Settings.UI.Views;
using LTMessages.Chat;
using Microsoft.Xna.Framework;
using static LTMessages.LTMessagesModule;

namespace LTMessages.UI
{
    /// <summary>
    /// Action buttons followed by grouped settings. Shown on the Manage Modules page and on the editor's
    /// Settings tab, where the buttons that would open the editor itself are left out.
    /// </summary>
    internal sealed class ModuleSettingsView : View
    {
        public const string ChatSection = "Chat";

        private readonly Action _openEditor;
        private readonly Action _openHelp;
        private readonly (string Title, SettingEntry[] Settings)[] _sections;

        private readonly SettingEntry<ChatFocus> _focus;
        private readonly SettingEntry<ChatAction> _action;
        private readonly SettingEntry<ChatCommand> _command;

        private Checkbox _broadcast;
        private Label _destination;

        public ModuleSettingsView(Action openEditor, Action openHelp,
                                  SettingEntry<ChatFocus> focus, SettingEntry<ChatAction> action, SettingEntry<ChatCommand> command,
                                  params (string, SettingEntry[])[] sections)
        {
            _focus = focus;
            _action = action;
            _command = command;
            _openEditor = openEditor;
            _openHelp = openHelp;
            _sections = sections;
        }

        protected override void Build(Container panel)
        {
            var flow = new FlowPanel
            {
                FlowDirection = ControlFlowDirection.SingleTopToBottom,
                ControlPadding = new Vector2(0, 5),
                OuterControlPadding = new Vector2(10, 10),
                Size = panel.ContentRegion.Size,
                CanScroll = true,
                Parent = panel
            };

            var actions = new FlowPanel
            {
                FlowDirection = ControlFlowDirection.LeftToRight,
                ControlPadding = new Vector2(8, 5),
                Width = flow.Width - 20,
                HeightSizingMode = SizingMode.AutoSize,
                Parent = flow
            };
            if (_openEditor != null) AddButton(actions, "Open message editor", 180, _openEditor);
            if (_openHelp != null) AddButton(actions, "Help", 80, _openHelp);
            AddButton(actions, "Documentation", 130, () => Links.Open(Links.Documentation));
            AddButton(actions, "Support on Ko-fi", 140, () => Links.Open(Links.KoFi));

            foreach (var section in _sections)
            {
                new Label
                {
                    Text = section.Title,
                    Font = GameService.Content.DefaultFont18,
                    TextColor = Theme.Gold,
                    AutoSizeWidth = true,
                    Height = 30,
                    Parent = flow
                };

                if (section.Title == ChatSection) AddDestination(flow);

                foreach (SettingEntry setting in section.Settings)
                {
                    IView view = SettingView.FromType(setting, flow.Width - 20);
                    if (view == null) continue;

                    new ViewContainer
                    {
                        Width = flow.Width - 20,
                        HeightSizingMode = SizingMode.AutoSize,
                        Parent = flow
                    }.Show(view);
                }
            }
        }

        protected override void Unload()
        {
            // Settings outlive the view, so stop listening when it closes.
            _focus.SettingChanged -= OnFocusChanged;
            _action.SettingChanged -= OnActionChanged;
            _command.SettingChanged -= OnCommandChanged;
        }

        // A checkbox says more than "Shift Enter" about whether a click broadcasts or just chats.
        private void AddDestination(FlowPanel flow)
        {
            _broadcast = new Checkbox
            {
                Text = "Send as squad broadcast (commanders and lieutenants only)",
                BasicTooltipText = "Checked: squad broadcast (Shift+Enter).\nUnchecked: normal chat (Enter).",
                Parent = flow
            };
            _broadcast.CheckedChanged += (s, e) => _focus.Value = _broadcast.Checked ? ChatFocus.ShiftEnter : ChatFocus.Enter;

            _destination = new Label
            {
                Width = flow.Width - 30,
                WrapText = true,
                AutoSizeHeight = true,
                TextColor = Theme.Gold,
                Parent = flow
            };

            _focus.SettingChanged += OnFocusChanged;
            _action.SettingChanged += OnActionChanged;
            _command.SettingChanged += OnCommandChanged;
            UpdateDestination();
        }

        private void OnFocusChanged(object sender, ValueChangedEventArgs<ChatFocus> e) => UpdateDestination();

        private void OnActionChanged(object sender, ValueChangedEventArgs<ChatAction> e) => UpdateDestination();

        private void OnCommandChanged(object sender, ValueChangedEventArgs<ChatCommand> e) => UpdateDestination();

        private void UpdateDestination()
        {
            _broadcast.Checked = _focus.Value == ChatFocus.ShiftEnter;
            _destination.Text = ChatCommands.Describe(_focus.Value, _action.Value, _command.Value);
        }

        private static void AddButton(Container parent, string text, int width, Action clicked)
        {
            var button = new StandardButton { Text = text, Width = width, Parent = parent };
            button.Click += (s, e) => clicked();
        }
    }
}
