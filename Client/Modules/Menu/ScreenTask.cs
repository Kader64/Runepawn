using Godot;

namespace Runepawn.Client.Menu;

/// <summary>Runs the work of a screen that nobody waits for, e.g. after a press of a button.</summary>
internal static class ScreenTask
{
    public static async void Run(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // The screen was closed.
        }
        catch (Exception exception)
        {
            GD.PushError($"A menu screen failed: {exception}");
        }
    }
}
