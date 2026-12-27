using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Windows.Input;
using Microsoft.Maui.Controls;

namespace Lottie.Maui
{
    public class AnimationView : View
    {
        /// <summary>The <see cref="RepeatCount"/> value that repeats the animation forever, on Android and iOS.</summary>
        public const int RepeatForever = -1;

        //public static readonly BindableProperty ImageProperty = BindableProperty.Create(nameof(Image),
        //    typeof(ImageSource), typeof(AnimationView), default(ImageSource));

        public static readonly BindableProperty AnimationProperty = BindableProperty.Create(nameof(Animation),
            typeof(object), typeof(AnimationView), default(object), propertyChanged: OnAnimationInputChanged);

        public static readonly BindableProperty AnimationSourceProperty = BindableProperty.Create(nameof(AnimationSource),
            typeof(AnimationSource), typeof(AnimationView), AnimationSource.AssetOrBundle, propertyChanged: OnAnimationInputChanged);

        public static readonly BindableProperty CacheCompositionProperty = BindableProperty.Create(nameof(CacheComposition),
            typeof(bool), typeof(AnimationView), true);

        public static readonly BindableProperty FallbackResourceProperty = BindableProperty.Create(nameof(FallbackResource),
            typeof(ImageSource), typeof(AnimationView), default(ImageSource));

        //public static readonly BindableProperty CompositionProperty = BindableProperty.Create(nameof(Composition),
        //    typeof(ILottieComposition), typeof(AnimationView), default(ILottieComposition));

        public static readonly BindableProperty MinFrameProperty = BindableProperty.Create(nameof(MinFrame),
            typeof(int), typeof(AnimationView), int.MinValue);

        public static readonly BindableProperty MinProgressProperty = BindableProperty.Create(nameof(MinProgress),
            typeof(float), typeof(AnimationView), float.MinValue);

        public static readonly BindableProperty MaxFrameProperty = BindableProperty.Create(nameof(MaxFrame),
            typeof(int), typeof(AnimationView), int.MinValue);

        public static readonly BindableProperty MaxProgressProperty = BindableProperty.Create(nameof(MaxProgress),
            typeof(float), typeof(AnimationView), float.MinValue);

        public static readonly BindableProperty SpeedProperty = BindableProperty.Create(nameof(Speed),
            typeof(float), typeof(AnimationView), 1.0f);

        public static readonly BindableProperty RepeatModeProperty = BindableProperty.Create(nameof(RepeatMode),
            typeof(RepeatMode), typeof(AnimationView), RepeatMode.Restart);

        public static readonly BindableProperty RepeatCountProperty = BindableProperty.Create(nameof(RepeatCount),
            typeof(int), typeof(AnimationView), 0);

        public static readonly BindableProperty IsAnimatingProperty = BindableProperty.Create(nameof(IsAnimating),
            typeof(bool), typeof(AnimationView), false);

        public static readonly BindableProperty ImageAssetsFolderProperty = BindableProperty.Create(nameof(ImageAssetsFolder),
            typeof(string), typeof(AnimationView), default(string), propertyChanged: OnAnimationInputChanged);

        //public static new readonly BindableProperty ScaleProperty = BindableProperty.Create(nameof(Scale),
        //    typeof(float), typeof(AnimationView), 1.0f);

        public static readonly BindableProperty FrameProperty = BindableProperty.Create(nameof(Frame),
            typeof(int), typeof(AnimationView), default(int));

        public static readonly BindableProperty ProgressProperty = BindableProperty.Create(nameof(Progress),
            typeof(float), typeof(AnimationView), 0.0f);

        //TODO: Maybe make TimeSpan
        public static readonly BindableProperty DurationProperty = BindableProperty.Create(nameof(Duration),
            typeof(long), typeof(AnimationView), default(long));

        public static readonly BindableProperty AutoPlayProperty = BindableProperty.Create(nameof(AutoPlay),
            typeof(bool), typeof(AnimationView), true);

        public static readonly BindableProperty CommandProperty = BindableProperty.Create(nameof(Command),
            typeof(ICommand), typeof(AnimationView));

        public static readonly BindableProperty EnableMergePathsForKitKatAndAboveProperty = BindableProperty.Create("EnableMergePathsForKitKatAndAbove", // a string: nameof would name the obsolete property
            typeof(bool), typeof(AnimationView), false);

