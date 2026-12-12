using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using LTMessages.Chat;
using Xunit;
using static LTMessages.LTMessagesModule;

namespace LTMessages.Tests
{
    public class ChatSenderTests
    {
        private sealed class FakeIO : IChatIO
        {
            public bool IsGameReady { get; set; } = true;
            public bool IsGameFocused { get; set; } = true;
            public bool IsTextInputFocused { get; set; }

            public string Clipboard = "users own text";
            public readonly List<string> Actions = new List<string>();
            public Action OnOpenChat = () => { };
            public bool ChatOpens = true;
            public bool FailClipboard;
            public TaskCompletionSource<bool> Hold;       // blocks short delays
            public TaskCompletionSource<bool> CopyWindow = new TaskCompletionSource<bool>();

            public void FocusGame() => Actions.Add("focus");
            public void PressOpenChat(bool withShift) { Actions.Add(withShift ? "shift+enter" : "enter-open"); IsTextInputFocused = ChatOpens; OnOpenChat(); }
            public void PressPaste() => Actions.Add("paste:" + Clipboard);
            public void PressEnter() { Actions.Add("enter"); IsTextInputFocused = false; }

            public Task<byte[]> SaveClipboardAsync() => Task.FromResult(Encoding.Unicode.GetBytes(Clipboard));

            public Task SetClipboardTextAsync(string text)
            {
                if (FailClipboard) throw new InvalidOperationException("clipboard locked");
                Clipboard = text;
                return Task.CompletedTask;
            }

            public Task<string> GetClipboardTextAsync() => Task.FromResult(Clipboard);

            public Task RestoreClipboardAsync(byte[] content)
            {
                Clipboard = Encoding.Unicode.GetString(content);
                return Task.CompletedTask;
            }

            public Task Delay(int milliseconds)
            {
                if (milliseconds == ChatSender.CopyRestoreDelayMs) return CopyWindow.Task;
                return Hold?.Task ?? Task.CompletedTask;
            }
        }

        private static ChatSender Sender(FakeIO io) => new ChatSender(io, (ex, text) => { });

        private static Task<SendResult> Send(ChatSender sender, string message = "Stack on Tag") =>
            sender.SendAsync(message, ChatFocus.ShiftEnter, ChatCommand.Default, 150);

        [Fact]
        public async Task SendsOneMessageAndRestoresTheClipboard()
        {
            var io = new FakeIO();

            Assert.Equal(SendResult.Sent, await Send(Sender(io)));

            Assert.Equal(new[] { "focus", "shift+enter", "paste:Stack on Tag", "enter" }, io.Actions);
            Assert.Equal("users own text", io.Clipboard);
        }

        [Fact]
        public async Task PrefixesTheChannelCommandAndKeepsAllCharacters()
        {
            var io = new FakeIO();

            await Sender(io).SendAsync("Überfall @ Süd ♥", ChatFocus.Enter, ChatCommand.Map, 150);

            Assert.Contains("paste:/map Überfall @ Süd ♥", io.Actions);
            Assert.Contains("enter-open", io.Actions);
        }

        [Fact]
        public async Task DoesNothingOutsideTheGame()
        {
            var io = new FakeIO { IsGameReady = false };

            Assert.Equal(SendResult.GameNotReady, await Send(Sender(io)));
            Assert.Empty(io.Actions);
        }

        [Fact]
        public async Task DoesNotSubmitTextTheUserIsTyping()
        {
            var io = new FakeIO { IsTextInputFocused = true };

            Assert.Equal(SendResult.ChatAlreadyOpen, await Send(Sender(io)));
            Assert.Empty(io.Actions);
        }

        [Fact]
        public async Task PressesNoMoreKeysWhenTheChatBoxDoesNotOpen()
        {
            var io = new FakeIO { ChatOpens = false };

            Assert.Equal(SendResult.ChatDidNotOpen, await Send(Sender(io)));

            Assert.Equal(new[] { "focus", "shift+enter" }, io.Actions);  // no V, which would dodge
            Assert.Equal("users own text", io.Clipboard);
        }

