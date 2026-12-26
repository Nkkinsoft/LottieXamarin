// Copyright (c) Baseflow. All rights reserved.
// Licensed under the Apache-2.0 license. See LICENSE file in the project root for full license information.

using System;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;

namespace Com.Airbnb.Lottie;

public partial class LottieComposition
{
    public partial class Factory
    {
        /// <summary>
        /// Asynchronously loads a composition from a file stored in /assets.
        /// </summary>
        /// <param name="context">Android context.</param>
        /// <param name="fileName">Asset file name.</param>
        /// <param name="onLoaded">Callback when composition is loaded.</param>
        /// <returns>Cancellable operation.</returns>
        /// <remarks>Like lottie-android's deprecated factory, <paramref name="onLoaded"/> is never called when the load fails. Use <see cref="FromAssetFileNameAsync"/> to observe failures.</remarks>
        public static ICancellable FromAssetFileName(Context context, string fileName, Action<LottieComposition?> onLoaded)
            => Factory.FromAssetFileName(context, fileName, new ActionCompositionLoaded(onLoaded))!;

        /// <summary>
        /// Asynchronously loads a composition from an arbitrary input stream.
        /// </summary>
        /// <param name="stream">Input stream containing JSON.</param>
        /// <param name="onLoaded">Callback when composition is loaded.</param>
        /// <returns>Cancellable operation.</returns>
        /// <remarks>Like lottie-android's deprecated factory, <paramref name="onLoaded"/> is never called when the load fails. Use <see cref="FromInputStreamAsync"/> to observe failures.</remarks>
        public static ICancellable FromInputStream(System.IO.Stream stream, Action<LottieComposition?> onLoaded)
            => Factory.FromInputStream(stream, new ActionCompositionLoaded(onLoaded))!;

        /// <summary>
        /// Asynchronously loads a composition from a JSON string. This is useful for animations loaded from the network.
        /// </summary>
        /// <param name="jsonString">JSON string containing animation data.</param>
        /// <param name="onLoaded">Callback when composition is loaded.</param>
        /// <returns>Cancellable operation.</returns>
        /// <remarks>Like lottie-android's deprecated factory, <paramref name="onLoaded"/> is never called when the load fails. Use <see cref="FromJsonStringAsync"/> to observe failures.</remarks>
        public static ICancellable FromJsonString(string jsonString, Action<LottieComposition?> onLoaded)
            => Factory.FromJsonString(jsonString, new ActionCompositionLoaded(onLoaded))!;

        /// <summary>
        /// Asynchronously loads a composition from a file stored in /assets.
        /// </summary>
        /// <param name="context">Android context.</param>
        /// <param name="fileName">Asset file name.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task that completes with the loaded composition, or faults with the error lottie reports (missing file, invalid JSON).</returns>
        public static Task<LottieComposition> FromAssetFileNameAsync(Context context, string fileName, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
            return LottieCompositionFactory.FromAssetAsync(context, fileName, cancellationToken);
        }

        /// <summary>
        /// Asynchronously loads a composition from an arbitrary input stream. Lottie closes the stream once it has read it.
        /// </summary>
        /// <param name="stream">Input stream containing JSON.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task that completes with the loaded composition, or faults with the error lottie reports.</returns>
        public static Task<LottieComposition> FromInputStreamAsync(System.IO.Stream stream, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(stream);
            return LottieCompositionFactory.FromJsonInputStreamAsync(stream, null, cancellationToken);
        }

        /// <summary>
        /// Asynchronously loads a composition from a raw JSON string. This is useful for animations loaded from the network.
        /// </summary>
        /// <param name="jsonString">JSON string containing animation data.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Task that completes with the loaded composition, or faults with the error lottie reports.</returns>
        public static Task<LottieComposition> FromJsonStringAsync(string jsonString, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(jsonString);
            return LottieCompositionFactory.FromJsonStringAsync(jsonString, null, cancellationToken);
        }

        private sealed class ActionCompositionLoaded(Action<LottieComposition?> onLoaded) : Java.Lang.Object, IOnCompositionLoadedListener
        {
            private readonly Action<LottieComposition?> _onLoaded = onLoaded;

            public void OnCompositionLoaded(LottieComposition? composition)
                => _onLoaded?.Invoke(composition);
        }
    }
}
