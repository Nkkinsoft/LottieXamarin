// Copyright (c) Baseflow. All rights reserved.
// Licensed under the Apache-2.0 license. See LICENSE file in the project root for full license information.

using System;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using Android.Runtime;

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
            return LoadAsync(() => LottieCompositionFactory.FromAsset(context, fileName), cancellationToken);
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
            return LoadAsync(() => LottieCompositionFactory.FromJsonInputStream(stream, null), cancellationToken);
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
            return LoadAsync(() => LottieCompositionFactory.FromJsonString(jsonString, null), cancellationToken);
        }

        // Uses LottieCompositionFactory's LottieTask, which reports failures to a failure listener.
        // The deprecated Factory API only adds a success listener, so a failed load never completed the Task.
        private static Task<LottieComposition> LoadAsync(Func<LottieTask?> startLoad, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return Task.FromCanceled<LottieComposition>(cancellationToken);

            var lottieTask = startLoad() ?? throw new InvalidOperationException("lottie-android did not start the load.");
            var completion = new TaskCompletionSource<LottieComposition>(TaskCreationOptions.RunContinuationsAsynchronously);
            var load = new PendingLoad(lottieTask, (composition, error) =>
            {
                if (error is not null)
                    completion.TrySetException(error);
                else if (composition is not null)
                    completion.TrySetResult(composition);
                else
                    completion.TrySetException(new InvalidOperationException("Lottie returned no composition."));
            });
            load.Start();

            if (!cancellationToken.CanBeCanceled || completion.Task.IsCompleted)
                return completion.Task;

            // Runs on the thread that cancels the token. Neither call throws, so CancellationTokenSource.Cancel()
            // never throws in the caller's code because of a pending load.
            var registration = cancellationToken.Register(() =>
            {
                load.Detach();
                completion.TrySetCanceled(cancellationToken);
            });

            _ = completion.Task.ContinueWith(
                static (_, state) => ((CancellationTokenRegistration)state!).Unregister(),
                registration,
                CancellationToken.None,
                TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);

            return completion.Task;
        }

        // Listens to one LottieTask and removes its listeners once the load ends or is cancelled, so a task kept in
        // LottieCompositionFactory's cache does not hold on to them. Nothing here throws back into Java.
        // The two listeners are Java peers. They are removed from the task when the load ends and then left to the
        // GC bridge: disposing one from inside its own Java callback is not safe.
        private sealed class PendingLoad
        {
            private readonly object _gate = new();
            private readonly LottieTask _task;
            private readonly Action<LottieComposition?, Exception?> _onDone;
#pragma warning disable IDISP006 // Implement IDisposable: see the comment on the class.
            private readonly ResultListener _successListener;
            private readonly ResultListener _failureListener;
#pragma warning restore IDISP006
            private bool _attached;
            private bool _finished;

            public PendingLoad(LottieTask task, Action<LottieComposition?, Exception?> onDone)
            {
                _task = task;
                _onDone = onDone;
                _successListener = new ResultListener(this, isFailure: false);
                _failureListener = new ResultListener(this, isFailure: true);
            }

            public void Start()
            {
                lock (_gate)
                {
                    // A task that already has a result (a cached composition) calls the listener before
                    // AddListener returns and then still adds it, so remove it again in that case.
                    _task.AddListener(_successListener);
                    _task.AddFailureListener(_failureListener);
                    _attached = true;
                    if (_finished)
                        RemoveListeners();
                }
            }

            // Stops listening without reporting anything (cancellation).
            public void Detach()
            {
                lock (_gate)
                {
                    _finished = true;
                    if (_attached)
                        RemoveListeners();
                }
            }

            private void Finish(LottieComposition? composition, Exception? error)
            {
                lock (_gate)
                {
                    if (_finished)
                        return;
                    _finished = true;
                    if (_attached)
                        RemoveListeners();
                }

                _onDone(composition, error);
            }

            private void RemoveListeners()
            {
                _attached = false;
                try
                {
                    _task.RemoveListener(_successListener);
                    _task.RemoveFailureListener(_failureListener);
                }
#pragma warning disable CA1031 // Best effort, called from Java callbacks and cancellation: must not throw.
                catch (Exception ex)
#pragma warning restore CA1031
                {
                    // A listener left on a finished task is never called again.
                    System.Diagnostics.Debug.WriteLine($"Lottie: could not remove a load listener: {ex.Message}");
                }
            }

            private sealed class ResultListener(PendingLoad owner, bool isFailure) : Java.Lang.Object, ILottieListener
            {
                public void OnResult(Java.Lang.Object? result)
                {
                    if (isFailure)
                    {
                        owner.Finish(null, ToException(result));
                        return;
                    }

                    var composition = result as LottieComposition
                        ?? (result is null ? null : GetObject<LottieComposition>(result.Handle, JniHandleOwnership.DoNotTransfer));
                    owner.Finish(composition, null);
                }

                // Lottie reports a java.lang.Throwable. Java.Lang.Throwable derives from System.Exception in
                // .NET for Android (not from Java.Lang.Object), so convert the peer through JNI.
                private static Exception ToException(Java.Lang.Object? error)
                {
                    if (error is null)
                        return new InvalidOperationException("Lottie failed to load the animation.");
                    Exception? throwable = GetObject<Java.Lang.Throwable>(error.Handle, JniHandleOwnership.DoNotTransfer);
                    return throwable ?? new InvalidOperationException(error.ToString());
                }
            }
        }

        private sealed class ActionCompositionLoaded(Action<LottieComposition?> onLoaded) : Java.Lang.Object, IOnCompositionLoadedListener
        {
            private readonly Action<LottieComposition?> _onLoaded = onLoaded;

            public void OnCompositionLoaded(LottieComposition? composition)
                => _onLoaded?.Invoke(composition);
        }
    }
}
