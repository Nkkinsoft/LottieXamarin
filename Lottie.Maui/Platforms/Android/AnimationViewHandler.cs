using Com.Airbnb.Lottie;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;

namespace Lottie.Maui.Platforms.Android
{
    /// <summary>Maps <see cref="AnimationView"/> to lottie-android's <see cref="LottieAnimationView"/>.</summary>
    public partial class AnimationViewHandler : ViewHandler<AnimationView, LottieAnimationView>
    {
        private AnimatorListener? _animatorListener;
        private AnimatorUpdateListener? _animatorUpdateListener;
        private LottieOnCompositionLoadedListener? _compositionLoadedListener;
        private LottieFailureListener? _failureListener;
        private ClickListener? _clickListener;
        private int _loadedAnimationVersion = -1;
        private bool _updateListenerAttached;

        /// <summary>The property mapper; MAUI applies every entry when the handler connects, then on each change.</summary>
        public static readonly PropertyMapper<AnimationView, AnimationViewHandler> PropertyMapper = new(ViewHandler.ViewMapper)
        {
            [nameof(AnimationView.CacheComposition)] = MapCacheComposition,
            [nameof(AnimationView.ImageAssetsFolder)] = MapImageAssetsFolderAndReload,
            [nameof(AnimationView.Animation)] = MapAnimation,
            [nameof(AnimationView.AnimationSource)] = MapAnimation,
            [nameof(AnimationView.AutoPlay)] = MapAutoPlay,
            [nameof(AnimationView.RepeatMode)] = MapRepeat,
            [nameof(AnimationView.RepeatCount)] = MapRepeat,
            [nameof(AnimationView.Speed)] = MapSpeed,
            [nameof(AnimationView.Progress)] = MapProgress,
            [nameof(AnimationView.MinFrame)] = MapMinFrame,
            [nameof(AnimationView.MaxFrame)] = MapMaxFrame,
            [nameof(AnimationView.MinProgress)] = MapMinProgress,
            [nameof(AnimationView.MaxProgress)] = MapMaxProgress,
            ["EnableMergePathsForKitKatAndAbove"] = MapEnableMergePaths, // the obsolete property, still mapped
            [nameof(AnimationView.EnableMergePaths)] = MapEnableMergePaths,
            [nameof(AnimationView.RenderMode)] = MapRenderMode,
            [nameof(AnimationView.AsyncUpdates)] = MapAsyncUpdates,
            [nameof(AnimationView.OnAnimationUpdate)] = MapAnimationUpdate,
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
        protected override LottieAnimationView CreatePlatformView() => new(Context);

        /// <inheritdoc />
        protected override void ConnectHandler(LottieAnimationView platformView)
        {
            base.ConnectHandler(platformView);

            _animatorListener = new AnimatorListener
            {
                OnAnimationStartImpl = () => { SetAnimating(true); VirtualView?.InvokePlayAnimation(); },
                OnAnimationResumeImpl = () => { SetAnimating(true); VirtualView?.InvokeResumeAnimation(); },
                OnAnimationPauseImpl = () => { SetAnimating(false); VirtualView?.InvokePauseAnimation(); },
                OnAnimationCancelImpl = () => { SetAnimating(false); VirtualView?.InvokeStopAnimation(); },
                OnAnimationEndImpl = () => { SetAnimating(false); VirtualView?.InvokeFinishedAnimation(); },
                OnAnimationRepeatImpl = () => VirtualView?.InvokeRepeatAnimation(),
            };
            _animatorUpdateListener = new AnimatorUpdateListener
            {
                OnAnimationUpdateImpl = progress => VirtualView?.InvokeAnimationUpdate(progress),
                // One JNI call for a primitive float instead of boxing AnimatedValue into a java.lang.Float every frame.
                ReadProgress = () => PlatformView?.Progress ?? 0f,
            };
            _compositionLoadedListener = new LottieOnCompositionLoadedListener
            {
                OnCompositionLoadedImpl = composition =>
                {
                    if (VirtualView is not { } view || composition is not LottieComposition loaded) return;
                    view.Duration = (long)loaded.Duration;
                    view.InvokeAnimationLoaded(loaded);
                },
            };
            _failureListener = new LottieFailureListener
            {
                OnResultImpl = exception => VirtualView?.InvokeFailure(exception),
            };
            _clickListener = new ClickListener
            {
                OnClickImpl = () => VirtualView?.InvokeClick(),
            };

            platformView.AddAnimatorListener(_animatorListener);
            // The per-frame update listener is attached by MapAnimationUpdate, only while OnAnimationUpdate has a handler.
            platformView.AddLottieOnCompositionLoadedListener(_compositionLoadedListener);
            platformView.SetFailureListener(_failureListener);
            // The click listener is attached by MapClickable, only while Clicked or Command is set.

            if (VirtualView is { } virtualView)
                BindPlaybackCommands(virtualView, platformView);
        }

        /// <inheritdoc />
        protected override void DisconnectHandler(LottieAnimationView platformView)
        {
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

            platformView.CancelAnimation();
            if (_animatorListener is not null) platformView.RemoveAnimatorListener(_animatorListener);
            if (_animatorUpdateListener is not null && _updateListenerAttached) platformView.RemoveUpdateListener(_animatorUpdateListener);
            _updateListenerAttached = false;
            if (_compositionLoadedListener is not null) platformView.RemoveLottieOnCompositionLoadedListener(_compositionLoadedListener);
            platformView.SetFailureListener(null);
            platformView.SetOnClickListener(null);

            // The listeners are Java peers: release them now instead of waiting for the GC bridge.
            _animatorListener?.Dispose();
            _animatorUpdateListener?.Dispose();
            _compositionLoadedListener?.Dispose();
            _failureListener?.Dispose();
            _clickListener?.Dispose();
            _animatorListener = null;
            _animatorUpdateListener = null;
            _compositionLoadedListener = null;
            _failureListener = null;
            _clickListener = null;

            _loadedAnimationVersion = -1; // a reconnected handler gets a new platform view to load into
            base.DisconnectHandler(platformView);
        }

        private void SetAnimating(bool animating)
        {
            if (VirtualView is { } view && view.IsAnimating != animating) view.IsAnimating = animating;
        }

        /// <summary>Loads the animation and starts it when <see cref="AnimationView.AutoPlay"/> is set.</summary>
        /// <remarks>
        /// Both the <see cref="AnimationView.Animation"/> and <see cref="AnimationView.AnimationSource"/> keys map here, and
        /// MAUI applies every key when the handler connects: the view's AnimationVersion makes that one load, not two.
        /// A second load would also fail for <see cref="AnimationSource.Stream"/>, whose stream is closed after the first read.
        /// </remarks>
        public static void MapAnimation(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is null || view.IsUpdatingAnimation || handler._loadedAnimationVersion == view.AnimationVersion)
                return;

            handler._loadedAnimationVersion = view.AnimationVersion;
            handler.PlatformView.TrySetAnimation(view);
            if (view.AutoPlay || view.IsAnimating)
                handler.PlatformView?.PlayAnimation();
        }

