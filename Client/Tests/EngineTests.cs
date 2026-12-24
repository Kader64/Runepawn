using System.Reflection;
using Godot;

namespace Runepawn.Client.Tests;

/// <summary>Marks a method that runs inside the engine. It may return <see cref="Task"/>.</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class EngineTestAttribute : Attribute;

/// <summary>
/// Base class for tests that need nodes, scenes or resources. Each test gets a new instance, already in the tree.
/// Tests without the engine belong in <c>Tests/Client.Tests</c>.
/// </summary>
internal abstract partial class EngineTestCase : Node
{
    /// <summary>Waits until deferred calls and the next frame are done.</summary>
    protected async Task NextFrameAsync()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    protected static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    protected static void Equal<T>(T expected, T actual) =>
        Check(EqualityComparer<T>.Default.Equals(expected, actual), $"Expected {expected}, got {actual}.");
}

/// <summary>Runs every <see cref="EngineTestAttribute"/> method and exits with code 1 when any fails or none exist.</summary>
internal sealed partial class EngineTests : Node
{
    private const string OnlyArgument = "--only=";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    public override void _Ready() => _ = RunAsync();

    private async Task RunAsync()
    {
        var exitCode = 1;
        try
        {
            // Adding nodes to the root is not allowed while the scene is still starting.
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            exitCode = await RunAllAsync() ? 0 : 1;
        }
        catch (Exception exception)
        {
            GD.PrintErr(exception);
        }
        // Godot can abort on exit when objects from the tests are still being finalized, so they are released before it starts to close.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GetTree().Quit(exitCode);
    }

    private static string NameOf(MethodInfo test) => $"{test.DeclaringType!.Name}.{test.Name}";

    private async Task<bool> RunAllAsync()
    {
        var (passed, failed) = (0, 0);
        var only = OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith(OnlyArgument))?[OnlyArgument.Length..] ?? "";
        var tests = Assembly.GetExecutingAssembly().GetTypes()
            .Where(type => type.IsSubclassOf(typeof(EngineTestCase)))
            .SelectMany(type => type.GetMethods())
            .Where(method => method.GetCustomAttribute<EngineTestAttribute>() is not null)
            .Where(method => NameOf(method).Contains(only, StringComparison.OrdinalIgnoreCase));

        foreach (var test in tests)
        {
            var name = NameOf(test);
            var instance = (EngineTestCase)Activator.CreateInstance(test.DeclaringType!)!;
            AddChild(instance);
            try
            {
                if (test.Invoke(instance, null) is Task task) await task.WaitAsync(Timeout);
                passed++;
                GD.Print($"  passed  {name}");
            }
            catch (Exception exception)
            {
                failed++;
                GD.PrintErr($"  FAILED  {name}: {(exception as TargetInvocationException)?.InnerException ?? exception}");
            }
            instance.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        GD.Print($"Engine tests: {passed} passed, {failed} failed.");
        return failed == 0 && passed > 0;
    }
}
