using Dalamud.Interface.Utility;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace ChillCore.Gui;

// Ported from ECommons (MIT, NightmareXIV): ImGuiEx.RealtimeDragDrop, ImGuiDragDrop, GradientColor

public static partial class IceGui
{
    /// <summary>
    /// Drag-to-reorder rows in a table, moving the item live while you drag.
    /// Usage:
    ///  1. Begin() before the table
    ///  2. NextRow() at the start of each row (first column)
    ///  3. DrawButtonDummy(...) where the drag handle should be
    ///  4. End() after the table
    ///  Optional: SetRowColor(id) right after TableNextRow to highlight the dragged row.
    /// </summary>
    public class RealtimeDragDrop<T>(string dragDropId, Func<T, string> getUniqueId, bool smallButton = false)
    {
        private readonly List<(Vector2 RowPos, Vector2 ButtonPos, Action BeginDraw, Action AcceptDraw)> MoveCommands = [];
        private Vector2 InitialDragDropCurpos;
        private Vector2 ButtonDragDropCurpos;
        private readonly string DragDropID = dragDropId;
        private string? CurrentDrag = null;
        private readonly Func<T, string> GetUniqueId = getUniqueId;
        private readonly bool Small = smallButton;

        /// <summary>Step 1. Call before the table begins.</summary>
        public void Begin() => MoveCommands.Clear();

        /// <summary>Step 2. Call at the beginning of each row (first column). Just stores the cursor.</summary>
        public void NextRow() => InitialDragDropCurpos = ImGui.GetCursorPos();

        /// <summary>Step 3. Call where you want the drag handle.</summary>
        public void DrawButtonDummy(T item, IList<T> list, int targetPosition)
            => DrawButtonDummy(GetUniqueId(item), list, targetPosition);

        /// <inheritdoc cref="DrawButtonDummy(T, IList{T}, int)"/>
        public void DrawButtonDummy(string uniqueId, IList<T> list, int targetPosition)
            => DrawButtonDummy(uniqueId, x => GenericHelpers.MoveItemToPosition(list, s => GetUniqueId(s) == x, targetPosition));

        /// <inheritdoc cref="DrawButtonDummy(T, IList{T}, int)"/>
        public void DrawButtonDummy(string uniqueId, Action<string> onAcceptDragDropPayload)
        {
            ImGui.PushFont(UiBuilder.IconFont);
            ButtonDragDropCurpos = ImGui.GetCursorPos();
            var size = ImGuiHelpers.GetButtonSize(FontAwesomeIcon.ArrowsUpDownLeftRight.ToIconString());
            if (Small) size = size with { Y = ImGui.CalcTextSize(FontAwesomeIcon.ArrowsUpDownLeftRight.ToIconString()).Y };
            ImGui.Dummy(size);
            ImGui.PopFont();
            EndRow(uniqueId, onAcceptDragDropPayload);
        }

        public uint HighlightColor => ImGui.GetColorU32(GradientColor.Get(IceColor.Green, IceColor.Green with { W = IceColor.Green.W / 4 }, 500));