        public static readonly BindableProperty EnableMergePathsProperty = BindableProperty.Create(nameof(EnableMergePaths),
            typeof(bool), typeof(AnimationView), false);

        public static readonly BindableProperty RenderModeProperty = BindableProperty.Create(nameof(RenderMode),
            typeof(RenderMode), typeof(AnimationView), RenderMode.Automatic);

        public static readonly BindableProperty AsyncUpdatesProperty = BindableProperty.Create(nameof(AsyncUpdates),
            typeof(AsyncUpdates), typeof(AnimationView), AsyncUpdates.Automatic);

        /// <summary>
        /// Changes each time <see cref="Animation"/>, <see cref="AnimationSource"/> or <see cref="ImageAssetsFolder"/> changes,
        /// or a SetAnimationFromXxx method is called. Handlers load the animation once per version: MAUI applies every
        /// mapper key when a handler connects, and several keys lead to the same load.
        /// </summary>
        internal int AnimationVersion { get; private set; }

        /// <summary>
        /// True while a SetAnimationFromXxx method sets <see cref="AnimationSource"/> and <see cref="Animation"/>
        /// together; handlers wait for both values instead of loading the old animation with the new source type.
        /// </summary>
        internal bool IsUpdatingAnimation { get; private set; }

        /// <summary>The cache key passed with a stream by <see cref="SetAnimationFromStream(Stream, string?)"/>.</summary>
        internal string? StreamCacheKey { get; private set; }

        /// <summary>The assembly passed to <see cref="SetAnimationFromEmbeddedResource(string, Assembly?)"/>, kept as a reference
        /// so the resource is found without loading the assembly by name (which trimming and Native AOT do not support well).</summary>
        internal Assembly? ResourceAssembly { get; private set; }

        private static void OnAnimationInputChanged(BindableObject bindable, object oldValue, object newValue)
        {
            var view = (AnimationView)bindable;
            if (!view.IsUpdatingAnimation)
            {
                // Animation or AnimationSource set directly: the key and assembly of an earlier SetAnimationFromXxx call no longer apply.
                view.StreamCacheKey = null;
                view.ResourceAssembly = null;
            }
            view.AnimationVersion++;
        }

        /// <summary>
        /// Returns the duration of an animation (Frames / FrameRate * 1000)
        /// </summary>
        public long Duration
        {
            get { return (long)GetValue(DurationProperty); }
            internal set { SetValue(DurationProperty, value); }
        }

        /// <summary>
        /// Indicates if a Lottie Animation should be cached
        /// </summary>
        public bool CacheComposition
        {
            get { return (bool)GetValue(CacheCompositionProperty); }
            set { SetValue(CacheCompositionProperty, value); }
        }

        /// <summary>
        /// Set the Animation that you want to play. This can be a URL (either local path or remote), Json string, or Stream
        /// </summary>
        public object? Animation
        {
            get { return GetValue(AnimationProperty); }
            set { SetValue(AnimationProperty, value); }
        }

        /// <summary>
        /// Indicates where the Animation is located and from which source it should be loaded
        /// Default value is AssetOrBundle
        /// </summary>
        public AnimationSource AnimationSource
        {
            get { return (AnimationSource)GetValue(AnimationSourceProperty); }
            set { SetValue(AnimationSourceProperty, value); }
        }

        /// <summary>
        /// Used in case an animations fails to load
        /// </summary>
        public ImageSource? FallbackResource
        {
            get { return (ImageSource?)GetValue(FallbackResourceProperty); }
            set { SetValue(FallbackResourceProperty, value); }
        }

        //public ILottieComposition Composition
        //{
        //    get { return (ILottieComposition)GetValue(CompositionProperty); }
        //    set { SetValue(CompositionProperty, value); }
        //}

        /// <summary>
        /// Sets or gets the minimum frame that the animation will start from when playing or looping.
        /// </summary>
        public int MinFrame
        {
            get { return (int)GetValue(MinFrameProperty); }
            set { SetValue(MinFrameProperty, value); }
        }

        /// <summary>
        /// Sets or gets the minimum progress that the animation will start from when playing or looping.
        /// </summary>
        public float MinProgress
        {
            get { return (float)GetValue(MinProgressProperty); }
            set { SetValue(MinProgressProperty, value); }
        }

