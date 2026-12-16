using Android.Runtime;
using Com.Airbnb.Lottie;

namespace Lottie.Maui.Platforms.Android
{
    public class LottieFailureListener : Java.Lang.Object, ILottieListener
    {
        public LottieFailureListener(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer)
        {
        }

        public LottieFailureListener()
        {
        }

        public Action<Exception>? OnResultImpl { get; set; }

        public void OnResult(Java.Lang.Object? p0)
        {
            // Lottie reports a java.lang.Throwable. Java.Lang.Throwable derives from System.Exception in
            // .NET for Android (not from Java.Lang.Object), so convert the peer through JNI.
            Exception error = p0 is null
                ? new Exception("Lottie failed to load the animation.")
                : Java.Lang.Object.GetObject<Java.Lang.Throwable>(p0.Handle, JniHandleOwnership.DoNotTransfer)
                  ?? new Exception(p0.ToString());
            OnResultImpl?.Invoke(error);
        }
    }
}
