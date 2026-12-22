#nullable enable
using Moonbreak.Core;

namespace Moonbreak
{
    /// <summary>
    /// The console's ProjectSettings (<c>moonbreak/console/*</c>). Defaults reproduce the original behaviour,
    /// so a project that never touches them sees no change. plugin.gd registers the same names and defaults
    /// in the editor so they show up under Project Settings; at runtime missing entries fall back to the
    /// defaults here, which is why both lists must stay in sync. Reading goes through Moonbreak Core's
    /// <see cref="MoonbreakSettings"/>.
    /// </summary>
    public static class ConsoleSettings
    {
        public const string PauseTreeKey = "moonbreak/console/pause_tree";
        public const string LayerKey = "moonbreak/console/layer";
        public const string LayoutScaleKey = "moonbreak/console/layout_scale";
        public const string FitWindowKey = "moonbreak/console/fit_window";
        public const string OutputLogKey = "moonbreak/console/output_log";
        public const string OutputLogLinesKey = "moonbreak/console/output_log_lines";

        /// <summary>Pause the scene tree while the console is open. Off for games whose clocks must keep running.</summary>
        public static bool bPauseTree => MoonbreakSettings.GetBool(PauseTreeKey, true);

        /// <summary>CanvasLayer of the console. Raise it when the game draws its own layers at or above 128.</summary>
        public static int Layer => MoonbreakSettings.GetInt(LayerKey, 128);

        /// <summary>
        /// Canvas scale of the console. The console lives in the viewport's logical (content-scaled) units, so
        /// it already grows with <c>Window.ContentScaleFactor</c>; this picks how big one console pixel is in
        /// those units. 1 = the 700x440 panel is 700x440 logical pixels. A pixel-art game rendered at a small
        /// logical size with a large integer content scale wants a value below 1.
        /// </summary>
        public static float LayoutScale => MoonbreakSettings.GetFloat(LayoutScaleKey, 1.0f);

        /// <summary>Shrink the panel below <see cref="LayoutScale"/> when the window is too small to hold it.</summary>
        public static bool bFitWindow => MoonbreakSettings.GetBool(FitWindowKey, true);

        /// <summary>Show command results in a small on-screen log that fades out (otherwise stdout only).</summary>
        public static bool bOutputLog => MoonbreakSettings.GetBool(OutputLogKey, false);

        /// <summary>How many result lines the on-screen log keeps.</summary>
        public static int OutputLogLines => MoonbreakSettings.GetInt(OutputLogLinesKey, 16);
    }
}
