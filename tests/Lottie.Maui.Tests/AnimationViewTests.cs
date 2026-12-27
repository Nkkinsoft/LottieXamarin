using System.Text;
using System.Text.Json;
using System.Windows.Input;
using Xunit;

namespace Lottie.Maui.Tests;

public class AnimationViewTests
{
    private const string TinyJson = """{"v":"5.7.4","fr":30,"ip":0,"op":30,"w":100,"h":100,"layers":[]}""";

    [Fact]
    public void SetAnimationFromJson_sets_source_and_value_with_one_new_version()
    {
        var view = new AnimationView();
        int before = view.AnimationVersion;

        view.SetAnimationFromJson(TinyJson);

        Assert.Equal(AnimationSource.Json, view.AnimationSource);
        Assert.Equal(TinyJson, view.Animation);
        Assert.False(view.IsUpdatingAnimation);
        Assert.True(view.AnimationVersion > before);
    }

    [Fact]
    public void Calling_a_SetAnimationFromXxx_method_again_with_the_same_value_asks_for_a_new_load()
    {
        var view = new AnimationView();
        view.SetAnimationFromJson(TinyJson);
        int version = view.AnimationVersion;

        view.SetAnimationFromJson(TinyJson);

        Assert.True(view.AnimationVersion > version);
    }

    [Fact]
    public void Stream_cache_key_is_used_only_while_CacheComposition_is_on()
    {
        var view = new AnimationView();
        view.SetAnimationFromStream(new MemoryStream(Encoding.UTF8.GetBytes(TinyJson)), "tiny");

        Assert.Equal("stream:tiny", view.GetCompositionCacheKey());

        view.CacheComposition = false;
        Assert.Null(view.GetCompositionCacheKey());
    }

    [Fact]
    public void Stream_without_a_key_is_not_cached()
    {
        var view = new AnimationView();
        view.SetAnimationFromStream(new MemoryStream(Encoding.UTF8.GetBytes(TinyJson)));

        Assert.Null(view.GetCompositionCacheKey());
    }

    [Fact]
    public void Setting_Animation_directly_drops_the_key_of_an_earlier_SetAnimationFromStream()
    {
        var view = new AnimationView();
        view.SetAnimationFromStream(new MemoryStream(Encoding.UTF8.GetBytes(TinyJson)), "tiny");

        view.Animation = new MemoryStream(Encoding.UTF8.GetBytes(TinyJson));

        Assert.Null(view.StreamCacheKey);
        Assert.Null(view.GetCompositionCacheKey());
    }

    [Fact]
    public void A_stream_factory_opens_a_new_stream_for_each_load()
    {
        int opened = 0;
        var view = new AnimationView();
        view.SetAnimationFromStream(() =>
        {
            opened++;
            return new MemoryStream(Encoding.UTF8.GetBytes(TinyJson));
        });

        using var first = view.OpenAnimationStream();
        using var second = view.OpenAnimationStream();

        Assert.Equal(2, opened);
        Assert.NotSame(first, second);
        Assert.Equal(AnimationSource.Stream, view.AnimationSource);
    }

    [Fact]
    public void Embedded_resource_is_found_by_the_end_of_its_name_and_holds_valid_lottie_json()
    {
        var view = new AnimationView();
        view.SetAnimationFromEmbeddedResource<AnimationViewTests>("tiny.json");

        using var stream = view.GetStreamFromAssembly();

        Assert.NotNull(stream);
        using var document = JsonDocument.Parse(stream);
        Assert.True(document.RootElement.TryGetProperty("layers", out _));
        Assert.True(document.RootElement.GetProperty("op").GetDouble() > document.RootElement.GetProperty("ip").GetDouble());
    }

    [Fact]
    public void Embedded_resource_cache_key_names_the_assembly_and_the_resource()
    {
        var view = new AnimationView();
        view.SetAnimationFromEmbeddedResource<AnimationViewTests>("tiny.json");

        var key = view.GetCompositionCacheKey();

        Assert.NotNull(key);
        Assert.StartsWith("embedded:Lottie.Maui.Tests/", key, StringComparison.Ordinal);
        Assert.EndsWith("tiny.json", key, StringComparison.Ordinal);
    }

    [Fact]
    public void Resource_url_written_in_XAML_finds_an_already_loaded_assembly_by_name()
    {
        var view = new AnimationView
        {
            AnimationSource = AnimationSource.EmbeddedResource,
            Animation = "resource://tiny.json?assembly=Lottie.Maui.Tests",
        };

        using var stream = view.GetStreamFromAssembly();

        Assert.NotNull(stream);
    }

    [Fact]
    public void Missing_embedded_resource_gives_no_stream()
    {
        var view = new AnimationView();
        view.SetAnimationFromEmbeddedResource<AnimationViewTests>("missing.json");

        Assert.Null(view.GetStreamFromAssembly());
        Assert.Null(view.GetCompositionCacheKey());
    }

    [Fact]
    public void The_view_takes_taps_only_while_something_handles_them()
    {
        var view = new AnimationView();
        Assert.False(view.HasClickHandlers);

        EventHandler handler = (_, _) => { };
        view.Clicked += handler;
        Assert.True(view.HasClickHandlers);

        view.Clicked -= handler;
        Assert.False(view.HasClickHandlers);

        view.Command = new TestCommand();
        Assert.True(view.HasClickHandlers);
    }

