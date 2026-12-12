# LT Messages 1.1.0

Updated for Blish HUD 1.3. **Requires Blish HUD 1.3.0 or newer.**

## New
- **Send as squad broadcast** checkbox, with a line saying where your messages will go
- Settings tab in the editor, matching the Manage Modules page
- Reorder messages with Up and Down
- Switch lists from the top of the popup, and open the editor from the bottom
- A `.bak` copy of each list is kept when it is saved

## Changed
- Messages are pasted into chat instead of typed one key at a time, so every character works. Your clipboard is put back afterwards.
- **Chat Focus** is now the squad broadcast checkbox. Your saved choice carries over.
- **Typing Delay** is replaced by **Chat Open Delay**.
- Right-clicking the corner icon no longer opens the editor. Use **Edit messages** in the popup.
- The popup stays hidden over loading screens and the world map.

## Fixed
- Deleted messages came back after a restart
- The selected list was forgotten after a restart
- A clipboard error in Paste Only mode could crash Blish HUD
- Characters missing from the keyboard layout were silently dropped
- Sending while already typing in chat submitted the half-written text
- Disabling and re-enabling the module could make actions fire twice

## Upgrading
Your message lists and settings carry over. If you installed `.bhm` files by hand, close Blish HUD and remove the older ones.