        /// <summary>
        /// Sets or gets the maximum frame that the animation will end at when playing or looping.
        /// </summary>
        public int MaxFrame
        {
            get { return (int)GetValue(MaxFrameProperty); }
            set { SetValue(MaxFrameProperty, value); }
        }

        /// <summary>
        /// Sets or gets the maximum progress that the animation will end at when playing or looping.
        /// </summary>
        public float MaxProgress
        {
            get { return (float)GetValue(MaxProgressProperty); }
            set { SetValue(MaxProgressProperty, value); }
        }

        /// <summary>
        /// Returns the current playback speed. This will be &lt; 0 if the animation is playing backwards.
        /// </summary>
        public float Speed
        {
            get { return (float)GetValue(SpeedProperty); }
            set { SetValue(SpeedProperty, value); }
        }

        /// <summary>
        /// What the animation does when it reaches the end and has repeats left: <see cref="RepeatMode.Restart"/> (the default)
        /// or <see cref="RepeatMode.Reverse"/>. It applies only when <see cref="RepeatCount"/> is above 0 or <see cref="RepeatForever"/>.
        /// </summary>
        public RepeatMode RepeatMode
        {
            get { return (RepeatMode)GetValue(RepeatModeProperty); }
            set { SetValue(RepeatModeProperty, value); }
        }

        /// <summary>
        /// How many extra times the animation plays after the first time. 0 (the default) plays it once;
        /// <see cref="RepeatForever"/> (-1, or any negative value) repeats it until it is stopped, on Android and iOS.
        /// </summary>
        public int RepeatCount
        {
            get { return (int)GetValue(RepeatCountProperty); }
            set { SetValue(RepeatCountProperty, value); }
        }

        /// <summary>
        /// Indicates if the Animation is playing
        /// </summary>
        public bool IsAnimating
        {
            get { return (bool)GetValue(IsAnimatingProperty); }
            internal set { SetValue(IsAnimatingProperty, value); }
        }

        /// <summary>
        /// If you use image assets, you must explicitly specify the folder in assets/ in which they are located because bodymovin uses the name filenames across all compositions
        /// </summary>
        public string? ImageAssetsFolder
        {
            get { return (string?)GetValue(ImageAssetsFolderProperty); }
            set { SetValue(ImageAssetsFolderProperty, value); }
        }

        //public new float Scale
        //{
        //    get { return (float)GetValue(ScaleProperty); }
        //    set { SetValue(ScaleProperty, value); }
        //}

        /// <summary>
        /// Sets the progress to the specified frame.
        /// If the composition isn't set yet, the progress will be set to the frame when it is.
        /// </summary>
        public int Frame
        {
            get { return (int)GetValue(FrameProperty); }
            set { SetValue(FrameProperty, value); }
        }

        /// <summary>
        /// Returns the current progress of the animation
        /// </summary>
        public float Progress
        {
            get { return (float)GetValue(ProgressProperty); }
            set { SetValue(ProgressProperty, value); }
        }

        /// <summary>
        /// When true the Lottie animation will automatically start playing when loaded
        /// </summary>
        public bool AutoPlay
        {
            get { return (bool)GetValue(AutoPlayProperty); }
            set { SetValue(AutoPlayProperty, value); }
        }

        /// <summary>
        /// Will be called when the view is clicked
        /// </summary>
        public ICommand? Command
        {
            get { return (ICommand?)GetValue(CommandProperty); }
            set { SetValue(CommandProperty, value); }
        }

        /// <summary>
        /// When true the Lottie animation will enable merge paths for devices with KitKat and above
        /// </summary>
        [Obsolete("Use EnableMergePaths. lottie-android 6 replaced this setting with a feature flag.")]
        public bool EnableMergePathsForKitKatAndAbove
        {
            get { return (bool)GetValue(EnableMergePathsForKitKatAndAboveProperty); }
            set { SetValue(EnableMergePathsForKitKatAndAboveProperty, value); }
        }

        /// <summary>
        /// Turns on merge paths (the After Effects "Merge Paths" shape operation), which Lottie leaves off by default
        /// because they can be slow. Android only; lottie-ios 2.x does not support them.
        /// </summary>
        public bool EnableMergePaths
        {
            get { return (bool)GetValue(EnableMergePathsProperty); }
            set { SetValue(EnableMergePathsProperty, value); }
        }

