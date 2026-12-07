# Notes for whoever works on this installer next

This installer is the [Engram Installer](https://github.com/chazzarchibald-ops/engram-vita/tree/main/installer)
with another plugin in it, and the two are worked on from different computers.
These notes say what was changed here from the Engram side, and why, so the
next session on either side starts informed.

## 19 November 2026: the copy that could fail quietly (commit `f9f39fd`)

### What went wrong

On a retail 3.65 Vita, Engram Installer's **Install or update Engram** left
the old plugin where it was. `ur0:tai/engram.suprx` kept its old contents and
its old date, and Settings went on showing the old version after a restart.

The copy step was the one this installer had too:

1. write the new plugin beside the old one, as `<file>.installer-new`, and read
   it back;
2. `sceIoRename` it over the old file;
3. if that is refused, `sceIoRemove` the old file and rename again.

For the old file to survive untouched, the system must have refused both the
rename and the removal. The screen then said only "Couldn't copy ...", with
nothing to say why.

**The cause was not found.** The same step had worked on that Vita two days
before. Engram is loaded by the home screen (`*main`) while the installer
runs, so its file may have been held. That is a guess. `tweaks.suprx` is only loaded by Settings, so
this installer may be less exposed, but the code was the same.

### What was changed

In `main.c`, `files.c` and `files.h`, the same change as in Engram Installer
(engram-vita commit `17a4e68`):

- `replace_file()` now takes the new contents as well. If the rename and the
  remove-then-rename are both refused, it writes the new contents over the file
  where it is (`file_write_checked`, so it is read back and compared). Writing
  in place is how the file has always been replaced over FTP on that Vita,
  with the plugin loaded. If that fails too, the old contents are written back
  as before.
- `put_file()` is the plugin's copy in one place: beside the file, into place
  with `replace_file()`, read back from there. If it can't even be written
  beside the file, it is written where it goes.
- taiHEN's `config.txt` goes through the same `replace_file()`, so it has the
  same fallback.
- `file_write_error()` (files.c) keeps the system's answer when a write fails,
  and `put_error` (main.c) the answer to the step that failed last. The two
  messages show it: "Couldn't copy tweaks.suprx to ur0:tai/tweaks.suprx
  (0x........)" and "Couldn't write the config (0x........)". If someone
  reports one of these, the code is the thing to ask for.

Renaming is still tried first: it can't leave half a file if the power goes.

### How far it was tested

- **Engram Installer:** confirmed on the console. After the change, Install
  put the new plugin in and Settings showed the new version.
- **This installer:** it builds with no new warnings. It had not been run on a
  console when this note was written.

### What was published, and what to do about it

- `main` moved from `cb2dc61` (Tweaks/Plugins 1.1) to `f9f39fd`. **Pull before
  working**, or the next push is rejected.
- The `v1.1` tag was moved from `cb2dc61` to `f9f39fd` with a forced push, so
  the tag matches the source of the VPK on the release. A plain fetch keeps
  the old tag: use `git fetch --tags --force`.
- `tweaks_installer.vpk` on the v1.1 pre-release was replaced with a build of
  `f9f39fd` (443,647 bytes; the one before was 447,113). `tweaks.suprx` on the
  release, the notes and the pre-release flag were left as they were, and the
  new VPK carries that same `tweaks.suprx`, byte for byte.
- That VPK was built on a different computer with a different VitaSDK from the
  one 1.1 was first built with. Besides `eboot.bin`, its two `param.sfo` files
  differ: this SDK's `vita-mksfoex` leaves `CONTENT_ID` empty and `ATTRIBUTE2`
  0, and writes `BOOT_FILE`, `EBOOT_*`, `LAREA_TYPE` and
  `NP_COMMUNICATION_ID` where the other wrote `GC_*`, `REGION_DENY` and
  `SAVEDATA_MAX_SIZE`. Engram Installer is built with the same SDK and
  installs, runs and updates itself on the console. The text files in it have
  Windows line ends. If the release is rebuilt on the first computer, build
  from `f9f39fd` or later.

## 19 November 2026, later: the old plugin put back (commit `24ae654`)

### What was missing

The fix above writes the plugin over the file where it is when the system
refuses both the rename and the removal. Writing a file where it is empties it
first. If that write then failed partway, `ur0:tai/tweaks.suprx` was left
empty or cut short, and nothing put it right: `replace_file()` writes the old
contents back when it is given them, the config gave them, and `put_file()`
gave it none for the plugin. Before `f9f39fd` the old plugin survived that
case, because nothing wrote over it.

It would not have been silent: the screen says "Couldn't copy tweaks.suprx"
with the code. But the plugin in `ur0:tai` stayed broken until Install was run
again.

### What was changed

`put_file()` in `main.c` only:

- it reads the plugin that is there before it starts;
- if the new one doesn't go in (or doesn't read back the same), the old one is
  written back, unless the file still holds it;