        /// <summary>Call after TableNextRow to color the row being moved. Returns whether it's the dragged row.</summary>
        public bool SetRowColor(string uniqueId, bool setColor = true)
        {
            if (CurrentDrag != uniqueId) return false;
            if (setColor)
            {
                var col = HighlightColor;
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, col);
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, col);
                ImGui.TableSetBgColor(ImGuiTableBgTarget.CellBg, col);
            }
            return true;
        }

        /// <inheritdoc cref="SetRowColor(string, bool)"/>
        public bool SetRowColor(T element, bool setColor = true) => SetRowColor(GetUniqueId(element), setColor);

        private void EndRow(string uniqueId, Action<string> onAcceptDragDropPayload)
        {
            MoveCommands.Add((InitialDragDropCurpos, ButtonDragDropCurpos, SourceAction, TargetAction));

            void SourceAction()
            {
                ImGui.PushFont(UiBuilder.IconFont);
                var btxt = $"{FontAwesomeIcon.ArrowsUpDownLeftRight.ToIconString()}##{DragDropID}Move{uniqueId}";
                if (Small) ImGui.SmallButton(btxt);
                else ImGui.Button(btxt);
                ImGui.PopFont();
                if (ImGui.IsItemHovered())
                    ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);
                if (ImGui.BeginDragDropSource(ImGuiDragDropFlags.SourceNoPreviewTooltip))
                {
                    ImGuiDragDrop.SetDragDropPayload(DragDropID, uniqueId);
                    CurrentDrag = uniqueId;
                    ImGui.EndDragDropSource();
                }
                else if (CurrentDrag == uniqueId)
                {
                    CurrentDrag = null;
                }
            }

            void TargetAction()
            {
                if (ImGui.BeginDragDropTarget())
                {
                    if (ImGuiDragDrop.AcceptDragDropPayload(DragDropID, out var payload, ImGuiDragDropFlags.AcceptBeforeDelivery | ImGuiDragDropFlags.AcceptNoDrawDefaultRect))
                        onAcceptDragDropPayload(payload);
                    ImGui.EndDragDropTarget();
                }
            }
        }

        public bool AcceptPayload([NotNullWhen(true)] out string? uniqueId, ImGuiDragDropFlags flags = ImGuiDragDropFlags.None)
        {
            uniqueId = null;
            if (ImGui.BeginDragDropTarget())
            {
                if (ImGuiDragDrop.AcceptDragDropPayload(DragDropID, out var payload, flags))
                    uniqueId = payload;
                ImGui.EndDragDropTarget();
            }
            return uniqueId != null;
        }

        /// <summary>Step 4. Call outside of the table.</summary>
        /// <param name="numRows">How many lines tall your tallest row is.</param>
        public void End(int numRows = 1)
        {
            var cur = ImGui.GetCursorPos();
            foreach (var x in MoveCommands)
            {
                ImGui.SetCursorPos(x.ButtonPos);
                x.BeginDraw();
                x.AcceptDraw();
                ImGui.SetCursorPos(x.RowPos);
                var height = ImGui.GetFrameHeight() * numRows + ImGui.GetStyle().ItemInnerSpacing.Y - numRows;
                ImGui.Dummy(new Vector2(ImGui.GetContentRegionAvail().X, height));
                x.AcceptDraw();
            }
            ImGui.SetCursorPos(cur);
        }
    }
}

/// <summary>String payload helpers for ImGui drag and drop.</summary>
public static unsafe class ImGuiDragDrop
{
    public static void SetDragDropPayload(string type, string data, ImGuiCond cond = 0)
    {
        Span<byte> utf8Bytes = stackalloc byte[Encoding.UTF8.GetByteCount(data)];
        Encoding.UTF8.GetBytes(data, utf8Bytes);
        ImGui.SetDragDropPayload(type, (ReadOnlySpan<byte>)utf8Bytes, cond);
    }

    public static bool AcceptDragDropPayload(string type, [NotNullWhen(true)] out string? payload, ImGuiDragDropFlags flags = ImGuiDragDropFlags.None)
    {
        var pload = ImGui.AcceptDragDropPayload(type, flags);
        payload = pload.IsNull ? null : Encoding.UTF8.GetString((byte*)pload.Data, pload.DataSize);
        return payload != null;
    }
}

/// <summary>Color that pulses between two colors over time.</summary>
public static class GradientColor
{
    public static Vector4 Get(Vector4 start, Vector4 end, int milliseconds = 1000)
    {
        var delta = (end - start) / milliseconds;
        var time = Environment.TickCount64 % (milliseconds * 2);
        return time < milliseconds
            ? start + delta * (time % milliseconds)
            : end - delta * (time % milliseconds);
    }
}
