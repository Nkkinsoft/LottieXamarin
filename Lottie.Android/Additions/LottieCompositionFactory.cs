// Copyright (c) Baseflow. All rights reserved.
// Licensed under the Apache-2.0 license. See LICENSE file in the project root for full license information.

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using Android.Runtime;

namespace Com.Airbnb.Lottie;

/// <summary>
/// Task-based loads on top of lottie-android's <see cref="LottieCompositionFactory"/>. Unlike the deprecated
/// <c>LottieComposition.Factory</c>, these report failures (a missing asset, invalid JSON, a network error) by faulting
/// the task, can be cancelled, and are not marked obsolete.
/// </summary>
public partial class LottieCompositionFactory
{
    /// <summary>Loads a composition from a file in the app's assets (cached under the file name by lottie).</summary>
    /// <param name="context">Android context.</param>
    /// <param name="fileName">Asset path, such as <c>animations/intro.json</c> or a <c>.zip</c> with images.</param>
    /// <param name="cancellationToken">Stops waiting for the result; lottie may still finish the load and cache it.</param>
    public static Task<LottieComposition> FromAssetAsync(Context context, string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return LottieTaskLoader.LoadAsync(() => FromAsset(context, fileName), cancellationToken);
    }

    /// <summary>Loads a composition from a raw resource (for example <c>Resource.Raw.intro</c>).</summary>
    public static Task<LottieComposition> FromRawResAsync(Context context, int rawResId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        return LottieTaskLoader.LoadAsync(() => FromRawRes(context, rawResId), cancellationToken);
    }

    /// <summary>Downloads a composition (JSON or a <c>.zip</c> with images) and caches it under the URL.</summary>
    public static Task<LottieComposition> FromUrlAsync(Context context, string url, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        return LottieTaskLoader.LoadAsync(() => FromUrl(context, url), cancellationToken);
    }

    /// <summary>
    /// Loads a composition from a stream of JSON. lottie reads the stream on a background thread and closes it, so do
    /// not dispose it yourself. With <paramref name="cacheKey"/> a cached composition is reused and the stream is closed unread.
    /// </summary>
    public static Task<LottieComposition> FromJsonInputStreamAsync(Stream stream, string? cacheKey = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        return LottieTaskLoader.LoadAsync(() => FromJsonInputStream(stream, cacheKey), cancellationToken);
    }

    /// <summary>Loads a composition from a JSON string, cached under <paramref name="cacheKey"/> when one is given.</summary>
    public static Task<LottieComposition> FromJsonStringAsync(string json, string? cacheKey = null, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        return LottieTaskLoader.LoadAsync(() => FromJsonString(json, cacheKey), cancellationToken);
    }
}

/// <summary>Turns a lottie-android <see cref="LottieTask"/> into a <see cref="Task{TResult}"/>.</summary>
internal static class LottieTaskLoader
{
    // Uses LottieCompositionFactory's LottieTask, which reports failures to a failure listener.
    // The deprecated Factory API only adds a success listener, so a failed load never completed the Task.
    internal static Task<LottieComposition> LoadAsync(Func<LottieTask?> startLoad, CancellationToken cancellationToken)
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
}
