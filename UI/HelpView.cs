using Blish_HUD;
using Blish_HUD.Controls;
using Blish_HUD.Graphics.UI;
using Microsoft.Xna.Framework;

namespace LTMessages.UI
{
    /// <summary>The editor's help and about tab.</summary>
    internal sealed class HelpView : View
    {
        private const string Text = @"SENDING
Left-click the LT Messages icon (or use your popup keybind), then click a message.
Each click sends one message. It is pasted into the chat box, and your clipboard is put back afterwards.
Click the list name at the top of the popup to switch lists.

SETTINGS
On the Settings tab here, or in Blish HUD > Manage Modules > LT Messages

Send as squad broadcast: checked sends a squad broadcast and needs commander or lieutenant.
Unchecked posts in normal chat and works without a squad, for example with /say.
Chat Action: Send pastes and sends. Paste Only copies the message so you can paste it with Ctrl+V.
Chat Command: Default uses the current channel; the others prefix a slash command.
Chat Open Delay: raise this if the chat box opens but the message is missing or cut off.
LT Mode Enabled: messages are only sent while this is on.

EDITING
The Messages tab adds, edits, reorders and deletes messages. Changes are saved immediately.
You can also edit the files in your Blish HUD folder under ltmessages:
messages.txt and messages_1.txt to messages_5.txt, one Title,Message per line.
The previous version of a file is kept as a .bak copy.

NOT SENDING?
Check that LT Mode is on, that you are in game and not in another text box,
and that Chat Command is correct. Then try a longer Chat Open Delay.

Thanks to the Guild Wars 2 and Blish HUD communities.";

        private readonly string _version;

        public HelpView(string version) => _version = version;

        protected override void Build(Container panel)
        {
            // A window is wider and taller than the area inside its frame.
            Point area = panel.ContentRegion.Size;

            new Label
            {
                Text = $"LT Messages v{_version}  -  by Senzall  -  MIT License",
                Font = GameService.Content.DefaultFont16,
                TextColor = Theme.Gold,
                AutoSizeWidth = true,
                AutoSizeHeight = true,
                Parent = panel
            };

            AddLink(panel, "Documentation", 0, Links.Documentation);
            AddLink(panel, "GitHub", 160, Links.GitHub);
            AddLink(panel, "Support on Ko-fi", 320, Links.KoFi);

            var scroll = new Panel
            {
                Location = new Point(0, 70),
                Size = new Point(area.X, area.Y - 70),
                CanScroll = true,
                Parent = panel
            };

            new Label
            {
                Text = Text,
                Width = area.X - 25,
                WrapText = true,
                AutoSizeHeight = true,
                Parent = scroll
            };
        }

        private static void AddLink(Container parent, string text, int x, string url)
        {
            var button = new StandardButton
            {
                Text = text,
                BasicTooltipText = "Opens in your browser",
                Width = 150,
                Location = new Point(x, 30),
                Parent = parent
            };
            button.Click += (s, e) => Links.Open(url);
        }
    }
}
