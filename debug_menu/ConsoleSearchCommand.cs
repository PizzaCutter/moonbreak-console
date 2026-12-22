#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Moonbreak
{
    /// <summary>
    /// Searchable-dropdown row: button + LineEdit filter over an overlay ItemList; runs
    /// "<see cref="Command"/> {picked}" through the console. The choices come from <see cref="Options"/>
    /// (fixed, set in the inspector) or, for live data, from a subclass overriding <see cref="BuildOptions"/>.
    /// They are rebuilt every time the field gains focus, so live sources (enemies alive right now) are never stale.
    /// </summary>
    public partial class ConsoleSearchCommand : Control
    {
        [Export] public string Command = "";
        /// <summary>Fixed choices; ignored when a subclass overrides <see cref="BuildOptions"/>.</summary>
        [Export] public string[] Options = System.Array.Empty<string>();
        [Export] public Button Btn_Run = null!;
        [Export] public LineEdit Txt_Search = null!;
        [Export] public ItemList List_Options = null!;

        private List<string> _options = new();

        public override void _Ready()
        {
            List_Options.Visible = false;
            Btn_Run.Pressed += OnRunPressed;
            Txt_Search.TextChanged += OnTextChanged;
            Txt_Search.FocusEntered += OnSearchFocused;
            List_Options.ItemSelected += OnItemSelected;
        }

        public override void _ExitTree()
        {
            Btn_Run.Pressed -= OnRunPressed;
            Txt_Search.TextChanged -= OnTextChanged;
            Txt_Search.FocusEntered -= OnSearchFocused;
            List_Options.ItemSelected -= OnItemSelected;
        }

        /// <summary>The choices to offer; called on every focus of the search field.</summary>
        protected virtual IEnumerable<string> BuildOptions()
        {
            return Options;
        }

        private void OnRunPressed()
        {
            string value = Txt_Search.Text.Trim();
            if (value.Length == 0)
            {
                GD.Print($"[Debug] {Command}: nothing chosen");
                return;
            }
            DevConsole.Instance.ExecuteRaw($"{Command} {value}");
        }

        private void OnSearchFocused()
        {
            _options = BuildOptions().Distinct().OrderBy(n => n).ToList();
            Refill(Txt_Search.Text);
        }

        private void OnTextChanged(string text)
        {
            Refill(text);
        }

        private void Refill(string filter)
        {
            List_Options.Clear();
            foreach (string option in _options)
            {
                if (filter.Length == 0 || option.Contains(filter, System.StringComparison.OrdinalIgnoreCase))
                {
                    List_Options.AddItem(option);
                }
            }
            List_Options.Visible = List_Options.ItemCount > 0;
            DebugDropdown.Place(List_Options, Txt_Search);
        }

        private void OnItemSelected(long index)
        {
            Txt_Search.Text = List_Options.GetItemText((int)index);
            DebugDropdown.CloseSoon(List_Options);
            Txt_Search.ReleaseFocus();
        }
    }
}
