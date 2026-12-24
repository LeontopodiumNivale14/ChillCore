using ChillCore.Logging;
using System.Runtime.CompilerServices;

namespace ChillCore.Automation;

// Ported from ECommons' NeoTaskManager (MIT, NightmareXIV).

/// <summary>
/// Defines how a TaskManager (or a single task) behaves. Any null property falls back to the
/// manager's <see cref="TaskManager.DefaultConfiguration"/>, which never has nulls.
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

    /// <summary>After this long the task fails. Default 30000 (30s).</summary>
    public int? TimeLimitMS { get; set; }
    /// <summary>Clear the whole queue when a task times out (otherwise only that task is dropped). Default true.</summary>
    public bool? AbortOnTimeout { get; set; }
    /// <summary>Clear the whole queue when a task throws (otherwise only that task is dropped). Default true.</summary>
    public bool? AbortOnError { get; set; }
    /// <summary>Don't log anything on timeout. Default false.</summary>
    public bool? TimeoutSilently { get; set; }
    /// <summary>Log task start/finish to the console. Default false.</summary>
    public bool? ShowDebug { get; set; }
    /// <summary>Log task exceptions. Default true.</summary>
    public bool? ShowError { get; set; }
    /// <summary>Always run the default config's events too, not just when a task has no config. Default true.</summary>
    public bool? ExecuteDefaultConfigurationEvents { get; set; }
    /// <summary>If set, aborting (timeout / returning null) only drops tasks with this guid instead of the whole queue.</summary>
    public Guid? DiscardGuid { get; set; }

    /// <param name="continue">Set true to keep running the task.</param>
    /// <param name="abort">null = use config, true = abort whole queue, false = drop only this task.</param>
    public delegate void OnTaskExceptionDelegate(TaskManagerTask task, Exception exception, ref bool @continue, ref bool? abort);
    public OnTaskExceptionDelegate? OnTaskException;

    /// <param name="remainingTimeMS">Raise it to give the task more time.</param>
    public delegate void OnTaskTimeoutDelegate(TaskManagerTask task, ref long remainingTimeMS);
    public OnTaskTimeoutDelegate? OnTaskTimeout;

    /// <param name="isCompleted">Change the result: false = run again, null = cancel the queue.</param>
    public delegate void OnTaskCompletionDelegate(TaskManagerTask task, ref bool? isCompleted);
    public OnTaskCompletionDelegate? OnTaskCompletion;

    /// <summary>Runs every framework update alongside the task.</summary>
    public delegate void CompanionActionDelegate(TaskManagerTask task);
    public CompanionActionDelegate? CompanionAction;

    /// <summary>Copy of <paramref name="dominantConfiguration"/> with its nulls filled from this one.</summary>
    /// <param name="copyEvents">true = take events from the dominant config, false = keep this config's events.</param>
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
