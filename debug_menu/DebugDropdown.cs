#nullable enable
using Godot;

namespace Moonbreak
{
    /// <summary>
    /// Floats a debug-row suggestion list under its search field as an overlay. The ItemList lives inside
    /// the row's VBox, so left alone it takes layout space and shoves every row below it down; this pulls it
    /// out of the container's layout and draws it above the rest of the menu (and out of clipping panels).
    /// </summary>
    public static class DebugDropdown
    {
        private const float ListHeight = 90f;
        private const double CloseGraceSeconds = 0.4;

        public static void Place(ItemList list, Control anchor)
        {
            if (!list.Visible)
            {
                return;
            }

            // TopLevel alone isn't enough: the list is still a descendant of the row's ScrollContainer and
            // Panel, which clip mouse picking to their rects — so the part of the list hanging outside them
            // doesn't receive clicks and the press falls through to the world. Hoist it to the menu's
            // CanvasLayer once, where nothing clips it.
            if (list.GetParent() is not CanvasLayer)
            {
                Node? layer = list;
                while (layer != null && layer is not CanvasLayer)
                {
                    layer = layer.GetParent();
                }
                if (layer != null)
                {
                    list.Reparent(layer, keepGlobalTransform: false);
                }
            }
            list.ZIndex = 10;
            list.GlobalPosition = anchor.GlobalPosition + new Vector2(0f, anchor.Size.Y);
            list.Size = new Vector2(anchor.Size.X, ListHeight);
        }

        /// <summary>
        /// Closes the list a beat after a pick instead of instantly. ItemList fires ItemSelected on the
        /// press, so hiding right there leaves nothing under the cursor for a fast second click (a
        /// double-click, or re-picking) — that press falls through the GUI to the game. A short grace keeps
        /// the list absorbing those clicks.
        /// </summary>
        public static void CloseSoon(ItemList list)
        {
            SceneTreeTimer timer = list.GetTree().CreateTimer(CloseGraceSeconds);
            timer.Timeout += () =>
            {
                if (GodotObject.IsInstanceValid(list))
                {
                    list.Visible = false;
                }
            };
        }
    }
}
