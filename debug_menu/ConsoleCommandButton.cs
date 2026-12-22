#nullable enable
using Godot;

namespace Moonbreak
{
    /// <summary>
    /// A button that runs one console line when pressed. Goes through <see cref="DevConsole.ExecuteRaw"/>, so a
    /// click and a typed command do exactly the same thing (history, parsing, output).
    /// </summary>
    public partial class ConsoleCommandButton : Button
    {
        /// <summary>The console line to run, e.g. <c>Engine.timescale 0.5</c>.</summary>
        [Export] public string Command = "";

        public override void _Ready()
        {
            Pressed += OnButtonPressed;
        }

        public override void _ExitTree()
        {
            Pressed -= OnButtonPressed;
        }

        private void OnButtonPressed()
        {
            if (Command.Length == 0) { return; }
            DevConsole.Instance.ExecuteRaw(Command);
        }
    }
}
