using Android.Animation;
using Android.OS;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.Activity.Result;
using AndroidX.Activity.Result.Contract;
using AndroidX.AppCompat.App;
using AndroidX.AppCompat.Widget;
using AndroidX.Core.View;
using AndroidX.Fragment.App;
using Com.Airbnb.Lottie;
using Google.Android.Material.Snackbar;
using AlertDialog = AndroidX.AppCompat.App.AlertDialog;
using Fragment = AndroidX.Fragment.App.Fragment;
using Toolbar = AndroidX.AppCompat.Widget.Toolbar;
using Uri = Android.Net.Uri;

namespace LottieSamples.Droid
{
    /// <summary>
    /// Plays an animation picked from the app's assets, a JSON file on the device or a URL, with play, restart, loop,
    /// scale and render-mode controls. Loads go through LottieCompositionFactory's task-based methods, which report
    /// failures instead of never calling back.
    /// </summary>
    public class AnimationFragment : Fragment, Animator.IAnimatorListener, ValueAnimator.IAnimatorUpdateListener
    {
        public const string ExtraAnimationName = "animation_name";
        public const string AssetRequestKey = "choose_asset";
        private const float ScaleSliderFactor = 50f;

        private static readonly Dictionary<string, string> AssetFolders = new(StringComparer.Ordinal)
        {
            ["WeAccept.json"] = "Images/WeAccept",
        };

        private ViewGroup? instructionsContainer;
        private ViewGroup? animationContainer;
        private LottieAnimationView? animationView;
        private AppCompatSeekBar? seekBar;
        private AppCompatSeekBar? scaleSeekBar;
        private TextView? scaleTextView;
        private ImageButton? invertButton;
        private ImageButton? playButton;
        private ImageButton? loopButton;
        private TextView? animationNameView;
        private ActivityResultLauncher? openFileLauncher;
        private CancellationTokenSource? loadCancellation;

        public override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // Replaces StartActivityForResult/OnActivityResult and SetTargetFragment, which AndroidX deprecated.
            openFileLauncher = RegisterForActivityResult(new ActivityResultContracts.GetContent(), new ResultCallback(result =>
            {
                if (result is Uri uri)
                    LoadFile(uri);
            }));
            ParentFragmentManager!.SetFragmentResultListener(AssetRequestKey, this, new AssetResultListener((_, bundle) =>
            {
                if (bundle?.GetString(ExtraAnimationName) is { Length: > 0 } assetName)
                    LoadAsset(assetName);
            }));
        }

        public override View? OnCreateView(LayoutInflater? inflater, ViewGroup? container, Bundle? savedInstanceState)
        {
            var view = inflater!.Inflate(Resource.Layout.fragment_animation, container, false)!;

            var toolbar = view.FindViewById<Toolbar>(Resource.Id.toolbar)!;
            instructionsContainer = view.FindViewById<ViewGroup>(Resource.Id.instructions)!;
            animationContainer = view.FindViewById<ViewGroup>(Resource.Id.animation_container)!;
            var lottieView = animationView = view.FindViewById<LottieAnimationView>(Resource.Id.animation_view)!;
            seekBar = view.FindViewById<AppCompatSeekBar>(Resource.Id.seek_bar)!;
            invertButton = view.FindViewById<ImageButton>(Resource.Id.invert_colors)!;
            playButton = view.FindViewById<ImageButton>(Resource.Id.play_button)!;
            var scaleBar = scaleSeekBar = view.FindViewById<AppCompatSeekBar>(Resource.Id.scale_seek_bar)!;
            var scaleText = scaleTextView = view.FindViewById<TextView>(Resource.Id.scale_text)!;
            loopButton = view.FindViewById<ImageButton>(Resource.Id.loop)!;
            animationNameView = view.FindViewById<TextView>(Resource.Id.animation_name)!;

            playButton.Click += PlayButton_Click;
            view.FindViewById<ImageButton>(Resource.Id.restart)!.Click += RestartButton_Click;
            loopButton.Click += LoopButton_Click;
            invertButton.Click += InvertButton_Click;
            view.FindViewById<ImageButton>(Resource.Id.load_asset)!.Click += LoadAssetButton_Click;
            view.FindViewById<ImageButton>(Resource.Id.load_file)!.Click += LoadFileButton_Click;
            view.FindViewById<ImageButton>(Resource.Id.load_url)!.Click += LoadUrlButton_Click;
            // Scanning a QR code needs a barcode library this sample does not ship, so the button is hidden.
            view.FindViewById<ImageButton>(Resource.Id.qrscan)!.Visibility = ViewStates.Gone;

            ((AppCompatActivity)RequireActivity()!).SetSupportActionBar(toolbar);
            toolbar.SetNavigationIcon(Resource.Drawable.ic_back);
            toolbar.NavigationClick += (_, _) => ParentFragmentManager!.PopBackStack();

            lottieView.AddAnimatorListener(this);
            lottieView.AddAnimatorUpdateListener(this);
            SetLooping(true);
            PostUpdatePlayButton();

            seekBar.ProgressChanged += (_, e) =>
            {
                if (e.FromUser && !lottieView.IsAnimating)
                    lottieView.Progress = e.Progress / 100f;
            };

            scaleBar.ProgressChanged += (_, e) =>
            {
                float scale = e.Progress / ScaleSliderFactor;
                lottieView.ScaleX = scale;
                lottieView.ScaleY = scale;
                scaleText.Text = FormatScale(scale);
            };

            return view;
        }

