using System.IO;
using System.Net.Http;
using Airbnb.Lottie;
using Foundation;

namespace Lottie.Maui.Platforms.Ios
{
    /// <summary>Builds lottie-ios compositions from the sources <see cref="AnimationView"/> supports.</summary>
    public static class AnimationViewExtensions
    {
        private static readonly Lazy<HttpClient> SharedHttpClient = new(() => new HttpClient { Timeout = TimeSpan.FromSeconds(30) });

        /// <summary>
        /// Creates the composition for the view's <see cref="AnimationView.Animation"/> on the calling thread (remote URLs excluded;
        /// see <see cref="DownloadCompositionAsync"/>). The handler itself parses JSON, files and streams on a background thread.
        /// </summary>
        public static LOTComposition? GetAnimation(this AnimationView animationView)
        {
            ArgumentNullException.ThrowIfNull(animationView);
            var animation = animationView.Animation;

            switch (animationView.AnimationSource)
            {
                case AnimationSource.AssetOrBundle:
                    if (animation is string name)
                    {
                        var bundle = GetAssetsBundle(animationView.ImageAssetsFolder);
                        return bundle is null ? LOTComposition.AnimationNamed(name) : LOTComposition.AnimationNamed(name, bundle);
                    }
                    return null;
                case AnimationSource.Url:
                    // Local files only here; http(s) URLs are downloaded by the handler.
                    return animation is string url ? LoadFromFile(GetLocalPath(url)) : null;
                case AnimationSource.Json:
                    return animation switch
                    {
                        string json => FromJson(json),
                        NSDictionary dictionary => LOTComposition.AnimationFromJSON(dictionary),
                        _ => null,
                    };
                case AnimationSource.Stream:
                    return LoadFromStream(animationView.OpenAnimationStream());
                case AnimationSource.EmbeddedResource:
                    return LoadFromStream(animationView.GetStreamFromAssembly());
                default:
                    return null;
            }
        }

        /// <summary>Creates a composition from a bundle name, a stream of JSON, or nothing.</summary>
        public static LOTComposition? GetAnimation(this AnimationView animationView, object? animation)
        {
            ArgumentNullException.ThrowIfNull(animationView);

            return animation switch
            {
                string name => LOTComposition.AnimationNamed(name),
                Stream stream => LoadFromStream(stream),
                _ => null,
            };
        }

        /// <summary>Downloads animation JSON from <paramref name="uri"/> and builds the composition.</summary>
        public static async Task<LOTComposition?> DownloadCompositionAsync(Uri uri, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(uri);
            var bytes = await SharedHttpClient.Value.GetByteArrayAsync(uri, cancellationToken).ConfigureAwait(false);
            using var data = NSData.FromArray(bytes);
            return FromJson(data);
        }

        /// <summary>Reads a stream of JSON, closes it and builds the composition. Safe to call on a background thread.</summary>
        internal static LOTComposition? LoadFromStream(Stream? stream)
        {
            if (stream is null) return null;
            using (stream)
            using (var data = NSData.FromStream(stream))
            {
                return data is null ? null : FromJson(data);
            }
        }

        /// <summary>
        /// Reads a local animation file and builds the composition, with images looked up next to the file as lottie-ios's
        /// animationWithFilePath: does. Safe to call on a background thread (it does not touch lottie-ios's cache).
        /// </summary>
        internal static LOTComposition? LoadFromFile(string path)
        {
            if (!File.Exists(path)) return null;
            using var data = NSData.FromFile(path);
            if (data is null) return null;
            var composition = FromJson(data);
            if (composition is not null)
                composition.RootDirectory = Path.GetDirectoryName(path);
            return composition;
        }

        /// <summary>Turns a file:// URL into a path; other strings are taken as paths.</summary>
        internal static string GetLocalPath(string url) =>
            Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.IsFile ? uri.LocalPath : url;

        internal static LOTComposition? FromJson(string json)
        {
            using var data = NSData.FromString(json, NSStringEncoding.UTF8);
            return FromJson(data);
        }

        private static LOTComposition? FromJson(NSData data)
        {
            var parsed = NSJsonSerialization.Deserialize(data, NSJsonReadingOptions.MutableContainers, out var error);
            if (error is not null)
                throw new FormatException($"The Lottie animation is not valid JSON: {error.LocalizedDescription}");
            return parsed is NSDictionary dictionary ? LOTComposition.AnimationFromJSON(dictionary) : null;
        }

        // ImageAssetsFolder names a bundle (absolute, or relative to the app bundle) holding the images.
        private static NSBundle? GetAssetsBundle(string? folder)
        {
            if (string.IsNullOrEmpty(folder)) return null;
            var path = Path.IsPathRooted(folder) ? folder : Path.Combine(NSBundle.MainBundle.BundlePath, folder);
            return NSBundle.FromPath(path);
        }
    }
}
