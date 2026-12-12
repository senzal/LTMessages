using System;
using System.IO;
using System.Linq;
using LTMessages.Data;
using Xunit;

namespace LTMessages.Tests
{
    public sealed class MessageStoreTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "ltm-" + Guid.NewGuid().ToString("N"));
        private readonly string _folder;

        public MessageStoreTests() => _folder = Path.Combine(_root, "ltmessages");

        public void Dispose()
        {
            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private MessageStore Open()
        {
            var store = new MessageStore(_folder);
            store.Load();
            return store;
        }

        private static MessageEntry Entry(string title, string message = "text") => new MessageEntry(title, message);

        private static string[] Titles(MessageStore store, int list = 0) => store.GetMessages(list).Select(m => m.Title).ToArray();

        [Fact]
        public void NewInstallGetsTheDefaultLists()
        {
            var store = Open();

            Assert.Equal(30, store.GetMessages(0).Count);
            Assert.Equal("Stack", Assert.Single(store.GetMessages(1)).Title);
            Assert.Equal("Default", store.NameOf(0));
            Assert.Equal("List 5", store.NameOf(5));
        }

        [Fact]
        public void ReadsFilesWrittenByVersion101()
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllLines(Path.Combine(_folder, "messages_2.txt"), new[] { "# comment", "", "Go,Go, now!", "bad line" });
            File.WriteAllLines(Path.Combine(_folder, "module_data.txt"), new[] { "ActiveList=2", "ListName:2:WvW: blue" });

            var store = Open();

            Assert.Equal(2, store.ActiveIndex);
            Assert.Equal("WvW: blue", store.NameOf(2));
            Assert.Equal("Go, now!", Assert.Single(store.GetMessages(2)).Message);
        }

        [Fact]
        public void DeleteSurvivesARestart()
        {
            var store = Open();
            int before = store.GetMessages(0).Count;

            store.Remove(0, store.GetMessages(0)[0]);

            Assert.Equal(before - 1, Open().GetMessages(0).Count);
            Assert.DoesNotContain("Stack", Titles(Open()));
        }

        [Fact]
        public void SelectedListAndNameSurviveARestart()
        {
            var store = Open();
            store.SelectList(3);
            Assert.True(store.TryRename(3, "Metas", out _));

            var reopened = Open();

            Assert.Equal(3, reopened.ActiveIndex);
            Assert.Equal("Metas", reopened.NameOf(3));
        }

        [Theory]
        [InlineData("")]
        [InlineData("default")]
        [InlineData("a name that is much too long for a list")]
        public void RejectsUnusableListNames(string name)
        {
            var store = Open();

            Assert.False(store.TryRename(1, name, out string error));
            Assert.NotNull(error);
            Assert.Equal("List 1", store.NameOf(1));
        }

        [Fact]
        public void AddUpdateAndMove()
        {
            var store = Open();
            store.Add(1, Entry("Two"));
            store.Update(1, Entry("Stack", "Stack on Tag"), Entry("One"));
            store.Move(1, Entry("Two"), -1);
            store.Move(1, Entry("Two"), -1);  // already first

            Assert.Equal(new[] { "Two", "One" }, Titles(Open(), 1));
        }

        [Fact]
        public void EditingAnEntryRemovedByHandAppendsIt()
        {
            var store = Open();
            var original = store.GetMessages(1)[0];
            File.WriteAllText(store.PathFor(1), "Other,kept");

            store.Update(1, original, Entry("Edited"));

            Assert.Equal(new[] { "Other", "Edited" }, Titles(store, 1));
        }

        [Fact]
        public void SavingKeepsABackupAndLeavesNoTempFile()
        {
            var store = Open();
            File.WriteAllText(store.PathFor(1), "Mine,hand written");

            store.Add(1, Entry("New"));

            Assert.Equal("Mine,hand written", File.ReadAllText(store.PathFor(1) + ".bak"));
            Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
        }

        [Fact]
        public void DetectsHandEditsButNotItsOwnWrites()
        {
            var store = Open();
            store.GetMessages(0);
            store.Add(0, Entry("Own"));
            Assert.False(store.HasExternalChanges());

            File.AppendAllText(store.PathFor(0), "Hand,edit" + Environment.NewLine);

            Assert.True(store.HasExternalChanges());
            Assert.False(store.HasExternalChanges());
        }

        [Fact]
        public void RestoreDefaultsAffectsOnlyTheRequestedList()
        {
            var store = Open();
            store.Add(1, Entry("Extra"));
            store.Add(2, Entry("Extra"));

            store.RestoreDefaults(1);
            Assert.Single(store.GetMessages(1));
            Assert.Equal(2, store.GetMessages(2).Count);

            store.RestoreAllDefaults();
            Assert.Single(store.GetMessages(2));
        }

        [Theory]
        [InlineData("a,b", "message")]
        [InlineData("#tag", "message")]
        [InlineData("", "message")]
        [InlineData("title", "   ")]
        [InlineData("seventeen letters", "message")]
        public void RejectsInputThatWouldNotReloadUnchanged(string title, string message)
        {
            Assert.False(MessageFile.TryCreate(title, message, out _, out string error));
            Assert.NotNull(error);
        }

        [Fact]
        public void PastedLineBreaksBecomeSpaces()
        {
            Assert.True(MessageFile.TryCreate("Two", "one\r\ntwo", out var entry, out _));
            Assert.Equal("one  two", entry.Message);
        }

        [Fact]
        public void LongMessagesInAFileAreTruncated()
        {
            var parsed = MessageFile.Parse(new[] { "Long," + new string('x', 250) });

            Assert.Equal(MessageFile.MaxMessageLength, parsed[0].Message.Length);
        }

        [Fact]
        public void MigratesLegacyFilesOnceWithoutOverwriting()
        {
            string legacy = Path.Combine(_root, "legacy");
            Directory.CreateDirectory(legacy);
            File.WriteAllText(Path.Combine(legacy, "messages.txt"), "Old,data");

            Assert.True(MessageStore.MigrateLegacy(legacy, _folder));
            Assert.Equal(new[] { "Old" }, Titles(Open()));

            File.WriteAllText(Path.Combine(legacy, "messages.txt"), "Newer,data");
            Assert.False(MessageStore.MigrateLegacy(legacy, _folder));
            Assert.False(MessageStore.MigrateLegacy(legacy, legacy + "\\"));
            Assert.Equal(new[] { "Old" }, Titles(Open()));
        }
    }
}