        /// <summary>True when either merge-path setting is on.</summary>
#pragma warning disable CS0618 // reads the obsolete property on purpose, so existing XAML keeps working
        internal bool MergePathsEnabled => EnableMergePaths || EnableMergePathsForKitKatAndAbove;
#pragma warning restore CS0618

        /// <summary>
        /// How lottie-android draws the animation: <see cref="RenderMode.Automatic"/> (the default), <see cref="RenderMode.Hardware"/>
        /// or <see cref="RenderMode.Software"/>. Android only.
        /// </summary>
        public RenderMode RenderMode
        {
            get { return (RenderMode)GetValue(RenderModeProperty); }
            set { SetValue(RenderModeProperty, value); }
        }

        /// <summary>
        /// Whether lottie-android prepares each frame on a background thread (<see cref="AsyncUpdates.Enabled"/>), which helps
        /// complex animations stay smooth. Android only. With it on, dynamic property callbacks run on that background thread.
        /// </summary>
        public AsyncUpdates AsyncUpdates
        {
            get { return (AsyncUpdates)GetValue(AsyncUpdatesProperty); }
            set { SetValue(AsyncUpdatesProperty, value); }
        }

        /// <summary>
        /// Called when the Lottie animation starts playing
        /// </summary>
        public event EventHandler? OnPlayAnimation;

        /// <summary>
        /// Called when the Lottie animation is paused
        /// </summary>
        public event EventHandler? OnPauseAnimation;

        /// <summary>
        /// Called when the Lottie animation is resumed after pausing
        /// </summary>
        public event EventHandler? OnResumeAnimation;

        /// <summary>
        /// Called when the Lottie animation is stopped
        /// </summary>
        public event EventHandler? OnStopAnimation;

        /// <summary>
        /// Called when the Lottie animation is repeated
        /// </summary>
        public event EventHandler? OnRepeatAnimation;

        private EventHandler? _clicked;

        /// <summary>
        /// Called when the Lottie animation is clicked. The view only takes taps while this event has a handler
        /// or <see cref="Command"/> is set, so it does not swallow taps meant for its parent otherwise.
        /// </summary>
        public event EventHandler? Clicked
        {
            add
            {
                _clicked += value;
                Handler?.UpdateValue(nameof(Clicked));
            }
            remove
            {
                _clicked -= value;
                Handler?.UpdateValue(nameof(Clicked));
            }
        }

        /// <summary>True when a tap on the view has something to do: a <see cref="Clicked"/> handler or a <see cref="Command"/>.</summary>
        internal bool HasClickHandlers => _clicked is not null || Command is not null;

        private EventHandler<float>? _animationUpdate;

        /// <summary>
        /// Called on every frame while the animation plays, with the current progress (0 to 1). Android only.
        /// The native per-frame listener is attached only while this event has a handler, so leave it unsubscribed when unused.
        /// </summary>
        public event EventHandler<float>? OnAnimationUpdate
        {
            add
            {
                _animationUpdate += value;
                Handler?.UpdateValue(nameof(OnAnimationUpdate));
            }
            remove
            {
                _animationUpdate -= value;
                Handler?.UpdateValue(nameof(OnAnimationUpdate));
            }
        }

        /// <summary>True when <see cref="OnAnimationUpdate"/> has a handler.</summary>
        internal bool HasAnimationUpdateHandlers => _animationUpdate is not null;

        /// <summary>
        /// Called when the Lottie animation is loaded with the Lottie Composition as parameter
        /// </summary>
        public event EventHandler<object>? OnAnimationLoaded;

        /// <summary>
        /// Called when the animation fails to load or when an exception happened when trying to play
        /// </summary>
        public event EventHandler<Exception>? OnFailure;

        /// <summary>
        /// Called when the Lottie animation is finished playing
        /// </summary>
        public event EventHandler? OnFinishedAnimation;

        internal void InvokePlayAnimation()
        {
            OnPlayAnimation?.Invoke(this, EventArgs.Empty);
        }

        internal void InvokeResumeAnimation()
        {
            OnResumeAnimation?.Invoke(this, EventArgs.Empty);
        }

        internal void InvokeStopAnimation()
        {
            OnStopAnimation?.Invoke(this, EventArgs.Empty);
        }

