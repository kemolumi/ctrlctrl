using Ico.Reader;
using Ico.Reader.Data;
using System.Collections.Concurrent;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Desktop.Helpers
{
    public static class IconFetcher
    {
        private static readonly IcoReader Reader = new();
        private static readonly ConcurrentDictionary<(string, int, int), ImageSource> Cache = new();

        /// <param name="path">File to read.</param>
        /// <param name="pixelSize">Wanted width in pixels.</param>
        /// <param name="groupIndex">Which icon in an exe/dll (0 = first).</param>
        /// <returns>A frozen image, or null if no icon could be read.</returns>
        public static ImageSource? Get(string? path, int pixelSize = 32, int groupIndex = 0)
        {
            if (string.IsNullOrWhiteSpace(path) || groupIndex < 0) return null;

            var key = (path.ToUpperInvariant(), pixelSize, groupIndex);
            if (Cache.TryGetValue(key, out var cached)) return cached;

            try
            {
                var data = Reader.Read(path);
                if (data == null) return null;

                var groups = data.IconGroups.Cast<IIcoGroup>().ToList();
                if (groupIndex >= groups.Count) return null;

                var images = data.GetImageReferences(groups[groupIndex]);

                var best = images.Where(i => i.Width >= pixelSize)
                                 .OrderBy(i => i.Width)
                                 .ThenByDescending(i => i.BitCount)
                                 .FirstOrDefault()
                           ?? images.OrderByDescending(i => i.Width)
                                    .ThenByDescending(i => i.BitCount)
                                    .FirstOrDefault();
                if (best == null) return null;

                return Cache.GetOrAdd(key, ToImageSource(data.GetImage(best)));
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static Task<ImageSource?> GetAsync(string? path, int pixelSize = 32, int groupIndex = 0)
                => Task.Run(() => Get(path, pixelSize, groupIndex));

        public static void ClearCache() => Cache.Clear();

        private static BitmapImage ToImageSource(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();

            return bitmap;
        }
    }
}