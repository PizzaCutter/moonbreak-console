#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace Moonbreak
{
    public partial class DevConsole : CanvasLayer
    {
        public static DevConsole Instance { get; private set; } = null!;

        /// <summary>The panel's minimum size in console units (see <see cref="ConsoleUI"/>), used to fit small windows.</summary>
        private static readonly Vector2 PanelSize = new Vector2(700, 440);
        /// <summary>Share of the window the panel may fill when <see cref="ConsoleSettings.bFitWindow"/> shrinks it.</summary>
        private const float FitMargin = 0.96f;
        private const float MinLayoutScale = 0.1f;

        /// <summary>Command-line user argument (after <c>--</c>) holding a <see cref="RunScript"/> script.</summary>
        public const string ScriptArg = "--console=";

        /// <summary>Raised after the console UI is shown.</summary>
        public event Action? Opened;
        /// <summary>Raised after the console UI is hidden.</summary>
        public event Action? Closed;
        /// <summary>Every result line the console prints (text without the <c>[Console]</c> prefix, error flag).</summary>
        public event Action<string, bool>? OutputPrinted;

        /// <summary>Parent of the panel and the output log, sized to the viewport in console units. Modulate it to fade the whole console.</summary>
        public Control Root { get; private set; } = null!;
        public ConsoleUI Ui => _ui;
        /// <summary>Null unless <see cref="ConsoleSettings.bOutputLog"/> is on.</summary>
        public ConsoleOutputLog? OutputLog { get; private set; }
        public bool bIsOpen => _ui.Visible;
        public bool bIsOutputLogShowing => OutputLog?.bShowing ?? false;

        /// <summary>
        /// Restricts the console (panel and output log) to this rectangle, in the viewport's logical units, e.g. a
        /// panel area next to a small game window. Null = the whole viewport.
        /// </summary>
        public Rect2? LayoutArea
        {
            get => _layoutArea;
            set
            {
                if (_layoutArea == value) { return; }
                _layoutArea = value;
                ApplyLayout();
            }
        }

        private Rect2? _layoutArea;
        private ConsoleUI _ui = null!;
        private bool _bPauseTree = true;
        private float _layoutScale = 1f;
        private bool _bFitWindow = true;

        private readonly List<string> _history = new();
        private int _historyIndex = -1;
        private string _savedInput = "";

        private const int MaxHistory = 100;
        private const string HistoryPath = "user://console_history.json";

        public override void _Ready()
        {
            Instance = this;
            Layer = ConsoleSettings.Layer;
            ProcessMode = ProcessModeEnum.Always;
            _bPauseTree = ConsoleSettings.bPauseTree;
            _layoutScale = Mathf.Max(MinLayoutScale, ConsoleSettings.LayoutScale);
            _bFitWindow = ConsoleSettings.bFitWindow;

            CommandRegistry.ScanAssemblies();
            LoadHistory();

            // Root never takes the mouse itself: with the panel hidden the game must get every click.
            Root = new Control { Name = "Root", MouseFilter = Control.MouseFilterEnum.Ignore };
            AddChild(Root);

            // Added before the panel so it draws underneath it.
            if (ConsoleSettings.bOutputLog)
            {
                OutputLog = new ConsoleOutputLog { Name = "OutputLog", MaxLines = Mathf.Max(1, ConsoleSettings.OutputLogLines) };
                Root.AddChild(OutputLog);
            }

            _ui = new ConsoleUI { FilterContext = CommandContext.Game };
            Root.AddChild(_ui);
            _ui.Hide();

            GetViewport().SizeChanged += ApplyLayout;
            ApplyLayout();

            RunScriptFromCommandLine();
        }

        public override void _ExitTree()
        {
            GetViewport().SizeChanged -= ApplyLayout;
        }

        /// <summary>
        /// Sizes the console to the viewport. Its CanvasLayer is drawn in the viewport's logical units (after
        /// content scaling), so the panel follows <c>Window.ContentScaleFactor</c> by itself; the layer scale
        /// only applies <see cref="ConsoleSettings.LayoutScale"/>. A scaled layer no longer matches its parent
        /// rect, so the root is then sized by hand (anchors would fill only 1/scale of the window). With
        /// <see cref="LayoutArea"/> set, the same happens inside that rectangle.
        /// </summary>
        public void ApplyLayout()
        {
            if (Root == null) { return; }
            Rect2 area = _layoutArea ?? new Rect2(Vector2.Zero, GetViewport().GetVisibleRect().Size);
            float scale = _layoutScale;
            if (_bFitWindow && area.Size.X > 0 && area.Size.Y > 0)
            {
                float fit = Mathf.Min(area.Size.X * FitMargin / PanelSize.X, area.Size.Y * FitMargin / PanelSize.Y);
                scale = Mathf.Max(MinLayoutScale, Mathf.Min(scale, fit));
            }

            if (_layoutArea == null && Mathf.IsEqualApprox(scale, 1f))
            {
                // Unscaled and unrestricted: plain full-rect anchors, exactly the original layout.
                Scale = Vector2.One;
                Root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
                return;
            }

            Scale = new Vector2(scale, scale);
            Root.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            Root.Position = area.Position / scale;
            Root.Size = area.Size / scale;
        }

        public override void _Input(InputEvent @event)
        {
            if (@event is not InputEventKey key || !key.Pressed || key.Echo) { return; }

            bool toggle = InputMap.HasAction("dev_console_toggle")
                ? Input.IsActionJustPressed("dev_console_toggle")
                : key.Keycode == Key.Quoteleft;

            if (toggle)
            {
                if (_ui.Visible) { Close(); } else { Open(); }
                GetViewport().SetInputAsHandled();
                return;
            }

            if (!_ui.Visible) { return; }

            switch (key.Keycode)
            {
                case Key.Escape:
                    Close();
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Up when key.CtrlPressed:
                    NavigateHistory(-1);
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Down when key.CtrlPressed:
                    NavigateHistory(1);
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Up:
                    _ui.MoveSelection(-1);
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Down:
                    _ui.MoveSelection(1);
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Tab:
                    _ui.CommitSelection();
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.Enter:
                case Key.KpEnter:
                    _ui.TryExecuteOrCommit();
                    GetViewport().SetInputAsHandled();
                    return;
                case Key.C when key.CtrlPressed:
                    _ui.ClearInput();
                    GetViewport().SetInputAsHandled();
                    return;
            }

            bool isTextKey = key.Unicode != 0
                || key.Keycode == Key.Backspace
                || key.Keycode == Key.Delete
                || key.Keycode == Key.Left
                || key.Keycode == Key.Right
                || key.Keycode == Key.Home
                || key.Keycode == Key.End;

            if (!isTextKey) { GetViewport().SetInputAsHandled(); }
        }

        private void NavigateHistory(int delta)
        {
            if (_history.Count == 0) { return; }

            if (delta < 0) // Ctrl+Up — older
            {
                if (_historyIndex == -1)
                {
                    _savedInput = _ui.GetInput();
                    _historyIndex = _history.Count - 1;
                }
                else
                {
                    _historyIndex = Mathf.Max(0, _historyIndex - 1);
                }
                _ui.SetInput(_history[_historyIndex]);
            }
            else // Ctrl+Down — newer
            {
                if (_historyIndex == -1) { return; }
                _historyIndex++;
                if (_historyIndex >= _history.Count)
                {
                    _historyIndex = -1;
                    _ui.SetInput(_savedInput);
                }
                else
                {
                    _ui.SetInput(_history[_historyIndex]);
                }
            }
        }

        public void Open()
        {
            _historyIndex = -1;
            _savedInput = "";
            if (_bPauseTree) { GetTree().Paused = true; }
            OutputLog?.Dismiss();
            ApplyLayout();
            _ui.Show();
            _ui.FocusInput();
            Opened?.Invoke();
        }

        public void Close()
        {
            _ui.Hide();
            if (_bPauseTree) { GetTree().Paused = false; }
            Closed?.Invoke();
        }

        /// <summary>Hides the on-screen output log now (no-op when it is off).</summary>
        public void DismissOutputLog()
        {
            OutputLog?.Dismiss();
        }

        /// <summary>
        /// Prints a result line the way the console's own results are printed: <c>[Console] text</c> on stdout
        /// (stderr when <paramref name="bError"/>), plus the on-screen log and <see cref="OutputPrinted"/>.
        /// </summary>
        public void Print(string text, bool bError = false)
        {
            Emit($"[Console] {text}", text, bError);
        }

        private void Emit(string line, string shown, bool bError)
        {
            if (bError) { GD.PrintErr(line); } else { GD.Print(line); }
            OutputLog?.AddLine(shown, bError);
            OutputPrinted?.Invoke(shown, bError);
        }

        /// <summary>
        /// Runs a <c>;</c>-separated list of console lines on timers, as if typed: <c>"Gold.add 5;@4 Status;close"</c>.
        /// The first item runs after <paramref name="startDelaySeconds"/>, each next one <paramref name="stepSeconds"/>
        /// later. An item starting with <c>@seconds </c> runs at that time since the call instead (later items
        /// continue from there). <c>open</c> / <c>close</c> show and hide the console UI. Timers ignore pause and
        /// time scale. A game can call this with its own flag; <c>--console=...</c> on the command line (debug
        /// builds) does the same at startup.
        /// </summary>
        public void RunScript(string script, double startDelaySeconds = 1.5, double stepSeconds = 0.5)
        {
            double at = startDelaySeconds;
            foreach (string raw in script.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string item = raw.Trim();
                if (item.StartsWith('@'))
                {
                    int space = item.IndexOf(' ');
                    if (space > 1 && double.TryParse(item[1..space], NumberStyles.Float, CultureInfo.InvariantCulture, out double absolute))
                    {
                        at = absolute;
                        item = item[(space + 1)..].Trim();
                    }
                }
                if (item.Length == 0) { continue; }

                string command = item;
                SceneTreeTimer timer = GetTree().CreateTimer(at, processAlways: true, processInPhysics: false, ignoreTimeScale: true);
                timer.Timeout += () => RunScriptItem(command);
                at += stepSeconds;
            }
        }

        private void RunScriptItem(string command)
        {
            GD.Print($"[ConsoleScript] > {command}");
            switch (command)
            {
                case "open":
                    if (!bIsOpen) { Open(); }
                    break;
                case "close":
                    if (bIsOpen) { Close(); }
                    break;
                default:
                    ExecuteRaw(command);
                    break;
            }
        }

        // Debug builds only: a shipped game should not run commands handed to it on the command line.
        private void RunScriptFromCommandLine()
        {
            if (!OS.IsDebugBuild()) { return; }
            foreach (string arg in OS.GetCmdlineUserArgs().Concat(OS.GetCmdlineArgs()))
            {
                if (arg.StartsWith(ScriptArg))
                {
                    RunScript(arg[ScriptArg.Length..]);
                    return;
                }
            }
        }

        private void SaveHistory()
        {
            // Fully qualified: with .NET implicit usings, FileAccess is also System.IO.FileAccess.
            using Godot.FileAccess? file = Godot.FileAccess.Open(HistoryPath, Godot.FileAccess.ModeFlags.Write);
            if (file == null) { return; }
            file.StoreString(Json.Stringify(_history.ToArray()));
        }

        private void LoadHistory()
        {
            if (!Godot.FileAccess.FileExists(HistoryPath)) { return; }
            using Godot.FileAccess? file = Godot.FileAccess.Open(HistoryPath, Godot.FileAccess.ModeFlags.Read);
            if (file == null) { return; }
            Godot.Collections.Array parsed = Json.ParseString(file.GetAsText()).AsGodotArray();
            foreach (Godot.Variant entry in parsed)
            {
                _history.Add(entry.AsString());
            }
        }

        public void ExecuteRaw(string input)
        {
            string trimmed = input.Trim();
            if (string.IsNullOrEmpty(trimmed)) { return; }

            if (_history.Count == 0 || _history[^1] != trimmed)
            {
                _history.Add(trimmed);
                if (_history.Count > MaxHistory) { _history.RemoveAt(0); }
                SaveHistory();
            }

            string[] parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string commandQuery = parts[0];
            string[] args = parts.Skip(1).ToArray();

            List<CommandEntry> results = CommandRegistry.QueryForContext(commandQuery, CommandContext.Game);
            if (results.Count == 0)
            {
                Print($"Unknown command: {commandQuery}");
                return;
            }

            CommandEntry cmd = results.Find(c => c.Name.ToLowerInvariant() == commandQuery.ToLowerInvariant())
                      ?? results[0];

            if (cmd.InstanceMethod != null)
            {
                List<Node> matches = CommandRegistry.FindNodesOfType(GetTree().Root, cmd.TargetType!);
                if (matches.Count == 0)
                {
                    Print($"{cmd.Name}: no instances found.");
                    return;
                }
                foreach (Node node in matches)
                {
                    try
                    {
                        object?[] converted = CommandRegistry.ConvertArgs(args, cmd.InstanceMethod.GetParameters());
                        object? result = cmd.InstanceMethod.Invoke(node, converted);
                        string? output = result?.ToString();
                        string line = string.IsNullOrEmpty(output) ? $"[{node.Name}] ok" : $"[{node.Name}] {output}";
                        Emit(line, line, false);
                    }
                    catch (Exception e)
                    {
                        string msg = e.InnerException?.Message ?? e.Message;
                        string line = $"[{node.Name}] Error: {msg}";
                        Emit(line, line, true);
                    }
                }
            }
            else
            {
                try
                {
                    string? output = cmd.Invoke(args);
                    if (!string.IsNullOrEmpty(output))
                    {
                        Print(output);
                    }
                }
                catch (Exception e)
                {
                    string msg = e.InnerException?.Message ?? e.Message;
                    Print($"Error: {msg}", true);
                }
            }
        }

    }
}
