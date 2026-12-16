# Performance report

Date: 15 December 2026

Only reproducible measurements gathered during this modernization are reported. Native playback FPS, initialization latency, allocations and memory were not invented; they require device instrumentation and representative animations.

## Measured results

| Measurement | Before | After | Change |
| --- | ---: | ---: | ---: |
| Source repository payload (excluding `.git` and generated outputs) | 66.69 MiB | 15.51 MiB | -51.18 MiB (-76.7%) |
| Full Release solution build | 516.79 s, failed | 510.16 s, passed | 6.63 s faster (-1.3%); error removed |
| Three-package Release pack | not previously available | 105.45 s, passed | baseline unavailable |
| Build diagnostics | 1,077 warnings + 1 D8 error | package build: 0 warnings, 0 errors | release package gate clean |

The final solution covers only supported .NET 11 targets, while the baseline also attempted .NET 10; the linker dominates both runs, so the small timing delta must not be presented as a broad compiler-speed improvement. The large source reduction comes mainly from removing legacy samples, duplicate Android archives and inactive Apple binaries. The retained 8.40 MiB iOS static library is the largest remaining source file and is required by the package.

## Final package sizes

| Artifact | Bytes |
| --- | ---: |
| `Com.Nkkinsoft.Android.Lottie.7.0.0.nupkg` | 568,627 |
| `Com.Nkkinsoft.Android.Lottie.7.0.0.snupkg` | 284,128 |
| `Com.Nkkinsoft.iOS.Lottie.3.0.0.nupkg` | 2,968,410 |
| `Com.Nkkinsoft.iOS.Lottie.3.0.0.snupkg` | 113,447 |
| `Com.Nkkinsoft.Maui.Lottie.2.0.0.nupkg` | 49,649 |
| `Com.Nkkinsoft.Maui.Lottie.2.0.0.snupkg` | 35,255 |

No trustworthy pre-modernization NuGet artifacts were present, so package-size deltas are not claimed.

## Runtime-oriented changes

- Handler disconnect cancels playback/download work, removes native listeners/recognizers, clears command closures and disposes Java peers.
- Property mappers update only the changed native property; animation reload is limited to source-related changes.
- iOS URL loading is asynchronous and cancellable; composition application is marshalled to the UI thread.
- Task continuations for Android composition loading run asynchronously and cancellation registration is disposed.
- Central AndroidX alignment removes duplicate AAR processing and the failing D8 path.

## Recommended device benchmark matrix

Measure cold/warm asset load, JSON parse, first frame, steady playback frame time, managed allocations and post-disconnect retained objects on at least one Android arm64 device and one iOS arm64 device. Use the same small, medium and image-heavy animations, fixed Release settings, 30 iterations after warm-up, and report median plus p95.