    [Fact]
    public void The_per_frame_listener_is_wanted_only_while_OnAnimationUpdate_has_a_handler()
    {
        var view = new AnimationView();
        Assert.False(view.HasAnimationUpdateHandlers);

        float last = -1;
        EventHandler<float> handler = (_, progress) => last = progress;
        view.OnAnimationUpdate += handler;
        Assert.True(view.HasAnimationUpdateHandlers);

        view.InvokeAnimationUpdate(0.5f);
        Assert.Equal(0.5f, last);

        view.OnAnimationUpdate -= handler;
        Assert.False(view.HasAnimationUpdateHandlers);
    }

    [Fact]
    public void Either_merge_path_setting_turns_merge_paths_on()
    {
        var view = new AnimationView();
        Assert.False(view.MergePathsEnabled);

        view.EnableMergePaths = true;
        Assert.True(view.MergePathsEnabled);

        view.EnableMergePaths = false;
#pragma warning disable CS0618 // the obsolete setting must keep working
        view.EnableMergePathsForKitKatAndAbove = true;
#pragma warning restore CS0618
        Assert.True(view.MergePathsEnabled);
    }

    [Fact]
    public void Performance_settings_default_to_automatic()
    {
        var view = new AnimationView();

        Assert.Equal(RenderMode.Automatic, view.RenderMode);
        Assert.Equal(AsyncUpdates.Automatic, view.AsyncUpdates);
    }

    [Fact]
    public void Embedded_resource_lookup_gives_the_same_answer_while_the_animation_is_unchanged()
    {
        var view = new AnimationView();
        view.SetAnimationFromEmbeddedResource<AnimationViewTests>("tiny.json");

        Assert.True(view.TryResolveEmbeddedResource(out var firstAssembly, out var firstName));
        Assert.True(view.TryResolveEmbeddedResource(out var secondAssembly, out var secondName));

        Assert.Same(firstAssembly, secondAssembly);
        Assert.Equal(firstName, secondName);
    }

    [Fact]
    public void Embedded_resource_lookup_is_redone_when_the_animation_changes()
    {
        var view = new AnimationView();
        view.SetAnimationFromEmbeddedResource<AnimationViewTests>("tiny.json");
        Assert.True(view.TryResolveEmbeddedResource(out _, out _));

        view.SetAnimationFromEmbeddedResource<AnimationViewTests>("missing.json");

        Assert.False(view.TryResolveEmbeddedResource(out _, out _));
        Assert.Null(view.GetStreamFromAssembly());
    }

    [Fact]
    public void Embedded_resource_lookup_is_redone_when_Animation_is_set_directly()
    {
        var view = new AnimationView();
        view.SetAnimationFromEmbeddedResource<AnimationViewTests>("tiny.json");
        Assert.True(view.TryResolveEmbeddedResource(out _, out _));

        view.Animation = "resource://missing.json?assembly=Lottie.Maui.Tests";

        Assert.False(view.TryResolveEmbeddedResource(out _, out _));
    }

    [Fact]
    public void Changing_the_image_folder_asks_for_a_new_load()
    {
        var view = new AnimationView();
        view.SetAnimationFromAssetOrBundle("anim.json");
        int version = view.AnimationVersion;

        view.ImageAssetsFolder = "images";

        Assert.True(view.AnimationVersion > version);
    }

    [Fact]
    public void Setting_Animation_to_the_value_it_already_has_does_not_reload()
    {
        var view = new AnimationView { Animation = "anim.json" };
        int version = view.AnimationVersion;

        view.Animation = "anim.json";

        Assert.Equal(version, view.AnimationVersion);
    }

    [Fact]
    public void Progress_and_Frame_count_as_set_only_once_assigned()
    {
        // The handlers apply only the one that was set, so a default Frame of 0 no longer resets a Progress set in XAML.
        var view = new AnimationView();
        Assert.False(view.IsSet(AnimationView.ProgressProperty));
        Assert.False(view.IsSet(AnimationView.FrameProperty));

        view.Progress = 0.5f;

        Assert.True(view.IsSet(AnimationView.ProgressProperty));
        Assert.False(view.IsSet(AnimationView.FrameProperty));
    }

    [Fact]
    public void Click_runs_the_command_only_when_it_can_execute()
    {
        var command = new CountingCommand { CanRun = false };
        var view = new AnimationView { Command = command };
        int clicked = 0;
        view.Clicked += (_, _) => clicked++;

        view.InvokeClick();
        Assert.Equal(1, clicked);
        Assert.Equal(0, command.Runs);

        command.CanRun = true;
        view.InvokeClick();
        Assert.Equal(2, clicked);
        Assert.Equal(1, command.Runs);
        Assert.Same(view, command.LastParameter);
    }

    private sealed class CountingCommand : ICommand
    {
        public bool CanRun { get; set; }
        public int Runs { get; private set; }
        public object? LastParameter { get; private set; }

        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => CanRun;

        public void Execute(object? parameter)
        {
            Runs++;
            LastParameter = parameter;
        }
    }

    private sealed class TestCommand : ICommand
    {
        public event EventHandler? CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
        }
    }
}
