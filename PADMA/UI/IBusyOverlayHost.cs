namespace PADMA.UI;

/// <summary>
/// A page that can show its busy overlay while an action runs.
/// </summary>
public interface IBusyOverlayHost
{
    bool IsBusy { get; }

    Task RunBusyAsync(string text, Func<Task> action);
}
