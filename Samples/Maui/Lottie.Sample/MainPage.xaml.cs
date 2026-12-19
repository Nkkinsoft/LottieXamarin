namespace Lottie.Sample;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        Embedded.SetAnimationFromEmbeddedResource<MainPage>("LottieLogo1.json");

        // A factory lets the view open a fresh stream whenever it reloads; the cache key shares the parsed animation.
        Streamed.SetAnimationFromStream(
            () => typeof(MainPage).Assembly.GetManifestResourceStream("LottieLogo1.json")
                ?? throw new InvalidOperationException("LottieLogo1.json is not embedded."),
            cacheKey: "LottieLogo1");
    }

    private void OnAnimationLoaded(object? sender, object composition) =>
        Status.Text = $"Loaded: {Logo.Duration} ms";

    private void OnFailure(object? sender, Exception error) => Status.Text = $"Failed: {error.Message}";

    private void OnLogoClicked(object? sender, EventArgs e) => Status.Text = "Tapped";

    private void OnPause(object? sender, EventArgs e) => Logo.PauseAnimation();

    private void OnResume(object? sender, EventArgs e) => Logo.ResumeAnimation();

    private void OnStop(object? sender, EventArgs e) => Logo.StopAnimation();

    private void OnPlay(object? sender, EventArgs e) => Logo.PlayAnimation();

    private void OnEmbeddedFinished(object? sender, EventArgs e) => Status.Text = "Embedded animation finished";
}
