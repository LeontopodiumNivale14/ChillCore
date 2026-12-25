using ChillCore.Logging;
using System.Collections.Generic;

namespace ChillCore.Automation;

// Everything that gets things into the queue. Enqueue (goes to the back), Insert (goes to the front), delays, and stacks

public partial class TaskManager
{
    #region Enqueue
    public void Enqueue(Func<bool?> func, string taskName, TaskManagerConfiguration? configuration = null) => EnqueueTask(new(func, taskName, configuration));
    public void Enqueue(Func<bool?> func, TaskManagerConfiguration? configuration = null) => EnqueueTask(new(func, configuration));
    public void Enqueue(Func<bool> func, string taskName, TaskManagerConfiguration? configuration = null) => EnqueueTask(new(func, taskName, configuration));
    public void Enqueue(Func<bool> func, TaskManagerConfiguration? configuration = null) => EnqueueTask(new(func, configuration));
    public void Enqueue(Action action, string taskName, TaskManagerConfiguration? configuration = null) => EnqueueTask(new(action, taskName, configuration));
    public void Enqueue(Action action, TaskManagerConfiguration? configuration = null) => EnqueueTask(new(action, configuration));

    public void EnqueueTask(TaskManagerTask task) => EnqueueMulti(task);

    /// <summary>Adds tasks to the end of the queue, in the order you gave them</summary>
    public void EnqueueMulti(params TaskManagerTask?[] tasks)
    {
        foreach (var task in tasks)
        {
            if (task == null) continue;
            var target = Stack.Count > 0 ? Stack[^1].Tasks : Tasks;
            Log($"{(Stack.Count > 0 ? "(stack) " : "")}Enqueued task {task}", task.Configuration?.ShowDebug ?? DefaultConfiguration.ShowDebug!.Value);
            target.Add(task);
        }
    }
    #endregion

    #region Insert
    // Insert just puts ONE task at the front. If you want to throw a couple in and have them stay in order, use InsertMulti
    public void Insert(Func<bool?> func, string taskName, TaskManagerConfiguration? configuration = null) => InsertTask(new(func, taskName, configuration));
    public void Insert(Func<bool?> func, TaskManagerConfiguration? configuration = null) => InsertTask(new(func, configuration));
    public void Insert(Func<bool> func, string taskName, TaskManagerConfiguration? configuration = null) => InsertTask(new(func, taskName, configuration));
    public void Insert(Func<bool> func, TaskManagerConfiguration? configuration = null) => InsertTask(new(func, configuration));
    public void Insert(Action action, string taskName, TaskManagerConfiguration? configuration = null) => InsertTask(new(action, taskName, configuration));
    public void Insert(Action action, TaskManagerConfiguration? configuration = null) => InsertTask(new(action, configuration));

    public void InsertTask(TaskManagerTask task) => InsertMulti(task);

    /// <summary>Adds tasks to the front of the queue, and keeps them in the same order</summary>
    public void InsertMulti(params TaskManagerTask?[] tasks)
    {
        for (var i = tasks.Length - 1; i >= 0; i--)
        {
            var task = tasks[i];
            if (task == null) continue;
            var target = Stack.Count > 0 ? Stack[^1].Tasks : Tasks;
            Log($"{(Stack.Count > 0 ? "(stack) " : "")}Inserted task {task}", task.Configuration?.ShowDebug ?? DefaultConfiguration.ShowDebug!.Value);
            target.Insert(0, task);
        }
    }
    #endregion

    #region Delay
    /// <summary>Adds a wait to the queue. <paramref name="isFrame"/> => counts in frames instead of ms</summary>
    public void EnqueueDelay(int ms, bool isFrame = false, TaskManagerConfiguration? configuration = null)
        => EnqueueTask(isFrame ? new FrameDelayTask(ms, configuration) : new DelayTask(ms, configuration));

    /// <summary>Same thing, but the wait goes to the front of the queue</summary>
    public void InsertDelay(int ms, bool isFrame = false, TaskManagerConfiguration? configuration = null)
        => InsertTask(isFrame ? new FrameDelayTask(ms, configuration) : new DelayTask(ms, configuration));

    /// <summary>Same as <see cref="EnqueueDelay"/>. Only here so anything that was using the old ECommons task manager still compiles</summary>
    public void DelayNext(string _, int ms, bool isFrame = false) => EnqueueDelay(ms, isFrame);
    /// <inheritdoc cref="DelayNext(string, int, bool)"/>
    public void DelayNext(int ms, bool isFrame = false) => EnqueueDelay(ms, isFrame);
    #endregion

    #region Stack
    public sealed record StackDetails(string Name)
    {
        public List<TaskManagerTask> Tasks { get; } = [];
    }

    /// <summary>
    /// Temporary spot to hold tasks. While you're inside of <see cref="EnqueueStack(string?, Action)"/> / <see cref="InsertStack(string?, Action)"/>, <br></br>
    /// anything you Enqueue/Insert goes in here first, and then it all gets added to the actual queue at once
    /// </summary>
    public List<StackDetails> Stack { get; } = [];
    public bool IsStackActive => Stack.Count > 0;

    /// <summary>Runs <paramref name="executeAction"/>, grabs every task that it queues up, then adds all of them to the end</summary>
    public void EnqueueStack(Action executeAction) => EnqueueStack(null, executeAction);
    public void EnqueueStack(string? name, Action executeAction)
    {
        if (CollectStack(name, executeAction) is { } stack)
            EnqueueMulti([.. stack]);
    }

    /// <summary>Runs <paramref name="executeAction"/>, grabs every task that it queues up, then puts all of them at the front</summary>
    public void InsertStack(Action executeAction) => InsertStack(null, executeAction);
    public void InsertStack(string? name, Action executeAction)
    {
        if (CollectStack(name, executeAction) is { } stack)
            InsertMulti([.. stack]);
    }

    private List<TaskManagerTask>? CollectStack(string? name, Action executeAction)
    {
        var details = new StackDetails(name ?? "Unnamed stack");
        Stack.Add(details);
        try
        {
            executeAction();
        }
        catch (Exception e)
        {
            e.Log();
            Stack.Remove(details);
            return null;
        }
        Stack.Remove(details);
        foreach (var item in details.Tasks)
            item.Name = $"[Stack ({details.Tasks.Count}): {details.Name}] {item.Name}";
        return details.Tasks;
    }
    #endregion
}
