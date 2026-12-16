using System.Threading.Tasks;
using Foundation;
using System.Runtime.InteropServices;

namespace Airbnb.Lottie
{
    /// <summary>Task-based helpers over the completion-block playback methods.</summary>
    public partial class LOTAnimationView
    {
        /// <summary>Plays the animation; the task completes with <see langword="true"/> when it finishes, or <see langword="false"/> when it is interrupted.</summary>
        public Task<bool> PlayAsync() => Run(completion => PlayWithCompletion(completion));

        /// <summary>Plays from the current position to <paramref name="toProgress"/> (0–1).</summary>
        public Task<bool> PlayToProgressAsync(NFloat toProgress) => Run(completion => PlayToProgress(toProgress, completion));

        /// <summary>Plays from <paramref name="fromStartProgress"/> to <paramref name="toEndProgress"/> (0–1).</summary>
        public Task<bool> PlayFromProgressAsync(NFloat fromStartProgress, NFloat toEndProgress) =>
            Run(completion => PlayFromProgress(fromStartProgress, toEndProgress, completion));

        /// <summary>Plays from the current position to <paramref name="toFrame"/>.</summary>
        public Task<bool> PlayToFrameAsync(NSNumber toFrame) => Run(completion => PlayToFrame(toFrame, completion));

        /// <summary>Plays from <paramref name="fromStartFrame"/> to <paramref name="toEndFrame"/>.</summary>
        public Task<bool> PlayFromFrameAsync(NSNumber fromStartFrame, NSNumber toEndFrame) =>
            Run(completion => PlayFromFrame(fromStartFrame, toEndFrame, completion));

        private static Task<bool> Run(System.Action<LOTAnimationCompletionBlock> start)
        {
            var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            start(finished => tcs.TrySetResult(finished));
            return tcs.Task;
        }
    }
}
