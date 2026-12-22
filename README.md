# Moonbreak Console

Developer console for Godot 4 C# (.NET 8). Floating modal overlay with fuzzy command search, available both in-game and in the editor.

![Moonbreak Console demo](example.gif)

## Installation

Needs [Moonbreak Core](https://github.com/PizzaCutter/moonbreak-core) (shared fuzzy search and settings
helpers). Add both as git submodules:

```
git submodule add https://github.com/PizzaCutter/moonbreak-core addons/moonbreak_core
git submodule add https://github.com/PizzaCutter/moonbreak-console addons/moonbreak_console
```

Build the C# project once, then enable in Godot: **Project → Project Settings → Plugins → Moonbreak Console →
Enable** (Moonbreak Core too; it sets nothing up). Enabling registers the `DevConsole` autoload
(`res://addons/moonbreak_console/DevConsole.cs`); that is the only setup step. Without `addons/moonbreak_core` the C#
project won't build, and `plugin.gd` says so in the Output panel.

## API at a glance

```csharp
[ConsoleCommand(Category = "Gold", Description = "Add gold")] static string Add(int n) { ... }  // a command
DevConsole.Instance.ExecuteRaw("Gold.Add 10");          // run a line as if typed
DevConsole.Instance.RunScript("Gold.Add 10;@3 open");   // run lines on timers
DevConsole.Instance.Opened / Closed / OutputPrinted      // hooks for game glue
DevConsole.Instance.Print("text") / Root / Ui            // print a result line; fade or restyle the console
```

## Settings

Under **Project Settings → Moonbreak → Console** (`moonbreak/console/*`). The defaults keep the original behaviour.

| Setting | Default | What it does |
|---|---|---|
| `pause_tree` | `true` | Pause the scene tree while the console is open. Turn off when clocks/tweens must keep running. |
| `layer` | `128` | CanvasLayer of the console. Raise it if the game draws its own layers at or above 128. |
| `layout_scale` | `1.0` | Canvas scale of the console. The console is drawn in the viewport's logical units, so it already follows `Window.ContentScaleFactor`; this sets how big one console pixel is in those units. A 1080p game keeps 1. A pixel-art game with a small logical size (say 640x360) and a large integer content scale wants about `0.5`. |
| `fit_window` | `true` | Shrink the panel (never grow it) when the window is too small to hold the 700x440 panel. |
| `output_log` | `false` | Show the results of the last commands in a small on-screen log (bottom-left) that fades after a few seconds. Without it results only go to stdout. |
| `output_log_lines` | `16` | Lines the on-screen log keeps. |

## Running commands from the command line

Debug builds read a `--console=` argument (put it after `--` so Godot passes it through):

```
godot --path . -- --console="Engine.timescale 0.5;@4 Console.help;open"
```

Items are separated by `;`. The first runs 1.5 s after startup, the next ones 0.5 s apart. An item that starts
with `@<seconds> ` runs at that time after startup instead (later items continue from there). `open` and `close`
show and hide the console UI. Each item is echoed as `[ConsoleScript] > item`; results print as usual. A game can
run its own flag through the same code with `DevConsole.Instance.RunScript(script)`.

## Hooks for game glue

| Member | Use it for |
|---|---|
| `event Action Opened`, `event Action Closed` | Resize or refocus a window, hide game UI, play a sound. |
| `event Action<string, bool> OutputPrinted` | Every result line (text without `[Console]`, error flag), e.g. to mirror it into an in-game log. |
| `bool bIsOpen`, `bool bIsOutputLogShowing`, `DismissOutputLog()` | Keep a small window enlarged until the result has been read. |
| `Control Root` | Parent of the panel and the output log; modulate it to fade the console with the game. |
| `ConsoleUI Ui` → `OverlayColor` | Dim the background less (or more) in a given situation. |
| `Rect2? LayoutArea` | Confine the console to part of the viewport (logical units), e.g. a panel area beside a small game window. `OutputLog.bPinTop` puts the result log at the top of that area. |
| `ApplyLayout()` | Re-fit after you resize the window yourself (it also runs on every viewport size change). |