        public override void OnViewCreated(View? view, Bundle? savedInstanceState)
        {
            base.OnViewCreated(view, savedInstanceState);
            // Replaces HasOptionsMenu/OnCreateOptionsMenu/OnOptionsItemSelected, which AndroidX deprecated.
            RequireActivity()!.AddMenuProvider(new AnimationMenu(this), ViewLifecycleOwner!, global::AndroidX.Lifecycle.Lifecycle.State.Resumed!);
        }

        public override void OnStop()
        {
            animationView?.CancelAnimation();
            base.OnStop();
        }

        public override void OnDestroyView()
        {
            loadCancellation?.Cancel();
            loadCancellation?.Dispose();
            loadCancellation = null;
            animationView?.RemoveAnimatorListener(this);
            animationView?.RemoveUpdateListener(this);
            base.OnDestroyView();
        }

        private void PlayButton_Click(object? sender, EventArgs e)
        {
            if (animationView is not { } view) return;
            if (view.IsAnimating)
            {
                view.PauseAnimation();
            }
            else
            {
                if (view.Progress >= 1f)
                    view.Progress = 0f;
                view.ResumeAnimation();
            }
            PostUpdatePlayButton();
        }

        private void RestartButton_Click(object? sender, EventArgs e)
        {
            if (animationView is not { } view) return;
            bool restart = view.IsAnimating;
            view.CancelAnimation();
            view.Progress = 0f;
            if (restart)
                view.PlayAnimation();
        }

        private void LoopButton_Click(object? sender, EventArgs e) => SetLooping(loopButton is { Activated: false });

        private void SetLooping(bool loop)
        {
            if (loopButton is not null) loopButton.Activated = loop;
            // LottieAnimationView.Loop(bool) is deprecated: a repeat count of Infinite (-1) loops.
            if (animationView is not null) animationView.RepeatCount = loop ? LottieDrawable.Infinite : 0;
        }

        private void InvertButton_Click(object? sender, EventArgs e)
        {
            if (animationContainer is null || invertButton is null) return;
            animationContainer.Activated = !animationContainer.Activated;
            invertButton.Activated = animationContainer.Activated;
        }

        private void LoadAssetButton_Click(object? sender, EventArgs e)
        {
            animationView?.CancelAnimation();
            new ChooseAssetDialogFragment().Show(ParentFragmentManager!, "assets");
        }

        private void LoadFileButton_Click(object? sender, EventArgs e)
        {
            animationView?.CancelAnimation();
            try
            {
                // The old filter "*/*.json" is not a MIME type. File pickers list JSON as application/json or octet-stream.
                openFileLauncher?.Launch(new Java.Lang.String("*/*"));
            }
            catch (Android.Content.ActivityNotFoundException)
            {
                Toast.MakeText(RequireContext()!, "Please install a file manager.", ToastLength.Short)?.Show();
            }
        }

        private void LoadUrlButton_Click(object? sender, EventArgs e)
        {
            animationView?.CancelAnimation();
            var urlView = new EditText(RequireContext()!) { Hint = "https://" };
            new AlertDialog.Builder(RequireContext()!)
                .SetTitle("Enter a URL")!
                .SetView(urlView)!
                .SetPositiveButton("Load", (_, _) => LoadUrl(urlView.Text ?? string.Empty))!
                .SetNegativeButton("Cancel", (_, _) => { })!
                .Show();
        }

        private void LoadAsset(string assetName)
        {
            if (animationView is not null)
                animationView.ImageAssetsFolder = AssetFolders.TryGetValue(assetName, out var folder) ? folder : null;
            var context = RequireContext()!;
            Load(token => LottieCompositionFactory.FromAssetAsync(context, assetName, token), assetName);
        }

        private void LoadFile(Uri uri)
        {
            // Read through the ContentResolver: the old "_data" column lookup finds nothing on Android 10 and later,
            // and the old code never loaded the path it found.
            System.IO.Stream? stream;
            try
            {
                stream = RequireContext()!.ContentResolver?.OpenInputStream(uri);
            }
            catch (Java.IO.FileNotFoundException ex)
            {
                OnLoadError(ex);
                return;
            }
            if (stream is null)
            {
                OnLoadError(null);
                return;
            }
            Load(token => LottieCompositionFactory.FromJsonInputStreamAsync(stream, uri.ToString(), token), uri.LastPathSegment ?? "File");
        }

