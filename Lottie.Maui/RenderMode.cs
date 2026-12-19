namespace Lottie.Maui
{
    /// <summary>How lottie-android draws the animation (<see cref="AnimationView.RenderMode"/>). Android only.</summary>
    public enum RenderMode
    {
        /// <summary>Lottie picks hardware or software drawing from the animation and the Android version (the default).</summary>
        Automatic,

        /// <summary>Draws with the GPU. Faster for most animations, but some masks and mattes are slower or unsupported on old Android versions.</summary>
        Hardware,

        /// <summary>Draws into a bitmap on the CPU. Use it when hardware drawing shows artefacts.</summary>
        Software
    }
}