        internal void InvokePauseAnimation()
        {
            OnPauseAnimation?.Invoke(this, EventArgs.Empty);
        }

        internal void InvokeRepeatAnimation()
        {
            OnRepeatAnimation?.Invoke(this, EventArgs.Empty);
        }

        internal void InvokeAnimationUpdate(float progress)
        {
            _animationUpdate?.Invoke(this, progress);
        }

        internal void InvokeAnimationLoaded(object animation)
        {
            OnAnimationLoaded?.Invoke(this, animation);
        }

        internal void InvokeFailure(Exception ex)
        {
            OnFailure?.Invoke(this, ex);
        }

        internal void InvokeFinishedAnimation()
        {
            OnFinishedAnimation?.Invoke(this, EventArgs.Empty);
        }

        internal void InvokeClick()
        {
            _clicked?.Invoke(this, EventArgs.Empty);
            Command.ExecuteCommandIfPossible(this);
        }

        internal ICommand? PlayCommand { get; set; }
        internal ICommand? PauseCommand { get; set; }
        internal ICommand? ResumeCommand { get; set; }
        internal ICommand? StopCommand { get; set; }
        internal ICommand? ClickCommand { get; set; }
        internal ICommand? PlayMinAndMaxFrameCommand { get; set; }
        internal ICommand? PlayMinAndMaxProgressCommand { get; set; }
        internal ICommand? ReverseAnimationSpeedCommand { get; set; }

        /// <summary>
        /// Simulate a click action on the view
        /// </summary>
        public void Click()
        {
            ClickCommand.ExecuteCommandIfPossible(this);
        }

        /// <summary>
        /// Plays the animation from the beginning. If speed is &lt; 0, it will start at the end and play towards the beginning
        /// </summary>
        public void PlayAnimation()
        {
            PlayCommand.ExecuteCommandIfPossible();
        }

        /// <summary>
        /// Continues playing the animation from its current position. If speed &lt; 0, it will play backwards from the current position.
        /// </summary>
        public void ResumeAnimation()
        {
            ResumeCommand.ExecuteCommandIfPossible();
        }

        /// <summary>
        /// Will stop and reset the currently playing animation
        /// </summary>
        public void StopAnimation()
        {
            StopCommand.ExecuteCommandIfPossible();
        }

        /// <summary>
        /// Will pause the currently playing animation. Call ResumeAnimation to continue
        /// </summary>
        public void PauseAnimation()
        {
            PauseCommand.ExecuteCommandIfPossible();
        }

        public void PlayMinAndMaxFrame(int minFrame, int maxFrame)
        {
            PlayMinAndMaxFrameCommand.ExecuteCommandIfPossible((minFrame, maxFrame));
        }

        public void PlayMinAndMaxProgress(float minProgress, float maxProgress)
        {
            PlayMinAndMaxProgressCommand.ExecuteCommandIfPossible((minProgress, maxProgress));
        }

        /// <summary>
        /// Reverses the current animation speed. This does NOT play the animation.
        /// </summary>
        public void ReverseAnimationSpeed()
        {
            ReverseAnimationSpeedCommand.ExecuteCommandIfPossible();
        }

        /// <summary>Loads an animation from the Android assets or the iOS app bundle.</summary>
        public void SetAnimationFromAssetOrBundle(string path) => SetAnimation(AnimationSource.AssetOrBundle, path);

        /// <summary>
        /// Loads an animation embedded as a resource in <paramref name="assembly"/> (the app assembly by default).
        /// <paramref name="resourceName"/> is the full manifest name or just its end, such as <c>LottieLogo1.json</c>.
        /// The composition is cached under the assembly and resource name while <see cref="CacheComposition"/> is on.
        /// </summary>
        public void SetAnimationFromEmbeddedResource(string resourceName, Assembly? assembly = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(resourceName);
            assembly ??= Microsoft.Maui.Controls.Application.Current?.GetType().Assembly ?? GetType().Assembly;
            SetAnimation(
                AnimationSource.EmbeddedResource,
                $"resource://{resourceName}?assembly={Uri.EscapeDataString(assembly.GetName().Name ?? string.Empty)}",
                resourceAssembly: assembly);
        }