        private void LoadUrl(string url)
        {
            if (!System.Uri.TryCreate(url.Trim(), UriKind.Absolute, out var parsed) || (parsed.Scheme != "https" && parsed.Scheme != "http"))
            {
                OnLoadError(null);
                return;
            }
            // lottie downloads on its own background thread and caches the result under the URL.
            var context = RequireContext()!;
            Load(token => LottieCompositionFactory.FromUrlAsync(context, parsed.AbsoluteUri, token), "Network animation");
        }

        // One load at a time: a newer pick cancels the wait for an older one. The awaits resume on the UI thread,
        // so the views are only touched there (the old OkHttp callback touched them from a background thread).
        private async void Load(Func<CancellationToken, Task<LottieComposition>> load, string name)
        {
            loadCancellation?.Cancel();
            loadCancellation?.Dispose();
            var cancellation = loadCancellation = new CancellationTokenSource();
            try
            {
                var composition = await load(cancellation.Token);
                if (!cancellation.IsCancellationRequested)
                    SetComposition(composition, name);
            }
            catch (System.OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                if (!cancellation.IsCancellationRequested)
                    OnLoadError(ex);
            }
        }

        private void SetComposition(LottieComposition composition, string name)
        {
            if (animationView is null || View is null) return;
            if (instructionsContainer is not null) instructionsContainer.Visibility = ViewStates.Gone;
            if (seekBar is not null) seekBar.Progress = 0;
            animationView.Composition = composition;
            if (animationNameView is not null) animationNameView.Text = name;
            if (scaleTextView is not null) scaleTextView.Text = FormatScale(animationView.ScaleX);
            if (scaleSeekBar is not null) scaleSeekBar.Progress = (int)(animationView.ScaleX * ScaleSliderFactor);
            animationView.PlayAnimation();
            PostUpdatePlayButton();
        }

        private static string FormatScale(float scale) => scale.ToString("0.00", System.Globalization.CultureInfo.CurrentCulture);

        // Posted so the button reads IsAnimating after the animator has changed state.
        private void PostUpdatePlayButton() => playButton?.Post(() =>
        {
            if (playButton is not null && animationView is not null)
                playButton.Activated = animationView.IsAnimating;
        });

        private void OnLoadError(Exception? error)
        {
            if (error is not null)
                Log.Warn("LottieSample", $"Could not load the animation: {error.Message}");
            if (View is { } view)
                Snackbar.Make(view, "Failed to load animation", Snackbar.LengthLong).Show();
        }

        public void OnAnimationCancel(Animator animation) => PostUpdatePlayButton();

        public void OnAnimationEnd(Animator animation) => PostUpdatePlayButton();

        public void OnAnimationRepeat(Animator animation)
        {
        }

        public void OnAnimationStart(Animator animation) => PostUpdatePlayButton();

        public void OnAnimationUpdate(ValueAnimator animation)
        {
            if (seekBar is not null)
                seekBar.Progress = (int)(animation.AnimatedFraction * 100);
        }

        private sealed class AnimationMenu(AnimationFragment owner) : Java.Lang.Object, IMenuProvider
        {
            public void OnCreateMenu(IMenu? menu, MenuInflater? menuInflater) =>
                menuInflater?.Inflate(Resource.Menu.fragment_animation, menu);

            public bool OnMenuItemSelected(IMenuItem? menuItem)
            {
                if (menuItem is null || owner.animationView is not { } view) return false;
                if (menuItem.IsCheckable)
                    menuItem.SetChecked(!menuItem.IsChecked);

                if (menuItem.ItemId == Resource.Id.hardware_acceleration)
                {
                    view.RenderMode = menuItem.IsChecked ? RenderMode.Hardware : RenderMode.Software;
                    return true;
                }

                if (menuItem.ItemId == Resource.Id.merge_paths)
                {
                    // EnableMergePathsForKitKatAndAbove is deprecated in lottie-android 6: merge paths are a feature flag.
                    view.EnableFeatureFlag(LottieFeatureFlag.MergePathsApi19, menuItem.IsChecked);
                    return true;
                }

                return false;
            }
        }

        private sealed class ResultCallback(Action<Java.Lang.Object?> onResult) : Java.Lang.Object, IActivityResultCallback
        {
            public void OnActivityResult(Java.Lang.Object? result) => onResult(result);
        }

        private sealed class AssetResultListener(Action<string?, Bundle?> onResult) : Java.Lang.Object, IFragmentResultListener
        {
            public void OnFragmentResult(string? requestKey, Bundle? result) => onResult(requestKey, result);
        }
    }
}
