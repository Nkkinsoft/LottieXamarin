// Copyright (c) Baseflow. All rights reserved.
// Licensed under the Apache-2.0 license. See LICENSE file in the project root for full license information.

namespace Com.Airbnb.Lottie;

public partial class LottieAnimationView
{
    /// <summary>
    /// Delegate to handle the loading of bitmaps that are not packaged in the assets of your app.
    /// </summary>
    /// <param name="funcAssetLoad">Function to load bitmap from a Lottie image asset.</param>
    public void SetImageAssetDelegate(Func<LottieImageAsset, Android.Graphics.Bitmap?> funcAssetLoad)
    {
        SetImageAssetDelegate(new ImageAssetDelegateImpl(funcAssetLoad));
    }

    /// <summary>
    /// Sets a dynamic property to a fixed value for every element that matches <paramref name="keyPath"/>,
    /// for example a fill color:
    /// <c>view.SetDynamicValue(new KeyPath("**", "Fill 1"), LottieProperty.Color, Java.Lang.Integer.ValueOf(Color.Red.ToArgb()))</c>.
    /// </summary>
    /// <param name="keyPath">The elements to change. Use <c>"**"</c> to match any depth and <c>"*"</c> to match one level.</param>
    /// <param name="property">One of the <c>LottieProperty</c> constants, such as <c>LottieProperty.Color</c>.</param>
    /// <param name="value">The value, boxed as the Java type that the property expects (for example <c>Java.Lang.Integer</c> for colors).</param>
    public void SetDynamicValue(Com.Airbnb.Lottie.Model.KeyPath keyPath, Java.Lang.Object property, Java.Lang.Object value)
    {
        ArgumentNullException.ThrowIfNull(keyPath);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(value);
        AddValueCallback(keyPath, property, new Com.Airbnb.Lottie.Value.LottieValueCallback(value));
    }

    /// <summary>
    /// Computes a dynamic property on every frame for every element that matches <paramref name="keyPath"/>.
    /// Return <c>null</c> from <paramref name="callback"/> to keep the animation's own value.
    /// </summary>
    /// <param name="keyPath">The elements to change.</param>
    /// <param name="property">One of the <c>LottieProperty</c> constants.</param>
    /// <param name="callback">Receives the frame and keyframe values and returns the value, boxed as the Java type that the property expects.</param>
    public void SetDynamicValue(Com.Airbnb.Lottie.Model.KeyPath keyPath, Java.Lang.Object property, Func<Com.Airbnb.Lottie.Value.LottieFrameInfo, Java.Lang.Object?> callback)
    {
        ArgumentNullException.ThrowIfNull(keyPath);
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(callback);
        AddValueCallback(keyPath, property, new SimpleValueCallback(callback));
    }

    private sealed class SimpleValueCallback(Func<Com.Airbnb.Lottie.Value.LottieFrameInfo, Java.Lang.Object?> callback)
        : Java.Lang.Object, Com.Airbnb.Lottie.Value.ISimpleLottieValueCallback
    {
        private readonly Func<Com.Airbnb.Lottie.Value.LottieFrameInfo, Java.Lang.Object?> _callback = callback;

        public Java.Lang.Object? GetValue(Com.Airbnb.Lottie.Value.LottieFrameInfo? frameInfo)
            => frameInfo is null ? null : _callback(frameInfo);
    }

    private sealed class ImageAssetDelegateImpl(Func<LottieImageAsset, Android.Graphics.Bitmap?> funcAssetLoad)
        : Java.Lang.Object, IImageAssetDelegate
    {
        private readonly Func<LottieImageAsset, Android.Graphics.Bitmap?> _funcAssetLoad = funcAssetLoad;

        public Android.Graphics.Bitmap? FetchBitmap(LottieImageAsset? asset)
            => asset is null ? null : _funcAssetLoad(asset);
    }
}
