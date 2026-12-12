using System.Threading.Tasks;

namespace LTMessages.Chat
{
    /// <summary>Everything <see cref="ChatSender"/> needs from the game, the keyboard and the clipboard.</summary>
    internal interface IChatIO
    {
        bool IsGameReady { get; }
        bool IsGameFocused { get; }
        bool IsTextInputFocused { get; }

        void FocusGame();
        void PressOpenChat(bool withShift);
        void PressPaste();
        void PressEnter();

        Task<byte[]> SaveClipboardAsync();
        Task SetClipboardTextAsync(string text);
        Task<string> GetClipboardTextAsync();
        Task RestoreClipboardAsync(byte[] content);

        Task Delay(int milliseconds);
    }
}
