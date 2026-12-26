using System.IO;
using Com.Airbnb.Lottie;

namespace Lottie.Maui.Platforms.Android
{
    public static class AnimationViewExtensions
    {
        public static void TrySetAnimation(this LottieAnimationView lottieAnimationView, AnimationView animationView)
        {
            if (lottieAnimationView == null)
                throw new ArgumentNullException(nameof(lottieAnimationView));

            if (animationView == null)
                throw new ArgumentNullException(nameof(animationView));

            switch (animationView.AnimationSource)
            {
                case AnimationSource.AssetOrBundle:
                    lottieAnimationView.TrySetAnimation(animationView, animationView.Animation);
                    break;
                case AnimationSource.Url:
                    if (animationView.Animation is string stringAnimation)
                    {
                        if (Uri.TryCreate(stringAnimation, UriKind.Absolute, out var uri) && uri.IsFile)
                        {
                            // lottie-android reads the stream on a background thread and closes it itself. A `using` here
                            // closed it as soon as SetAnimation returned, before the read, so local files failed to load.
                            var fileStream = File.OpenRead(uri.LocalPath);
                            lottieAnimationView.SetAnimation(fileStream, animationView.CacheComposition ? uri.AbsoluteUri : null);
                        }
                        else
                        {
                            lottieAnimationView.SetAnimationFromUrl(stringAnimation);
                        }
                    }
                    break;
                case AnimationSource.Json:
                    if (animationView.Animation is string jsonAnimation)
                        lottieAnimationView.SetAnimationFromJson(jsonAnimation, null); // the one-argument overload is deprecated; no cache key, as before
                    break;
                case AnimationSource.Stream:
                case AnimationSource.EmbeddedResource:
                    var stream = animationView.AnimationSource == AnimationSource.Stream
                        ? animationView.OpenAnimationStream()
                        : animationView.GetStreamFromAssembly();
                    if (stream is null)
                    {
                        if (animationView.Animation is null)
                            lottieAnimationView.CancelAnimation();
                        else
                            animationView.InvokeFailure(new InvalidOperationException($"Lottie could not open the animation ({animationView.AnimationSource})."));
                        break;
                    }
                    // lottie-android reads the stream on a background thread and closes it; with a cache key it reuses
                    // a cached composition and closes the stream unread.
                    lottieAnimationView.SetAnimation(stream, animationView.GetCompositionCacheKey());
                    break;
                default:
                    break;
            }
        }

        public static void TrySetAnimation(this LottieAnimationView lottieAnimationView, AnimationView animationView, object? animation)
        {
            if (lottieAnimationView == null)
                throw new ArgumentNullException(nameof(lottieAnimationView));

            if (animationView == null)
                throw new ArgumentNullException(nameof(animationView));

            switch (animation)
            {
                case int intAnimation:
                    lottieAnimationView.SetAnimation(intAnimation);
                    break;
                case string stringAnimation:

                    //TODO: check if json
                    //animationView.SetAnimationFromJson(stringAnimation);
                    //TODO: check if url
                    //animationView.SetAnimationFromUrl(stringAnimation);

                    lottieAnimationView.SetAnimation(stringAnimation);
                    break;
                case Stream streamAnimation:
                    lottieAnimationView.SetAnimation(streamAnimation, animationView.GetCompositionCacheKey());
                    break;
                case null:
                    lottieAnimationView.CancelAnimation();
                    break;
                default:
                    break;
            }
        }

        public static void ConfigureRepeat(this LottieAnimationView lottieAnimationView, RepeatMode repeatMode, int repeatCount)
        {
            ArgumentNullException.ThrowIfNull(lottieAnimationView);

            // LottieDrawable.Infinite is a repeat *count* (-1), not a repeat mode.
            var plan = RepeatPlan.From(repeatMode, repeatCount);
            lottieAnimationView.RepeatMode = plan.Reverse ? LottieDrawable.Reverse : LottieDrawable.Restart;
            lottieAnimationView.RepeatCount = plan.IsForever ? LottieDrawable.Infinite : plan.Count;
        }

        /// <summary>Converts the MAUI <see cref="global::Lottie.Maui.RenderMode"/> to lottie-android's.</summary>
        public static Com.Airbnb.Lottie.RenderMode ToNative(this global::Lottie.Maui.RenderMode renderMode) => renderMode switch
        {
            global::Lottie.Maui.RenderMode.Hardware => Com.Airbnb.Lottie.RenderMode.Hardware!,
            global::Lottie.Maui.RenderMode.Software => Com.Airbnb.Lottie.RenderMode.Software!,
            _ => Com.Airbnb.Lottie.RenderMode.Automatic!,
        };

        /// <summary>Converts the MAUI <see cref="global::Lottie.Maui.AsyncUpdates"/> to lottie-android's.</summary>
        public static Com.Airbnb.Lottie.AsyncUpdates ToNative(this global::Lottie.Maui.AsyncUpdates asyncUpdates) => asyncUpdates switch
        {
            global::Lottie.Maui.AsyncUpdates.Enabled => Com.Airbnb.Lottie.AsyncUpdates.Enabled!,
            global::Lottie.Maui.AsyncUpdates.Disabled => Com.Airbnb.Lottie.AsyncUpdates.Disabled!,
            _ => Com.Airbnb.Lottie.AsyncUpdates.Automatic!,
        };
    }
}
