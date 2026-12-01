<p align="center"><img src="docs/icone.png" width="104" alt=""></p>
<h1 align="center">Canopée</h1>
<p align="center">A trainer for <b>The Forest</b> (Windows, Steam): 241 mods, a live map, the full inventory,<br>a bestiary, a building catalogue and more than 160 places to go.<br><a href="README.fr.md">Lire en français</a></p>
<p align="center"><a href="https://github.com/TheUnknownMurda/the-forest-canopee/releases/latest/download/CanopeeSetup.exe"><b>⬇ Download CanopeeSetup.exe</b></a></p>

![The menu](docs/camp.jpg)

<p align="center"><sub>Screenshots are in French; the whole menu is also in English.</sub></p>

## Install

1. Download [CanopeeSetup.exe](https://github.com/TheUnknownMurda/the-forest-canopee/releases/latest/download/CanopeeSetup.exe) and open it.
2. Click **Install**. It finds the game by itself. Nothing else to install, no administrator rights.
3. Start The Forest as usual and press **Insert**.

<p align="center"><img src="docs/installer.png" width="640" alt="The installer"></p>

> Windows may say it does not know this app, because it is not signed. Click **More info**, then **Run anyway**.
> The SHA-256 of every file is on the [release page](https://github.com/TheUnknownMurda/the-forest-canopee/releases/latest), and the whole source is here.
> Your antivirus may also take a few seconds to scan it the first time. If it removes a file, the installer tells you which one.

- **Update:** open the new `CanopeeSetup.exe`. Your settings stay.
- **Remove:** *Windows Settings › Apps › Canopée*, or **Uninstall** in Canopée. The game folder goes back as it was.

<details><summary>Without installing</summary>

- **Use without installing**, at the bottom of the installer, opens the launcher straight away.
- Already have BepInEx 5 in the game? Unzip `Canopee-BepInEx.zip` from the [latest release](https://github.com/TheUnknownMurda/the-forest-canopee/releases/latest) into the game folder.
- `CanopeeSetup.exe /S` installs without a window (`--jeu "<game folder>"`, `--sans-raccourci` for no desktop shortcut, `--sans-activer` to leave it off).

</details>

## Play

With **Always on, even from Steam** (the default), Canopée loads every time the game starts.
Turn it off in Canopée and it only loads when you click **Play with Canopée**; when you quit, the game folder goes back as it was.

<p align="center"><img src="docs/launcher.png" width="640" alt="The launcher"></p>

| Key | What it does |
| --- | --- |
| **Insert** | open and close the menu |
| **X** (hold) | quick wheel: push the mouse towards a favourite, release |
| **End** | turn everything off |
| **Tab** / **Shift Tab** | next / previous page |
| any letter, menu open | search a mod, an item or a place; **Enter** runs the first result |
| **right-click** a mod | give it a key (with Ctrl, Shift, Alt), add it to favourites, reset it |

The first three can be changed in *Settings*.

## The menu

The dial on the left is a cross-section of a trunk: every mod you turn on lights a ring, in its page's slice.
On the right, your vitals: drag a gauge to set it, click the padlock to lock it.

| Page | What is inside |
| --- | --- |
| **Camp** | one-click presets, favourites, quick travel |
| **Survival** | invincibility, hunger, thirst, cold, stamina, healing, armour, strength, save anywhere |
| **Movement** | speeds, jumps, gravity, flying, walls, teleports, water, rafts |
| **Combat** | damage, ammo, aiming, explosions, fire, lumberjack |
| **Items** | the game's 231 items to take or drop, kits, magnet, big bag |
| **Building** | free materials, instant building, repairs, more than 100 structures in the catalogue |
| **Nature** | path of the sun, weather, trees, grass |
| **Enemies** | calm them, tune them, send them away; a bestiary to call them one by one |
| **Wildlife** | bring, tame, remove |
| **Vision** | markers, radar, outlines, full bright, compass, field of view, third person, free camera |
| **Map** | the game's relief, live players and enemies, caves, rare items, story clues, your own marks |
| **Group** | co-op companions: join, revive, resupply |
| **Story** | difficulty, game type, doors, map, Steam achievements (protected or unlocked) |
| **Fun** | big heads, upside-down world, fire eyes, telekinesis, fireworks… |
| **Settings** | colour, size, keys, profiles, language |

| | |
| --- | --- |
| ![Map](docs/carte.jpg) | ![Items](docs/objets.jpg) |
| ![Nature](docs/nature.jpg) | ![Bestiary](docs/bestiaire.jpg) |
| ![Building](docs/chantier.jpg) | ![Search](docs/recherche.jpg) |
| ![Quick wheel](docs/roue.jpg) | ![In game](docs/hud.jpg) |

## Good to know

- **Tested alone.** 230 of the 241 mods were run in single player on the Steam version. Co-op and the actions that change your
  Steam account have not been tested.
- **Co-op.** At home or hosting, everything works. As a guest, Canopée follows the host's "cheats" setting: if they are not allowed,
  everything rests. What touches the world (enemies, weather, building) is for the host.
- **VAC.** Some dedicated servers turn Valve Anti-Cheat on. Switch *Always on* off before joining one.
- **Steam achievements.** Some mods can unlock them by accident. *Story › Protect my achievements* blocks that.
  *Unlock every achievement* changes your account for good; it asks first.
- **Your other mods.** The launcher lists those already in the game's `BepInEx/plugins` and can load them too.
- **Where things live.** Program: `%LOCALAPPDATA%\Programs\Canopee`. Mod and settings: `%LOCALAPPDATA%\Canopee`.
  In the game folder, only `winhttp.dll` and `doorstop_config.ini`; whatever was there before is kept aside and put back.

## Build

```powershell
.\build.ps1
```

You need Windows, the .NET SDK and the game installed (the mod compiles against its own files). The result lands in `dist`.

```
src/Canopee        the mod (BepInEx 5, C#, .NET 3.5 for Unity 5.6)
  Core/            mod registry, input, teleports, catalogue, settings
  Mods/            the mods, page by page
  UI/              drawing engine, vector icons, pages, map, in-game display
  Dev/             test bench (Dev build only)
src/Lanceur        launcher and installer, one program (WPF, no dependency)
lib/               BepInEx 5.4.23.5
```

## Licence

Code under the [MIT](LICENSE) licence. Canopée ships with [BepInEx](https://github.com/BepInEx/BepInEx) and the libraries listed in
[LICENCES.txt](LICENCES.txt), each under its own licence.
The Forest belongs to Endnight Games; Canopée contains none of its files and is not affiliated with them.
