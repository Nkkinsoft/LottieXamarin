namespace Lottie.Maui
{
    /// <summary>
    /// Whether lottie-android 6 works out each frame on a background thread (<see cref="AnimationView.AsyncUpdates"/>). Android only.
    /// </summary>
    public enum AsyncUpdates
    {
        /// <summary>Lottie decides; in lottie-android 6.7 this is the same as <see cref="Disabled"/>.</summary>
        Automatic,

        /// <summary>
        /// Frames are prepared on a background thread, which keeps the UI thread free for complex animations.
        /// Dynamic property callbacks then run on that thread.
        /// </summary>
        Enabled,

        /// <summary>Everything runs on the UI thread.</summary>
        Disabled
    }
}
