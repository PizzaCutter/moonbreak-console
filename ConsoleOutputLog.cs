#nullable enable
using System.Collections.Generic;
using System.Linq;
using Godot;
using Moonbreak.Core;

namespace Moonbreak
{
    /// <summary>
    /// Small on-screen log of the last command results, bottom-left of the console layer. The console closes
    /// right after a command runs, so without this the result only reaches stdout, which nobody sees in a
    /// running game. Lines that arrive close together stack into one burst; the burst stays up for a time
    /// that grows with its length, then fades. Opening the console hides it (the results list takes over).
    /// </summary>
    public partial class ConsoleOutputLog : Control
    {
        /// <summary>Results this close together (seconds) are shown as one burst instead of replacing each other.</summary>
        private const double BurstGapSeconds = 1.2;
        private const double FadeSeconds = 0.4;
        private const int MaxLineChars = 220;
        private const float Margin = 16f;
        private const float MaxWidth = 760f;

        private static readonly Color BgColor = new Color("#0b0c0dee");
        private static readonly Color BorderColor = new Color("#222426");
        private static readonly Color TextColor = new Color("#d0d0d0");
        private static readonly Color ErrorColor = new Color("#ff7a70");

        public int MaxLines = 16;

        /// <summary>Pin the log to the top-left corner instead of the bottom-left (e.g. level with a small game window beside it).</summary>
        public bool bPinTop
        {
            get => _bPinTop;
            set
            {
                if (_bPinTop == value) { return; }
                _bPinTop = value;
                if (_panel != null) { PinToCorner(); }
            }
        }

        private bool _bPinTop;

        private readonly List<(string Text, bool bError)> _lines = new();
        private PanelContainer _panel = null!;
        private Label _label = null!;
        private double _shownUntil;
        private double _lastLineAt = -10;

        /// <summary>True while a burst is on screen (including its fade).</summary>
        public bool bShowing => _panel.Visible;

        public override void _Ready()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

            _panel = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore, Visible = false };
            _panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
            {
                BgColor = BgColor,
                BorderColor = BorderColor,
                BorderWidthLeft = 1, BorderWidthRight = 1, BorderWidthTop = 1, BorderWidthBottom = 1,
                ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 8, ContentMarginBottom = 8,
            });
            // Pinned to the bottom-left corner and growing upwards, so a longer burst never runs off screen.
            _panel.AnchorLeft = 0;
            _panel.AnchorRight = 0;
            _panel.AnchorTop = 1;
            _panel.AnchorBottom = 1;
            _panel.GrowVertical = GrowDirection.Begin;
            AddChild(_panel);

            _label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = MouseFilterEnum.Ignore };
            _label.AddThemeColorOverride("font_color", TextColor);
            _panel.AddChild(_label);

            Resized += FitWidth;
            FitWidth();
        }

        /// <summary>Adds result text (may hold several lines) and (re)starts the display timer.</summary>
        public void AddLine(string text, bool bError)
        {
            double now = Now();
            if (now - _lastLineAt > BurstGapSeconds)
            {
                _lines.Clear();
            }
            _lastLineAt = now;
            foreach (string line in text.Split('\n'))
            {
                _lines.Add((line.TrimEnd(), bError));
            }
            if (_lines.Count > MaxLines)
            {
                _lines.RemoveRange(0, _lines.Count - MaxLines);
            }

            _label.Text = string.Join("\n", _lines.Select(l => l.Text.Length > MaxLineChars ? l.Text[..MaxLineChars] + "..." : l.Text));
            _label.AddThemeColorOverride("font_color", _lines.Any(l => l.bError) ? ErrorColor : TextColor);
            PinToCorner();
            _panel.Visible = true;
            _panel.Modulate = Colors.White;
            int chars = _lines.Sum(l => l.Text.Length);
            _shownUntil = now + Mathf.Clamp(3.0 + chars / 40.0, 4.0, 14.0);
        }

        /// <summary>Hides the current burst now.</summary>
        public void Dismiss()
        {
            _panel.Visible = false;
            _shownUntil = 0;
        }

        public override void _Process(double delta)
        {
            if (!_panel.Visible) { return; }
            double left = _shownUntil - Now();
            if (left <= 0)
            {
                _panel.Visible = false;
                return;
            }
            _panel.Modulate = new Color(1, 1, 1, (float)Mathf.Clamp(left / FadeSeconds, 0.0, 1.0));
        }

        private void FitWidth()
        {
            if (_panel == null) { return; }
            float width = Mathf.Max(0f, Mathf.Min(MaxWidth, Size.X - 2f * Margin));
            _panel.CustomMinimumSize = new Vector2(width, 0);
            PinToCorner();
        }

        // Collapses the rect onto the corner point: the minimum size then grows it right (GrowHorizontal End)
        // and away from the corner vertically to exactly the content, so a shorter burst shrinks back too.
        private void PinToCorner()
        {
            float anchorY = _bPinTop ? 0f : 1f;
            float offsetY = _bPinTop ? Margin : -Margin;
            _panel.AnchorTop = anchorY;
            _panel.AnchorBottom = anchorY;
            _panel.GrowVertical = _bPinTop ? GrowDirection.End : GrowDirection.Begin;
            _panel.OffsetLeft = Margin;
            _panel.OffsetRight = Margin;
            _panel.OffsetTop = offsetY;
            _panel.OffsetBottom = offsetY;
        }

        // Real time, not game time: the tree may be paused or time-scaled while results are read.
        private static double Now() => RealTime.Seconds;
    }
}
