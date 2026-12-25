using FFXIVClientStructs.FFXIV.Client.System.Framework;
using System.Reflection;

namespace ChillCore.Automation;

// Ported from ECommons' NeoTaskManager (MIT, NightmareXIV).

/// <summary>
/// One single thing for the <see cref="TaskManager"/> to do. It runs every framework tick until it returns: <br></br>
/// <c>true</c> = done, go to the next one. <c>false</c> = not yet, try again next tick. <c>null</c> = stop here and clear the queue
/// </summary>
public class TaskManagerTask
{
    public string Name { get; set; }
    public string Location { get; init; }
    public Func<bool?> Function { get; init; }
    public TaskManagerConfiguration? Configuration { get; init; }

    public TaskManagerTask(Func<bool?> function, TaskManagerConfiguration? configuration = null)
        : this(function, function.GetMethodInfo().Name, configuration) { }

    public TaskManagerTask(Func<bool> function, TaskManagerConfiguration? configuration = null)
        : this(function, function.GetMethodInfo().Name, configuration) { }

    public TaskManagerTask(Action action, TaskManagerConfiguration? configuration = null)
        : this(action, action.GetMethodInfo().Name, configuration) { }

    public TaskManagerTask(Func<bool?> function, string taskName, TaskManagerConfiguration? configuration = null)
    {
        Function = function;
        Configuration = configuration;
        Name = taskName;
        Location = function.GetMethodInfo().DeclaringType?.Name ?? "";
    }

    public TaskManagerTask(Func<bool> function, string taskName, TaskManagerConfiguration? configuration = null)
    {
        Function = () => function();
        Configuration = configuration;
        Name = taskName;
        Location = function.GetMethodInfo().DeclaringType?.Name ?? "";
    }

    public TaskManagerTask(Action action, string taskName, TaskManagerConfiguration? configuration = null)
    {
        Function = () =>
        {
            action();
            return true;
        };
        Configuration = configuration;
        Name = taskName;
        Location = action.GetMethodInfo().DeclaringType?.Name ?? "";
    }

    public override string ToString() => $"{Name}@{Location}";
}

public class TaskTimeoutException : Exception;

/// <summary>Waits for however many ms. If it somehow times out, it doesn't take the whole queue with it</summary>
public class DelayTask
{
    private long? StopAt;
    internal TaskManagerTask Task;

    public DelayTask(int ms, TaskManagerConfiguration? configuration = null)
    {
        var config = new TaskManagerConfiguration(timeLimitMS: ms * 2 + 5000, abortOnTimeout: false).With(configuration, configuration != null);
        Task = new((Func<bool?>)(() =>
        {
            StopAt ??= Environment.TickCount64 + ms;
            return Environment.TickCount64 >= StopAt;
        }), $"Delay ({ms}ms)", config);
    }

    public static implicit operator TaskManagerTask(DelayTask task) => task.Task;
}

/// <summary>Waits for however many frames</summary>
public unsafe class FrameDelayTask
{
    private long? StopAt;
    internal TaskManagerTask Task;

    public FrameDelayTask(int frames, TaskManagerConfiguration? configuration = null)
    {
        var config = new TaskManagerConfiguration(abortOnTimeout: false).With(configuration, configuration != null);
        Task = new((Func<bool?>)(() =>
        {
            StopAt ??= Framework.Instance()->FrameCounter + frames;
            return Framework.Instance()->FrameCounter >= StopAt;
        }), $"Delay ({frames} frames)", config);
    }

    public static implicit operator TaskManagerTask(FrameDelayTask task) => task.Task;
}