## Usage

Press **backtick** (`` ` ``) to open in either context. Type to fuzzy-search commands. Escape to close.

To override the backtick in-game, define an action named `dev_console_toggle` in Godot's Input Map.

## Keyboard Shortcuts

| Key | Action |
|---|---|
| `` ` `` | Open / close console |
| `Escape` | Close console |
| `Enter` | Execute selected command (or autocomplete if params required) |
| `Tab` | Commit highlighted result into input bar |
| `Up` / `Down` | Move selection through results list |
| `Ctrl+Up` / `Ctrl+Down` | Cycle through command history (in-game only) |
| `Ctrl+C` | Clear the input bar |

## Command Execution

Typing and pressing Enter on a command with no parameters executes it immediately.

For commands with parameters, the first Enter autocompletes `Category.Name ` into the input bar — type your arguments, then Enter again to execute:

```
> Engine.timescale 0.5   ← Enter executes directly once params are present
```

## Command History

Executed commands are saved to `user://console_history.json` and restored across sessions (up to 100 entries). Consecutive duplicates are not stored. Use `Ctrl+Up` / `Ctrl+Down` to navigate. Navigating past the newest entry restores whatever you had typed before browsing.

History is currently in-game only. Editor console history is planned (see Planned Features).

## Fuzzy Search

Two match modes, sorted descending by score:

- **Substring match** — `kil` in `AI.KillAllEnemies` → score 1000+
- **Fuzzy non-contiguous** — `kle` matches `AI.KillAllEnemies` (k…l…e in order) → lower score

Results update on every keypress. Matched characters are highlighted in the results list. Search only applies to `Category.Name` — typing a space switches to parameter entry without affecting the results.

The counter in the top-right of the input bar shows `matched/total` commands. The matcher is Moonbreak Core's
`Moonbreak.Core.FuzzySearch` (same ranking as the other Moonbreak tools' search boxes).

## Registering Commands

### Static commands

Decorate any `static` method with `[ConsoleCommand]`. Any return type works — `void` produces no output, anything else is printed via `.ToString()`:

```csharp
using Moonbreak;

public static class Cheats
{
    [ConsoleCommand(Category = "AI", Description = "Kill all enemies instantly")]
    private static string KillAllEnemies()
    {
        GameManager.Instance.KillAllEnemies();
        return "All enemies killed";
    }

    [ConsoleCommand(Category = "Debug", Description = "Set timescale")]
    private static void SetTimescale(float value) { Engine.TimeScale = value; }
}
```

No wiring needed. The registry scans all loaded assemblies at startup via reflection.

### Instance commands

Decorate any instance method on a `Node` subclass with `[ConsoleCommand]`. At execute-time the console scans the live scene tree and calls the method on every matching node, printing one result line per instance:

```csharp
public partial class Character : CharacterBody3D
{
    [ConsoleCommand(Description = "Set Health")]
    public void SetHealth(int value)
    {
        Health = Mathf.Clamp(value, 0, MaxHealth);
    }
}
```

### Free-text arguments

A `params` last parameter takes every remaining word, so text with spaces arrives whole:

```csharp
[ConsoleCommand(Category = "Quest", Description = "Start a quest: <minutes> [title words...]")]
private static string Start(int minutes, params string[] title) => $"{minutes} min: {string.Join(' ', title)}";
```

Arguments are converted with the invariant culture (`0.5` works on every locale); enum parameters accept their
member names, case-insensitive.

### Manual registration

For runtime-dynamic commands, use the escape hatch:

```csharp
CommandRegistry.Register("mycommand", "Category", "Description", args => "output");
```

## Command Context

Commands are tagged with a `Context` that controls which console surfaces they appear in:

| Context | In-game console | Editor console |
|---|---|---|
| `Game` (default) | ✓ | ✗ |
| `Editor` | ✗ | ✓ |
| `Both` | ✓ | ✓ |

```csharp
// Game-only (default — no need to write Context = CommandContext.Game)
[ConsoleCommand(Description = "Set Health")]
public void SetHealth(int value) { ... }

// Editor-only
[ConsoleCommand(Context = CommandContext.Editor, Description = "Save the current scene")]
private static void SaveScene() { EditorInterface.Singleton.SaveScene(); }

// Both
[ConsoleCommand(Context = CommandContext.Both, Description = "List all commands")]
private static string Help() { ... }
```

## Editor Console

The editor console uses the same UI and fuzzy search as the in-game console, overlaid directly on the editor viewport. Press backtick while in the editor (not running the game) to open it.

Editor commands have access to `EditorInterface.Singleton` for interacting with the editor:

```csharp
#if TOOLS
using Godot;
using Moonbreak;

internal static class MyEditorTools
{
    [ConsoleCommand(Name = "SelectNode", Category = "Editor",
        Context = CommandContext.Editor, Description = "Select a node by name")]
    private static void SelectNode(string name)
    {
        var root = EditorInterface.Singleton.GetEditedSceneRoot();
        // ... find and select node
    }
}
#endif
```

### Built-in editor commands

| Command | Description |
|---|---|
| `Editor.ReloadScene` | Reload the currently open scene |
| `Editor.SaveScene` | Save the currently open scene |
| `Editor.PlayScene` | Start playing the current scene |
| `Editor.StopScene` | Stop the running scene |
| `Editor.ReloadEditor` | Restart the editor (saves first) |

## Debug menu building blocks

`debug_menu/` holds small scripts for a hand-authored debug panel whose rows run console lines, so a click and a
typed command do the same thing:

| Script | Node | What it does |
|---|---|---|
| `DebugMenu` | CanvasLayer | Toggles with F1 (`ToggleKey`, or an Input Map action `debug_menu_toggle`). `CategoryButtons` (Button → category) and `CategoryContainers` (category → VBoxContainer) switch the visible section; `DefaultCategory` is shown first. |
| `ConsoleCommandButton` | Button | Runs `Command` when pressed. |
| `ConsoleArgCommand` | Control | `Btn_Run` + `Txt_Value` (LineEdit): runs `Command {value}`; `DefaultValue` pre-fills the field. |
| `ConsoleSearchCommand` | Control | `Btn_Run` + `Txt_Search` (LineEdit) + `List_Options` (ItemList): a filterable dropdown that runs `Command {picked}`. Fixed choices go in `Options`; for live game data subclass it and override `BuildOptions()`. The list closes on a pick, a click outside it, or when the row is hidden. |
| `DebugDropdown` | static | `Place(list, anchor)` floats an ItemList under its field above the menu; `CloseSoon(list)` hides it after a short grace so a fast second click does not fall through to the game. |

```csharp
// A row whose choices come from the running game:
public partial class SpawnEnemyRow : ConsoleSearchCommand
{
    protected override IEnumerable<string> BuildOptions()
        => GetTree().GetNodesInGroup("enemy_spawns").Select(n => n.Name.ToString());
}
```

## Built-in Commands

| Command | Context | Description |
|---|---|---|
| `Console.help` | Both | Lists all registered commands with descriptions |
| `Console.quit` | Game | Quits the application |
| `Engine.timescale <float>` | Game | Sets `Engine.TimeScale` |

## Planned Features

### Editor console history
Command history (Ctrl+Up / Ctrl+Down) for the editor console, matching the in-game behaviour. Saved separately to `user://editor_console_history.json`.

### Enum argument autocomplete
After typing a command name and a space, the suggestion list switches to showing valid values for the next parameter. For `enum` parameters, this means listing all enum members. For `bool`, shows `true`/`false`. Driven by `ParameterInfo` reflection already available on each `CommandEntry`.

## About
This project was built with heavy AI assistance (Claude) as a learning exercise in AI-collaborative development. The goal was figuring out how to work effectively with AI as a programming tool, not just using it as an autocomplete.
