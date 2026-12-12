using static LTMessages.LTMessagesModule;

namespace LTMessages.Chat
{
    internal static class ChatCommands
    {
        /// <summary>The slash command for a channel, or an empty string for the active channel.</summary>
        public static string Prefix(ChatCommand command)
        {
            switch (command)
            {
                case ChatCommand.Squad:    return "/squad";
                case ChatCommand.Subgroup: return "/subgroup";
                case ChatCommand.Party1:   return "/1";
                case ChatCommand.Party2:   return "/2";
                case ChatCommand.Party3:   return "/3";
                case ChatCommand.Party4:   return "/4";
                case ChatCommand.Party5:   return "/5";
                case ChatCommand.Guild:    return "/guild";
                case ChatCommand.Guild1:   return "/g1";
                case ChatCommand.Guild2:   return "/g2";
                case ChatCommand.Guild3:   return "/g3";
                case ChatCommand.Guild4:   return "/g4";
                case ChatCommand.Guild5:   return "/g5";
                case ChatCommand.Guild6:   return "/g6";
                case ChatCommand.Say:      return "/say";
                case ChatCommand.Map:      return "/map";
                case ChatCommand.Party:    return "/party";
                case ChatCommand.Team:     return "/team";
                default:                   return string.Empty;
            }
        }

        /// <summary>Tells the user in plain words where clicking a message will put it.</summary>
        public static string Describe(ChatFocus focus, ChatAction action, ChatCommand command)
        {
            if (action == ChatAction.PasteOnly) return "COPY ONLY: the message is copied. Paste it yourself with Ctrl+V.";

            if (focus == ChatFocus.ShiftEnter)
            {
                string broadcast = "SQUAD BROADCAST: shown large on your squad's screens. Needs commander or lieutenant.";
                return command == ChatCommand.Default ? broadcast : broadcast + " Set Chat Command to Default for broadcasts.";
            }

            return command == ChatCommand.Default
                ? "CHAT: posted in your last used chat channel."
                : $"CHAT: posted with {Prefix(command)}.";
        }

        /// <summary>The text that goes into the chat box.</summary>
        public static string Compose(ChatCommand command, string message)
        {
            string prefix = Prefix(command);
            return prefix.Length == 0 ? message : prefix + " " + message;
        }
    }
}
