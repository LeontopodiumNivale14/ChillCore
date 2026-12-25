using ChillCore.Logging;
using ChillCore.Services;
using System.Collections.Generic;

namespace ChillCore.Automation;

// Ported from ECommons' NeoTaskManager (MIT, NightmareXIV).
//
// It's a queue of small functions. Runs one every framework tick, and doesn't move on until that one says it's done
//   var tm = new TaskManager(new(timeLimitMS: 60000, showDebug: true));
//   tm.Enqueue(() => TargetNpc());               // true = done, false = try again next tick
//   tm.EnqueueDelay(500);
//   tm.Enqueue(() => Interact(), "Interact");     // gave it a name, so it shows up in the debug logs
//   tm.Abort();                                   // clears out everything
// You don't need to clean these up yourself, ChillCoreMain.Dispose() gets all of them

public partial class TaskManager : IDisposable
{
    private static readonly List<TaskManager> Instances = [];
    internal static void DisposeAll()
    {
        foreach (var x in Instances.ToArray())
            x.Dispose();
    }

    /// <summary>What every task falls back on if it doesn't have its own settings. Never has any nulls in it</summary>
    public readonly TaskManagerConfiguration DefaultConfiguration;

    /// <summary>The most tasks there's been at once since the queue was last empty. Mainly used for <see cref="Progress"/></summary>
    public int MaxTasks { get; private set; } = 0;
    public int NumQueuedTasks => Tasks.Count + (CurrentTask == null ? 0 : 1);
    public float Progress => MaxTasks == 0 ? 0 : (MaxTasks - NumQueuedTasks) / (float)MaxTasks;

    /// <summary>True if there's anything running or still in the queue</summary>
    public bool IsBusy => Tasks.Count != 0 || CurrentTask != null;

    /// <summary>Everything that's still in the queue. ONLY change this from the framework thread</summary>
    public List<TaskManagerTask> Tasks { get; init; } = [];

    /// <summary>The task that's running right now</summary>
    public TaskManagerTask? CurrentTask { get; private set; } = null;

    /// <summary>How many ms are left before the current task times out. You can set this to give it more/less time</summary>
    public long RemainingTimeMS
    {
        get => AbortAt - Environment.TickCount64;
        set => AbortAt = Environment.TickCount64 + value;
    }

    /// <summary>For debugging. Tasks only move forward when you call <see cref="Step"/></summary>
    public bool StepMode
    {
        get => stepMode;
        set
        {
            if (stepMode == value) return;
            stepMode = value;
            if (stepMode) Svc.Framework.Update -= Tick;
            else Svc.Framework.Update += Tick;
        }
    }

    private long AbortAt = 0;
    private bool stepMode = false;

    public TaskManager(TaskManagerConfiguration? defaultConfiguration = null)
    {
        DefaultConfiguration = new TaskManagerConfiguration
        {
            AbortOnTimeout = true,
            AbortOnError = true,
            ShowDebug = false,
            ShowError = true,
            TimeLimitMS = 30000,
            TimeoutSilently = false,
            ExecuteDefaultConfigurationEvents = true,
        }.With(defaultConfiguration);
        DefaultConfiguration.AssertNotNull();
        Svc.Framework.Update += Tick;
        Instances.Add(this);
    }

    public void Dispose()
    {
        Svc.Framework.Update -= Tick;
        Instances.Remove(this);
        GC.SuppressFinalize(this);
    }

    /// <summary>Clears out the entire queue, right now</summary>
    public void Abort()
    {
        Tasks.Clear();
        AbortAt = 0;
        CurrentTask = null;
        Stack.Clear();
    }

    /// <summary>Only gets rid of the task that's running, the rest of the queue keeps going</summary>
    public void AbortCurrent() => CurrentTask = null;

    public void Step()
    {
        if (!StepMode) throw new InvalidOperationException("Can not use step function outside of step mode");
        Tick(null);
    }

