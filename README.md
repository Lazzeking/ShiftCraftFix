# Shift Craft Fix

Fixes two vanilla bugs in shift-click crafting (see anegostudios/VintageStory-Issues#9858):

- When only part of a craft fits in the inventory, the rest dropped on the ground without using up its ingredients, a free craft.
- When the leftovers in the grid make a different recipe, that recipe was crafted and dropped on the ground.

Stashed out of Polymorph as it was out of scope (yup, rabbit holes go this far)

## Config

The server writes `ModConfig/shiftcraftfix.json` on first start:

- `DropOnlyLeftovers` (default `false`): what a shift-click craft drops on the ground once the inventory is full.
  - `false`, as vanilla: the rest of the same recipe is crafted onto the ground until the grid runs out of it.
  - `true`: only the rest of a craft that did not fit is dropped; the ingredients for further crafts stay in the grid.

## Building

- `dotnet build` builds the mod into `bin/Debug/net10.0`, which the VS Code launch configs load as a mod folder.
- `dotnet build -c Release` packs it as `bin/Release/ShiftCraftFix-v<version>.zip`.
- `dotnet build -c ReleaseToMods` packs it straight into the game's `Mods` folder, replacing older versions.

The version comes from `resources/modinfo.json`, write each one's changes in `changelog.md`. The game and data folders default to the Flatpak install; set `VINTAGE_STORY` and `VINTAGE_STORY_DATA` to use others.

## Testing

`tools/test-instance.sh <name> [mod ...]` starts the game with its own data folder, holding only this mod and the mods you name, so your normal mods, settings and saves stay out of it. Mods you name come from your `Mods` folder or are downloaded from the Mod DB, dependencies included:

```sh
tools/test-instance.sh insanemonkey overhaullib ardynleveling@1.0.17
tools/test-instance.sh insanemonkey overhaullib --no-mod   # the same without this mod
tools/test-instance.sh shiftcraftfix --menu                  # stop at the main menu
tools/test-instance.sh shiftcraftfix-optimum --optimum       # the Optimum client instead of the Flatpak
```

Run it without arguments for every option.
