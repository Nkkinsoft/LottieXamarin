Lottie for .NET for iOS (Com.Nkkinsoft.iOS.Lottie) - lottie-ios 2.5.x (Objective-C LOT* API), .NET 10/11, iOS 15+

var animation = LOTAnimationView.AnimationNamed("LottieLogo1");   // LottieLogo1.json in the app bundle
View.AddSubview(animation);
bool finished = await animation.PlayAsync();

Simulator on Apple silicon: the native library has an x86_64 simulator slice only, so run the
simulator build as iossimulator-x64 (Rosetta). Devices (arm64) are unaffected.

Docs: https://github.com/Nkkinsoft/LottieXamarin