    private void Tick(IFramework? _)
    {
        if (Tasks.Count == 0 && CurrentTask == null)
        {
            MaxTasks = 0;
            return;
        }

        if (CurrentTask == null)
        {
            CurrentTask = Tasks[0];
            Tasks.RemoveAt(0);
            AbortAt = 0;
        }

        var task = CurrentTask;
        var cfg = task.Configuration;
        var def = DefaultConfiguration;
        var timeLimitMS = cfg?.TimeLimitMS ?? def.TimeLimitMS!.Value;
        var abortOnTimeout = cfg?.AbortOnTimeout ?? def.AbortOnTimeout!.Value;
        var abortOnError = cfg?.AbortOnError ?? def.AbortOnError!.Value;
        var timeoutSilently = cfg?.TimeoutSilently ?? def.TimeoutSilently!.Value;
        var showDebug = cfg?.ShowDebug ?? def.ShowDebug!.Value;
        var showError = cfg?.ShowError ?? def.ShowError!.Value;
        var runDefaultEvents = cfg == null || (cfg.ExecuteDefaultConfigurationEvents ?? def.ExecuteDefaultConfigurationEvents!.Value);

        if (NumQueuedTasks > MaxTasks) MaxTasks = NumQueuedTasks;

        try
        {
            if (AbortAt == 0)
            {
                RemainingTimeMS = timeLimitMS;
                Log($"→Starting to execute task [{task}], timeout={RemainingTimeMS}", showDebug);
            }

            if (RemainingTimeMS < 0)
            {
                var time = RemainingTimeMS;
                if (runDefaultEvents) def.FireOnTaskTimeout(task, ref time);
                cfg?.FireOnTaskTimeout(task, ref time);
                if (RemainingTimeMS != time)
                {
                    Log($"→→Task [{task}] changed remaining time during {nameof(TaskManagerConfiguration.OnTaskTimeout)} from {RemainingTimeMS} to {time}", showDebug);
                    RemainingTimeMS = time;
                }
            }
            if (RemainingTimeMS < 0)
            {
                Log($"→→Task timed out {task}", showDebug);
                throw new TaskTimeoutException();
            }

            var result = task.Function();
            if (CurrentTask == null)
            {
                IceLog.Warning("[TaskManager] Task manager was aborted from inside the task.");
                return;
            }

            if (result != false)
            {
                var newResult = result;
                if (runDefaultEvents) def.FireOnTaskCompletion(task, ref newResult);
                cfg?.FireOnTaskCompletion(task, ref newResult);
                if (newResult != result)
                {
                    Log($"→→Task [{task}] result changed during {nameof(TaskManagerConfiguration.OnTaskCompletion)} from [{result}] to [{newResult}]", showDebug);
                    result = newResult;
                }
            }

            if (result == true)
            {
                Log($"→→Task [{task}] completed successfully", showDebug);
                CurrentTask = null;
            }
            else if (result == null)
            {
                Log($"→→Received abort request from task [{task}]", showDebug);
                AbortByGuidOrAll(task, timeoutSilently);
            }
        }
        catch (TaskTimeoutException e)
        {
            if (!timeoutSilently)
                IceLog.Warning($"[TaskManager] Task [{task}] timed out after {timeLimitMS}ms\n{e.StackTrace}");
            if (abortOnTimeout)
                AbortByGuidOrAll(task, timeoutSilently);
            else
                CurrentTask = null;
        }
        catch (Exception e)
        {
            if (showError)
                e.Log();

            var doAbort = abortOnError;
            var @continue = false;
            if (CurrentTask != null)
            {
                bool? eventAbortResult = null;
                if (runDefaultEvents) def.FireOnTaskException(task, e, ref @continue, ref eventAbortResult);
                cfg?.FireOnTaskException(task, e, ref @continue, ref eventAbortResult);
                if (eventAbortResult != null && !@continue)
                {
                    Log($"→→Task [{task}] errored and its abort behavior was changed from [{doAbort}] to [{eventAbortResult.Value}]", showDebug);
                    doAbort = eventAbortResult.Value;
                }
                if (@continue)
                    Log($"→→Task [{task}] errored but was ordered to continue execution", showDebug);
            }
            if (!@continue)
            {
                if (doAbort) Abort();
                else CurrentTask = null;
            }
        }

        if (runDefaultEvents) def.FireCompanionAction(task);
        cfg?.FireCompanionAction(task);
    }

    /// <summary>If the task has a DiscardGuid, then only the tasks with that same one get dropped. Otherwise it just clears everything</summary>
    private void AbortByGuidOrAll(TaskManagerTask task, bool silent)
    {
        var guid = task.Configuration?.DiscardGuid;
        if (guid != null)
        {
            var n = Tasks.RemoveAll(x => x.Configuration?.DiscardGuid == guid);
            if (!silent) IceLog.Warning($"[TaskManager] Removed {n} tasks with matching GUID {guid}");
            CurrentTask = null;
        }
        else
        {
            Abort();
        }
    }

    private static void Log(string message, bool toConsole)
    {
        if (toConsole)
            IceLog.Debug("[TaskManager] " + message);
        else
            IceLog.Verbose("[TaskManager] " + message);
    }
}
