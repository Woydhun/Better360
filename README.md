<div align="center">
  <img src="assets/banner.png" alt="Better360: everything for your Xbox 360 in one easy app">

  <h1>Better360</h1>

  <p><b>One Windows app for all your Xbox 360 files.</b><br>
  Made for people, not for technicians: every page works in numbered steps, and an Info button explains every button.</p>

  <p>
    <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-2A2F38?style=for-the-badge&labelColor=171A1F" alt="Windows 10 and 11">
    <img src="https://img.shields.io/badge/Install-not%20needed-9FD12F?style=for-the-badge&labelColor=171A1F" alt="No installation needed">
    <a href="LICENSE"><img src="https://img.shields.io/badge/License-GPL%203-2A2F38?style=for-the-badge&labelColor=171A1F" alt="License: GPL 3"></a>
  </p>

  <h3><a href="../../releases/latest">⬇ Download</a> &nbsp;·&nbsp; <a href="#quick-start">Quick start</a> &nbsp;·&nbsp; <a href="#which-page-do-i-need">Which page do I need?</a> &nbsp;·&nbsp; <a href="#questions">Questions</a></h3>
</div>

---

## What is Better360?

Working with Xbox 360 files used to mean many small programs, each with its own strange words. Better360 puts those jobs into **one app with one look**. Drop a file on the window and it opens in the right tool.

<div align="center">
  <img src="assets/home.png" alt="The Home page with a search box and all tools" width="860">
</div>

## Why Better360?

| | |
| --- | --- |
| **Step by step** | Each page has numbered steps: choose, change, press the button. Steps you can skip say so. |
| **Info on every page** | The Info button (or F1) explains what the page does, what each button is for and when to use it. |
| **Just type what you want** | Search for "play iso", "unlock", "cover" or "gamertag" on the Home page. |
| **Back always works** | The Back button and the side buttons of your mouse bring you to where you were. |
| **Careful with your files** | The save and profile editors keep a copy of the old file. Your ISO files are never changed when you make GOD games. |
| **Nothing to install** | Unpack it and start it. |

## Play your games without the disc

**Make GOD games** turns ISO files into games that start from the hard drive or a USB stick.

<table>
  <tr>
    <td width="50%"><img src="assets/make-god-games.png" alt="Step 1: games are added to the list"></td>
    <td width="50%"><img src="assets/finished.png" alt="The games are ready to send to the Xbox"></td>
  </tr>
  <tr>
    <td align="center"><b>1.</b> Add your games and press the button</td>
    <td align="center"><b>2.</b> Send them to your Xbox</td>
  </tr>
</table>

## How it works

```mermaid
flowchart LR
    A["Your files<br/>ISO, saves, DLC, profiles"] -->|drag and drop| B["Better360<br/>opens the right page"]
    B --> C["Change, repair<br/>or convert"]
    C -->|home network| D["Your Xbox 360"]
    C -->|USB stick or hard drive| D
```

## Which page do I need?

| I want to… | Page |
| --- | --- |
| play an ISO from the hard drive or a USB stick | **Make GOD games** |
| look into a game disc, unpack it, make an ISO, or burn it | **Game discs (ISO)** |
| get the update that fits my disc | **Game updates** |
| see my saves, DLC and games with real names and send them to my Xbox | **My Xbox files** |
| dress my avatar | **Avatar Gallery** |
| change what is inside a save or DLC file | **Save and DLC editor** |
| change a gamertag, pass code or achievements | **Gamer profiles** |
| have nice covers in the Aurora menu | **Game covers (Aurora)** |
| make your own Aurora theme | **Make a theme** |
| open or change a menu skin | **Skins (XZP)** |
| copy something to or from my Xbox | **Files on my Xbox** |
| open an Xbox hard drive or USB stick on my PC | **Xbox drive on this PC** |

## Make your own Aurora theme

**Make a theme** lets anyone restyle the Aurora menu: pick your colours, a background and your own sounds. It reads a skin you already have, so nothing important can be missing, and it needs no other program. You can see every screen of your theme before you send it.

<div align="center">
  <img src="assets/make-a-theme.png" alt="The Make a theme page, with colours, a live preview and sounds" width="860">
</div>

> [!NOTE]
> The menu sounds, and how a theme looks once it is on the console, have **not been tested on a real Xbox 360 yet**. Keep your current skin as a backup, and tell me how it goes.

## A closer look

<table>
  <tr>
    <td width="50%"><img src="assets/my-xbox-files.png" alt="My Xbox files"><br><b>My Xbox files</b><br>Real names instead of long numbers. Unlock, repair, sort and send many files at once.</td>
    <td width="50%"><img src="assets/game-discs.png" alt="Game discs"><br><b>Game discs (ISO)</b><br>See what is on a disc or in a GOD game, and take out what you need.</td>
  </tr>
  <tr>
    <td><img src="assets/save-editor.png" alt="Save and DLC editor"><br><b>Save and DLC editor</b><br>Change files, names, pictures and IDs. Better360 signs the file when you save.</td>
    <td><img src="assets/settings.png" alt="Settings"><br><b>Settings</b><br>Usually you only enter the IP address of your Xbox, once.</td>
  </tr>
</table>

<div align="center">
  <img src="assets/info.png" alt="The Info window of the page Make GOD games" width="430"><br>
  <b>The Info window</b>: plain words, on every page
