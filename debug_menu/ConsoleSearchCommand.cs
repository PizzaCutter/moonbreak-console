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
    /// The list closes on a pick, on a click anywhere outside the field and the list, and when the row is hidden (another
    /// category, or the menu closed).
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
            VisibilityChanged += OnVisibilityChanged;
        }

        public override void _ExitTree()
        {
            Btn_Run.Pressed -= OnRunPressed;
            Txt_Search.TextChanged -= OnTextChanged;
            Txt_Search.FocusEntered -= OnSearchFocused;
            List_Options.ItemSelected -= OnItemSelected;
            VisibilityChanged -= OnVisibilityChanged;
        }

        // Not consumed: the click still reaches whatever it landed on (a category button switches and closes in one go).
        public override void _Input(InputEvent @event)
        {
            if (!List_Options.Visible || @event is not InputEventMouseButton { Pressed: true } mb) { return; }
            if (List_Options.GetGlobalRect().HasPoint(mb.Position) || Txt_Search.GetGlobalRect().HasPoint(mb.Position)) { return; }
            Close();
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

        // The list is hoisted out of the row (DebugDropdown.Place), so hiding the row does not hide it.
        private void OnVisibilityChanged()
        {
            if (!IsVisibleInTree()) { Close(); }
        }

        private void Close()
        {
            List_Options.Visible = false;
            if (Txt_Search.HasFocus()) { Txt_Search.ReleaseFocus(); }
        }

        private void OnItemSelected(long index)
        {
            Txt_Search.Text = List_Options.GetItemText((int)index);
            DebugDropdown.CloseSoon(List_Options);
            Txt_Search.ReleaseFocus();
        }
    }
}
