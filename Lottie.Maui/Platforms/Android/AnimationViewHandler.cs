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

        /// <summary>The property mapper; MAUI applies every entry when the handler connects, then on each change.</summary>
        public static readonly PropertyMapper<AnimationView, AnimationViewHandler> PropertyMapper = new(ViewHandler.ViewMapper)
        {
            [nameof(AnimationView.CacheComposition)] = MapCacheComposition,
            [nameof(AnimationView.ImageAssetsFolder)] = MapImageAssetsFolder,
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
            [nameof(AnimationView.EnableMergePathsForKitKatAndAbove)] = MapEnableMergePaths,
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
            platformView.AddAnimatorUpdateListener(_animatorUpdateListener);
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
            if (_animatorUpdateListener is not null) platformView.RemoveUpdateListener(_animatorUpdateListener);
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

        /// <summary>Applies <see cref="AnimationView.Speed"/>.</summary>
        public static void MapSpeed(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.Speed = view.Speed;
        }

        /// <summary>Applies <see cref="AnimationView.Progress"/>.</summary>
        public static void MapProgress(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.Progress = view.Progress;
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

        /// <summary>Applies <see cref="AnimationView.EnableMergePathsForKitKatAndAbove"/>.</summary>
        public static void MapEnableMergePaths(AnimationViewHandler handler, AnimationView view) =>
            handler.PlatformView?.EnableMergePathsForKitKatAndAbove(view.EnableMergePathsForKitKatAndAbove);

        /// <summary>Applies <see cref="AnimationView.Frame"/>.</summary>
        public static void MapFrame(AnimationViewHandler handler, AnimationView view)
        {
            if (handler.PlatformView is { } platformView) platformView.Frame = view.Frame;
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
