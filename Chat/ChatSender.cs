using System;
using System.Threading;
using System.Threading.Tasks;
using static LTMessages.LTMessagesModule;

namespace LTMessages.Chat
{
    internal enum SendResult
    {
        Sent,
        Copied,
        Busy,
        GameNotReady,
        GameNotFocused,
        ChatAlreadyOpen,
        ChatDidNotOpen,
        Failed
    }

    /// <summary>
    /// Sends one message per user action by pasting it into the chat box.
    /// Pasting supports every character, unlike typing key by key, which depends on the keyboard layout.
    /// </summary>
    internal sealed class ChatSender
    {
        internal const int FocusDelayMs = 100;
        internal const int PasteDelayMs = 50;
        internal const int ChatPollMs = 25;
        internal const int ChatPollAttempts = 20;
        internal const int SubmitDelayMs = 100;
        internal const int CopyRestoreDelayMs = 10000;

        private readonly IChatIO _io;
        private readonly Action<Exception, string> _log;
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);

        private byte[] _clipboardBeforeCopy;
        private int _copyGeneration;
        private bool _restorePending;

        public ChatSender(IChatIO io, Action<Exception, string> log)
        {
            _io = io;
            _log = log;
        }

        public async Task<SendResult> SendAsync(string message, ChatFocus focus, ChatCommand command, int chatOpenDelayMs)
        {
            // A second click while a send is in progress is dropped rather than interleaved.
            if (!await _gate.WaitAsync(0).ConfigureAwait(false)) return SendResult.Busy;

            try
            {
                if (!_io.IsGameReady) return SendResult.GameNotReady;

                // Opening chat while a text box has focus would submit whatever the user was typing.
                if (_io.IsTextInputFocused) return SendResult.ChatAlreadyOpen;

                _io.FocusGame();
                await _io.Delay(FocusDelayMs).ConfigureAwait(false);
                if (!_io.IsGameFocused) return SendResult.GameNotFocused;

                byte[] previous = await TrySaveClipboardAsync().ConfigureAwait(false);
                try
                {
                    await _io.SetClipboardTextAsync(ChatCommands.Compose(command, message)).ConfigureAwait(false);

                    _io.PressOpenChat(focus == ChatFocus.ShiftEnter);
                    await _io.Delay(chatOpenDelayMs).ConfigureAwait(false);

                    // Without an open chat box the paste keys reach the character (V dodges by default).
                    for (int i = 0; i < ChatPollAttempts && !_io.IsTextInputFocused; i++)
                    {
                        await _io.Delay(ChatPollMs).ConfigureAwait(false);
                    }

                    if (!_io.IsTextInputFocused) return SendResult.ChatDidNotOpen;

                    // Never paste into another application if the user switched away.
                    if (!_io.IsGameFocused) return SendResult.GameNotFocused;

                    _io.PressPaste();
                    await _io.Delay(PasteDelayMs).ConfigureAwait(false);
                    if (!_io.IsGameFocused) return SendResult.GameNotFocused;

                    _io.PressEnter();
                    await _io.Delay(SubmitDelayMs).ConfigureAwait(false);
                    return SendResult.Sent;
                }
                finally
                {
                    await TryRestoreClipboardAsync(previous).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _log(ex, "Failed to send a chat message");
                return SendResult.Failed;
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>
        /// Copies the message for the user to paste. <paramref name="restore"/> completes once the previous
        /// clipboard content has been put back, which happens only if the user has not copied something else.
        /// </summary>
        public async Task<SendResult> CopyAsync(string message, ChatCommand command, Action<Task> restore = null)
        {
            if (!await _gate.WaitAsync(0).ConfigureAwait(false)) return SendResult.Busy;

            try
            {
                string text = ChatCommands.Compose(command, message);

                // While an earlier copy is still pending, the clipboard holds our text, not the user's.
                if (!_restorePending)
                {
                    _clipboardBeforeCopy = await TrySaveClipboardAsync().ConfigureAwait(false);
                }

                await _io.SetClipboardTextAsync(text).ConfigureAwait(false);

                _restorePending = true;
                Task pending = RestoreLaterAsync(text, ++_copyGeneration);
                restore?.Invoke(pending);

                return SendResult.Copied;
            }
            catch (Exception ex)
            {
                _log(ex, "Failed to copy a message to the clipboard");
                return SendResult.Failed;
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task RestoreLaterAsync(string copied, int generation)
        {
            await _io.Delay(CopyRestoreDelayMs).ConfigureAwait(false);
            await _gate.WaitAsync().ConfigureAwait(false);
            try
            {
                if (generation != _copyGeneration) return;

                _restorePending = false;
                if (await _io.GetClipboardTextAsync().ConfigureAwait(false) == copied)
                {
                    await TryRestoreClipboardAsync(_clipboardBeforeCopy).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                _log(ex, "Failed to restore the clipboard");
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task<byte[]> TrySaveClipboardAsync()
        {
            try
            {
                return await _io.SaveClipboardAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _log(ex, "Could not read the clipboard, it will not be restored");
                return null;
            }
        }

        private async Task TryRestoreClipboardAsync(byte[] content)
        {
            if (content == null) return;

            try
            {
                await _io.RestoreClipboardAsync(content).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _log(ex, "Failed to restore the clipboard");
            }
        }
    }
}
