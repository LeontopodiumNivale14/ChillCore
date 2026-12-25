using Dalamud.Interface.Utility;
using System.Collections.Generic;

namespace ChillCore.Gui.Windows;

public abstract partial class IceTabWindow<TTab>
{
    // ---- Things to tweak if the animations feel off ----
    private const float IndicatorSpeed = 16f;       // higher = snappier
    private const float TransitionDuration = 0.18f; // seconds
    private const float TransitionSlidePx = 14f;    // gets scaled by GlobalScale

    #region Sliding sidebar indicator

    // If the sliding box is currently the one showing what's selected, then the tabs don't need to draw it themselves
    private bool _indicatorOwnsSelection;

    // Where each tab was last frame. It's relative to the list, that way scrolling doesn't mess it up
    private readonly Dictionary<TTab, (Vector2 Min, Vector2 Max)> _tabRects = [];
    private bool _indInit;
    private float _indAlpha;
    private Vector2 _indMin;
    private Vector2 _indMax;

    // Same thing, but where it is on screen. The icons use this to know how much of the box is on top of them
    private Vector2 _indScreenMin;
    private Vector2 _indScreenMax;

    private void RecordTabRect(TTab tab, Vector2 origin, bool fullWidth, float width, float padY)
    {
        var min = ImGui.GetItemRectMin() - origin;
        var max = ImGui.GetItemRectMax() - origin;

        min.Y -= padY;
        max.Y += padY;

        if (fullWidth)
        {
            min.X = 0f;
            max.X = width;
        }

        _tabRects[tab] = (min, max);
    }

    private void UpdateAndDrawIndicator(Vector2 origin, bool compact)
    {
        _indicatorOwnsSelection = false;

        if (!IceUi.Config.Animations_Enabled)
        {
            // Tabs are handling it themselves here. Resetting it so when it gets turned back on it just shows up
            // instead of flying in from wherever it was last
            _indInit = false;
            return;
        }

        var k = 1f - MathF.Exp(-IndicatorSpeed * ImGui.GetIO().DeltaTime);
        var hasTarget = _tabRects.TryGetValue(SelectedTab, out var target);

        _indAlpha += ((hasTarget ? 1f : 0f) - _indAlpha) * k;

        if (hasTarget)
        {
            // First time showing it (or coming back from the footer tab), so just show up in place and not fly across the whole sidebar
            if (!_indInit || _indAlpha < 0.05f)
            {
                _indMin = target.Min;
                _indMax = target.Max;

                if (!_indInit)
                {
                    _indAlpha = 1f;
                    _indInit = true;
                }
            }
            else
            {
                _indMin = Vector2.Lerp(_indMin, target.Min, k);
                _indMax = Vector2.Lerp(_indMax, target.Max, k);
            }
        }

        // Tabs only let the box take over if the selected tab is actually in this list
        _indicatorOwnsSelection = hasTarget;

        var min = _indScreenMin = origin + _indMin;
        var max = _indScreenMax = origin + _indMax;

        if (_indAlpha < 0.01f)
            return;

        var drawList = ImGui.GetWindowDrawList();
        var rounding = ImGui.GetStyle().FrameRounding;
        var accent = ImGui.GetColorU32(Fade(Theme_Colors.Accent, _indAlpha));

        if (compact)
        {
            drawList.AddRectFilled(min, max, ImGui.GetColorU32(Fade(CompactSelectedFill, _indAlpha)), rounding);
            drawList.AddRect(min, max, accent, rounding, ImDrawFlags.None, 1.5f);
            return;
        }

        var rowFill = ImGui.GetStyle().Colors[(int)ImGuiCol.HeaderActive];
        drawList.AddRectFilled(min, max, ImGui.GetColorU32(Fade(rowFill, _indAlpha)), rounding);
        drawList.AddRectFilled(min, new Vector2(min.X + 4f * ImGuiHelpers.GlobalScale, max.Y), accent);
    }

    private static Vector4 Fade(Vector4 c, float a) => c with { W = c.W * a };

    #endregion

    #region Tab content transition

    private TTab? _shownTab;
    private double _transitionStart;

    // How far along it is, 0 -> 1. 1 means it's done, so just draw like normal
    private float GetTransitionProgress(TTab selected)
    {
        // First frame, nothing to animate from yet
        if (_shownTab is not { } shown)
        {
            _shownTab = selected;
            return 1f;
        }

        // Still need to keep track of this while it's off, otherwise turning it back on replays an old tab swap
        if (!EqualityComparer<TTab>.Default.Equals(shown, selected))
        {
            _shownTab = selected;
            _transitionStart = ImGui.GetTime();
        }

        if (!IceUi.Config.Animations_Enabled)
            return 1f;

        var t = (float)((ImGui.GetTime() - _transitionStart) / TransitionDuration);
        if (t >= 1f)
            return 1f;

        // Starts fast, slows down at the end
        var inv = 1f - MathF.Max(0f, t);
        return 1f - inv * inv * inv;
    }

    #endregion
}
