using Airbnb.Lottie;
using Foundation;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;
using UIKit;

namespace Lottie.Maui.Platforms.Ios
{
    /// <summary>Maps <see cref="AnimationView"/> to lottie-ios's <see cref="LOTAnimationView"/>.</summary>
    public partial class AnimationViewHandler : ViewHandler<AnimationView, LOTAnimationView>
    {
        private LOTAnimationCompletionBlock? _completionBlock;
        private UITapGestureRecognizer? _tapRecognizer;
        private CancellationTokenSource? _loadCancellation;
        private int _completedRepeatCount;
        private int _loadedAnimationVersion = -1;

        /// <summary>The property mapper; MAUI applies every entry when the handler connects, then on each change.</summary>
        public static readonly PropertyMapper<AnimationView, AnimationViewHandler> PropertyMapper = new(ViewHandler.ViewMapper)
        {
            [nameof(AnimationView.Animation)] = MapAnimation,
            [nameof(AnimationView.AnimationSource)] = MapAnimation,
            [nameof(AnimationView.ImageAssetsFolder)] = MapAnimation,
            [nameof(AnimationView.AutoPlay)] = MapAutoPlay,
            [nameof(AnimationView.RepeatMode)] = MapRepeat,
            [nameof(AnimationView.RepeatCount)] = MapRepeat,
            [nameof(AnimationView.Speed)] = MapSpeed,
            [nameof(AnimationView.Progress)] = MapProgress,
            [nameof(AnimationView.CacheComposition)] = MapCacheComposition,
            [nameof(AnimationView.Frame)] = MapFrame,
            [nameof(AnimationView.Command)] = MapClickable,
            [nameof(AnimationView.Clicked)] = MapClickable,
        };

        /// <summary>Creates the handler with the default <see cref="PropertyMapper"/>.</summary>
        public AnimationViewHandler() : base(PropertyMapper)
        {
        }

        /// <summary>Creates the handler with a custom mapper.</summary>
        public AnimationViewHandler(IPropertyMapper mapper) : base(mapper ?? PropertyMapper)
        {
        }

        /// <inheritdoc />
        protected override LOTAnimationView CreatePlatformView() => new()
        {
            AutoresizingMask = UIViewAutoresizing.All,
            ContentMode = UIViewContentMode.ScaleAspectFit,
            UserInteractionEnabled = true,
        };

        /// <inheritdoc />
        protected override void ConnectHandler(LOTAnimationView platformView)
        {
            base.ConnectHandler(platformView);

            _completionBlock = OnAnimationCompleted;
            platformView.CompletionBlock = _completionBlock;

            // LOTAnimationView is a plain UIView: a tap recognizer raises Clicked / Command.
            // Enabled by MapClickable only while Clicked or Command is set.
            _tapRecognizer = new UITapGestureRecognizer(() => VirtualView?.InvokeClick()) { Enabled = false };
            platformView.AddGestureRecognizer(_tapRecognizer);

            if (VirtualView is { } view)
                BindPlaybackCommands(view, platformView);
        }

        /// <inheritdoc />
        protected override void DisconnectHandler(LOTAnimationView platformView)
        {
            _loadCancellation?.Cancel();
            _loadCancellation?.Dispose();
            _loadCancellation = null;

            if (VirtualView is { } view)
            {
                view.PlayCommand = null;
                view.PauseCommand = null;
                view.ResumeCommand = null;
                view.StopCommand = null;
                view.ClickCommand = null;
                view.PlayMinAndMaxFrameCommand = null;
                view.PlayMinAndMaxProgressCommand = null;
                view.ReverseAnimationSpeedCommand = null;
            }

            platformView.Stop();
            platformView.CompletionBlock = null;
            _completionBlock = null;
            if (_tapRecognizer is not null)
            {
                platformView.RemoveGestureRecognizer(_tapRecognizer);
                _tapRecognizer.Dispose();
                _tapRecognizer = null;
            }
            _loadedAnimationVersion = -1; // a reconnected handler gets a new platform view to load into
            base.DisconnectHandler(platformView);
        }

