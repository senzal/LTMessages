using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LTMessages.Data
{
    /// <summary>
    /// The message lists on disk. The files are the source of truth, so every read and edit goes to them
    /// and hand edits are never overwritten by stale data held in memory.
    /// Not thread safe: call it from Blish HUD's main thread.
    /// </summary>
    internal sealed class MessageStore
    {
        public const int ListCount = 6;
        public const int MaxListNameLength = 30;
        private const string DataFileName = "module_data.txt";

        private readonly Action<string> _warn;
        private readonly string[] _names = new string[ListCount];
        private readonly Dictionary<int, string> _seen = new Dictionary<int, string>();

        public string DirectoryPath { get; }

        /// <summary>The list shown in the popup, remembered between sessions.</summary>
        public int ActiveIndex { get; private set; }

        /// <summary>Raised after a list, a name or the active list changes through this class.</summary>
        public event EventHandler Changed;

        public MessageStore(string directoryPath, Action<string> warn = null)
        {
            DirectoryPath = directoryPath;
            _warn = warn;
            for (int i = 0; i < ListCount; i++) _names[i] = DefaultName(i);
        }

        /// <summary>
        /// Copies files from the folder used before 1.1.0 when Blish HUD stores module data elsewhere
        /// (portable mode or --settings). The originals are left in place.
        /// </summary>
        public static bool MigrateLegacy(string legacyPath, string newPath)
        {
            if (!Directory.Exists(legacyPath)) return false;

            string from = Path.GetFullPath(legacyPath).TrimEnd('\\', '/');
            string to = Path.GetFullPath(newPath).TrimEnd('\\', '/');
            if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase)) return false;

            // Any existing data in the new folder wins.
            Directory.CreateDirectory(to);
            if (Directory.EnumerateFiles(to, "*.txt").Any()) return false;

            bool copied = false;
            foreach (string file in Directory.EnumerateFiles(from, "*.txt"))
            {
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
                copied = true;
            }

            return copied;
        }

        public static string FileNameFor(int listIndex) =>
            listIndex == 0 ? "messages.txt" : $"messages_{listIndex}.txt";

        public string PathFor(int listIndex) => Path.Combine(DirectoryPath, FileNameFor(CheckIndex(listIndex)));

        public string NameOf(int listIndex) => _names[CheckIndex(listIndex)];

        public void Load()
        {
            Directory.CreateDirectory(DirectoryPath);

            string dataFile = Path.Combine(DirectoryPath, DataFileName);
            if (!File.Exists(dataFile)) return;

            foreach (string line in File.ReadAllLines(dataFile))
            {
                if (line.StartsWith("ActiveList="))
                {
                    if (int.TryParse(line.Substring(11), out int active) && IsValid(active)) ActiveIndex = active;
                }
                else if (line.StartsWith("ListName:"))
                {
                    string[] parts = line.Substring(9).Split(new[] { ':' }, 2);
                    if (parts.Length == 2 && int.TryParse(parts[0], out int index) && IsValid(index) && parts[1].Trim().Length > 0)
                    {
                        _names[index] = parts[1].Trim();
                    }
                }
            }
        }

        public List<MessageEntry> GetMessages(int listIndex)
        {
            string path = PathFor(listIndex);
            if (!File.Exists(path))
            {
                Write(listIndex, DefaultMessages.LinesFor(listIndex));
            }

            string text = File.ReadAllText(path);
            _seen[listIndex] = text;

            return MessageFile.Parse(SplitLines(text), _warn);
        }

        /// <summary>True when a list file no longer matches what was last read or written, for example after a hand edit.</summary>
        public bool HasExternalChanges()
        {
            bool changed = false;

            foreach (var pair in _seen.ToList())
            {
                string path = PathFor(pair.Key);
                string text = File.Exists(path) ? File.ReadAllText(path) : string.Empty;
                if (text != pair.Value)
                {
                    _seen[pair.Key] = text;
                    changed = true;
                }
            }

            return changed;
        }

        public void SelectList(int listIndex)
        {
            if (CheckIndex(listIndex) == ActiveIndex) return;

            ActiveIndex = listIndex;
            SaveData();
            OnChanged();
        }

        public bool TryRename(int listIndex, string name, out string error)
        {
            CheckIndex(listIndex);
            name = MessageFile.SingleLine(name);

            if (name.Length == 0) error = "List name cannot be empty";
            else if (name.Length > MaxListNameLength) error = $"List names are limited to {MaxListNameLength} characters";
            else if (Enumerable.Range(0, ListCount).Any(i => i != listIndex && string.Equals(_names[i], name, StringComparison.OrdinalIgnoreCase)))
                error = "Another list already has that name";
            else
            {
                error = null;
                _names[listIndex] = name;
                SaveData();
                OnChanged();
            }

            return error == null;
        }

        public void Add(int listIndex, MessageEntry entry)
        {
            var messages = GetMessages(listIndex);
            messages.Add(entry);
            Save(listIndex, messages);
        }

        /// <summary>Replaces <paramref name="original"/>, or appends if it has since been removed from the file.</summary>
        public void Update(int listIndex, MessageEntry original, MessageEntry replacement)
        {
            var messages = GetMessages(listIndex);
            int index = IndexOf(messages, original);

            if (index < 0) messages.Add(replacement);
            else messages[index] = replacement;

            Save(listIndex, messages);
        }

        public void Remove(int listIndex, MessageEntry entry)
        {
            var messages = GetMessages(listIndex);
            int index = IndexOf(messages, entry);
            if (index < 0) return;

            messages.RemoveAt(index);
            Save(listIndex, messages);
        }

        /// <summary>Moves an entry up (negative offset) or down the list.</summary>
        public void Move(int listIndex, MessageEntry entry, int offset)
        {
            var messages = GetMessages(listIndex);
            int index = IndexOf(messages, entry);
            int target = index + offset;
            if (index < 0 || target < 0 || target >= messages.Count) return;

            MessageEntry moved = messages[index];
            messages.RemoveAt(index);
            messages.Insert(target, moved);
            Save(listIndex, messages);
        }

        public void RestoreDefaults(int listIndex)
        {
            Write(CheckIndex(listIndex), DefaultMessages.LinesFor(listIndex));
            OnChanged();
        }

        public void RestoreAllDefaults()
        {
            for (int i = 0; i < ListCount; i++) Write(i, DefaultMessages.LinesFor(i));
            OnChanged();
        }

        private void Save(int listIndex, IEnumerable<MessageEntry> messages)
        {
            Write(listIndex, messages.Select(MessageFile.ToLine));
            OnChanged();
        }

        private void Write(int listIndex, IEnumerable<string> bodyLines)
        {
            string text = string.Join(Environment.NewLine, MessageFile.Format(listIndex, bodyLines)) + Environment.NewLine;
            WriteSafely(PathFor(listIndex), text);
            _seen[listIndex] = text;
        }

        private void SaveData()
        {
            var lines = new List<string> { $"ActiveList={ActiveIndex}" };
            lines.AddRange(Enumerable.Range(0, ListCount).Select(i => $"ListName:{i}:{_names[i]}"));

            WriteSafely(Path.Combine(DirectoryPath, DataFileName), string.Join(Environment.NewLine, lines) + Environment.NewLine);
        }

        // Writes through a temporary file so a crash cannot leave a half-written list, and keeps a .bak copy.
        private void WriteSafely(string path, string text)
        {
            Directory.CreateDirectory(DirectoryPath);

            string temp = path + ".tmp";
            File.WriteAllText(temp, text);

            if (!File.Exists(path))
            {
                File.Move(temp, path);
                return;
            }

            try
            {
                File.Replace(temp, path, path + ".bak");
            }
            catch (IOException)
            {
                // Some synced and network folders do not support Replace.
                File.Copy(path, path + ".bak", true);
                File.Copy(temp, path, true);
                File.Delete(temp);
            }
        }

        private static int IndexOf(List<MessageEntry> messages, MessageEntry entry) =>
            messages.FindIndex(m => m.Title == entry.Title && m.Message == entry.Message);

        private static IEnumerable<string> SplitLines(string text) =>
            text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.None);

        private static string DefaultName(int listIndex) => listIndex == 0 ? "Default" : $"List {listIndex}";

        private static bool IsValid(int listIndex) => listIndex >= 0 && listIndex < ListCount;

        private static int CheckIndex(int listIndex) =>
            IsValid(listIndex) ? listIndex : throw new ArgumentOutOfRangeException(nameof(listIndex));

        private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
    }
}
