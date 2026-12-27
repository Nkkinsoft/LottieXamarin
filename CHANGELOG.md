# Changelog

## Unreleased: Lottie.Android 7.1.0, Lottie.Maui 2.0.1

### Lottie.Android 7.1.0

- **Task-based loads that are not obsolete:** `LottieCompositionFactory.FromAssetAsync`, `FromRawResAsync`, `FromUrlAsync`, `FromJsonInputStreamAsync` and `FromJsonStringAsync` return `Task<LottieComposition>`, fail with lottie's error and can be cancelled. The `FromXxxAsync` methods on `LottieComposition.Factory` still work and forward to them, but that class is deprecated in lottie-android, so every call raised CS0618.
- Package validation now compares the public API with 7.0.0, the latest published version.

### Lottie.Maui 2.0.1

- **Android: local files load.** `AnimationSource.Url` with a `file://` URL closed the file before lottie read it on its background thread, so the load failed. The cache key now follows `CacheComposition`.
- **`Progress` set in XAML is kept.** On Android the unset `Frame` (0) was applied after it when the view appeared and moved the animation back to the start; on iOS a `Progress` or `Frame` set before the animation loaded was lost. Each is now applied only once set, and on iOS again when the animation arrives (for a view that does not auto-play).
- **Android: changing `ImageAssetsFolder` reloads the animation,** so its images come from the new folder. Before, the change had no effect.
- **Faster embedded resources:** the resource is looked up once per animation instead of two or three times per load (each lookup listed the assembly's resources and could scan every loaded assembly).
- Package validation against the published 2.0.0 (and 3.0.0 for Lottie.iOS), so a change that breaks the public API fails the build before it reaches NuGet.

### Samples

- Native Android sample: picking a JSON file now loads it (it did nothing), URL loads no longer touch views from a background thread, deprecated AndroidX and lottie APIs are replaced, the typography demo keeps letters in typed order, and the sample builds without warnings (about 170 before). It no longer needs OkHttp.
- The MAUI sample shows a still frame (`AutoPlay="False"`, `Progress="0.5"`).

### Repository

- Dependency updates from Dependabot: actions/checkout 7, setup-dotnet 6, setup-java 6, upload-artifact 7; AsyncFixer 2.1.0, Roslynator 5.1.0, xunit.runner.visualstudio 4.0.2.
- 28 unit tests (7 new): embedded resource lookup, reload rules, `Progress`/`Frame`, clicks and commands.

## 19 December 2026: v7.0.0 release (Android 7.0.0, iOS 3.0.0, Maui 2.0.0), medium audit fixes

### Lottie.Maui

- **Repeat works the same on Android and iOS.** `RepeatCount = -1` (`AnimationView.RepeatForever`) repeats forever on both platforms (iOS played it once). `RepeatMode.Infinite` is obsolete; it still means "restart forever". On iOS, `Reverse` forever uses lottie's native auto-reverse loop, and Play restores the normal speed after a reversed repeat.
- **Lower per-frame cost on Android.** The update listener is attached only while `OnAnimationUpdate` has a handler, and it reads the progress as a plain float instead of boxing a `java.lang.Float` every frame.
- **New performance settings (Android):** `RenderMode` (`Automatic`, `Hardware`, `Software`) and `AsyncUpdates` (lottie-android 6 background frame preparation). `EnableMergePaths` replaces `EnableMergePathsForKitKatAndAbove` (now obsolete) and uses lottie's `MergePathsApi19` feature flag instead of the deprecated method.
- **iOS no longer parses JSON on the UI thread.** JSON text, local files, streams and embedded resources are read and parsed on a background thread, like remote URLs already were; a newer load cancels an older one.
- **Caching for streams and embedded resources.** `SetAnimationFromStream(stream, cacheKey)` and `SetAnimationFromStream(Func<Stream>, cacheKey)` share one parsed animation between views (list cells, for example); embedded resources are cached under their assembly and name. iOS uses lottie-ios's `LOTAnimationCache`, on the UI thread only.
- `SetAnimationFromStream(Func<Stream>)` lets the view open a new stream whenever it reloads. The docs now say that the view owns and closes a stream it is given.
- `SetAnimationFromEmbeddedResource<T>(name)`; the assembly passed in is kept as a reference instead of being loaded again by name, which suits trimming and Native AOT.
- **Mac Catalyst and Windows:** the package now installs in a default MAUI app (it failed with NU1202). `AnimationView` shows an empty placeholder there and raises `OnFailure` with `PlatformNotSupportedException` when an animation is set. Plain `net10.0`/`net11.0` targets let class libraries and tests reference it.

### Repository

- First unit tests (`tests/Lottie.Maui.Tests`), run by CI on every pull request.
- A Release workflow packs on `v*` tags and pushes to nuget.org when a `NUGET_API_KEY` secret is set.
- CI also builds the sample for Mac Catalyst.
- `CS0618` (obsolete APIs) and the nullability warnings `CS8618`/`CS8765` are no longer hidden for the whole repository. IDisposableAnalyzers 4.0.8, Roslynator 4.16.1.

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