        [Fact]
        public async Task DoesNotPasteAfterTheGameLosesFocus()
        {
            var io = new FakeIO();
            io.OnOpenChat = () => io.IsGameFocused = false;

            Assert.Equal(SendResult.GameNotFocused, await Send(Sender(io)));

            Assert.Equal(new[] { "focus", "shift+enter" }, io.Actions);
            Assert.Equal("users own text", io.Clipboard);
        }

        [Fact]
        public async Task ReportsAClipboardFailureWithoutPressingKeys()
        {
            var io = new FakeIO { FailClipboard = true };

            Assert.Equal(SendResult.Failed, await Send(Sender(io)));
            Assert.Equal(new[] { "focus" }, io.Actions);
        }

        [Fact]
        public async Task ASecondClickDuringASendIsIgnored()
        {
            var io = new FakeIO { Hold = new TaskCompletionSource<bool>() };
            var sender = Sender(io);

            Task<SendResult> first = Send(sender);
            Assert.Equal(SendResult.Busy, await Send(sender, "second"));

            io.Hold.SetResult(true);
            Assert.Equal(SendResult.Sent, await first);
            Assert.Single(io.Actions, a => a == "enter");

            Assert.Equal(SendResult.Sent, await Send(sender));  // released afterwards
        }

        [Fact]
        public async Task CopyRestoresTheOriginalClipboardEvenAfterTwoCopies()
        {
            var io = new FakeIO();
            var sender = Sender(io);
            var restores = new List<Task>();

            Assert.Equal(SendResult.Copied, await sender.CopyAsync("one", ChatCommand.Squad, restores.Add));
            await sender.CopyAsync("two", ChatCommand.Default, restores.Add);
            Assert.Equal("two", io.Clipboard);

            io.CopyWindow.SetResult(true);
            await Task.WhenAll(restores);

            Assert.Equal("users own text", io.Clipboard);
        }

        [Fact]
        public async Task CopyDoesNotOverwriteSomethingTheUserCopiedLater()
        {
            var io = new FakeIO();
            var restores = new List<Task>();
            await Sender(io).CopyAsync("one", ChatCommand.Default, restores.Add);

            io.Clipboard = "a waypoint link";
            io.CopyWindow.SetResult(true);
            await Task.WhenAll(restores);

            Assert.Equal("a waypoint link", io.Clipboard);
        }

        [Fact]
        public void DescribesWhereAMessageWillGo()
        {
            string Where(ChatFocus focus, ChatCommand command, ChatAction action = ChatAction.Send) =>
                ChatCommands.Describe(focus, action, command);

            Assert.StartsWith("SQUAD BROADCAST", Where(ChatFocus.ShiftEnter, ChatCommand.Default));
            Assert.DoesNotContain("Set Chat Command", Where(ChatFocus.ShiftEnter, ChatCommand.Default));
            Assert.Contains("Set Chat Command to Default", Where(ChatFocus.ShiftEnter, ChatCommand.Say));
            Assert.Equal("CHAT: posted with /say.", Where(ChatFocus.Enter, ChatCommand.Say));
            Assert.Equal("CHAT: posted in your last used chat channel.", Where(ChatFocus.Enter, ChatCommand.Default));
            Assert.StartsWith("COPY ONLY", Where(ChatFocus.ShiftEnter, ChatCommand.Say, ChatAction.PasteOnly));
        }

        [Theory]
        [InlineData("Default", "hi")]
        [InlineData("Squad", "/squad hi")]
        [InlineData("Guild6", "/g6 hi")]
        [InlineData("Party3", "/3 hi")]
        [InlineData("Team", "/team hi")]
        public void ComposesChannelCommands(string command, string expected)
        {
            Assert.Equal(expected, ChatCommands.Compose((ChatCommand)Enum.Parse(typeof(ChatCommand), command), "hi"));
        }
    }
}