        /// <summary>Starts a loaded animation when <see cref="AnimationView.AutoPlay"/> turns on.</summary>
        public static void MapAutoPlay(AnimationViewHandler handler, AnimationView view)
        {
            if (view.AutoPlay && handler.PlatformView is { Composition: not null, IsAnimating: false } platformView)
                platformView.PlayAnimation();
        }

        /// <summary>Applies <see cref="AnimationView.RepeatMode"/> and <see cref="AnimationView.RepeatCount"/>.</summary>
        public static void MapRepeat(AnimationViewHandler handler, AnimationView view) =>
            handler.PlatformView?.ConfigureRepeat(view.RepeatMode, view.RepeatCount);

        /// <summary>Attaches the per-frame update listener only while <see cref="AnimationView.OnAnimationUpdate"/> has a handler.</summary>
        /// <remarks>Every attached listener costs a Java-to-.NET call on each frame, even when nothing listens to the event.</remarks>
        public static void MapAnimationUpdate(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is not { } platformView || handler._animatorUpdateListener is not { } listener) return;

            bool wanted = view.HasAnimationUpdateHandlers;
            if (wanted == handler._updateListenerAttached) return;
            if (wanted)
                platformView.AddAnimatorUpdateListener(listener);
            else
                platformView.RemoveUpdateListener(listener);
            handler._updateListenerAttached = wanted;
        }