        /// <summary>Loads an animation embedded as a resource in the assembly that defines <typeparamref name="T"/>.</summary>
        public void SetAnimationFromEmbeddedResource<T>(string resourceName) =>
            SetAnimationFromEmbeddedResource(resourceName, typeof(T).Assembly);

        /// <summary>Loads an animation from a JSON string.</summary>
        public void SetAnimationFromJson(string json) => SetAnimation(AnimationSource.Json, json);

        /// <summary>Loads an animation from a URL (remote, or a local file path).</summary>
        public void SetAnimationFromUrl(string url) => SetAnimation(AnimationSource.Url, url);

        /// <summary>
        /// Loads an animation from a stream of JSON. The view owns the stream from then on: it reads it once and closes it,
        /// so do not reuse or dispose it yourself.
        /// </summary>
        public void SetAnimationFromStream(Stream stream) => SetAnimationFromStream(stream, null);

        /// <summary>
        /// Loads an animation from a stream of JSON and caches the composition under <paramref name="cacheKey"/>, so other views
        /// (for example the cells of a list) that pass the same key reuse it instead of parsing the JSON again.
        /// The view owns the stream: it closes it, unread when the key is already cached.
        /// </summary>
        public void SetAnimationFromStream(Stream stream, string? cacheKey)
        {
            ArgumentNullException.ThrowIfNull(stream);
            SetAnimation(AnimationSource.Stream, stream, cacheKey);
        }

        /// <summary>
        /// Loads an animation from streams that <paramref name="streamFactory"/> opens, so the view can reload it (after the
        /// handler reconnects, for example) without a used-up stream. The view closes each stream it opens.
        /// With <paramref name="cacheKey"/> the composition is cached and the factory is not called again while it stays cached.
        /// </summary>
        public void SetAnimationFromStream(Func<Stream> streamFactory, string? cacheKey = null)
        {
            ArgumentNullException.ThrowIfNull(streamFactory);
            SetAnimation(AnimationSource.Stream, streamFactory, cacheKey);
        }

        // Sets the source type and the value together, then asks the handler for one load. Setting them one after
        // the other used to reload the previous value with the new source type first, which raised OnFailure.
        // The load runs even when both values are unchanged, so calling a SetAnimationFromXxx method again reloads.
        private void SetAnimation(AnimationSource source, object? animation, string? cacheKey = null, Assembly? resourceAssembly = null)
        {
            IsUpdatingAnimation = true;
            try
            {
                StreamCacheKey = cacheKey;
                ResourceAssembly = resourceAssembly;
                AnimationSource = source;
                Animation = animation;
            }
            finally
            {
                IsUpdatingAnimation = false;
            }

            AnimationVersion++;
            Handler?.UpdateValue(nameof(Animation));
        }

        // Resolves an EmbeddedResource animation: "name.json" (looked up in the app assembly) or
        // "resource://name.json?assembly=<name>" as built by SetAnimationFromEmbeddedResource, which also keeps the
        // assembly itself in ResourceAssembly. The name may be the full manifest name or just its tail ("LottieLogo1.json").
        // The last successful resolution and the AnimationVersion it belongs to. A load asks for it two or three times
        // (cache key, stream, failure message), and each lookup lists the assembly's resources and may scan the loaded
        // assemblies; a list of animated cells asked for it once per cell and per key.
        private int _resolvedEmbeddedVersion = -1;
        private Assembly? _resolvedEmbeddedAssembly;
        private string? _resolvedEmbeddedName;

        internal bool TryResolveEmbeddedResource([NotNullWhen(true)] out Assembly? assembly, [NotNullWhen(true)] out string? manifestName)
        {
            if (_resolvedEmbeddedVersion == AnimationVersion && _resolvedEmbeddedAssembly is not null && _resolvedEmbeddedName is not null)
            {
                assembly = _resolvedEmbeddedAssembly;
                manifestName = _resolvedEmbeddedName;
                return true;
            }

            if (!TryResolveEmbeddedResourceUncached(out assembly, out manifestName))
                return false;

            _resolvedEmbeddedVersion = AnimationVersion;
            _resolvedEmbeddedAssembly = assembly;
            _resolvedEmbeddedName = manifestName;
            return true;
        }

