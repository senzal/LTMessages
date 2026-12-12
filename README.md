# LT Messages

**Send preset squad messages with one click!**

Allows LTs and Commanders to send preset squad broadcast messages. Helping squads and LTs literally get the message out!

[![Version](https://img.shields.io/badge/version-1.1.0-blue.svg)](https://github.com/senzal/LTMessages/releases)
[![Blish HUD](https://img.shields.io/badge/Blish%20HUD-1.3.0%2B-orange.svg)](https://blishhud.com/)
[![Ko-fi](https://img.shields.io/badge/Support_on-Ko--fi-FF5E5B?style=flat&logo=ko-fi&logoColor=white)](https://ko-fi.com/senzall)

---

## What Does It Do?

As a Lieutenant or Commander in Guild Wars 2, you often need to send the same messages to your squad:
- "Tag is moving"
- "Stack on Tag"
- "Take the Waypoint"
- "Don't stand in the red circles"

This module lets you send these messages with a single click, either automatically sent to squad chat or copied to your clipboard.

---

## Quick Start

### Installation
1. Download `bh.lt.messages_1.1.0.bhm` from [Releases](https://github.com/senzal/LTMessages/releases)
2. Place it in: `Documents\Guild Wars 2\addons\blishhud\modules\`
3. Restart Blish HUD
4. Enable the module

### Basic Usage
1. Look for the **[LT] icon** in your Blish HUD corner menu
2. **Left-click** to see your messages
3. Click any message to send it to squad chat

That's it!

---

## Features

### 📨 Message Sending
- **Click to send**: One click sends your message to any chat channel
- **Flexible chat targeting**: Send to squad, map, party, guild, whispers, and more
- **Broadcast or chat**: one checkbox, with a line saying where messages will go
- **Chat Action**: Auto-send (pastes and sends, then restores your clipboard) or Paste Only (clipboard)
- **20+ chat channels**: /squad, /map, /party, /guild, /say, /team, and more

### 📋 Multiple Message Lists
- **6 customizable lists**: Organize messages for different events
- **Custom list names**: Rename lists to "WvW", "Meta Events", "HP Trains", etc.
- **Quick switching**: Dropdown selector in editor to switch between lists

### ✏️ Message Editor
- Click **Edit messages** at the bottom of the popup to open the editor
- Add, edit, reorder, or delete messages without leaving the game
- Rename your message lists with custom names
- Changes save automatically
- **Built-in Help button** for quick reference

### 📖 In-Game Help
- Comprehensive help dialog accessible from editor or settings
- Explains all settings and features
- Common configuration examples
- Troubleshooting guide
- No need to leave the game to find answers

### 🎨 Easy to Use
- Clean popup menu at your cursor
- Switch lists straight from the popup
- X button to close
- Optional keyboard shortcuts if you want them

### 🛡️ Safety First
- **LT Mode toggle**: Turn off when you're not commanding
- Won't accidentally send messages when disabled

---

## How to Use Messages

### Sending Messages
1. **Left-click the [LT] icon** in the corner
2. A popup appears with your message list
3. Click any message to send it
4. Close the popup by clicking X, pressing ESC, or clicking outside

### Editing Messages
1. **Left-click the [LT] icon**, then click **Edit messages**
2. Use **Add message**, **Edit**, **Delete**, **Up** and **Down**
3. Changes are saved as you make them
4. The **Help and About** tab explains every setting

### Default Messages Included
The module comes with 30 comprehensive messages organized in logical commander flow:

**Pre-Movement & Positioning** (5 messages)
- Stack, Wait, Buffs, Stealth, Blast

**Movement Commands** (7 messages)
- Moving, Stop, Port, Portal, Unlock-WP, Take-WP, Link-WP

**Combat - Priority Actions** (8 messages)
- Focus, Kill-Adds, Spread, Dodge, Rez, Mount-CC, Need-CC, Safe

**Objectives** (5 messages)
- HP-Combat, HP-Commune, F-Vista, POI-Tag, POI-Marker

**Squad Management** (5 messages)
- Guard, Loot, Help, No-Drop, Break

---

## Settings

Use the **Settings** tab in the editor (popup, **Edit messages**), or open Blish HUD settings → LT Messages module

### Essential Settings
- **LT Mode Enabled**: Turn on when you're LT/Commander (prevents accidental sends)
- **Send as squad broadcast**: checked for a squad broadcast (commanders and lieutenants), unchecked for normal chat
- **Chat Action**: Send (one click) or Paste Only (copy, then Ctrl+V)
- **Chat Command**: Choose which channel to send to (Default, /squad, /map, /party, /guild, etc.)
- **Show Corner Icon**: Display the [LT] icon in Blish menu

### Optional Settings
- **Popup Keybind**: Set a hotkey to open the message popup (optional)
- **Toggle LT Mode Keybind**: Hotkey to toggle LT Mode on/off (optional)
- **Open Editor Keybind**: Hotkey to open the message editor (optional)
- **Chat Open Delay (ms)**: How long to wait for the chat box (50-500, default 150)

---

## Advanced: Editing Messages Files

You can also edit messages with a text editor:

1. Navigate to: `Documents\Guild Wars 2\addons\blishhud\ltmessages\`
2. Edit the message file for your list:
   - `messages.txt` (List 0 - "Default")
   - `messages_1.txt` through `messages_5.txt` (Lists 1-5)
3. Open in Notepad or any text editor
4. Edit and save (changes load automatically). The previous version is kept as a `.bak` file.

**Format:**
```
Title,Message
Moving,Tag is moving
Stack,Stack on Tag
```
- Title: Max 16 characters (shown in the popup), no commas
- Message: Max 199 characters (GW2 chat limit)
- Lines starting with # are comments

---

## Troubleshooting

### Messages aren't sending
- Make sure **LT Mode** is enabled in settings
- Set **Chat Action** to "Send" (or use "Paste Only" and manually paste)
- Try increasing **Chat Open Delay** in settings
- **Send as squad broadcast** only works for commanders and lieutenants. Untick it otherwise
- Close any text box you are typing in; the module will not send over it
- Check that **Chat Command** is set correctly for your target channel

### Popup isn't showing
- Left-click the **[LT] icon** in the corner
- Or set a **Popup Keybind** in settings

### Module not loading
- Check you have **Blish HUD 1.3.0 or newer**
- Make sure the `.bhm` file is in `Documents\Guild Wars 2\addons\blishhud\modules\`
- Check Blish HUD logs: `Documents\Guild Wars 2\addons\blishhud\logs\`

---

## FAQ

**Q: Does it work with other chat channels besides squad?**
A: Yes! Set **Chat Command** to any of 20+ options: /squad, /map, /party, /guild, /say, /team, whispers (/1-/5), guild channels (/g1-/g6), and more.

**Q: Can I use this without being a Commander?**
A: Yes! It works for anyone in a squad. Just enable LT Mode when you want to send messages.

**Q: Will this get me banned?**
A: Each click sends exactly one chat message and nothing else. No action can guarantee how ArenaNet applies its rules, so see their third-party program policy if you are unsure.

**Q: Can I organize messages for different events?**
A: Yes! Use the 6 customizable message lists. Rename them to "WvW", "Metas", "HP Trains", etc. and switch between them in the editor.

**Q: Do I need to set up keybinds?**
A: No! Keybinds are completely optional. The corner icon works great on its own.

---

## Support & Contributing

- **Documentation**: [senzall.com/ltmessages](https://senzall.com/ltmessages)
- **Issues or Questions**: [GitHub Issues](https://github.com/senzal/LTMessages/issues)
- **Blish HUD Discord**: [discord.gg/FYKN3qh](https://discord.gg/FYKN3qh)

If LT Messages has made your squad comms a little smoother, a coffee is always appreciated!

[![Support me on Ko-fi](https://ko-fi.com/img/githubbutton_sm.svg)](https://ko-fi.com/senzall)

Pull requests are welcome! See [CONTRIBUTING.md](CONTRIBUTING.md) for guidelines.

---

## Changelog

See [CHANGELOG.md](CHANGELOG.md) for full version history.

**v1.1.0**
- Updated for Blish HUD 1.3
- Messages are pasted, so every character works
- New editor window, message reordering, list switching from the popup
- Fixes: deleted messages returning, selected list forgotten, possible crash in Paste Only mode

**v1.0.1**
- Two-tab editor: 📝 Editor + ℹ️ About panel with links
- Ko-fi support link in settings and About tab
- Documentation link to senzall.com/ltmessages
- Links now open in front of GW2 (browser focus fix)

**v0.9.1** — Bug fixes and polish

**v0.9.0** (Major Feature Update)
- Custom list names for organizing messages
- Refactored chat system with flexible channel targeting
- 20+ chat channel options (squad, map, party, guild, whispers, etc.)
- Optimized typing delay with 16 options (5-150ms, default 40ms)
- 6 customizable message lists
- In-game help dialog with comprehensive guides
- Updated to GW2's actual 199 character limit

---

## Credits

- **Created by**: Senzall
- **Built for**: [Blish HUD](https://blishhud.com/)
- **Made with ❤️ for the Guild Wars 2 community**

## License

MIT License - see [LICENSE](LICENSE) file for details.
