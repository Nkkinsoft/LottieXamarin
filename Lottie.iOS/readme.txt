Lottie for .NET for iOS (Com.Nkkinsoft.iOS.Lottie) - lottie-ios 2.5.x (Objective-C LOT* API), .NET 10/11, iOS 15+

var animation = LOTAnimationView.AnimationNamed("LottieLogo1");   // LottieLogo1.json in the app bundle
View.AddSubview(animation);
bool finished = await animation.PlayAsync();

The native library is an xcframework with arm64 devices and arm64 + x86_64 simulators, so the
simulator runs natively on Apple silicon Macs.

Docs: https://github.com/Nkkinsoft/LottieXamarin
