using Microsoft.Maui.Hosting;

namespace Lottie.Maui
{
    /// <summary>Registers <see cref="AnimationView"/> with the MAUI app.</summary>
    public static class LottieMauiAppBuilderExtensions
    {
        /// <summary>
        /// Registers the native handler for <see cref="AnimationView"/> (lottie-android on Android,
        /// lottie-ios on iOS). Call it once in <c>MauiProgram.CreateMauiApp</c>:
        /// <c>builder.UseMauiApp&lt;App&gt;().UseLottie();</c>
        /// </summary>
        public static MauiAppBuilder UseLottie(this MauiAppBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
#if ANDROID
            builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<AnimationView, Platforms.Android.AnimationViewHandler>());
#elif IOS
            builder.ConfigureMauiHandlers(handlers => handlers.AddHandler<AnimationView, Platforms.Ios.AnimationViewHandler>());
#endif
            return builder;
        }
    }
}
