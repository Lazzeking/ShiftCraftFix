## Version 0.1.0 (2026-12-03)

- First release
- Shift-click crafting no longer gives a free craft when only part of the last craft fits in the inventory: the rest still drops on the ground, and its ingredients are now used up
- When the leftovers in the grid make a different recipe, shift-click crafting stops at the recipe that was clicked, and the new one stays in the output slot instead of being crafted onto the ground
- Server config `DropOnlyLeftovers` in `ModConfig/shiftcraftfix.json`: once the inventory is full, drop only the leftovers of the last craft instead of crafting the rest of the same recipe onto the ground (off by default, as vanilla)