- where there was no plugin before, what is left of the new one is removed.

The same change is in Engram Installer (engram-vita commit `d793292`), where
`put_file()` was the same function.

### How far it was tested

It builds with no new warnings, here and (its `main.c`) on the Engram side.
**It has not been run on a console in either installer**, and the case it
covers has never been seen happen: it was found by reading the code.

### What was published

- Source on both sides: `main` here and `main` in engram-vita.
- `tweaks_installer.vpk` on the v1.1 pre-release was replaced with a build of
  `e951f3d` (447,535 bytes; sha256 `27726040...aabde3`), made on the first
  computer, the one 1.1 was first built on, with its VitaSDK. It carries the
  same `tweaks.suprx` as the release, byte for byte. `tweaks.suprx` on the
  release, the notes and the pre-release flag were left as they were.
- **The `v1.1` tag was not moved.** It still points at `f9f39fd`, so the
  release page shows that commit while its VPK is built from `e951f3d`, three
  commits later (this change and two commits of notes). Moving it takes a
  forced push of the tag, which was not done in that session.
- **Engram's 1.6 release was not touched.** Its VPK was built before
  `d793292`; one with this change has to be built from `d793292` or later.

## 19 November 2026, later still: the credit line (commit `9745a75`)

The main page says "Tweaks/Plugins by badmanwazzy37" under the version text,
right-aligned, in the same size and colour (`render_ui()` in `main.c`, and the
preview page). The My other projects window shows the version alone. This is
this installer's own wording: nothing to carry over to the Engram side unless
its author asks for the same there.

`tweaks_installer.vpk` on the v1.1 pre-release was replaced again, with a
build of `9745a75` (447,728 bytes; sha256 `6fd4c7de...d1ba534`), made on the
first computer. It has both copy fixes above and the credit line, and carries
the same `tweaks.suprx` as the release. The `v1.1` tag is still on `f9f39fd`.
The credit line has not been seen on a console, only in the preview page.

## What the Engram side took from here

Engram Installer's **My other projects** now works as this one's does:

- it installs a project's own installer, not its plugin. For Tweaks/Plugins it
  looks, on the release chosen, for a file named exactly
  `tweaks_installer.vpk`: **keep that name on releases**;
- only a project's newest release has an Install button, and pre-releases
  count as releases. Older ones can be read about and opened on GitHub.

## Keeping the two in step

Apart from names, title IDs and folders, these files were the same in both
installers on 19 November 2026: `gfx`, `liquid`, `lookup`, `package`,
`projects`, `live`, `net`, `files`, `update`, `unzip`, `json`, `png`, `sha1`,
`sha256`, `headbin`. A fix to one of them on either side most likely belongs
on the other too. `main.c` is where they differ: the plugin, its config lines
and the menu.

## 23 November 2026: plugin order, from issue #5 (Bluetooth Turbo)

Bluetooth Turbo's page went missing whenever YAMT was installed. The cause is
order, not a limit: YAMT's page hook swaps the whole Devices page for its own
copy (`plugin/user*/user.c` in yamt-vita, it checks `xml_buf+85`), so any
plugin that edits Devices before YAMT runs loses its row. With `tweaks.suprx`
first under `*NPXS10015`, our two load hooks make the other plugins' page
hooks run in the reverse of their order in the section, so a YAMT line high
up runs last. Listed last, YAMT runs first. Storage Turbo has the opposite
need: it skips a System page over 16 KB, so it must be below Engram.

- `4598591` (plugin): before probing, the log lists the load and page XML
  hook chains in the order they run, by module name. Seen on a retail 3.65
  console: it showed exactly the order worked out above.
- Plugin, next commit: each probed page goes out as a copy with
  `<!-- tweaks probe -->` after its last line. A page that comes back without
  it was swapped whole; the plugin that carries a copy of that page in its
  memory is named, and if it doesn't run first the log says which plugins lose
  their rows and to move its line to the bottom. Built, not yet run on a
  console.
- Installer, same commit: after putting our line first, it moves an active
  `yamt.suprx` line to the end of `*NPXS10015` (only there: without us in a
  section the natural order already suits YAMT). Checked against a real
  config with a C# copy of the logic; the VPK is built, not yet run on a
  console. The Engram installer doesn't need this: Engram isn't first in the
  section.