        private bool TryResolveEmbeddedResourceUncached([NotNullWhen(true)] out Assembly? assembly, [NotNullWhen(true)] out string? manifestName)
        {
            assembly = null;
            manifestName = null;
            if (Animation is not string embeddedAnimation || string.IsNullOrWhiteSpace(embeddedAnimation))
                return false;

            string resourceName = embeddedAnimation;
            string? assemblyName = null;
            if (embeddedAnimation.StartsWith("resource://", StringComparison.OrdinalIgnoreCase))
            {
                var rest = embeddedAnimation.Substring("resource://".Length);
                int query = rest.IndexOf('?');
                resourceName = query >= 0 ? rest.Substring(0, query) : rest;
                const string AssemblyKey = "assembly=";
                int key = query >= 0 ? rest.IndexOf(AssemblyKey, query, StringComparison.OrdinalIgnoreCase) : -1;
                if (key >= 0)
                {
                    var value = rest.Substring(key + AssemblyKey.Length);
                    int end = value.IndexOf('&');
                    assemblyName = Uri.UnescapeDataString(end >= 0 ? value.Substring(0, end) : value);
                }
            }

            assembly = ResourceAssembly;
            if (assembly is null && !string.IsNullOrEmpty(assemblyName))
            {
                // A resource:// string written in XAML: find the assembly among the loaded ones first, then load it by name.
                assembly = AppDomain.CurrentDomain.GetAssemblies()
                    .FirstOrDefault(a => string.Equals(a.GetName().Name, assemblyName, StringComparison.OrdinalIgnoreCase));
                if (assembly is null)
                {
                    try { assembly = Assembly.Load(new AssemblyName(assemblyName)); }
                    catch (Exception ex) when (ex is FileNotFoundException or FileLoadException or BadImageFormatException or ArgumentException) { assembly = null; }
                }
            }

            assembly ??= Microsoft.Maui.Controls.Application.Current?.GetType().Assembly;
            if (assembly is null)
                return false;

            manifestName = FindManifestResourceName(assembly, resourceName);
            return manifestName is not null;
        }

        private static string? FindManifestResourceName(Assembly assembly, string resourceName)
        {
            var names = assembly.GetManifestResourceNames();
            var prefixed = $"{assembly.GetName().Name}.{resourceName}";
            foreach (var name in names)
            {
                if (string.Equals(name, resourceName, StringComparison.Ordinal) || string.Equals(name, prefixed, StringComparison.Ordinal))
                    return name;
            }

            // Resources in sub-folders are named "<Assembly>.<Folder>.<File>": match on the tail.
            var dotted = resourceName.Replace('/', '.').Replace('\\', '.');
            foreach (var name in names)
            {
                if (name.EndsWith("." + resourceName, StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith("." + dotted, StringComparison.OrdinalIgnoreCase))
                    return name;
            }
            return null;
        }

        /// <summary>Opens the embedded resource that <see cref="Animation"/> names, or returns null when it cannot be found.</summary>
        internal Stream? GetStreamFromAssembly() =>
            TryResolveEmbeddedResource(out var assembly, out var manifestName) ? assembly.GetManifestResourceStream(manifestName) : null;

        /// <summary>
        /// Opens the stream for <see cref="AnimationSource.Stream"/>: the stream itself, or a new one from a <c>Func&lt;Stream&gt;</c>.
        /// The caller closes it.
        /// </summary>
        internal Stream? OpenAnimationStream() => Animation switch
        {
            Stream stream => stream,
            Func<Stream> factory => factory(),
            _ => null,
        };

        /// <summary>
        /// The key the native caches use for this animation, or null when it should not be cached: streams are cached only
        /// under the key given to SetAnimationFromStream, embedded resources under their assembly and manifest name.
        /// </summary>
        internal string? GetCompositionCacheKey()
        {
            if (!CacheComposition)
                return null;

            return AnimationSource switch
            {
                AnimationSource.Stream => string.IsNullOrEmpty(StreamCacheKey) ? null : "stream:" + StreamCacheKey,
                AnimationSource.EmbeddedResource when TryResolveEmbeddedResource(out var assembly, out var manifestName)
                    => $"embedded:{assembly.GetName().Name}/{manifestName}",
                _ => null,
            };
        }

        // setImageAssetDelegate(ImageAssetDelegate assetDelegate) {

        // setFontAssetDelegate(

        // setTextDelegate(TextDelegate textDelegate)

        // setScaleType

        //RenderMode
    }
}
