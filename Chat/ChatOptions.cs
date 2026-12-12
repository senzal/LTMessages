namespace LTMessages
{
    // These enums stay nested in LTMessagesModule on purpose: Blish HUD saves each setting with the
    // full type name of its value, so moving or renaming them would reset every user's settings.
    public partial class LTMessagesModule
    {
        internal enum ChatFocus
        {
            ShiftEnter,  // Opens squad chat (Shift+Enter)
            Enter        // Opens last used chat (Enter)
        }

        internal enum ChatAction
        {
            PasteOnly,   // Copy to clipboard only
            Send         // Paste and send the message
        }

        internal enum ChatCommand
        {
            Default,     // Use whatever channel is already selected
            Squad,
            Subgroup,
            Party1,
            Party2,
            Party3,
            Party4,
            Party5,
            Guild,
            Guild1,
            Guild2,
            Guild3,
            Guild4,
            Guild5,
            Guild6,
            Say,
            Map,
            Party,
            Team
        }
    }
}
