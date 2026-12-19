# Changelog

## 15 December 2026: .NET 11 SDK generation

### Lottie.Android 7.0.0

- Targets `net10.0-android` (.NET 10 LTS) and `net11.0-android`. Apps on .NET 10 can update without moving to .NET 11, and package validation checks both targets against 6.7.5.
- **No longer requires preview features.** `EnablePreviewFeatures` on the `net11.0-android` target stamped `[RequiresPreviewFeatures]` on the assembly, so apps failed to compile with CA2252 unless they opted into preview features too.
- Okio 3.18.2; app-only settings (`AndroidUseAapt2`, `AndroidDexTool`, `AndroidLinkTool`, tiered compilation) removed from the library, where they had no effect.
- `FromAssetFileNameAsync`, `FromInputStreamAsync` and `FromJsonStringAsync` now fail with lottie's error when the asset is missing or the JSON is invalid; before, the `Task` never completed. They use `LottieCompositionFactory` instead of the deprecated `LottieComposition.Factory`, release their listeners when the load ends or is cancelled, and return `Task<LottieComposition>` (no longer nullable).
- Package validation compares the public API with 6.7.5, the latest published version (it used 6.7.4).

### Lottie.iOS 3.0.0

- iOS only (`net10.0-ios` and `net11.0-ios`, iOS 15+). The Mac Catalyst target, which failed because it bound the macOS API, is removed, as are the macOS and tvOS libraries.
- The native library is now `Lottie.xcframework`, rebuilt from lottie-ios 2.5.3: `arm64` devices plus `arm64` and `x86_64` simulators, without bitcode. Simulator builds run natively on Apple-silicon Macs; before, the fat `libLottie-ios.a` had no `arm64` simulator slice and needed Rosetta. It exports the same 67 `LOT*` classes.
- Versioned after the bundled native library, lottie-ios 2.5.x (the descriptions used to claim lottie-ios 4.5.x).
- The native library is linked once through `NativeReference` (the duplicate `[LinkWith]` attribute files are no longer compiled), and `PlayAsync`, `PlayToProgressAsync`, `PlayFromProgressAsync`, `PlayToFrameAsync` and `PlayFromFrameAsync` work again (they were commented out).

### Lottie.Maui 2.0.0

- `builder.UseLottie()` registers the handler; before, apps had to find and register the platform handler type themselves.
- Targets .NET MAUI 10.0.130 (`net10.0`, LTS) and .NET MAUI 11.0.20 (`net11.0`) on Android and iOS, with centrally managed package versions.
- Android: `RepeatMode.Infinite` now loops (it set the repeat *mode* to the infinite *count*); `IsAnimating` and `Duration` update; load failures pass the real Java exception; listeners are released on disconnect; the per-frame update callback can no longer crash the app.
- iOS: `Clicked` and `Command` fire on tap; remote URLs are downloaded asynchronously (they were treated as bundle names); invalid JSON raises `OnFailure`; `IsAnimating` and `Duration` update; finite repeat counts and `Reverse` work; `ImageAssetsFolder` resolves relative to the app bundle.
- Embedded resources are found by full manifest name or by file name, without reflection on `Assembly.GetCallingAssembly`.
- The animation loads once when the handler connects (it loaded twice on Android and three times on iOS), so `AnimationSource.Stream` works. The `SetAnimationFromXxx` methods set the source type and the value together and load once, instead of first reloading the old value with the new source type and raising `OnFailure`.
- The view only takes taps while `Clicked` has a handler or `Command` is set, so it no longer swallows taps meant for a `CollectionView` item or a parent's gesture recognizer.
- The sample app targets .NET MAUI 11 and uses the control.

### Repository

- Xamarin.Forms (`Lottie.Forms`) and its samples, and the obsolete macOS, Mac Catalyst, tvOS, Windows, Tizen and UWP code, are removed.
- `Lottie.slnx` replaces `Lottie.sln`; `global.json` pins the .NET 11 SDK; `build-pack.cmd` packs all three packages.
