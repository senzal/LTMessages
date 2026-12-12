using System;
using System.Threading.Tasks;
using Blish_HUD;

namespace LTMessages.Chat
{
    /// <summary>
    /// <see cref="IChatIO"/> backed by the game window, the keyboard and Blish HUD's clipboard helper.
    /// Blish HUD's own GameIntegration.Chat is obsolete, so modules drive the chat box themselves.
    /// </summary>
    internal sealed class Gw2ChatIO : IChatIO
    {
        public bool IsGameReady => GameService.GameIntegration.Gw2Instance.Gw2IsRunning
                                && GameService.GameIntegration.Gw2Instance.IsInGame;

        public bool IsGameFocused => GameService.GameIntegration.Gw2Instance.Gw2HasFocus;

        public bool IsTextInputFocused => GameService.Gw2Mumble.UI.IsTextInputFocused;

        public void FocusGame() => GameService.GameIntegration.Gw2Instance.FocusGw2();

        public void PressOpenChat(bool withShift)
        {
            if (withShift) NativeKeyboard.Stroke(NativeKeyboard.Shift, NativeKeyboard.Return);
            else NativeKeyboard.Stroke(NativeKeyboard.Return);
        }

        public void PressPaste() => NativeKeyboard.Stroke(NativeKeyboard.Control, NativeKeyboard.V);

        public void PressEnter() => NativeKeyboard.Stroke(NativeKeyboard.Return);

        public Task<byte[]> SaveClipboardAsync() => ClipboardUtil.WindowsClipboardService.GetAsUnicodeBytesAsync();

        public async Task SetClipboardTextAsync(string text)
        {
            if (!await ClipboardUtil.WindowsClipboardService.SetTextAsync(text))
            {
                throw new InvalidOperationException("The clipboard could not be written. Another program may be using it.");
            }
        }

        public Task<string> GetClipboardTextAsync() => ClipboardUtil.WindowsClipboardService.GetTextAsync();

        public Task RestoreClipboardAsync(byte[] content) => ClipboardUtil.WindowsClipboardService.SetUnicodeBytesAsync(content);

        public Task Delay(int milliseconds) => Task.Delay(milliseconds);
    }
}