- Plugin, the commit after: Tweaks/Plugins Settings moved below the plugin
  list (`tw_build_root` now writes `extra` before `head`), and Write Log moved
  into it. New switch there, **Reorder Page Replacers** (`reorder=` in
  `ur0:data/tweaks/config.txt`, on by default): when the probe finds a page
  replacer that doesn't run first, `tai_move_last` in `store.c` moves its line
  (the module's own path, so `ux0:` lines work too) to after the last plugin
  line of `*NPXS10015`, keeping the line endings, backing up the config as
  `tai_set` does, and fixing the line numbers the taiHEN switches use. Turned
  on mid-launch, it moves what that launch's probe found. A reboot applies it.
  The splice was checked with a C# copy on a real config (CRLF and LF, a file
  without a final newline); not yet run on a console. The README screenshots
  show the old layout.

## 23 November 2026: our own icons in Settings

Settings' row icons are textures in `vs0:app/NPXS10015/system_settings_plugin.rco`,
named by the first 4 bytes of SHA-1 of the name (big-endian); each is an 80 x 80
INDEX8 GIM, zlib-compressed. `rco.c` makes `ur0:data/tweaks/system_settings_plugin.rco`
from the console's own file with six more (`rco_icons.h`, made by
`installer/design/make_rco_icon.ps1` from `RcoIcon.cs`), remade when the stamp
(size, FNV-1a sum, `RCO_ICONS_VERSION`) no longer matches. Settings loads the RCO
by passing Paf's plugin loader (ScePafToplevel 0x4D9A9DD0, NID 0xF702E40A, a
SceSettings import) init parameters with the path as a string object at +0x2C;
our hook on that import, installed when the settings core loads (0x9001000A
before then), writes the copy's path into the same buffer.

Learned the hard way, on a retail 3.65 console:
- An `icon=` that isn't a texture name (file paths in any form) gives a blank
  plane; Paf never opens the file.
- Hooking `sceIoOpen` in ScePaf to swap the file worked, but ScePaf is shared
  with the home screen: the console crashed on the next screenshot or PS-button
  press. Never hook ScePaf.
- Icons page: a `<list>` per row, values are numbers, so `setting_set` handles
  `ic_` keys before turning values into on/off.
- `taiInjectData` on the path string in SceSettings worked, but now and then
  the whole console froze on reopening Settings, before it loaded any module
  (three times). With it off (`ownicons=0`) it never froze; it was replaced by
  the loader hook. Guard steps are synced to the card and record every module
  load, so a freeze says where.
- The loader call was found from a dump of SceSettings' segment 0 (MOVW/MOVT
  of the path's address at +0x844, the call at +0x152C on 3.65), disassembled
  with `arm-vita-eabi-objdump -b binary -Mforce-thumb`.
- The freezes on reopening Settings (whole console, forced power-off) turned
  out not to be ours: Storage Turbo 0.4.0's own `ur0:data/turbostorage/user.log`
  shows its Settings module (`storageturbo_settings.suprx`) logging its first
  line and never installing its hooks in 6 of 52 launches, each followed by a
  boot. Right after that line it registers the Settings process with its kernel
  HUD (`tsHudRegisterProc`). Our own log, flushed line by line, and a heartbeat
  file had stopped within a second of our module_start finishing. It came after
  quick close-and-reopen cycles. Not yet confirmed by turning its line off; if
  it's reported, that's the evidence to send its author.

## 30 November 2026: "Couldn't check that github.com is who it says" on some Vitas

github.com and api.github.com now hold two certificates and pick by what the
client offers: RSA (Sectigo DV R36 -> Root R46 -> USERTrust RSA) to a client
that offers only RSA, and ECDSA (Sectigo DV E36 -> Root E46 -> USERTrust ECC)
to one that offers ECDSA. `ca_certs.h` had only the RSA family, so a Vita whose
SSL library offers ECDSA got a chain it couldn't check. It now also has USERTrust
ECC and, trusted directly, DV E36 (as with R36, so no SHA-384 signature has to be
checked on the Vita). The release-file hosts now send Let's Encrypt YR1 -> Root
YR -> ISRG Root X1, still ending at the X1 we have.

`make_ca_certs.py` is replaced by `make_ca_certs.ps1` (PowerShell; Windows
roots, plus the current ca_certs.h, by SHA-256 fingerprint; the intermediates
from api.github.com, verified against the roots). The four certificates that
were there are byte for byte the same. **The Engram installer's ca_certs.h needs
the same two additions** (its net.c is the same).

## 7 December 2026: the installer talks to GitHub through libcurl and OpenSSL

