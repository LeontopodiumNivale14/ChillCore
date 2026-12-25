using ChillCore.Logging;
using System.Runtime.CompilerServices;

namespace ChillCore.Automation;

// Ported from ECommons' NeoTaskManager (MIT, NightmareXIV).

/// <summary>
/// How a TaskManager (or just one task) should act. Anything that you leave as null uses the one from <br></br>
/// <see cref="TaskManager.DefaultConfiguration"/> instead, and that one never has any nulls
/// </summary>
public class TaskManagerConfiguration
{
    /// <param name="timeLimitMS">Default: 30000</param>
    /// <param name="abortOnTimeout">Default: true</param>
    /// <param name="abortOnError">Default: true</param>
    /// <param name="timeoutSilently">Default: false</param>
    /// <param name="showDebug">Default: false</param>
    /// <param name="showError">Default: true</param>
    /// <param name="executeDefaultConfigurationEvents">Default: true</param>
    [OverloadResolutionPriority(1)]
    public TaskManagerConfiguration(int? timeLimitMS = null, bool? abortOnTimeout = null, bool? abortOnError = null, bool? timeoutSilently = null, bool? showDebug = null, bool? showError = null, bool? executeDefaultConfigurationEvents = null, Guid? discardGuid = null)
    {
        TimeLimitMS = timeLimitMS;
        AbortOnTimeout = abortOnTimeout;
        AbortOnError = abortOnError;
        TimeoutSilently = timeoutSilently;
        ShowDebug = showDebug;
        ShowError = showError;
        ExecuteDefaultConfigurationEvents = executeDefaultConfigurationEvents;
        DiscardGuid = discardGuid;
    }

    public TaskManagerConfiguration(TimeSpan? timeLimit, bool? abortOnTimeout = null, bool? abortOnError = null, bool? timeoutSilently = null, bool? showDebug = null, bool? showError = null, bool? executeDefaultConfigurationEvents = null)
        : this((int?)timeLimit?.TotalMilliseconds, abortOnTimeout, abortOnError, timeoutSilently, showDebug, showError, executeDefaultConfigurationEvents)
    {
    }

    /// <summary>How long a task has before it fails. Default is 30000 (30s)</summary>
    public int? TimeLimitMS { get; set; }
    /// <summary>If a task times out, clear the whole queue (otherwise it's just that task). Default is true</summary>
    public bool? AbortOnTimeout { get; set; }
    /// <summary>If a task throws, clear the whole queue (otherwise it's just that task). Default is true</summary>
    public bool? AbortOnError { get; set; }
    /// <summary>Doesn't log anything if it times out. Default is false</summary>
    public bool? TimeoutSilently { get; set; }
    /// <summary>Logs when a task starts/finishes. Default is false</summary>
    public bool? ShowDebug { get; set; }
    /// <summary>Logs any exceptions from the task. Default is true</summary>
    public bool? ShowError { get; set; }
    /// <summary>Always runs the events from the default config too, not just when the task doesn't have its own. Default is true</summary>
    public bool? ExecuteDefaultConfigurationEvents { get; set; }
    /// <summary>If this is set, then aborting (timed out / returned null) only drops the tasks with the same guid, and not the whole queue</summary>
    public Guid? DiscardGuid { get; set; }

    /// <param name="continue">Set this to true if you want the task to keep going</param>
    /// <param name="abort">null = whatever the config says, true = clear the whole queue, false = only drop this task</param>
    public delegate void OnTaskExceptionDelegate(TaskManagerTask task, Exception exception, ref bool @continue, ref bool? abort);
    public OnTaskExceptionDelegate? OnTaskException;

    /// <param name="remainingTimeMS">Make this higher if you want to give the task more time</param>
    public delegate void OnTaskTimeoutDelegate(TaskManagerTask task, ref long remainingTimeMS);
    public OnTaskTimeoutDelegate? OnTaskTimeout;

    /// <param name="isCompleted">In case you want to change the result. false = run it again, null = cancel the queue</param>
    public delegate void OnTaskCompletionDelegate(TaskManagerTask task, ref bool? isCompleted);
    public OnTaskCompletionDelegate? OnTaskCompletion;

    /// <summary>Runs every framework update while the task is going</summary>
    public delegate void CompanionActionDelegate(TaskManagerTask task);
    public CompanionActionDelegate? CompanionAction;

    /// <summary>Copy of <paramref name="dominantConfiguration"/>, and anything that's null in it gets filled in from this one</summary>
    /// <param name="copyEvents">true = use the events from the dominant config, false = keep the ones from this config</param>
    public TaskManagerConfiguration With(TaskManagerConfiguration? dominantConfiguration, bool copyEvents = true)
    {
        var ret = new TaskManagerConfiguration
        {
            TimeLimitMS = dominantConfiguration?.TimeLimitMS ?? TimeLimitMS,
            AbortOnError = dominantConfiguration?.AbortOnError ?? AbortOnError,
            AbortOnTimeout = dominantConfiguration?.AbortOnTimeout ?? AbortOnTimeout,
            ShowDebug = dominantConfiguration?.ShowDebug ?? ShowDebug,
            ShowError = dominantConfiguration?.ShowError ?? ShowError,
            TimeoutSilently = dominantConfiguration?.TimeoutSilently ?? TimeoutSilently,
            ExecuteDefaultConfigurationEvents = dominantConfiguration?.ExecuteDefaultConfigurationEvents ?? ExecuteDefaultConfigurationEvents,
            DiscardGuid = dominantConfiguration?.DiscardGuid ?? DiscardGuid,
        };
        var source = copyEvents ? dominantConfiguration : this;
        ret.OnTaskCompletion = source?.OnTaskCompletion;
        ret.OnTaskTimeout = source?.OnTaskTimeout;
        ret.OnTaskException = source?.OnTaskException;
        ret.CompanionAction = source?.CompanionAction;
        return ret;
    }

    internal void FireOnTaskException(TaskManagerTask task, Exception ex, ref bool @continue, ref bool? abort)
    {
        try { OnTaskException?.Invoke(task, ex, ref @continue, ref abort); }
        catch (Exception e) { LogEventError(nameof(OnTaskException), e); }
    }

    internal void FireOnTaskTimeout(TaskManagerTask task, ref long remainingTime)
    {
        try { OnTaskTimeout?.Invoke(task, ref remainingTime); }
        catch (Exception e) { LogEventError(nameof(OnTaskTimeout), e); }
    }

    internal void FireOnTaskCompletion(TaskManagerTask task, ref bool? isCompleted)
    {
        try { OnTaskCompletion?.Invoke(task, ref isCompleted); }
        catch (Exception e) { LogEventError(nameof(OnTaskCompletion), e); }
    }

    internal void FireCompanionAction(TaskManagerTask task)
    {
        try { CompanionAction?.Invoke(task); }
        catch (Exception e) { LogEventError(nameof(CompanionAction), e); }
    }

    private static void LogEventError(string evt, Exception e)
    {
        IceLog.Error($"During processing {evt} event, an exception was raised:");
        e.Log();
    }

    internal void AssertNotNull()
    {
        if (TimeLimitMS == null || AbortOnTimeout == null || AbortOnError == null || TimeoutSilently == null
            || ShowDebug == null || ShowError == null || ExecuteDefaultConfigurationEvents == null)
            throw new NullReferenceException("Default TaskManagerConfiguration must not contain nulls");
    }
}