        /// <summary>Applies <see cref="AnimationView.RenderMode"/>.</summary>
        public static void MapRenderMode(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView)
                platformView.RenderMode = view.RenderMode.ToNative();
        }

        /// <summary>Applies <see cref="AnimationView.AsyncUpdates"/>.</summary>
        public static void MapAsyncUpdates(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView)
                platformView.AsyncUpdates = view.AsyncUpdates.ToNative();
        }

        /// <summary>Applies <see cref="AnimationView.Speed"/>.</summary>
        public static void MapSpeed(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.Speed = view.Speed;
        }

        /// <summary>Applies <see cref="AnimationView.Progress"/> once it has been set.</summary>
        /// <remarks>
        /// Progress and <see cref="AnimationView.Frame"/> both move the playhead, and MAUI applies every key when the handler
        /// connects: applying the unset one too reset a Progress set in XAML to the first frame.
        /// </remarks>
        public static void MapProgress(AnimationViewHandler handler, AnimationView view)
        {
            if (view.IsSet(AnimationView.ProgressProperty) && handler.PlatformView is { } platformView)
                platformView.Progress = view.Progress;
        }

        /// <summary>Applies <see cref="AnimationView.CacheComposition"/>.</summary>
        public static void MapCacheComposition(AnimationViewHandler handler, AnimationView view) =>
            handler.PlatformView?.SetCacheComposition(view.CacheComposition);

        /// <summary>Applies <see cref="AnimationView.MinFrame"/> when set.</summary>
        public static void MapMinFrame(AnimationViewHandler handler, AnimationView view)
        {
            if (view.MinFrame != int.MinValue) handler.PlatformView?.SetMinFrame(view.MinFrame);
        }

        /// <summary>Applies <see cref="AnimationView.MaxFrame"/> when set.</summary>
        public static void MapMaxFrame(AnimationViewHandler handler, AnimationView view)
        {
            if (view.MaxFrame != int.MinValue) handler.PlatformView?.SetMaxFrame(view.MaxFrame);
        }

        /// <summary>Applies <see cref="AnimationView.MinProgress"/> when set.</summary>
        public static void MapMinProgress(AnimationViewHandler handler, AnimationView view)
        {
            if (view.MinProgress != float.MinValue) handler.PlatformView?.SetMinProgress(view.MinProgress);
        }

        /// <summary>Applies <see cref="AnimationView.MaxProgress"/> when set.</summary>
        public static void MapMaxProgress(AnimationViewHandler handler, AnimationView view)
        {
            if (view.MaxProgress != float.MinValue) handler.PlatformView?.SetMaxProgress(view.MaxProgress);
        }

        /// <summary>Applies <see cref="AnimationView.ImageAssetsFolder"/>.</summary>
        public static void MapImageAssetsFolder(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView)
                platformView.ImageAssetsFolder = string.IsNullOrEmpty(view.ImageAssetsFolder) ? null : view.ImageAssetsFolder;
        }

        /// <summary>Applies <see cref="AnimationView.ImageAssetsFolder"/> and reloads the animation so its images come from the new folder.</summary>
        /// <remarks>lottie-android reads the folder when it first draws an image, so changing it later had no effect.</remarks>
        public static void MapImageAssetsFolderAndReload(AnimationViewHandler handler, AnimationView view)
        {
            MapImageAssetsFolder(handler, view);
            MapAnimation(handler, view);
        }

        /// <summary>Applies <see cref="AnimationView.EnableMergePaths"/> (or the older EnableMergePathsForKitKatAndAbove) through lottie-android's feature flag.</summary>
        public static void MapEnableMergePaths(AnimationViewHandler handler, AnimationView view) =>
            handler.PlatformView?.EnableFeatureFlag(LottieFeatureFlag.MergePathsApi19, view.MergePathsEnabled);

        /// <summary>Applies <see cref="AnimationView.Frame"/> once it has been set (see <see cref="MapProgress"/>).</summary>
        public static void MapFrame(AnimationViewHandler handler, AnimationView view)
        {
            if (view.IsSet(AnimationView.FrameProperty) && handler.PlatformView is { } platformView)
                platformView.Frame = view.Frame;
        }

        /// <summary>Makes the view clickable only while <see cref="AnimationView.Clicked"/> or <see cref="AnimationView.Command"/> is set.</summary>
        /// <remarks>An attached click listener makes an Android view clickable, so it took taps meant for its parent (a CollectionView item, a TapGestureRecognizer).</remarks>
        public static void MapClickable(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is not { } platformView) return;
            bool wantsClicks = view.HasClickHandlers;
            platformView.SetOnClickListener(wantsClicks ? handler._clickListener : null);
            platformView.Clickable = wantsClicks; // SetOnClickListener(null) does not reset it
        }

        private static void BindPlaybackCommands(AnimationView view, LottieAnimationView platformView)
        {
            view.PlayCommand = new Command(platformView.PlayAnimation);
            view.PauseCommand = new Command(platformView.PauseAnimation);
            view.ResumeCommand = new Command(platformView.ResumeAnimation);
            view.StopCommand = new Command(() =>
            {
                platformView.CancelAnimation();
                platformView.Progress = 0f;
            });
            view.ClickCommand = new Command(() => platformView.PerformClick());
            view.PlayMinAndMaxFrameCommand = new Command(parameter =>
            {
                if (parameter is ValueTuple<int, int> frames)
                {
                    platformView.SetMinAndMaxFrame(frames.Item1, frames.Item2);
                    platformView.PlayAnimation();
                }
            });
            view.PlayMinAndMaxProgressCommand = new Command(parameter =>
            {
                if (parameter is ValueTuple<float, float> progress)
                {
                    platformView.SetMinAndMaxProgress(progress.Item1, progress.Item2);
                    platformView.PlayAnimation();
                }
            });
            view.ReverseAnimationSpeedCommand = new Command(platformView.ReverseAnimationSpeed);
        }
    }
}
