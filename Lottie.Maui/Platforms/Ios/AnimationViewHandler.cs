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

        /// <summary>Loads the animation (remote URLs asynchronously) and starts it when <see cref="AnimationView.AutoPlay"/> is set.</summary>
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
            // lottie-ios 2.x only loops forever natively; finite repeats are counted in OnAnimationCompleted.
            platformView.LoopAnimation = view.RepeatMode == RepeatMode.Infinite;
            handler._completedRepeatCount = 0;
        }

        /// <summary>Applies <see cref="AnimationView.Speed"/>.</summary>
        public static void MapSpeed(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.AnimationSpeed = view.Speed;
        }

        /// <summary>Applies <see cref="AnimationView.Progress"/>.</summary>
        public static void MapProgress(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.AnimationProgress = view.Progress;
        }

        /// <summary>Applies <see cref="AnimationView.CacheComposition"/>.</summary>
        public static void MapCacheComposition(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.CacheEnable = view.CacheComposition;
        }

        /// <summary>Applies <see cref="AnimationView.Frame"/>.</summary>
        public static void MapFrame(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { SceneModel: not null } platformView)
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

            if (view.AnimationSource == AnimationSource.Url && view.Animation is string url
                && Uri.TryCreate(url, UriKind.Absolute, out var uri) && !uri.IsFile)
            {
                _loadCancellation = new CancellationTokenSource();
                _ = LoadFromUrlAsync(view, uri, _loadCancellation.Token);
                return;
            }

            try
            {
                ApplyComposition(view, view.GetAnimation());
            }
            catch (Exception ex)
            {
                view.InvokeFailure(ex);
            }
        }

        private async Task LoadFromUrlAsync(AnimationView view, Uri uri, CancellationToken cancellationToken)
        {
            try
            {
                var composition = await AnimationViewExtensions.DownloadCompositionAsync(uri, cancellationToken).ConfigureAwait(false);
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (!cancellationToken.IsCancellationRequested && ReferenceEquals(VirtualView, view))
                        ApplyComposition(view, composition);
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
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
            if (view.AutoPlay || view.IsAnimating) Play();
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

            bool infinite = view.RepeatMode == RepeatMode.Infinite || view.RepeatCount < 0;
            bool repeat = (view.RepeatMode is RepeatMode.Restart or RepeatMode.Reverse or RepeatMode.Infinite)
                && (infinite || _completedRepeatCount < view.RepeatCount);
            if (repeat)
            {
                _completedRepeatCount++;
                if (view.RepeatMode == RepeatMode.Reverse)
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
