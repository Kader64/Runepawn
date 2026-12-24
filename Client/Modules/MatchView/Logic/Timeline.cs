namespace Runepawn.Client.MatchView.Logic;

/// <summary>
/// Animations as tasks. The owner calls <see cref="Advance"/> every frame, so tests can play a whole match without waiting.
/// Main thread only.
/// </summary>
internal sealed class Timeline
{
    private readonly List<Animation> _animations = [];

    /// <summary>Above 1 while the view is catching up with the server.</summary>
    public float Speed { get; set; } = 1;

    /// <param name="step">Called with the progress from 0 to 1. The last call always gets 1, unless the animation is cancelled.</param>
    public Task PlayAsync(double seconds, Action<float> step, CancellationToken cancellation = default)
    {
        if (cancellation.IsCancellationRequested) return Task.FromCanceled(cancellation);
        var animation = new Animation(seconds, step, cancellation);
        _animations.Add(animation);
        step(0);
        return animation.Done.Task;
    }

    public Task WaitAsync(double seconds, CancellationToken cancellation = default) => PlayAsync(seconds, _ => { }, cancellation);

    /// <summary>Waits for something that takes an unknown number of frames, but never longer than <paramref name="atMost"/> seconds.</summary>
    public Task WaitUntilAsync(Func<bool> isDone, double atMost, CancellationToken cancellation = default)
    {
        if (cancellation.IsCancellationRequested) return Task.FromCanceled(cancellation);
        if (isDone()) return Task.CompletedTask;
        var animation = new Animation(atMost, _ => { }, cancellation) { IsDone = isDone };
        _animations.Add(animation);
        return animation.Done.Task;
    }

    public void Advance(double delta)
    {
        foreach (var animation in _animations.ToArray())
        {
            if (animation.Cancellation.IsCancellationRequested)
            {
                _animations.Remove(animation);
                animation.Done.TrySetCanceled(animation.Cancellation);
                continue;
            }

            animation.Elapsed += delta * Speed;
            var progress = animation.Seconds <= 0 || animation.IsDone?.Invoke() == true ? 1 : Math.Min(1, animation.Elapsed / animation.Seconds);
            if (progress >= 1) _animations.Remove(animation);
            try
            {
                animation.Step((float)progress);
            }
            catch (Exception exception)
            {
                _animations.Remove(animation);
                animation.Done.TrySetException(exception);
                continue;
            }
            if (progress >= 1) animation.Done.TrySetResult();
        }
    }

    private sealed class Animation(double seconds, Action<float> step, CancellationToken cancellation)
    {
        public double Seconds { get; } = seconds;
        public Action<float> Step { get; } = step;
        public CancellationToken Cancellation { get; } = cancellation;
        /// <summary>Ends the animation before its time.</summary>
        public Func<bool>? IsDone { get; init; }
        public TaskCompletionSource Done { get; } = new();
        public double Elapsed { get; set; }
    }
}
