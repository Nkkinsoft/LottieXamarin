Lottie for .NET MAUI 10/11 (Com.Nkkinsoft.Maui.Lottie) - Android and iOS

1. Register the handler in MauiProgram.cs:

   builder.UseMauiApp<App>().UseLottie();

2. Put animation.json in Resources/Raw (MauiAsset) and use the control:

   xmlns:lottie="clr-namespace:Lottie.Maui;assembly=Lottie.Maui"

   <lottie:AnimationView Animation="animation.json"
                         AnimationSource="AssetOrBundle"
                         RepeatMode="Infinite"
                         HeightRequest="200" />

Other sources: SetAnimationFromJson, SetAnimationFromUrl, SetAnimationFromStream and
SetAnimationFromEmbeddedResource("animation.json", typeof(App).Assembly).
Playback: PlayAnimation, PauseAnimation, ResumeAnimation, StopAnimation; IsAnimating and
Duration (ms) update as the animation loads and plays.

Docs: https://github.com/Nkkinsoft/LottieXamarin