        /// <summary>
        /// Loads the animation and starts it when <see cref="AnimationView.AutoPlay"/> is set. JSON, files, streams and URLs are
        /// read and parsed on a background thread; bundle animations load on the UI thread through lottie-ios's own cache.
        /// </summary>
        /// <remarks>
        /// The <see cref="AnimationView.Animation"/>, <see cref="AnimationView.AnimationSource"/> and
        /// <see cref="AnimationView.ImageAssetsFolder"/> keys all map here, and MAUI applies every key when the handler
        /// connects: the view's AnimationVersion makes that one load, not three. A second load would also fail for
        /// <see cref="AnimationSource.Stream"/>, whose stream is closed after the first read.
        /// </remarks>
        public static void MapAnimation(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is null || view.IsUpdatingAnimation || handler._loadedAnimationVersion == view.AnimationVersion)
                return;

            handler._loadedAnimationVersion = view.AnimationVersion;
            handler.LoadAnimation(view);
        }

        /// <summary>Starts a loaded animation when <see cref="AnimationView.AutoPlay"/> turns on.</summary>
        public static void MapAutoPlay(AnimationViewHandler handler, AnimationView view)
        {
            if (view.AutoPlay && handler.PlatformView is { SceneModel: not null, IsAnimationPlaying: false })
                handler.Play();
        }

