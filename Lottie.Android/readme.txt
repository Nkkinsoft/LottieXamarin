Lottie for .NET for Android (Com.Nkkinsoft.Android.Lottie) - lottie-android 6.7.1, .NET 10/11, API 24+

Layout:
<com.airbnb.lottie.LottieAnimationView
    android:id="@+id/animation_view"
    android:layout_width="wrap_content"
    android:layout_height="wrap_content"
    app:lottie_fileName="animation.json"
    app:lottie_loop="true"
    app:lottie_autoPlay="true" />

C#:
var view = FindViewById<LottieAnimationView>(Resource.Id.animation_view);
view.SetAnimation("animation.json");   // Assets/animation.json (AndroidAsset)
view.PlayAnimation();

Docs: https://github.com/Nkkinsoft/LottieXamarin
