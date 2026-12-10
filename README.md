# Generic Mod Config Menu for GameHub (`com.gamehub.stardew.gmcm`)

Native GameHub in-game mod configuration UI framework for Stardew Valley 1.6.15+, built strictly on `GameHub.ModRuntime` with **zero SMAPI dependency**.

Inspired by [spacechase0/StardewValleyMods GenericModConfigMenu](https://github.com/spacechase0/StardewValleyMods).

## Features

- Exposes `IGenericModConfigMenuApi` via `IGameHubModRegistry.RegisterApi(...)` (`Register`, `Unregister`, `AddSectionTitle`, `AddParagraph`, `AddBoolOption`, `AddNumberOption`, `AddFloatOption`, `AddTextOption`, `AddKeybind`, `OpenModMenu`, `OpenModListMenu`).
- Renders a clickable **"Mod Config"** button on the Stardew Valley `TitleMenu` and injects a **"Mod Options"** `OptionsButton` into the in-game `OptionsPage`.
- Interactive Stardew `IClickableMenu` with checkboxes, numeric steppers, choice/text editors, live keybind capture, tooltips, scrolling, Reset Defaults, and Save & Close.
- Compatible with decoupled duck-typed consumer interfaces via `GameHubStardewLoader`'s `DispatchProxy` API registry.

## License

Licensed under the Apache License, Version 2.0. See `LICENSE`.