        /// <summary>Applies <see cref="AnimationView.RepeatMode"/> and <see cref="AnimationView.RepeatCount"/>.</summary>
        public static void MapRepeat(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is not { } platformView) return;
            // lottie-ios 2.x only loops forever natively (with autoReverseAnimation for the back-and-forth);
            // finite repeats are counted in OnAnimationCompleted. A negative RepeatCount means forever, as on Android.
            var plan = RepeatPlan.From(view.RepeatMode, view.RepeatCount);
            platformView.LoopAnimation = plan.IsForever;
            platformView.AutoReverseAnimation = plan.IsForever && plan.Reverse;
            handler._completedRepeatCount = 0;
        }

        /// <summary>Applies <see cref="AnimationView.Speed"/>.</summary>
        public static void MapSpeed(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.AnimationSpeed = view.Speed;
        }

        /// <summary>Applies <see cref="AnimationView.Progress"/> once it has been set; it is applied again when the animation loads.</summary>
        public static void MapProgress(AnimationViewHandler handler, AnimationView view)
        {
            if (view.IsSet(AnimationView.ProgressProperty) && handler.PlatformView is { SceneModel: not null } platformView)
                platformView.AnimationProgress = view.Progress;
        }

        /// <summary>Applies <see cref="AnimationView.CacheComposition"/>.</summary>
        public static void MapCacheComposition(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.CacheEnable = view.CacheComposition;
        }

        /// <summary>Applies <see cref="AnimationView.Frame"/> once it has been set; it is applied again when the animation loads.</summary>
        public static void MapFrame(AnimationViewHandler handler, AnimationView view)
        {
            if (view.IsSet(AnimationView.FrameProperty) && handler.PlatformView is { SceneModel: not null } platformView)
                platformView.SetProgressWithFrame(NSNumber.FromInt32(view.Frame));
        }

        /// <summary>Turns the tap recognizer on only while <see cref="AnimationView.Clicked"/> or <see cref="AnimationView.Command"/> is set.</summary>
        /// <remarks>An enabled recognizer took taps meant for the parent (a CollectionView item, a TapGestureRecognizer).</remarks>
        public static void MapClickable(AnimationViewHandler handler, AnimationView view)
        {
            if (handler._tapRecognizer is { } tapRecognizer)
                tapRecognizer.Enabled = view.HasClickHandlers;
        }

        private void LoadAnimation(AnimationView view)
        {
            if (PlatformView is null) return;

            _loadCancellation?.Cancel();
            _loadCancellation?.Dispose();
            _loadCancellation = null;

            try
            {
                var source = view.AnimationSource;
                var animation = view.Animation;

                // Bundle animations (and clearing the animation) stay on the UI thread: lottie-ios looks them up in its
                // LOTAnimationCache, which is not thread-safe, and a cached hit costs nothing.
                if (source == AnimationSource.AssetOrBundle || animation is null)
                {
                    ApplyComposition(view, view.GetAnimation());
                    return;
                }

                string? cacheKey = view.GetCompositionCacheKey();
                Func<CancellationToken, Task<LOTComposition?>> load;
                Stream? openedStream = null;
                switch (source)
                {
                    case AnimationSource.Url when animation is string url && Uri.TryCreate(url, UriKind.Absolute, out var uri) && !uri.IsFile:
                        cacheKey = view.CacheComposition ? uri.AbsoluteUri : null;
                        load = token => AnimationViewExtensions.DownloadCompositionAsync(uri, token);
                        break;
                    case AnimationSource.Url when animation is string file:
                        var path = AnimationViewExtensions.GetLocalPath(file);
                        cacheKey = view.CacheComposition ? path : null; // the key lottie-ios's animationWithFilePath: uses
                        load = token => Task.Run(() => AnimationViewExtensions.LoadFromFile(path), token);
                        break;
                    case AnimationSource.Json when animation is string json:
                        load = token => Task.Run(() => AnimationViewExtensions.FromJson(json), token);
                        break;
                    case AnimationSource.Json when animation is NSDictionary dictionary:
                        load = token => Task.Run<LOTComposition?>(() => LOTComposition.AnimationFromJSON(dictionary), token);
                        break;
                    case AnimationSource.Stream:
                    case AnimationSource.EmbeddedResource:
                        if (cacheKey is not null && LOTAnimationCache.SharedCache().AnimationForKey(cacheKey) is { } cachedStream)
                        {
                            // Cached: a stream factory is not called; a stream the view was given is closed unread.
                            (animation as Stream)?.Dispose();
                            ApplyComposition(view, cachedStream);
                            return;
                        }
                        // The stream is opened here (a factory is app code) and read on the background thread.
                        openedStream = source == AnimationSource.Stream ? view.OpenAnimationStream() : view.GetStreamFromAssembly();
                        var stream = openedStream;
                        load = token => Task.Run(() => AnimationViewExtensions.LoadFromStream(stream), token);
                        break;
                    default:
                        ApplyComposition(view, null);
                        return;
                }

                if (openedStream is null && cacheKey is not null && LOTAnimationCache.SharedCache().AnimationForKey(cacheKey) is { } cached)
                {
                    ApplyComposition(view, cached); // streams were looked up in the cache before they were opened
                    return;
                }

                _loadCancellation = new CancellationTokenSource();
                _ = LoadInBackgroundAsync(view, load, cacheKey, openedStream, _loadCancellation.Token);
            }
            catch (Exception ex)
            {
                view.InvokeFailure(ex);
            }
        }

        private async Task LoadInBackgroundAsync(
            AnimationView view, Func<CancellationToken, Task<LOTComposition?>> load, string? cacheKey, Stream? openedStream, CancellationToken cancellationToken)
        {
            try
            {
                var composition = await load(cancellationToken).ConfigureAwait(false);
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (cancellationToken.IsCancellationRequested || !ReferenceEquals(VirtualView, view))
                        return;
                    if (composition is not null && cacheKey is not null)
                        LOTAnimationCache.SharedCache().AddAnimation(composition, cacheKey); // the cache is used on the UI thread only
                    ApplyComposition(view, composition);
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                openedStream?.Dispose(); // Task.Run never started: close the stream it would have read
            }
            catch (Exception ex)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (!cancellationToken.IsCancellationRequested && ReferenceEquals(VirtualView, view))
                        view.InvokeFailure(ex);
                });
            }
        }

        private void ApplyComposition(AnimationView view, LOTComposition? composition)
        {
            if (PlatformView is not { } platformView) return;

            _completedRepeatCount = 0;
            platformView.SceneModel = composition;
            platformView.AnimationSpeed = view.Speed;

            if (composition is null)
            {
                if (view.Animation is not null)
                    view.InvokeFailure(new InvalidOperationException($"Lottie could not load the animation ({view.AnimationSource})."));
                return;
            }

            view.Duration = (long)(composition.TimeDuration * 1000);
            view.InvokeAnimationLoaded(composition);
            if (view.AutoPlay || view.IsAnimating)
            {
                Play();
                return;
            }

            // A still frame: Progress or Frame set before the animation loaded (in XAML, say) had no scene to move yet.
            // Frame wins when both are set, as it is mapped after Progress.
            if (view.IsSet(AnimationView.FrameProperty))
                platformView.SetProgressWithFrame(NSNumber.FromInt32(view.Frame));
            else if (view.IsSet(AnimationView.ProgressProperty))
                platformView.AnimationProgress = view.Progress;
        }

        private void Play()
        {
            if (PlatformView is not { } platformView || VirtualView is not { } view) return;
            platformView.PlayWithCompletion(_completionBlock);
            view.IsAnimating = true;
            view.InvokePlayAnimation();
        }

        private void BindPlaybackCommands(AnimationView view, LOTAnimationView platformView)
        {
            view.PlayCommand = new Command(() =>
            {
                _completedRepeatCount = 0;
                platformView.AnimationSpeed = view.Speed; // a Reverse repeat may have left the speed negative
                Play();
            });
            view.PauseCommand = new Command(() =>
            {
                platformView.Pause();
                view.IsAnimating = false;
                view.InvokePauseAnimation();
            });
            view.ResumeCommand = new Command(() =>
            {
                platformView.PlayWithCompletion(_completionBlock);
                view.IsAnimating = true;
                view.InvokeResumeAnimation();
            });
            view.StopCommand = new Command(() =>
            {
                platformView.Stop();
                platformView.AnimationProgress = 0;
                platformView.AnimationSpeed = view.Speed;
                _completedRepeatCount = 0;
                view.IsAnimating = false;
                view.InvokeStopAnimation();
            });
            view.ClickCommand = new Command(view.InvokeClick);
            view.PlayMinAndMaxFrameCommand = new Command(parameter =>
            {
                if (parameter is ValueTuple<int, int> frames)
                {
                    _completedRepeatCount = 0;
                    platformView.PlayFromFrame(NSNumber.FromInt32(frames.Item1), NSNumber.FromInt32(frames.Item2), _completionBlock);
                    view.IsAnimating = true;
                    view.InvokePlayAnimation();
                }
            });
            view.PlayMinAndMaxProgressCommand = new Command(parameter =>
            {
                if (parameter is ValueTuple<float, float> progress)
                {
                    _completedRepeatCount = 0;
                    platformView.PlayFromProgress(progress.Item1, progress.Item2, _completionBlock);
                    view.IsAnimating = true;
                    view.InvokePlayAnimation();
                }
            });
            view.ReverseAnimationSpeedCommand = new Command(() => platformView.AnimationSpeed = -platformView.AnimationSpeed);
        }

        private void OnAnimationCompleted(bool animationFinished)
        {
            if (PlatformView is not { } platformView || VirtualView is not { } view) return;

            if (!animationFinished)
            {
                // Interrupted (stop, pause or a new play call): the command that interrupted it reports the state.
                return;
            }

            var plan = RepeatPlan.From(view.RepeatMode, view.RepeatCount);
            if (plan.IsForever || _completedRepeatCount < plan.Count)
            {
                _completedRepeatCount++;
                if (plan.Reverse)
                    platformView.AnimationSpeed = -platformView.AnimationSpeed;
                view.InvokeRepeatAnimation();
                platformView.PlayWithCompletion(_completionBlock);
                return;
            }

            platformView.AnimationSpeed = view.Speed;
            view.IsAnimating = false;
            view.InvokeFinishedAnimation();
        }
    }
}
