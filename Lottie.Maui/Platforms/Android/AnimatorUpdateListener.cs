using Android.Animation;
using Android.Runtime;

namespace Lottie.Maui.Platforms.Android
{
    public class AnimatorUpdateListener : Java.Lang.Object, ValueAnimator.IAnimatorUpdateListener
    {
        public AnimatorUpdateListener()
        {
        }

        public AnimatorUpdateListener(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer)
        {
        }

        public Action<float>? OnAnimationUpdateImpl { get; set; }

        public void OnAnimationUpdate(ValueAnimator animation)
        {
            // Called from Java on every frame: an exception thrown here would crash the app, so ignore bad input.
            if (OnAnimationUpdateImpl is not { } onUpdate || animation?.AnimatedValue is not { } value)
                return;

            onUpdate((float)value); // LottieValueAnimator reports a java.lang.Float progress
        }
    }
}
