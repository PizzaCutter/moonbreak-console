# Changelog

## 0.3.1 (2026-12-22)

- `ConsoleSearchCommand`: the dropdown list now also closes on a click outside the field and the list, and when its
  row is hidden (another category, or the menu closed). Before, it stayed open until something was picked.

## 0.3.0 (2026-12-22)

- Needs [Moonbreak Core](https://github.com/PizzaCutter/moonbreak-core) (`addons/moonbreak_core`). `plugin.gd` reports
  a missing core in the Output panel instead of registering a broken autoload.
- `FuzzySearch` moved to core: `Moonbreak.FuzzySearch` is now `Moonbreak.Core.FuzzySearch` (same `Score` /
  `GetMatchPositions`). Breaking for code that called it directly.
- Settings are read through core's `MoonbreakSettings` and registered by core's `settings.gd`; same keys, defaults
  and behaviour. The output log's clock is core's `RealTime`.

## 0.2.0

- Settings under `moonbreak/console/*` (Project Settings): `pause_tree`, `layer`, `layout_scale`, `fit_window`,
  `output_log`, `output_log_lines`. Defaults keep the 0.1.0 behaviour.
- Layout follows the viewport's logical size and `layout_scale`; a scaled console is sized by hand so it still
  fills the window, and `fit_window` shrinks the panel in small windows.
- Optional on-screen output log of the last results (`ConsoleOutputLog`, `bPinTop`).
- `DevConsole.LayoutArea` confines the console to a rectangle of the viewport.
- `--console="cmd;@4 cmd;open"` command-line scripts (debug builds) and `DevConsole.RunScript`.
- Hooks: `Opened`, `Closed`, `OutputPrinted`, `Print`, `Root`, `Ui`, `bIsOpen`, `DismissOutputLog`, `ConsoleUI.OverlayColor`.
- `params` last parameters take the remaining words; arguments parse with the invariant culture; enum arguments.
- Debug-menu building blocks in `debug_menu/`: `DebugMenu`, `ConsoleCommandButton`, `ConsoleArgCommand`,
  `ConsoleSearchCommand`, `DebugDropdown`.
- `#nullable enable` in every file; `Godot.FileAccess` fully qualified so projects with .NET implicit usings compile
  without an alias.

## 0.1.0

- In-game and editor console with fuzzy search, history, static and instance commands.
