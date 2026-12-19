# Modernization report

Date: 15 December 2026

## Outcome

LottieXamarin is now organized as a .NET 11 SDK with three packages: Android 7.0.0, iOS 3.0.0, and MAUI 2.0.0. `Lottie.slnx` is the primary solution. Existing modernization edits were preserved on `modernization/dotnet11-sdk`; the verified pre-change backup is `E:\Libraries\LottieXamarin-Backup-20261215-122054`.

## Removed

- `Lottie.Forms` and all Xamarin.Forms samples.
- Classic Xamarin.iOS, Xamarin.Mac and Xamarin.tvOS samples.
- MAUI compatibility renderers and unused Mac, Tizen, UWP and Windows implementations.
- The legacy `Lottie.sln` and stale issue templates.
- Duplicate `lottie-6.7.1.zip`, its extracted AAR tree, and stale `lottie-4.2.2-sources.jar` after SHA-256 and build-input verification.
- Inactive macOS/tvOS native archives and duplicate `[LinkWith]` files.
- The deleted `lottie-android` path was a stale Git link with no `.gitmodules` mapping; the checked-in AAR remains the reproducible Android input.

`Lottie.iOS/ApiDefinitions.Mac.cs` is no longer compiled but was retained because it contained pre-existing local edits. Removing it requires an explicit decision to discard those edits.

## Architecture and dependencies

- Stable SDK 11.0.101 is installed; `global.json` requests 11.0.100 with feature-band roll-forward.
- Target frameworks are `net10.0-android`, `net10.0-ios`, `net11.0-android` and `net11.0-ios`; minimums are Android API 24 and iOS 15.
- Central package management aligns MAUI 11.0.20, AppCompat 1.8.0, Fragment Ktx 1.9.1, AndroidX lifecycle 2.11.0.1, Collection Ktx 1.6.0.1, OkIO 3.18.2 and analyzers.
- The AndroidX alignment removed the duplicate `FragmentKt` D8 failure and all NU1608 version-range warnings.
- MAUI uses handlers with deterministic listener subscription/removal, Java peer disposal, command detachment, cancellable iOS URL loading and UI-thread composition application.
- Deterministic builds, repository metadata, XML docs, embedded README/license/icon, and `.snupkg` generation are enabled.

## Upstream evaluation

- lottie-android 6.7.1 is the current stable upstream release and is retained.
- Modern lottie-ios releases are Swift-first and are not a drop-in replacement for the bundled Objective-C 2.5.x API. Migration requires Apple tooling, a new interop strategy and an XCFramework; the working iOS binding is preserved.
- The iOS native library is `Lottie.xcframework` (lottie-ios 2.5.3, static, no bitcode): `ios-arm64` and `ios-arm64_x86_64-simulator`, built by `Lottie.iOS/native/build-lottie-ios.sh`. It replaces the 8.8 MB fat `libLottie-ios.a`, which had armv7, armv7s, i386, x86_64 and arm64 device slices with bitcode but no arm64 simulator slice.

## Validation

| Area | Result |
| --- | --- |
| Android binding Release pack | Passed, zero warnings |
| iOS binding managed Release pack on Windows | Passed, zero warnings |
| MAUI Android/iOS Release pack | Passed, zero warnings |
| MAUI Android Release sample | Passed after AndroidX alignment; Release linker completed |
| Full `Lottie.slnx` Release build | Passed in 510.16 s, zero warnings/errors |
| NuGet manifest/content inspection | Passed for all six package files |
| Secret-pattern scan excluding local `tokens` | No matches |
| Apple native link/runtime | Not validated on Windows; macOS CI added |
| Unit tests | No platform-independent test project exists; build, link and package gates are used |

## Breaking changes

- Xamarin targets are removed. The .NET 10 (LTS) targets were removed and then restored, so apps on .NET 10 can update.
- Unsupported platform implementations are removed.
- Package majors are advanced to 7.0.0, 3.0.0 and 2.0.0.
- Android package validation compares both targets with 6.7.5, the latest published version.

## Remaining work

- Run the Apple CI job on macOS and test a physical iOS device plus x64 simulator.
- Rebuild the Objective-C native runtime as an XCFramework with an arm64 simulator slice before claiming Apple-silicon simulator support.
- Add device-level startup/loading/allocation benchmarks; Windows cannot produce credible native iOS measurements.
- Decide whether the preserved, uncompiled Mac API edit should be archived elsewhere and deleted.
