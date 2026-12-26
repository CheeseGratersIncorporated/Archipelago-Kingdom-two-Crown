# Kingdom Two Crowns — Archipelago

This project continues the [original Archipelago mod by Catalyss](https://github.com/Catalyss/Archipelago-Kingdom2Crown), created for an earlier Kingdom Two Crowns version. This version has been updated for Kingdom Two Crowns 2.5.4 with the assistance of AI (ChatGPT/Codex). Everyone is welcome to reuse, fork, and adapt the project; please retain applicable third-party notices and follow the licenses of its dependencies.

Archipelago integration for **Kingdom Two Crowns**.

## Compatibility target

- Kingdom Two Crowns **2.5.4** (Unity 6000.3), Windows x64
- Archipelago **0.6.8** (minimum version required by this APWorld)
- Mod plugin **0.4.0**
- APWorld **0.4.0**

The plugin and the APWorld must both be 0.4.0. Games generated with an older APWorld need plugin 0.3.7.

- BepInEx **6.0.0-be.793 with the Kingdom Two Crowns fix**, Unity IL2CPP, Windows x64

The plugin was compiled against the 2.5.4 game files. It has not been played through yet.

BepInEx 6.0.0-be.753 cannot start mods on game version 2.5.4: it stops with `Unsupported metadata version found! We support 23-31, got 39`. `PatchAK2C.zip` has the same limit, so do not use it with this game version.

## Release notes

See [release notes](RELEASE_NOTES-EN-FR.md).

## Files in this repository

- `BepInEx/plugins/ArchipelagoRandomizer/` — mod plugin and its required DLL dependencies.
- `K2CArchipelagoRandomizer.zip` — the mod plugin DLL and its runtime dependencies.
- `PatchAK2C.zip` — BepInEx files for game version 2.4.3 only. Not used with 2.5.4.
- `kingdomtwocrowns.apworld` — packaged Archipelago world for local generation.
- `worlds/kingdomtwocrowns/` — APWorld source.
- `src/Mod/` — BepInEx plugin source.

## Install BepInEx

Use [BepInEx 6.0.0-be.793 KTC Fix](https://github.com/abevol/KTC-ModDevLibs/releases/tag/bepinex-be.793-ktc.1), a community build by the author of the Royal Regalia mod. It is not an official BepInEx release.

1. Close the game. If an older BepInEx is installed, delete `BepInEx/core` and `BepInEx/interop` from the game folder.
2. Extract the zip into the game folder containing `KingdomTwoCrowns.exe`, replacing existing files.
3. Start the game once and wait. The first start generates the files in `BepInEx/interop` and can take several minutes.

## Install the mod

1. Install BepInEx as described above.
2. Copy this repository's `BepInEx/plugins/ArchipelagoRandomizer` folder into the game's `BepInEx/plugins` folder.
3. To generate a local Archipelago game, install `kingdomtwocrowns.apworld` in the Archipelago Launcher with **Install APWorld**. You can also double-click the `.apworld` file. See the [Archipelago setup guide](https://archipelago.gg/tutorial/Archipelago/setup_en#playing-with-custom-worlds). The `.apworld` is needed by the generator; the mod DLLs are needed in the game.
4. Launch the game, enter the server address and port, slot name, and optional password in the in-game connection panel, then load the generated seed. The DeathLink mode is selected in the generated YAML.

## Campaigns and options

Set `campaign` in the YAML to the campaign you will play: `europe`, `shogun`, `dead_lands` or `norse_lands`. Only checks and items that exist in it are used, so start that same campaign in-game. The mod warns you if you load a different one.

- `max_people_milestone` (default 50) is the largest number of residents, archers, workers, farmers, pikemen or shield carriers a check can ask for. `max_treasury_milestone` (default 150, up to 1000) does the same for coins banked on one island. Interest adds at most 8 coins a day, so high values take a long time.
- Every game contains 3 Gem Packs of 3 gems. They cover the island gems running short, whatever order you buy things in. `extra_gem_pack_count` (default 2) adds spares.
- When you lose the crown while connected, the mod returns the gems you were carrying, had dropped, or had stolen on that island at the start of the next reign.
- `shield_checks` (Norse Lands only) adds checks for the number of builders and archers carrying shields at once.
- `artifact_checks` (Norse Lands only) adds a check for taking each puzzle artifact: Horn of Portals (island 1, needs Day-Night Horse Use), Thor's Hammer (island 3), Hel's Trophy (island 4) and Loki's Staff (island 6). Loki's puzzle needs your crown knocked off, so it can cost you the reign.
- `boat_locks` (default off) locks every island after the first until its boat item arrives ("Island 2 Boat" and so on). Islands still open in order. You can always sail back to islands you have the boats for.
- `wall_lock` (default off) stops any wall from being built until the "Basic Walls" item arrives, including the free walls from castle upgrades. The logic expects walls before it asks you to leave island 1 or get past the walls upgrade of the town center.
- `tower_checks` adds checks for archer towers standing, of any level, counted over all islands. `max_towers_milestone` (default 20) is the largest number a check can ask for, up to 50 in Norse Lands and 40 elsewhere. Every island has four spots beside the campfire and usually 8 to 17 in total. Towers turned into hermit buildings do not count.
- `tree_checks` adds checks for trees cut down, counted in total over every island and reign while connected. `max_trees_milestone` (default 100) is the largest number a check can ask for.
- In Norse Lands, Stone Technology is basic wood, Iron Technology is advanced wood, and Hermit Bakery is the Brewery hermit.

Received coins and gems go into your bag once per seed and slot. To replay a seed from a new save, close the game and remove its `DeliveredCurrency_...` line from `BepInEx/config/APKingdom2Crown.cfg`.

## On screen

- Archipelago chat, hints and your items appear at the bottom right for 15 seconds. Open the pause menu to see the latest ones again.
- The top left shows how many people of each kind you have on all islands together, along with your catapults, and the next number that sends a check. Islands you have left keep the count they had when you sailed away, until you return. Banked coins are for the current island only. Press F7 to hide it, or change the key with `CountsKey` in `BepInEx/config/APKingdom2Crown.cfg`.

## DeathLink

Choose one mode in the YAML: **Disabled**, **DeathLink** (drop all carried coins when a linked player dies), **DeathLink Hard** (your crown is knocked off, but you can pick it up again), or **DeathLink Extreme** (you lose the crown for good and the reign ends). When DeathLink is enabled, losing your crown for good is also sent to Archipelago, unless a received DeathLink caused it. A DeathLink received while the game is paused applies when you resume. The connection panel does not override the YAML selection.

BepInEx generates the game's IL2CPP interop files on first launch. Do not copy `interop`, logs, cache, or personal config files from another installation.

## Build from source

Install the .NET 6 SDK, BepInEx as described above, and run the game once so BepInEx generates `BepInEx/interop`. Then build:

```powershell
dotnet build src/Mod/APKingdom2Crown.csproj -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\Kingdom Two Crowns"
```

`GameDir` can point to a different game installation. The project uses the generated interop assemblies and BepInEx core from that installation.

## Logs and troubleshooting

After launching, check `BepInEx/LogOutput.log`. When reporting a problem, include that log, the game version, the BepInEx version, and the Archipelago server version. Do not include save files or credentials.

## Third-party components

BepInEx is a separate project distributed under LGPL-2.1. `PatchAK2C.zip` redistributes BepInEx `core` files and a configuration-manager patcher from the tested modpack setup; install BepInEx as described above first. Included dependency DLLs retain their respective upstream terms; see [THIRD_PARTY.md](THIRD_PARTY.md).



