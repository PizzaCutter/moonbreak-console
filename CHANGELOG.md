# Changelog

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
