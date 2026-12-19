# LottieXamarin

.NET 10 (LTS) and .NET 11 bindings and a .NET MAUI handler for [Lottie](https://airbnb.design/lottie/) animations on Android and iOS. This is a community fork, not an official Airbnb release. Xamarin.Forms and the unsupported macOS, Mac Catalyst, tvOS, Windows and Tizen implementations have been removed.

## Packages

| Project | Package | Version | Targets | Native library |
| --- | --- | --- | --- | --- |
| `Lottie.Android` | `Com.Nkkinsoft.Android.Lottie` | 7.0.0 | `net10.0-android`, `net11.0-android` (API 24+) | lottie-android 6.7.1 |
| `Lottie.iOS` | `Com.Nkkinsoft.iOS.Lottie` | 3.0.0 | `net10.0-ios`, `net11.0-ios` (iOS 15+) | lottie-ios 2.5.x (Objective-C `LOT*` API) |
| `Lottie.Maui` | `Com.Nkkinsoft.Maui.Lottie` | 2.0.0 | .NET MAUI 10 and 11 on Android and iOS | uses the two bindings |

None of the packages require preview features.

## .NET MAUI

```csharp
// MauiProgram.cs
using Lottie.Maui;

builder.UseMauiApp<App>().UseLottie();
```

Put `animation.json` in `Resources/Raw` (build action `MauiAsset`), then:

```xml
<ContentPage xmlns:lottie="clr-namespace:Lottie.Maui;assembly=Lottie.Maui" ...>
    <lottie:AnimationView Animation="animation.json"
                          AnimationSource="AssetOrBundle"
                          RepeatMode="Infinite"
                          HeightRequest="200"
                          Clicked="OnAnimationClicked" />
</ContentPage>
```

| Source | How |
| --- | --- |
| App asset (Android `assets/`, iOS bundle) | `Animation="name.json"` with `AnimationSource="AssetOrBundle"` (the default) |
| JSON text | `SetAnimationFromJson(json)` |
| Remote or local URL | `SetAnimationFromUrl(url)` (iOS downloads it asynchronously; failures raise `OnFailure`) |
| Stream | `SetAnimationFromStream(stream)` |
| Embedded resource | `SetAnimationFromEmbeddedResource("name.json", typeof(App).Assembly)`; the name can be the full manifest name or just the file name |

Playback: `PlayAnimation()`, `PauseAnimation()`, `ResumeAnimation()`, `StopAnimation()`, `PlayMinAndMaxFrame()`, `PlayMinAndMaxProgress()`, `ReverseAnimationSpeed()`. `RepeatMode` is `Restart`, `Reverse` (with `RepeatCount` extra plays) or `Infinite`. `IsAnimating` and `Duration` (milliseconds) are updated by the control, and the events `OnAnimationLoaded`, `OnPlayAnimation`, `OnPauseAnimation`, `OnResumeAnimation`, `OnStopAnimation`, `OnRepeatAnimation`, `OnFinishedAnimation`, `OnAnimationUpdate` (Android), `OnFailure` and `Clicked` report what happens. `MinFrame`/`MaxFrame`/`MinProgress`/`MaxProgress`, `ImageAssetsFolder` and `EnableMergePathsForKitKatAndAbove` apply on Android; on iOS `ImageAssetsFolder` names a bundle folder that holds the images.

The sample app in `Samples/Maui/Lottie.Sample` shows an asset animation with playback buttons and an embedded-resource animation.

## Android binding

```xml
<PackageReference Include="Com.Nkkinsoft.Android.Lottie" Version="7.0.0" />
```

Place `animation.json` in your app's `Assets` folder (build action `AndroidAsset`):

```xml
<com.airbnb.lottie.LottieAnimationView
    xmlns:app="http://schemas.android.com/apk/res-auto"
    android:id="@+id/animation_view"
    android:layout_width="200dp"
    android:layout_height="200dp"
    app:lottie_fileName="animation.json"
    app:lottie_autoPlay="true"
    app:lottie_loop="true" />
```

```csharp
using Com.Airbnb.Lottie;

try
{
    var composition = await LottieComposition.Factory.FromAssetFileNameAsync(this, "animation.json");
    animationView.Composition = composition;
    animationView.PlayAnimation();
}
catch (Exception error)
{
    // Missing asset or invalid JSON: the Task fails with lottie's error.
}
```

`LottieComposition.Factory` also has `FromJsonStringAsync(json)` and `FromInputStreamAsync(stream)` (each takes an optional `CancellationToken`; a cancelled load ends with `OperationCanceledException`), and `LottieAnimationView.SetImageAssetDelegate(Func<LottieImageAsset, Bitmap?>)` supplies images from code. `Transforms/Metadata.xml` leaves out some upstream types (generic value callbacks, keyframe internals, the network package), so the managed API is not a one-to-one copy of lottie-android.

## iOS binding

```csharp
using Airbnb.Lottie;

var animation = LOTAnimationView.AnimationNamed("LottieLogo1");   // LottieLogo1.json in the app bundle
View.AddSubview(animation);
bool finished = await animation.PlayAsync();   // also PlayToProgressAsync, PlayFromProgressAsync, PlayToFrameAsync, PlayFromFrameAsync
```

The binding wraps the checked-in `libLottie-ios.a`, a build of lottie-ios 2.5.x, the last release with an Objective-C API (lottie-ios 3 and 4 are Swift-only and need a different kind of binding).

### iOS simulator on Apple silicon

`libLottie-ios.a` is a fat archive with `arm64` (devices) and `x86_64` (simulator) slices, but no `arm64` simulator slice. Device builds work everywhere. On an Apple-silicon Mac, run simulator builds as Intel:

```bash
dotnet build -f net11.0-ios -p:RuntimeIdentifier=iossimulator-x64
```

The lasting fix is an `xcframework` with an `arm64` simulator slice, built on a Mac from lottie-ios 2.5.3 (`xcodebuild -create-xcframework` with device and simulator builds), then referenced as `<NativeReference Include="Lottie.xcframework">`.

## Building and packing

You need the stable .NET 11 SDK pinned by `global.json` and the applicable workloads: `dotnet workload install android ios maui`. On Windows, run:

```
build-pack.cmd
```

It packs `Lottie.Android`, `Lottie.iOS` and `Lottie.Maui` into `artifacts\nuget` (`.nupkg` and `.snupkg`) and builds the Android sample in Release. Elsewhere:

```bash
dotnet pack Lottie.Android/Lottie.Android.csproj -c Release -o artifacts/nuget
dotnet pack Lottie.iOS/Lottie.iOS.csproj -c Release -o artifacts/nuget
dotnet pack Lottie.Maui/Lottie.Maui.csproj -c Release -o artifacts/nuget
```

`Lottie.slnx` is the primary solution and contains the three libraries and the MAUI sample. `Lottie.Android` checks its public API against the published 6.7.4 package when it packs. Apple native link and runtime validation requires macOS and is enforced by the Apple CI job.

See `MODERNIZATION-REPORT.md` and `PERFORMANCE-REPORT.md` for the validated platform matrix, removals, measurements and remaining native limitations.

## License and links

Licensed under [Apache-2.0](LICENSE). Lottie is an [Airbnb project](https://github.com/airbnb/lottie-android); this fork is maintained separately.

- [Repository and issues](https://github.com/Nkkinsoft/LottieXamarin)
- [Android package](https://www.nuget.org/packages/Com.Nkkinsoft.Android.Lottie/)
