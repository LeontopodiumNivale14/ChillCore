using ChillCore.Gui.ImGuiTable;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using System.Collections.Generic;
using static ChillCore.Logging.IceLogging;

namespace ChillCore.Gui.Panels;

/// <summary>Everything that's been logged through <see cref="Logging.IceLogging"/>. Has copy/clear buttons, and you can filter each column</summary>
public static class LogPanel
{
    private static LogTable? _table;

    /// <summary>Draws in whatever window/child you're currently in</summary>
    public static void Draw()
    {
        if (ImGui.Button("Copy Logs"))
            LogSystem.CopyToClipboard();
        ImGui.SameLine();
        if (ImGui.Button("Clear"))
            LogSystem.Clear();

        using var child = ImRaii.Child("ChillCore Log Table", new Vector2(-1, -1), false);
        if (!child.Success)
            return;

        // Have to make this here and not up top, since it needs a font to be able to measure the columns
        _table ??= new LogTable();
        _table.Reload();
        _table.Draw();
    }
}

public sealed class LogTable : Table<LogEntry>
{
    private int _lastSeenVersion = -1;

    public LogTable()
    {
        Id = "LogTable_V2";
        Columns = [new TimeColumn(), new CountColumn(), new LevelColumn(), new CategoryColumn(), new MessageColumn()];
        Sortable = true;
        Flags |= ImGuiTableFlags.Resizable | ImGuiTableFlags.SizingStretchProp;
    }

    public override void LoadRows()
    {
        Rows.Clear();
        Rows.AddRange(LogSystem.Snapshot());
    }

    /// <summary>
    /// Only rebuilds the rows if a log was added or they were cleared <br></br>
    /// The repeat counts still update live though, since the rows are using the same LogEntry
    /// </summary>
    public void Reload()
    {
        if (_lastSeenVersion == LogSystem.Version)
            return;

        _lastSeenVersion = LogSystem.Version;
        LoadRows();
        RowsLoaded = true;
        IsFilterDirty = true;
        IsSortDirty = true;
    }

    /// <summary>
    /// Column width that fits the header (label/filter box + sort arrow) AND the widest thing in the column <br></br>
    /// Table already multiplies by GlobalScale, and so does CalcTextSize... so need to divide it back out here
    /// </summary>
    private static float FitWidth(string header, float contentWidth)
    {
        var style = ImGui.GetStyle();
        var headerWidth = ImGui.CalcTextSize(header).X + style.FramePadding.X * 2 + Table.ArrowWidth * ImGuiHelpers.GlobalScale + style.ItemInnerSpacing.X;
        return MathF.Max(headerWidth, contentWidth) / ImGuiHelpers.GlobalScale;
    }

    private sealed class TimeColumn : Column<LogEntry>
    {
        public TimeColumn()
        {
            Label = "Time";
            // Repeated logs show up as "time - time", which is 3 separate items on the sameline. So need to add the spacing between them
            var content = ImGui.CalcTextSize("00:00:00").X * 2 + ImGui.CalcTextSize("-").X + ImGui.GetStyle().ItemSpacing.X * 2;
            Width = FitWidth(Label, content);
            Flags = ImGuiTableColumnFlags.WidthFixed;
        }

        public override int Compare(LogEntry lhs, LogEntry rhs) => lhs.LastOccurrence.CompareTo(rhs.LastOccurrence);

        public override void DrawColumn(LogEntry row)
        {
            ImGui.TextUnformatted($"{row.Timestamp:HH:mm:ss}");
            if (!row.IsRepeating)
                return;

            ImGui.SameLine();
            ImGui.TextDisabled("-");
            ImGui.SameLine();
            ImGui.TextUnformatted($"{row.LastOccurrence:HH:mm:ss}");
        }
    }

    private sealed class CountColumn : ColumnNumber<LogEntry>
    {
        public CountColumn()
        {
            Label = "Count";
            Width = FitWidth(Label, ImGui.CalcTextSize("x0000").X);
            Flags = ImGuiTableColumnFlags.WidthFixed;
        }

        public override int ToValue(LogEntry row) => row.Count;

        public override void DrawColumn(LogEntry row)
        {
            if (row.IsRepeating)
                IceGui.Text(new Vector4(1, 0.5f, 0, 1), $"x{row.Count}");
            else
                ImGui.TextDisabled("1");
        }
    }

    private sealed class LevelColumn : ColumnFlags<LogLevel, LogEntry>
    {
        private LogLevel _filterValue;

        public LevelColumn()
        {
            Label = "Level";
            Width = FitWidth(Label, Enum.GetNames<LogLevel>().Max(x => ImGui.CalcTextSize(x).X));
            AllFlags = Enum.GetValues<LogLevel>().Aggregate((a, b) => a | b);
            _filterValue = AllFlags;
            Flags = ImGuiTableColumnFlags.WidthFixed;
        }

        public override LogLevel FilterValue => _filterValue;

        public override void SetValue(LogLevel value, bool enable)
        {
            if (enable)
                _filterValue |= value;
            else
                _filterValue &= ~value;
        }

        public override bool ShouldShow(LogEntry row) => _filterValue.HasFlag(row.Level);

        public override int Compare(LogEntry lhs, LogEntry rhs) => lhs.Level.CompareTo(rhs.Level);

        public override void DrawColumn(LogEntry row)
        {
            var color = row.Level switch
            {
                LogLevel.Error => new Vector4(1, 0, 0, 1),
                LogLevel.Warning => new Vector4(1, 1, 0, 1),
                LogLevel.Info => new Vector4(0, 1, 1, 1),
                _ => new Vector4(0.7f, 0.7f, 0.7f, 1),
            };
            IceGui.Text(color, row.Level.ToString());
        }
    }

    private sealed class CategoryColumn : ColumnString<LogEntry>
    {
        public CategoryColumn()
        {
            Label = "Category";
            Flags = ImGuiTableColumnFlags.WidthFixed;
        }

        public override string ToName(LogEntry row) => row.Category ?? "";
        public override void DrawColumn(LogEntry row) => ImGui.TextUnformatted(ToName(row));
    }

    private sealed class MessageColumn : ColumnString<LogEntry>
    {
        public MessageColumn()
        {
            Label = "Message";
            Flags = ImGuiTableColumnFlags.WidthStretch;
        }

        public override string ToName(LogEntry row) => row.Message;
        public override void DrawColumn(LogEntry row) => ImGui.TextUnformatted(row.Message);
    }
}
