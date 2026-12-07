# Tweaks Reborn

*Formerly Tweaks/Plugins. Same plugin, same files and settings: updating from 1.1 keeps everything. The 1.1 installer can't update itself to 1.5 (this repository was renamed), so install `tweaks_installer.vpk` from [Releases](../../releases) with VitaShell once; from 1.5 on, it updates itself again.*

**Supported and tested on firmware 3.60 and 3.65** (retail, HENkaku Ensō).

Tweaks Reborn is a PS Vita plugin that brings your plugins' settings into one convenient place. It's for people who want direct access to the settings pages of their installed plugins without hunting through the Settings menus for wherever each plugin put its page.

It adds a **Tweaks Reborn** row to the Settings app, straight under **HENkaku Settings**, and moves every plugin's settings page into it. That's how a jailbroken iPhone lists its tweaks together in Settings. HENkaku Settings itself stays where it is.

## Screenshots

| Settings | Tweaks Reborn |
|---|---|
| ![Settings' first page: Flight Mode, HENkaku Settings, Tweaks Reborn with its Rows icon, Network, PlayStation Network, Devices](screenshots/settings.png) | ![Tweaks Reborn holding Engram 2.0, Wi-Fi Turbo, YAMT, Bluetooth Turbo and Tweaks Reborn Settings](screenshots/tweaks-reborn.png) |
| **Tweaks Reborn Settings** | **Icons** |
| ![Tweaks Reborn Settings: Write Log, Reorder Page Replacers, Plugins in Settings, Icons and taiHEN Plugins](screenshots/tweaks-reborn-settings.png) | ![The icon page for Engram 2.0: The plugin's own, Spanner (HENkaku's), Rows, Gather, Sliders, Plug and more, each with a tick box](screenshots/icons.png) |

- **Settings.** Tweaks Reborn has its own row on Settings' first page, straight under HENkaku Settings, with its own icon (Rows) instead of a second spanner. HENkaku Settings stays where it is.
- **Tweaks Reborn.** Every plugin's settings page, in one list: here Engram, Wi-Fi Turbo, YAMT and Bluetooth Turbo. Each opens just as it did where its plugin put it, and its icon can be changed on the Icons page. **Tweaks Reborn Settings** is always last, under the plugins.
- **Tweaks Reborn Settings.** Write Log turns the log on and off. Reorder Page Replacers keeps plugins like YAMT, which replace a whole page, from hiding the other plugins' rows (see [Plugin order](#plugin-order)). Plugins in Settings chooses which pages are listed in Tweaks Reborn, Icons chooses the icons, and taiHEN Plugins turns the plugins in your taiHEN config on and off. The **?** buttons explain each switch. All of them are described under [In Settings](#in-settings).
- **Icons.** One page for Tweaks Reborn's own row and one for each plugin listed (this is Engram's). Every icon there is shown as it will look: the plugin's own, HENkaku's spanner, Tweaks Reborn's six (Rows, Gather, Sliders, Plug, Switch, Tiles), badges for Engram, Wi-Fi Turbo, Storage Turbo, Bluetooth Turbo and YAMT, and nine of Sony's. Tick one, and it's used the next time Settings opens.

| Plugins in Settings | taiHEN Plugins |
|---|---|
| ![A switch for each plugin: Engram, Wi-Fi Turbo and YAMT](screenshots/plugins-in-settings.png) | ![A Reboot button, then the sections of the taiHEN config](screenshots/taihen-plugins.png) |

- **Plugins in Settings.** A switch for each plugin page found. On, it's listed in Tweaks Reborn; off, it stays where its plugin put it.
- **taiHEN Plugins.** A Reboot button, then a page for each section of your taiHEN config with a switch for each plugin line. Off puts a `#` in front of the line. The lines for HENkaku and Tweaks Reborn itself are never shown.

Before, those four plugins' pages were spread across three menus: Engram under System, Wi-Fi Turbo under Network, and YAMT ("Storage Devices") and Bluetooth Turbo under Devices.

