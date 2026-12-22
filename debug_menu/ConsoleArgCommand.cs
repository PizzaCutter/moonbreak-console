#nullable enable
using Godot;

namespace Moonbreak
{
    /// <summary>
    /// Button + a one-line value field: runs "<see cref="Command"/> {field text}" through the console. The
    /// generic row for any command that takes a single value (a number, an id).
    /// </summary>
    public partial class ConsoleArgCommand : Control
    {
        [Export] public string Command = "";
        [Export] public string DefaultValue = "";
        [Export] public Button Btn_Run = null!;
        [Export] public LineEdit Txt_Value = null!;

        public override void _Ready()
        {
            Txt_Value.Text = DefaultValue;
            Btn_Run.Pressed += OnRunPressed;
        }

        public override void _ExitTree()
        {
            Btn_Run.Pressed -= OnRunPressed;
        }

        private void OnRunPressed()
        {
            string value = Txt_Value.Text.Trim();
            if (value.Length == 0)
            {
                GD.Print($"[Debug] {Command}: no value");
                return;
            }
            DevConsole.Instance.ExecuteRaw($"{Command} {value}");
        }
    }
}
