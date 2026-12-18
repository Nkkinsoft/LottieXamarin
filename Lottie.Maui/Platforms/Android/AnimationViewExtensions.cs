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
                            using var fileStream = File.OpenRead(uri.LocalPath);
                            lottieAnimationView.SetAnimation(fileStream, stringAnimation);
                        }
                        else
                        {
                            lottieAnimationView.SetAnimationFromUrl(stringAnimation);
                        }
                    }
                    break;
                case AnimationSource.Json:
                    if (animationView.Animation is string jsonAnimation)
                        lottieAnimationView.SetAnimationFromJson(jsonAnimation);
                    break;
                case AnimationSource.Stream:
                    lottieAnimationView.TrySetAnimation(animationView, animationView.Animation);
                    break;
                case AnimationSource.EmbeddedResource:
                    lottieAnimationView.TrySetAnimation(animationView, animationView.GetStreamFromAssembly());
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
                    lottieAnimationView.SetAnimation(streamAnimation, null);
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

            switch (repeatMode)
            {
                case RepeatMode.Infinite:
                    // LottieDrawable.Infinite is a repeat *count* (-1), not a repeat mode.
                    lottieAnimationView.RepeatMode = LottieDrawable.Restart;
                    lottieAnimationView.RepeatCount = LottieDrawable.Infinite;
                    break;
                case RepeatMode.Reverse:
                    lottieAnimationView.RepeatMode = LottieDrawable.Reverse;
                    lottieAnimationView.RepeatCount = repeatCount;
                    break;
                default:
                    lottieAnimationView.RepeatMode = LottieDrawable.Restart;
                    lottieAnimationView.RepeatCount = repeatCount;
                    break;
            }
        }
    }
}