- **Finds pages by itself.** Each time Settings opens, every Settings page is checked for what plugins have added to it. A newly installed plugin shows up on the first launch, with no setup.
- **Each page in one place.** A page that has moved into Tweaks Reborn is removed from where its plugin put it.
- **Settings keep working.** Plugins still read and save their own values; only where the page is shown changes.
- **Works with plugins that replace a whole page.** YAMT swaps out the whole Devices page; Tweaks Reborn spots that, and can put YAMT's line where the other Devices plugins (Bluetooth Turbo) keep their rows. See [Plugin order](#plugin-order).
- **Its own icons.** Choose the icon of Tweaks Reborn's row, and of every plugin listed in it, from a page that shows each icon: badges for Engram, Wi-Fi Turbo, Storage Turbo, Bluetooth Turbo and YAMT, six of its own, HENkaku's spanner and nine of Sony's.
- **Safe.** A crash guard records how far each launch got, and if checking the other pages ever closes Settings, only that check is switched off. See [Safety](#safety).

Supported and tested on retail firmware **3.60** and **3.65** with HENkaku (Ensō), with YAMT, Storage Turbo, Wi-Fi Turbo, Bluetooth Turbo, Sysident and Engram installed.

## Install

### With the installer

Download `tweaks_installer.vpk` from [Releases](../../releases) and install it with VitaShell. Open **Tweaks Reborn Installer** from the home screen and choose **Install or update**, then restart the Vita.

The installer copies `tweaks.suprx` to `ur0:tai`, puts its line first under `*NPXS10015` in your taiHEN config (keeping a copy of the config first), moves YAMT's line to the bottom of that section if it's higher up (see [Plugin order](#plugin-order)), and takes the line out of anywhere else. It can also check GitHub for a new version and update itself, uninstall the plugin, and show the author's other projects, each with a **View QR** button that opens its page on your phone. Its source is in [installer](installer), and it is the [Engram](https://github.com/chazzarchibald-ops/engram-vita) installer with this plugin in it.

### By hand

1. Download `tweaks.suprx` from [Releases](../../releases) and copy it to `ur0:tai/tweaks.suprx`.
2. Add it to your taiHEN config (`ux0:tai/config.txt` if you have one, otherwise `ur0:tai/config.txt`) **as the first line** under `*NPXS10015`, the Settings app:
   ```text
   *NPXS10015
   ur0:tai/tweaks.suprx
   ur0:tai/henkaku.suprx
   ...your other Settings plugins
   ```
   If you have YAMT, put its line last in the section, as explained in [Plugin order](#plugin-order).
3. Reboot, or use HENkaku Settings → Reload taiHEN config, and open Settings.

List it under `*NPXS10015` only. `*NPXS10016` is the Settings pop-up that other apps open for a single page; Tweaks Reborn does nothing there.

To remove it, delete the line and reboot.

### Icons

Settings draws the icons on its pages from the textures in `vs0:app/NPXS10015/system_settings_plugin.rco`, picked by name. The first time Settings opens, Tweaks Reborn makes a copy of that file in `ur0:data/tweaks/` with its own icons added, and points Settings at the copy. The file on `vs0:` is never changed. The copy is made from your console's own file, so it matches your firmware, and it's made again if that file ever changes (`system_settings_plugin.stamp` records which one it came from). Delete both files to have them made again; if the copy can't be made, the log says why and Tweaks Reborn's own icons show as the spanner. `ownicons=0` in `ur0:data/tweaks/config.txt` turns this off.

If Settings sometimes freezes the whole console when you reopen it soon after closing it, and you use Storage Turbo 0.4.0: its log (`ur0:data/turbostorage/user.log`) showed its Settings module stopping right after it starts in those launches. Tweaks Reborn had finished starting by then.

The icons themselves are drawn by `installer/design/RcoIcon.cs` (`make_rco_icon.ps1`), which also writes `rco_icons.h`.

### Plugin order

With Tweaks Reborn first under `*NPXS10015`, the other plugins there edit Settings' pages in the reverse of their order in the section: the last line goes first. For most plugins the order doesn't matter, as each adds its rows to whatever page it's given. Two need a place:

- **YAMT goes last.** It replaces the whole Devices page with its own copy, so a plugin that adds to Devices before it (Bluetooth Turbo) loses its row. Listed last, YAMT runs first and the others add to its copy. The installer does this for you.
- **Storage Turbo goes below Engram.** It leaves the System page alone once that page is bigger than 16 KB, and Engram makes it bigger, so Storage Turbo has to see the page first.

The log lists the plugins in the order they run (`page XML hooks`), and says when a plugin replaces a whole page and which plugins lose their rows to it. With **Reorder Page Replacers** on, Tweaks Reborn also moves such a plugin's line itself; reboot afterwards.

## In Settings

At the bottom of **Tweaks Reborn**, below your plugins, is **Tweaks Reborn Settings**:

| Row | |
|---|---|
| **Write Log** | Turns `ur0:data/tweaks/log.txt` on or off |
| **Reorder Page Replacers** | On (the default): when a plugin that replaces a whole page, such as YAMT, isn't the first to edit it, its line is moved to the bottom of `*NPXS10015` in your taiHEN config, so it goes first from the next reboot. See [Plugin order](#plugin-order) |
| **Plugins in Settings** | A switch for each plugin page found. On: it's listed in Tweaks Reborn. Off: it stays where its plugin put it. Applies the next time Settings opens |
| **taiHEN Plugins** | A **Reboot** button, then your taiHEN config, one page per section (`*KERNEL`, `*main`, `*NPXS10015`, ...), with a switch for each plugin line. Off puts a `#` straight in front of the line (`#ur0:tai/plugin.suprx`); on takes it away |
| **Icons** | The icon of Tweaks Reborn's row on Settings' first page (Rows unless you change it), and of each plugin listed in Tweaks Reborn (its own unless you change it). Each opens a page with every icon shown: HENkaku's spanner, Tweaks Reborn's own (Rows, Gather, Sliders, Plug, Switch, Tiles, and one each for Engram, Wi-Fi Turbo, Storage Turbo, Bluetooth Turbo and YAMT) and nine of Sony's. Tick the one you want; it applies the next time Settings opens. See [Icons](#icons) |

About the taiHEN switches:

- They edit the config taiHEN is using: `ux0:tai/config.txt` if it exists, otherwise `ur0:tai/config.txt`. The page shows which.
- Only the `#` changes. Nothing else in the file is touched, and lines that are already commented out are listed as off.
- The lines for `henkaku.suprx` and `tweaks.suprx` are never shown or changed.
- Kernel plugins change after a restart; other plugins when their app next starts.
- The file as it was before the first change of each Settings launch is saved as `ur0:data/tweaks/tai_config_backup.txt`.
- **Be careful with storage plugins.** Turning off YAMT or another plugin your memory card depends on can leave `ux0:` unavailable after a restart.

## Config

`ur0:data/tweaks/config.txt` is written with defaults the first time Settings opens. The switches above write to it; it can also be edited by hand:

| Line | |
|---|---|
| `enabled=0` | Turns Tweaks Reborn off. Settings is back to normal the next time it opens |
| `log=0` | Stops `log.txt` being written |
| `probe=0` | Don't check the other Settings pages up front. Plugin pages are then listed from the launch after you first open the page they're on |
| `move=<id>` | Always put this entry in Tweaks Reborn, even if it has a custom widget |
| `keep=<id>` | Leave this entry where its plugin put it |
| `name=<id>:<title>` | Show this entry under another name. Built in: `name=id_yamt:YAMT`, since YAMT calls its page "Storage Devices" |

`<id>` is the id from the log, or simply the name you see. Case and punctuation don't matter, and `id_` in front or `_settings` behind can be left off: `keep=yamt`, `move=Wi-Fi Turbo`.

`ur0:data/tweaks/log.txt` carries on from one launch to the next, reboots included, with a dated line at the start of each. Past 64 KB it becomes `log_old.txt` and a new one starts. It lists every plugin page found, with the id to use in `move=`, `keep=` and `name=`.

## What gets moved

A plugin's page is moved when it's a `<setting_list>` or `<link>` that a plugin added:

- **Top menu:** any row that isn't one of Sony's.
- **Other pages:** any entry whose id isn't in Sony's original copy of that page. That includes plugins that replace a whole page with their own copy, as YAMT does with Devices.

These stay where they are:

- HENkaku Settings, and anything with `henkaku` in its id.
- Entries with a `<user_custom>`, a widget drawn by the page the plugin put it on. The log notes these. `move=<id>` moves one anyway.
- Single rows a plugin adds to one of Sony's pages, without a page of its own.

Pages with buttons are moved too. Wi-Fi Turbo's buttons work from Tweaks Reborn; if another plugin's stop working there, `keep=<id>` puts its page back and the log marks which pages have buttons.

## Safety

- **Crash guard:** `ur0:data/tweaks/building` exists from the moment the plugin starts until the top menu has been on screen for 5 seconds, and records the step it has reached, written straight to the card so it survives a forced power-off. Tweaks Reborn doesn't turn itself off after bad launches; to turn it off yourself, set `enabled=0` in `ur0:data/tweaks/config.txt`. (Older versions turned themselves off after two in a row, with `ur0:data/tweaks/disabled`; that file is now removed when found.)
- **It gives up as little as it can.** If Settings closed while the other pages were being checked up front, only that check is switched off (`ur0:data/tweaks/noprobe`), and plugin pages are listed after you open them once.
- **Updating gives it a fresh try.** `noprobe` is cleared when another version of the plugin is installed, or when you delete it.
- **The log says where it stopped.** After a launch that ended badly, the next one records which step it had reached, right under that launch in `log.txt`.
- Only the Settings app is affected. A user plugin can't take down anything else.

## Reporting a problem

Please attach these to your [issue](../../issues):

- `ur0:data/tweaks/log.txt`. Each launch starts with a dated `== Tweaks Reborn` line, and the two lines after it have your real firmware version (even when HENkaku spoofs it) and language.
- Your taiHEN `config.txt`.

## How it works

Settings builds each page from an XML layout, and plugins add their pages by hooking SceSettings' import of `scePafMiscLoadXmlLayout` (`0x3D643CE8` / `0x19FE55A8`) and editing that XML. HENkaku does this, and so do most plugins with a settings page. Tweaks Reborn hooks the same function.

- **Last in line.** It has to see each page after every other plugin has edited it. taiHEN puts each new hook straight after the first hook in a chain, so Tweaks Reborn adds two hooks back to back. Every hook added later lands between them, so its second hook stays last, and only that one edits anything. This is why it goes first in the config.
- **Probing.** The top menu loads before any other page, so plugins' pages elsewhere can't be seen directly. While the top menu loads, Tweaks Reborn finds each page's original XML in the Settings app's memory and sends it through SceSettings' own import stub. Every plugin's hook edits it exactly as when that page opens. Tweaks Reborn's last hook sees the finished page and notes the entries whose ids aren't in Sony's original. It then returns without letting Settings load it.
- **The top menu** gets a new `<setting_list id="tweaks_plugins">` after HENkaku's row, holding every plugin page found. With no HENkaku row, it goes after Flight Mode.
- **Other pages** lose the entries Tweaks Reborn now shows.
- **Fallback.** If probing isn't possible (Sony's pages weren't found, another plugin's hook runs after ours, or it's switched off), Tweaks Reborn remembers plugin pages in `ur0:data/tweaks/cache/` as you open them, and they join the list the next time Settings opens. Without Sony's originals to compare with, a page counts as a plugin's when its title isn't one of Sony's `msg_` text ids.

## Build

You need [VitaSDK](https://vitasdk.org) with the taiHEN stubs (`vdpm taihen`).

```sh
cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build
```

The plugin is `build/tweaks.suprx`.

The installer builds the same way, after the plugin, which it carries:

```sh
cmake -S installer -B installer/build -DCMAKE_BUILD_TYPE=Release
cmake --build installer/build
```

That makes `installer/build/tweaks_installer.vpk`. Its bubble and LiveArea images are drawn by `installer/design/make_art.ps1` (Windows PowerShell, nothing to install) and are already in `installer/sce_sys`.

A release that the installer can update itself from needs two files: `tweaks.suprx` and `tweaks_installer.vpk`, under a tag that is the version number (`v1.5`). Keep both file names: the installer looks for them, and finds the app to update by its title ID (`TWKS00001`), not its name. It takes a download only from this repository's own releases, under its name now (`vita-tweaks-reborn`) or before (`vita-tweaks-plugins`); installers older than 1.5 know only the old name, which is why they can't update themselves since the rename.

| File | |
|---|---|
| `main.c` | Hooks, probing, and which page gets which edit |
| `regroup.c` | The XML edits, with no hooks or file access |
| `store.c` | Config, log and page cache |

## Credits

- The way plugins add Settings pages comes from [HENkaku](https://github.com/henkaku/henkaku)'s settings page.
- [taiHEN](https://github.com/yifanlu/taiHEN) by Yifan Lu, whose hook chaining makes the load order trick possible.
- PS Vita plugin by badmanwazzy37.

## License

[MIT](LICENSE)
