using System;
using System.ComponentModel.Composition;
using System.IO;
using System.Threading.Tasks;
using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using Blish_HUD.Input;
using Blish_HUD.Modules;
using Blish_HUD.Settings;
using LTMessages.Chat;
using LTMessages.Data;
using LTMessages.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LTMessages
{
    [Export(typeof(Module))]
    public partial class LTMessagesModule : Module
    {
        private static readonly Logger Logger = Logger.GetLogger<LTMessagesModule>();

        private const string DirectoryName = "ltmessages";  // Also listed in manifest.json
        private const int CornerIconPriority = 1645843599;  // Keeps the icon's place among other modules
        private const double ReloadDebounceMs = 250;

        private SettingEntry<ChatFocus> _chatFocus;
        private SettingEntry<ChatAction> _chatAction;
        private SettingEntry<ChatCommand> _chatCommand;
        private SettingEntry<int> _chatOpenDelay;
        private SettingEntry<bool> _showCornerIcon;
        private SettingEntry<KeyBinding> _popupKeybind;
        private SettingEntry<KeyBinding> _toggleLTModeKeybind;
        private SettingEntry<KeyBinding> _openEditorKeybind;
        private SettingEntry<bool> _ltModeEnabled;

        private MessageStore _store;
        private ChatSender _sender;
        private Dialogs _dialogs;
        private MessagePopup _popup;
        private EditorWindow _editor;
        private CornerIcon _cornerIcon;
        private Texture2D _iconTexture;
        private FileSystemWatcher _watcher;

        private volatile bool _filesTouched;
        private double _quietMs;
        private volatile bool _unloaded;

        [ImportingConstructor]
        public LTMessagesModule([Import("ModuleParameters")] ModuleParameters moduleParameters)
            : base(moduleParameters)
        {
        }

        protected override void DefineSettings(SettingCollection settings)
        {
            _ltModeEnabled = settings.DefineSetting("LTModeEnabled", true,
                () => "LT Mode Enabled",
                () => "Enable this when you are a Lieutenant or Commander. Messages won't send when disabled.");

            _showCornerIcon = settings.DefineSetting("ShowCornerIcon", true,
                () => "Show Corner Icon",
                () => "Show the LT Messages icon next to the Blish HUD menu");

            _chatFocus = settings.DefineSetting("ChatFocus", ChatFocus.ShiftEnter,
                () => "Chat Focus",
                () => "Squad broadcast or normal chat");

            _chatAction = settings.DefineSetting("ChatAction", ChatAction.Send,
                () => "Chat Action",
                () => "Send pastes and sends the message. Paste Only copies it to the clipboard.");

            _chatCommand = settings.DefineSetting("ChatCommand", ChatCommand.Default,
                () => "Chat Command",
                () => "Channel to send to. Default uses the channel that is already active.");

            _chatOpenDelay = settings.DefineSetting("ChatOpenDelay", 150,
                () => "Chat Open Delay (ms)",
                () => "Time to wait for the chat box. Raise it if messages go missing or get cut off.");
            _chatOpenDelay.SetRange(50, 500);

            _popupKeybind = settings.DefineSetting("PopupKeybind", new KeyBinding(),
                () => "Popup Keybind",
                () => "Show the message popup at your cursor");

            _toggleLTModeKeybind = settings.DefineSetting("ToggleLTModeKeybind", new KeyBinding(),
                () => "Toggle LT Mode Keybind",
                () => "Turn LT Mode on or off");

            _openEditorKeybind = settings.DefineSetting("OpenEditorKeybind", new KeyBinding(),
                () => "Open Editor Keybind",
                () => "Open the message editor");

            // Remove entries left by versions before 1.1.0.
            foreach (string key in new[] { "SendDelay", "OpenEditorButton", "OpenHelpButton", "OpenDocsButton", "OpenKoFiButton" })
            {
                settings.UndefineSetting(key);
            }
        }

        public override IView GetSettingsView() => CreateSettingsView(
            () => _editor?.Show(),
            () => _editor?.Show(help: true));

        // One definition for both places the settings appear, so they cannot drift apart.
        private IView CreateSettingsView(Action openEditor, Action openHelp) => new ModuleSettingsView(
            openEditor,
            openHelp,
            _chatFocus, _chatAction, _chatCommand,
            ("General", new SettingEntry[] { _ltModeEnabled, _showCornerIcon }),
            (ModuleSettingsView.ChatSection, new SettingEntry[] { _chatAction, _chatCommand, _chatOpenDelay }),
            ("Keybinds", new SettingEntry[] { _popupKeybind, _toggleLTModeKeybind, _openEditorKeybind }));

        protected override Task LoadAsync()
        {
            string path = ModuleParameters.DirectoriesManager.GetFullDirectoryPath(DirectoryName);
            string legacyPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                                             "Guild Wars 2", "addons", "blishhud", DirectoryName);

            _store = new MessageStore(path, warning => Logger.Warn(warning));
            _sender = new ChatSender(new Gw2ChatIO(), (ex, text) => Logger.Warn(ex, text));

            try
            {
                if (MessageStore.MigrateLegacy(legacyPath, path))
                {
                    Logger.Info("Copied message lists from {legacyPath} to {path}", legacyPath, path);
                }

                _store.Load();
                SetupFileWatcher();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                // The module still loads; each later file operation reports its own failure.
                Logger.Warn(ex, "Could not prepare the message folder {path}", path);
            }

            return Task.CompletedTask;
        }

        // Controls are created here because this runs on the main thread, unlike LoadAsync.
        protected override void OnModuleLoaded(EventArgs e)
        {
            _dialogs = new Dialogs();
            _popup = new MessagePopup(_store, OnMessageSelected, () => _editor.Show());
            _editor = new EditorWindow(_store, _dialogs, () => CreateSettingsView(null, null), Version.ToString());

            UpdateCornerIcon();

            _showCornerIcon.SettingChanged += OnShowCornerIconChanged;
            _ltModeEnabled.SettingChanged += OnTooltipSettingChanged;
            _chatFocus.SettingChanged += OnTooltipSettingChanged;
            _chatAction.SettingChanged += OnTooltipSettingChanged;
            _chatCommand.SettingChanged += OnTooltipSettingChanged;

            Bind(_popupKeybind, OnPopupKeybind);
            Bind(_toggleLTModeKeybind, OnToggleLTModeKeybind);
            Bind(_openEditorKeybind, OnOpenEditorKeybind);

            base.OnModuleLoaded(e);
        }

        protected override void Update(GameTime gameTime)
        {
            // The popup is a game HUD element, so it stays hidden over loading screens and the map.
            if (_popup != null && _popup.Visible && !CanShowPopup) _popup.Hide();

            ReloadWhenFilesSettle(gameTime);
        }

        protected override void Unload()
        {
            _unloaded = true;

            // Settings outlive the module instance, so every handler has to be removed.
            if (_showCornerIcon != null)
            {
                _showCornerIcon.SettingChanged -= OnShowCornerIconChanged;
                _ltModeEnabled.SettingChanged -= OnTooltipSettingChanged;
                _chatFocus.SettingChanged -= OnTooltipSettingChanged;
                _chatAction.SettingChanged -= OnTooltipSettingChanged;
                _chatCommand.SettingChanged -= OnTooltipSettingChanged;

                Unbind(_popupKeybind, OnPopupKeybind);
                Unbind(_toggleLTModeKeybind, OnToggleLTModeKeybind);
                Unbind(_openEditorKeybind, OnOpenEditorKeybind);
            }

            _watcher?.Dispose();
            _dialogs?.Dispose();
            _editor?.Dispose();
            _popup?.Dispose();
            _cornerIcon?.Dispose();
            _iconTexture?.Dispose();
        }

        private bool CanShowPopup => GameService.GameIntegration.Gw2Instance.IsInGame && !GameService.Gw2Mumble.UI.IsMapOpen;

        private static void Bind(SettingEntry<KeyBinding> setting, EventHandler<EventArgs> handler)
        {
            setting.Value.Activated += handler;
            setting.Value.Enabled = true;
        }

        private static void Unbind(SettingEntry<KeyBinding> setting, EventHandler<EventArgs> handler)
        {
            setting.Value.Enabled = false;
            setting.Value.Activated -= handler;
        }

        private void OnPopupKeybind(object sender, EventArgs e)
        {
            if (CanShowPopup) _popup.ShowAtCursor();
        }

        private void OnOpenEditorKeybind(object sender, EventArgs e) => _editor.Show();

        private void OnToggleLTModeKeybind(object sender, EventArgs e)
        {
            _ltModeEnabled.Value = !_ltModeEnabled.Value;
            Notify($"LT Mode {(_ltModeEnabled.Value ? "enabled" : "disabled")}", ScreenNotification.NotificationType.Info);
        }

        private void OnShowCornerIconChanged(object sender, ValueChangedEventArgs<bool> e) => UpdateCornerIcon();

        private void OnTooltipSettingChanged<T>(object sender, ValueChangedEventArgs<T> e) => UpdateCornerIconTooltip();

        private void UpdateCornerIcon()
        {
            if (!_showCornerIcon.Value)
            {
                _cornerIcon?.Dispose();
                _cornerIcon = null;
                return;
            }

            if (_cornerIcon != null) return;

            _iconTexture = _iconTexture ?? ModuleParameters.ContentsManager.GetTexture("icon.png");

            _cornerIcon = new CornerIcon(_iconTexture, Name)
            {
                Priority = CornerIconPriority,
                Parent = GameService.Graphics.SpriteScreen
            };
            _cornerIcon.Click += OnPopupKeybind;  // same action as the keybind

            UpdateCornerIconTooltip();
        }

        private void UpdateCornerIconTooltip()
        {
            if (_cornerIcon == null) return;

            _cornerIcon.BasicTooltipText = "LT Messages\nClick to show messages\n"
                                         + $"LT Mode: {(_ltModeEnabled.Value ? "ENABLED" : "DISABLED")}\n"
                                         + ChatCommands.Describe(_chatFocus.Value, _chatAction.Value, _chatCommand.Value);
        }

        private async void OnMessageSelected(MessageEntry entry)
        {
            if (!_ltModeEnabled.Value)
            {
                Notify("LT Mode is disabled. Enable it in settings to send messages.", ScreenNotification.NotificationType.Warning);
                return;
            }

            // Read settings now, on the main thread.
            SendResult result = _chatAction.Value == ChatAction.Send
                ? await _sender.SendAsync(entry.Message, _chatFocus.Value, _chatCommand.Value, _chatOpenDelay.Value)
                : await _sender.CopyAsync(entry.Message, _chatCommand.Value);

            // The send finishes on a background thread.
            GameService.Overlay.QueueMainThreadUpdate(gameTime => ReportResult(result));
        }

        private void ReportResult(SendResult result)
        {
            if (_unloaded) return;

            Logger.Info("Send result: {result}. Chat Focus {focus}, delay {delay}ms, Mumble available {mumble}, text box focused now {focused}",
                        result, _chatFocus.Value, _chatOpenDelay.Value,
                        GameService.Gw2Mumble.IsAvailable, GameService.Gw2Mumble.UI.IsTextInputFocused);

            switch (result)
            {
                case SendResult.Copied:
                    Notify("Copied. Paste it into chat with Ctrl+V.", ScreenNotification.NotificationType.Info);
                    break;
                case SendResult.GameNotReady:
                    Notify("Messages can only be sent while you are in game.", ScreenNotification.NotificationType.Warning);
                    break;
                case SendResult.GameNotFocused:
                    Notify("Not sent: Guild Wars 2 lost focus.", ScreenNotification.NotificationType.Warning);
                    break;
                case SendResult.ChatAlreadyOpen:
                    Notify("Not sent: close the text box you are typing in first.", ScreenNotification.NotificationType.Warning);
                    break;
                case SendResult.ChatDidNotOpen:
                    Notify("Not sent: the chat box did not open. For squad broadcast you must be commander or lieutenant; otherwise untick it.", ScreenNotification.NotificationType.Warning);
                    break;
                case SendResult.Failed:
                    Notify("Failed to send. See the log for details.", ScreenNotification.NotificationType.Error);
                    break;
                // Sent needs no notification, and Busy means a send is already under way.
            }
        }

        private static void Notify(string message, ScreenNotification.NotificationType type) =>
            ScreenNotification.ShowNotification("LT Messages: " + message, type);

        private void SetupFileWatcher()
        {
            _watcher = new FileSystemWatcher(_store.DirectoryPath, "*.txt")
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName
            };

            // These arrive on a thread pool thread, so only set a flag for Update to act on.
            _watcher.Changed += OnFilesTouched;
            _watcher.Created += OnFilesTouched;
            _watcher.Renamed += OnFilesTouched;
            _watcher.EnableRaisingEvents = true;
        }

        private void OnFilesTouched(object sender, FileSystemEventArgs e)
        {
            _quietMs = 0;
            _filesTouched = true;
        }

        private void ReloadWhenFilesSettle(GameTime gameTime)
        {
            if (!_filesTouched) return;

            _quietMs += gameTime.ElapsedGameTime.TotalMilliseconds;
            if (_quietMs < ReloadDebounceMs) return;

            try
            {
                _filesTouched = false;
                if (!_store.HasExternalChanges()) return;

                _popup?.Refresh();
                _editor?.Refresh();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // The editor that changed the file may still hold it open, so try again shortly.
                Logger.Debug(ex, "Message file is not readable yet");
                _quietMs = 0;
                _filesTouched = true;
            }
        }
    }
}
