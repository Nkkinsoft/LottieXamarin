using Android.Content;

namespace LottieSamples.Droid
{
    public static class AssetUtils
    {
        /// <summary>The names of the .json files in <paramref name="path"/> of the app's assets, sorted.</summary>
        public static IReadOnlyList<string> GetJsonAssets(Context context, string path)
        {
            var assets = context.Assets?.List(path) ?? [];
            return assets
                .Where(item => item.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
