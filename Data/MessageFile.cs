using System;
using System.Collections.Generic;
using System.Linq;

namespace LTMessages.Data
{
    /// <summary>The "Title,Message" text format of a list file.</summary>
    internal static class MessageFile
    {
        public const int MaxMessageLength = 199;  // GW2 chat limit

        public static List<MessageEntry> Parse(IEnumerable<string> lines, Action<string> warn = null)
        {
            var messages = new List<MessageEntry>();

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#")) continue;

                string[] parts = line.Split(new[] { ',' }, 2);
                if (parts.Length != 2 || parts[0].Trim().Length == 0 || parts[1].Trim().Length == 0)
                {
                    warn?.Invoke($"Skipping line, expected 'Title,Message': {line}");
                    continue;
                }

                string message = parts[1].Trim();
                if (message.Length > MaxMessageLength)
                {
                    message = message.Substring(0, MaxMessageLength);
                    warn?.Invoke($"Message truncated to {MaxMessageLength} characters: {message}");
                }

                messages.Add(new MessageEntry(parts[0].Trim(), message));
            }

            return messages;
        }

        public static IEnumerable<string> Format(int listIndex, IEnumerable<string> bodyLines)
        {
            var header = new[]
            {
                "# ========================================",
                $"# LT Messages - List {listIndex}",
                "# ========================================",
                "# FORMAT: Title,Message",
                $"#   Title: max {MessageEntry.MaxTitleLength} characters, no commas",
                $"#   Message: max {MaxMessageLength} characters (GW2 chat limit)",
                "# Lines starting with # are ignored. Saved changes reload automatically.",
                "# ========================================",
                ""
            };

            return header.Concat(bodyLines);
        }

        public static string ToLine(MessageEntry entry) => entry.Title + "," + entry.Message;

        /// <summary>Checks user input and returns an entry that survives a save and reload unchanged.</summary>
        public static bool TryCreate(string title, string message, out MessageEntry entry, out string error)
        {
            entry = null;
            title = SingleLine(title);
            message = SingleLine(message);

            if (title.Length == 0 || message.Length == 0) error = "Title and message cannot be empty";
            else if (title.Contains(",")) error = "Titles cannot contain commas";
            else if (title.StartsWith("#")) error = "Titles cannot start with #";
            else if (title.Length > MessageEntry.MaxTitleLength) error = $"Titles are limited to {MessageEntry.MaxTitleLength} characters";
            else if (message.Length > MaxMessageLength) error = $"Messages are limited to {MaxMessageLength} characters";
            else
            {
                error = null;
                entry = new MessageEntry(title, message);
            }

            return entry != null;
        }

        public static string SingleLine(string value) =>
            (value ?? string.Empty).Replace("\r", " ").Replace("\n", " ").Trim();
    }
}
