# Mirrorsea Studio

A 3D photo studio, character creator and Aniilog for **Aniimo**, made by Abzu. It opens from inside [aLogs](https://github.com/AniiLogs/aLogs), or on its own.

### [Download the installer](https://github.com/FishboyAbzu/mirrorsea-studio/releases/latest/download/mirrorsea-studio-setup.exe)

For Windows 10 and 11. Aniimo has to be installed on the same PC, from Steam or with the publisher's launcher. [Other ways to get it](#get-it)

> Unofficial fan tool, not affiliated with or endorsed by Pawprint Studio. Models, art, music, icons and game terms come from the game's own files and belong to their owners.

![Two characters and an Aniimo in the Photo Studio](page/img/photo5.jpg)

- **Open world**: Breezy Plains and Whisperwake Isles as backdrops, with 22 areas and 13 cave levels, at any time of the day, in sun, rain, snow or thunder. Press Play and explore them as your character or an Aniimo: run, climb, swim and fly.
- **Homeland**: build your own backdrop with the game's building mode, change the weather and the time of day, then press Play and walk through it as your character or an Aniimo.
- **Pose Mode** (only here): bend any joint of a character or an Aniimo, down to the fingers. Save your own poses.
- **Photo Studio**: your characters and Aniimo together, on nine of the game's backdrops, in the Homeland or in the open world.
- **Moves and ultimates**: with the game's own camera. Pause at the best moment.
- **Your character**: copy your look from the game, then try on outfits, accessories and dyes.
- **Aniilog in 3D**: skills, forms and Transmog Sets, live on the model.
- **3D Viewer**: Aniimo, people, monsters and crystals from every side.

| | |
| --- | --- |
| ![A photo in the Homeland](page/img/home.jpg) | ![The building mode](page/img/build.jpg) |
| ![Play: walking through the Homeland](page/img/play.jpg) | ![Pose Mode](page/img/pose.jpg) |
| ![A moment of an ultimate](page/img/ultimate.jpg) | ![The Character Creator](page/img/creator.jpg) |

13 languages.

## Get it

- **The installer** (the easy way): open [`mirrorsea-studio-setup.exe`](https://github.com/FishboyAbzu/mirrorsea-studio/releases/latest/download/mirrorsea-studio-setup.exe). It asks for a folder and makes the shortcuts. For an update open the new one: your characters, poses, designs and photos stay. If you used the zip until now, choose its folder: what you made is in there. To remove it: Windows' Settings, Apps, Mirrorsea Studio.
- **In aLogs** (0.1.40 or newer): open the page "Mirrorsea Studio" and press its button. It finds the installed app by itself.
- **Without the installer**: unpack `mirrorsea-studio-<version>-win64.zip` from the [newest release](https://github.com/FishboyAbzu/mirrorsea-studio/releases/latest) anywhere you like and start `MirrorseaStudio.exe`.

You need Windows 10 or 11 (64 bit), Aniimo installed on the same PC, a graphics card with DirectX 11 and 4 GB of memory (8 GB for 4K), and about 500 MB of free space.

The installer and the app are not signed. If Windows says "Windows protected your PC", click "More info", then "Run anyway". Windows 11 with Smart App Control switched on does not start unsigned programs at all.

It never touches the running game and sends nothing about you or your PC.

<details>
<summary>Good to know</summary>

- It takes photos, no videos. It does not know your account: the Aniilog shows everything as collected, and a look you make here cannot be sent to the game.
- Only what is in the live game is shown. An outfit with a known release day opens by itself on that day.
- The open world shows the landscape with its water, plants and objects. People, wild Aniimo, puzzles and doors are not in it.
- Light, effects and moves are rebuilt to look like the game. In some places you can still see a difference.
- After an update of Aniimo parts of the picture can be missing until there is a new version of the studio.
- The studio smooths edges by itself. With an NVIDIA RTX card you can choose DLSS or DLAA instead (Settings, Display, Anti-Aliasing). If the graphics card stops responding while DLSS starts, the studio keeps DLSS off from then on and tells you.

</details>

<details>
<summary>What it reads, writes and sends</summary>

**Reads**
- The files of your installed Aniimo. It never changes, moves or deletes them. Close the studio before you update Aniimo.
- To find the game: Steam's folder in the registry and its list of libraries. When the game is not in one of the usual folders, also Windows' list of installed programs and the folder named in Aniimo's own log file.
- Only after you press "Read from the game", and only until you are done: the picture on your screen, to copy your look. The pictures are not saved. While aLogs runs, the studio uses the picture that aLogs already shares with its plug-ins.
- Only on the page "Look code": the small file in which the game keeps the look you are editing (`AppData\LocalLow\Aniimo\Aniimo\*_avatar.json`).
- Only when you open Import or press a button that pastes: the clipboard, for a look code, a pose code, a design code or a picture.
- Only when you choose DLSS: NVIDIA's library from your installed game, which is copied into the studio's data folder.
- Only when its last start ended while DLSS was starting: Windows' system log, to see whether the graphics driver was reset.

**Never touches** the running game: no memory, no network traffic, no key presses.

**Writes** into its own data folder: your characters, poses, studios and Homeland designs, photos, a log, and copies of the game's shaders that it makes at the first start (about 280 MB, some seconds) and again after an update of the game. Its settings are in the registry under `HKEY_CURRENT_USER\Software\Abzu\Mirrorsea Studio`. The installer adds the shortcuts you choose and an entry in Windows' list of apps, needs no administrator rights and downloads nothing.

**Sends nothing about you or your PC.** While an outfit still waits for its release day, the studio asks two public web servers (of cloudflare.com, google.com, microsoft.com or apple.com) what time it is.

</details>

<details>
<summary>For developers: files, releases, how aLogs installs it, building the launcher and the installer</summary>

This repository holds the plug-in (the page you see in aLogs and the small launcher behind its button) and the installer.

| Folder or file | What it is |
| --- | --- |
| `plugin.json` | the plug-in's description for aLogs |
| `page/` | the page and the settings in aLogs |
| `launcher/` | the program behind the button (Go, no dependencies) |
| `installer/` | the installer (C#, builds with the compiler that every Windows has) |
| `icon.png` | the logo |
| `CHANGELOG.md` | the patch notes, also shown in aLogs |

Every release has the tag `v<version>` and these files:

- `mirrorsea-<version>.zip`: the plug-in for aLogs
- `mirrorsea-studio-setup.exe`: the installer, with that version of the app inside. The same name in every release
- `mirrorsea-studio-<version>-win64.zip`: the app itself. It also runs without aLogs: unpack it anywhere and start `MirrorseaStudio.exe`
- `mirrorsea-studio-<version>.json`: version, size and SHA-256 of the app's zip and of every file in it
- `mirrorsea-studio.json`: the same under a name that never changes

What the app's zip contains of the game: names, numbers and positions out of its tables, four pictures for the start page made with the game's art, and some steps of the picture processing (light, fog, shadows, reflections, depth of field, particles) translated from the game's own shaders. The notices for free code are in `THIRD-PARTY-NOTICES.txt` in the zip.

- `releases/latest/download/mirrorsea-studio.json` always describes the newest version: `version`, `build`, `file`, `size`, `sha256`, `exe`, `files`.
- The launcher looks for the app in this order: the folder in its settings, `<data folder of the plug-in>\app`, `<folder of the plug-in>\app`, the folder the player told the installer, `%LOCALAPPDATA%\Programs\Mirrorsea Studio`.
- For an updater of aLogs the app belongs into `<data folder of the plug-in>\app`. The launcher starts it there with `--data "<data folder>\studio"`: everything the app writes goes into that folder, its own folder stays exactly as it was unpacked.
- `version.json` beside the exe says which version is there. The launcher passes it on in `hosted\status.json` (`studio.found`, `studio.version`, `studio.build`, `studio.running`).
- An update: load the zip named in `file`, compare its size and SHA-256, send the command `close` and wait until `studio.running` is false (the app saves first), unpack into `app.new`, rename `app` to `app.old` and `app.new` to `app`. The folder `studio` is never touched.
- Download about 35 MB, unpacked about 110 MB.

Building the launcher:

```
cd launcher
set GOOS=windows
set GOARCH=amd64
go build -trimpath -ldflags "-s -w -H windowsgui -X main.version=1.0.0" -o ../mirrorsea-launcher.exe .
```

`go test` checks where the launcher looks for the app.

Building the installer: drop the app's zip on `installer\build.bat`. Its switches: `--silent`, `--to "<folder>"`, `--no-desktop`, `--no-start-menu`, `--lang <en, de, ja ..>`. `Remove Mirrorsea Studio.exe` in the app's folder takes it away again (`--silent`; `--own` also deletes what the player made).

</details>

Made by Abzu. aLogs is made by Donne and the AniiLogs team.
Unofficial fan tool, not affiliated with or endorsed by Pawprint Studio. Models, art, music, icons and game terms come from the game's own files and belong to their owners. Aniimo, its characters and its art belong to Pawprint Studio and FunPlus.
