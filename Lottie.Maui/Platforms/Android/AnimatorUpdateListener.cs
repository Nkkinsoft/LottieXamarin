using Android.Animation;
using Android.Runtime;

namespace Lottie.Maui.Platforms.Android
{
    /// <summary>Forwards lottie-android's per-frame updates.</summary>
    public class AnimatorUpdateListener : Java.Lang.Object, ValueAnimator.IAnimatorUpdateListener
    {
        public AnimatorUpdateListener()
        {
        }

        public AnimatorUpdateListener(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer)
        {
        }

        /// <summary>Receives the progress (0 to 1) on every frame.</summary>
        public Action<float>? OnAnimationUpdateImpl { get; set; }

        /// <summary>
        /// Reads the progress without going through <see cref="ValueAnimator.AnimatedValue"/>, which allocates a
        /// java.lang.Float peer on every frame. The handler passes the view's own progress here.
        /// </summary>
        public Func<float>? ReadProgress { get; set; }

        public void OnAnimationUpdate(ValueAnimator animation)
        {
            // Called from Java on every frame: an exception thrown here would crash the app, so ignore bad input.
            if (OnAnimationUpdateImpl is not { } onUpdate)
                return;

            if (ReadProgress is { } readProgress)
            {
                onUpdate(readProgress());
                return;
            }

            if (animation?.AnimatedValue is { } value)
                onUpdate((float)value); // LottieValueAnimator reports a java.lang.Float progress
        }
    }
}
