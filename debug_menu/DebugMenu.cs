#nullable enable
using Godot;

namespace Moonbreak
{
    /// <summary>
    /// Toggleable debug panel (F1 by default): category buttons on one side, that category's rows on the
    /// other. Hand-authored in a scene rather than generated from every <see cref="ConsoleCommandAttribute"/>
    /// so each row gets exactly the control it needs (<see cref="ConsoleCommandButton"/>,
    /// <see cref="ConsoleArgCommand"/>, <see cref="ConsoleSearchCommand"/>, or a game's own row). Rows run
    /// everything through <see cref="DevConsole"/>, so a click and a typed command do the same thing.
    /// </summary>
    public partial class DebugMenu : CanvasLayer
    {
        /// <summary>Input Map action that toggles the menu; when the project defines it, it replaces <see cref="ToggleKey"/>.</summary>
        public const string ToggleAction = "debug_menu_toggle";

        // Fully qualified: with .NET implicit usings, Dictionary is also System.Collections.Generic.Dictionary.
        [Export] public Godot.Collections.Dictionary<Button, string> CategoryButtons { get; set; } = new();
        [Export] public Godot.Collections.Dictionary<string, VBoxContainer> CategoryContainers { get; set; } = new();
        [Export] public string DefaultCategory = "";
        [Export] public Key ToggleKey = Key.F1;

        public string ActiveCategory { get; private set; } = "";

        public override void _Ready()
        {
            Visible = false;

            foreach (System.Collections.Generic.KeyValuePair<Button, string> entry in CategoryButtons)
            {
                string category = entry.Value;
                entry.Key.Pressed += () => ShowCategory(category);
            }

            ShowCategory(DefaultCategory);
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is not InputEventKey key || !key.Pressed || key.Echo) { return; }

            bool bToggle = InputMap.HasAction(ToggleAction)
                ? @event.IsAction(ToggleAction)
                : key.Keycode == ToggleKey;
            if (!bToggle) { return; }

            Visible = !Visible;
            GetViewport().SetInputAsHandled();
        }

        /// <summary>Shows one category's container and hides the others.</summary>
        public void ShowCategory(string category)
        {
            ActiveCategory = category;
            foreach (System.Collections.Generic.KeyValuePair<string, VBoxContainer> entry in CategoryContainers)
            {
                entry.Value.Visible = entry.Key == ActiveCategory;
            }
        }
    }
}
