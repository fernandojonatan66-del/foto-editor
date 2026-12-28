using System.Runtime.InteropServices;
using CoreGraphics;
using FotoEditor.Core;
using Foundation;
using Photos;
using UIKit;

namespace FotoEditor.Mobile;

// Akses galeri iPhone: daftar foto, muat, simpan, dan konversi piksel.
static class PhotoLibrary
{
    const string ExportKey = "exports";
    const CGBitmapFlags Argb = CGBitmapFlags.ByteOrder32Little | CGBitmapFlags.PremultipliedFirst;

    static PHFetchOptions Newest() => new()
    {
        SortDescriptors = new[] { new NSSortDescriptor("creationDate", false) }
    };

    static List<PHAsset> ToList(PHFetchResult result)
    {
        var list = new List<PHAsset>();
        for (nint i = 0; i < result.Count; i++)
            if (result.ObjectAt(i) is PHAsset a && a.MediaType == PHAssetMediaType.Image) list.Add(a);
        return list;
    }

    public static List<PHAsset> All() => ToList(PHAsset.FetchAssets(PHAssetMediaType.Image, Newest()));

    public static List<PHAsset> InAlbum(PHAssetCollection album) => ToList(PHAsset.FetchAssets(album, Newest()));

    public static List<PHAsset> Exports()
    {
        var ids = NSUserDefaults.StandardUserDefaults.StringArrayForKey(ExportKey);
        if (ids == null || ids.Length == 0) return new();
        return ToList(PHAsset.FetchAssetsUsingLocalIdentifiers(ids, Newest()));
    }

    public static Task<UIImage> Load(PHAsset asset)
    {
        var done = new TaskCompletionSource<UIImage>();
        var options = new PHImageRequestOptions
        {
            DeliveryMode = PHImageRequestOptionsDeliveryMode.HighQualityFormat,
            NetworkAccessAllowed = true
        };
        PHImageManager.DefaultManager.RequestImageForAsset(asset, new CGSize(2560, 2560),
            PHImageContentMode.AspectFit, options, (image, info) => done.TrySetResult(image));
        return done.Task;
    }

    // Menggambar ulang foto (orientasi ikut dibetulkan) lalu mengambil pikselnya.
    public static ImageData ToData(UIImage image, int maxSide)
    {
        if (image == null) throw new InvalidImageException("Foto tidak bisa dibuka.");
        double w = image.Size.Width * image.CurrentScale, h = image.Size.Height * image.CurrentScale;
        double scale = Math.Min(1.0, maxSide / Math.Max(w, h));
        int width = Math.Max(1, (int)(w * scale)), height = Math.Max(1, (int)(h * scale));

        var format = new UIGraphicsImageRendererFormat { Scale = 1 };
        var upright = new UIGraphicsImageRenderer(new CGSize(width, height), format)
            .CreateImage(_ => image.Draw(new CGRect(0, 0, width, height)));

        var pixels = new int[width * height];
        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            using var space = CGColorSpace.CreateDeviceRGB();
            using var context = new CGBitmapContext(handle.AddrOfPinnedObject(), width, height, 8, width * 4, space, Argb);
            context.DrawImage(new CGRect(0, 0, width, height), upright.CGImage);
        }
        finally { handle.Free(); }
        return new ImageData(width, height, pixels);
    }

    public static UIImage ToImage(ImageData data)
    {
        var pixels = data.CopyPixels();
        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            using var space = CGColorSpace.CreateDeviceRGB();
            using var context = new CGBitmapContext(handle.AddrOfPinnedObject(), data.Width, data.Height, 8, data.Width * 4, space, Argb);
            return UIImage.FromImage(context.ToImage());
        }
        finally { handle.Free(); }
    }

    public static Task Save(UIImage image)
    {
        var done = new TaskCompletionSource<bool>();
        string id = null;
        PHPhotoLibrary.SharedPhotoLibrary.PerformChanges(
            () => id = PHAssetChangeRequest.FromImage(image).PlaceholderForCreatedAsset.LocalIdentifier,
            (ok, error) =>
            {
                if (!ok) { done.TrySetException(new IOException(error?.LocalizedDescription ?? "Gagal menyimpan.")); return; }
                var old = NSUserDefaults.StandardUserDefaults.StringArrayForKey(ExportKey) ?? Array.Empty<string>();
                var all = NSArray.FromStrings(old.Append(id).ToArray());
                NSUserDefaults.StandardUserDefaults[ExportKey] = all;
                done.TrySetResult(true);
            });
        return done.Task;
    }
}