The certificate change above wasn't the problem: the check failed with
`0x80431075, 0x80435061 (SCE_HTTPS_ERROR_HANDSHAKE), 0x0`, a handshake failure
before any certificate is looked at. github.com and api.github.com no longer
accept any SHA-1 cipher (AES128-SHA, ECDHE-RSA-AES128-SHA, DHE-RSA-AES128-SHA,
...) nor TLS 1.0/1.1; only TLS 1.2 with SHA-256 or AES-GCM ciphers. The Vita's
SceHttp/SceSsl (2017) offers none of those, so it fails on every Vita now.

`net.c` is rewritten on libcurl 8.17 with OpenSSL 1.1.1 (VitaSDK packages
`curl`, `openssl-1.1.1`, `zlib`, `zstd`, installed with `vdpm` on the 2026.08
channel), over the Vita's own sockets (SceNet). The interface in `net.h` is
unchanged. OpenSSL trusts only the six certificates of `ca_certs.h` (given as a
PEM blob), checks the full chain itself, follows redirects (https only), keeps
the 20 s timeouts, the max size, the length check, progress and Stop, and the
SHA-256 as the file arrives. Links: `curl ssl crypto zstd z pthread`, in place
of `SceHttp_stub SceSsl_stub`. The VPK grows from 474 KB to 2.2 MB.
**The Engram installer needs the same `net.c`** (and the same libraries).

Tested on a retail 3.65 console: Check for updates and My other projects reach GitHub again.

Later the same day: `ca_certs.h` also holds **Sectigo Public Server Authentication
Root E46** (self-signed, SHA-256 `c90f26f0...0c5383`), as the Engram installer
does. Without it the ECDSA chain checked only because curl turns on OpenSSL's
partial-chain mode (DV E36 trusted directly); `openssl s_client -CAfile` without
that flag answered "unable to get issuer certificate" for github.com and
api.github.com. Windows has no copy, so it came from the address in DV E36's own
AIA (`http://crt.sectigo.com/SectigoPublicServerAuthenticationRootE46.p7c`) and
was checked: self-signed, its signature good, its key the same as the E46 GitHub
sends, and DV E36 verifies with it alone. `make_ca_certs.ps1 -Extra <pem>` takes
roots from a file (still only by fingerprint); after that it reads them back
from ca_certs.h. With the 7, every GitHub host verifies on both chains without
partial chain.

## 1.5: Tweaks Reborn, and View QR

- **Renamed to Tweaks Reborn** (formerly Tweaks/Plugins) everywhere it is shown: Settings, the installer, its app names, the art. What isn't shown stays, so 1.1 installs carry on: `tweaks.suprx`, `ur0:data/tweaks`, the config and registry keys, the title IDs TWKS00001/TWKS00002, the repo address and the release file names. A 1.1 installer updates to 1.5 because it checks the new VPK by title ID, not by name. The notes above keep the old name.
- **Art:** `design/TwArt.cs` adds the Reborn ring (amber into magenta, an arrow pointing on round into its gap) around the bubble's rows, the LiveArea's hub and the gate's ball, and writes "Reborn" in the same colours.
- **View QR** in My other projects, beside Open its page and each Open release page: the same address as a QR code over the right side. Encoded by Nayuki's qrcodegen 1.8.0 (`qrcodegen.c`/`.h`, MIT, unchanged), drawn with `gfx_rect` (gfx_panel adds a light edge that would spoil the modules). Four buttons at a release don't fit at the usual padding, so the padding shrinks to fit.
- **Engram's bubble from its release.** My other projects shows Engram with the bubble of the `engram_installer.vpk` in its newest release (a pre-release counts, so a new icon can be seen before it goes out), not only the copy built in (`icons/engram_*.rgb`, still the fallback). Engram's repository holds no icon of its own; the VPK's `sce_sys/icon0.png` is the one. live.c downloads the VPK (452 KB) when its SHA-256 isn't the one the kept bubble came from, checks it against GitHub's digest, takes the PNG out with unzip.c and keeps it at 48 and 34 px in `ux0:data/tweaks_installer/bubbles`. VPKs over 4 MB are skipped: CyberFlow's is 15 MB, so it keeps its built-in bubble.
- **live.c is built at -O2.** With it at -O3, vita-elf-create (this VitaSDK) crashes with a heap corruption (0xC0000374) on the ELF, every time; the tree before this change converts at -O3, and so does this one with only live.c at -O2. Nothing in live.c needs the speed.
- **Repository renamed to vita-tweaks-reborn** (7 Dec 2026). GitHub sends the old address on, but its answers give the new name in every `browser_download_url`, and installers before this one only took a download from `.../vita-tweaks-plugins/releases/download/`: the 1.1 installer (and the first 1.5 pre-release VPK) can find the update but refuse it ("GitHub's details ... aren't as expected"). They have to install 1.5 by hand once. update.c now asks the new address and takes either name (`from_this_repo`), so another rename can't do this again as long as the old name is added to its list.