</div>

## Quick start

1. **Download** `Better360.zip` from [Releases](../../releases/latest) and unpack it into its own folder.
2. **Start** `Better360.exe`. Windows may show a blue warning, because the app is new and not signed: click *More info*, then *Run anyway*.
3. **Open Settings** and enter the IP address that Aurora or FreeStyle Dash shows on your Xbox. Click *Save and test*.
4. **Drop a file** on the window and follow the steps.

> [!NOTE]
> You need a modified Xbox 360 (RGH or JTAG) to use most of the results on the console.

## What you add yourself

Some things belong to other people or to your console, so they are **not included**. The app tells you when it needs one. Everything else works without them.

| What | What it is for | Where to add it |
| --- | --- | --- |
| Avatar items | Avatar Gallery | Choose the folder with the items you have |
| Your Console ID (12 digits) | Written into changed saves and profiles | Settings, step 3 |

> [!WARNING]
> Better360 signs changed saves and profiles with a key that it makes on your PC. It belongs to no console, so only a modified Xbox can accept it, and this has not been tested on a real console yet. If your Xbox refuses a file, choose the `KV.bin` of your own Xbox in Settings. Never share your `KV.bin`: it belongs to your console alone.

## Programs from other people

Three programs in the folder `tools` are **not part of Better360**. They were made by other people and are included unchanged, only to make things easier for you. You can delete them: everything else keeps working.

| Program | Made by | What Better360 uses it for |
| --- | --- | --- |
| `abgx360.exe` | Seacrest | Checking ISO files |
| `ImgBurn.exe` 2.5.8.0 | LIGHTNING UK! | Burning discs |
| `xextool.exe` | xorloser | Real names and pictures of games |

> [!CAUTION]
> **You use these programs at your own risk. I take no responsibility for them**: not for what they do, not for damage or lost data, and not for problems with your PC, your discs or your Xbox. I did not make them, I cannot check or fix them, and I give no guarantee of any kind.
>
> They are not digitally signed. Windows Defender found no threats on 27 December 2026, but please scan them yourself.
>
> **Do not download abgx360 from abgx360.net.** That address is shown inside the program, but it now belongs to somebody else and is full of casino advertising.

All rights to these programs stay with their authors. The license of Better360 does not cover them. If you are the author and do not want your program here, [open an issue](../../issues) and it will be removed.

<details>
<summary><b>Checksums (SHA-256)</b></summary>

```text
9c4e43769267eef915a642b0012ff45bb8a9a352bb8a315828bf0c9ec129347d  abgx360.exe
c496403d68704f5fce2e2e30033025b3e3c01357452f52e7074ddb2ed94a2496  ImgBurn.exe
10ba0228e3fa46ebbeff9dbb836387b245d7f6c29bf270a318764cd31da337e5  xextool.exe
```

</details>

## Questions

<details>
<summary><b>What is an ISO, and what is a GOD game?</b></summary>
<br>
An ISO is a copy of a whole game disc in one big file. GOD means "Games on Demand": the same game in the form that starts from the hard drive or a USB stick, without a disc.
</details>

<details>
<summary><b>My Xbox does not answer</b></summary>
<br>
Turn it on and start Aurora, FreeStyle Dash or XeXMenu. Your PC and your Xbox must be in the same home network. Check the IP address in Settings and click <i>Save and test</i>.
</details>

<details>
<summary><b>Can I go online with a changed profile?</b></summary>
<br>
No, do not do that. Microsoft can reset the gamerscore or ban the console.
</details>

<details>
<summary><b>Does the app send anything to the internet?</b></summary>
<br>
Only when you search for updates or covers: then the name or ID of the game goes to xboxunity.net or the Xbox servers. Avatar Gallery loads missing pictures from the Xbox picture server. There is no account, no tracking and no advertising.
</details>

<details>
<summary><b>Has everything been tested on a real console?</b></summary>
<br>
Avatar items are confirmed on a real Xbox 360. The other features have been tested on the PC, with automatic tests and by comparing the results with established tools. Keep a backup of profiles, saves and drives, and please report what does not work.
</details>

## Build it yourself

You need nothing except Windows, because it already contains the compiler.

```bat
cd Better360
build.cmd
```

`build.cmd test` makes `Test.exe`. Run it with one of these groups: `Own`, `Live`, `Pirs`, `Discs`, `Other`, `Net`, `Profile`, `Drive`, `Online`. The group `Con` needs your own `KV.bin`, chosen in Settings.

| Folder | What is in it |
| --- | --- |
| `Better360/ui` | The window, its pages and the Info texts |
| `Better360/core` | File formats, network and web services |
| `Better360/engine` | The X360 library |
| `AvatarGallery` | The Avatar Gallery, which also works as its own app |

## Help and ideas

Found a mistake, or is something hard to understand? [Open an issue](../../issues) and write which page you were on and what the line at the bottom said. If there is a file called `error.log` next to the app, look through it and add it.

## Please note

Use Better360 only with games and content that you own. It is a hobby project without any guarantee, and it is not connected to Microsoft. Xbox and Xbox 360 are trademarks of Microsoft.

## License

[GNU General Public License, version 3](LICENSE), except for the programs in the folder `tools`. Better360 uses a changed copy of the X360 library by DJ Shepherd, see its [notice](Better360/engine/X360/NOTICE.txt).
