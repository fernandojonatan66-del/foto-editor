using Android.Content;
using Android.Graphics;
using Android.Media;
using Android.Provider;
using FotoEditor.Core;
using AUri = Android.Net.Uri;

namespace FotoEditor.Mobile;

record Photo(AUri Uri, string Album);

// Akses galeri HP: daftar foto, muat, dan simpan.
static class PhotoLibrary
{
    public const string ExportAlbum = "FotoEditor";

    public static List<Photo> All(Context c)
    {
        var list = new List<Photo>();
        var root = MediaStore.Images.Media.ExternalContentUri;
        using var cursor = c.ContentResolver.Query(root, new[] { "_id", "bucket_display_name" }, null, null, "date_added DESC");
        while (cursor != null && cursor.MoveToNext())
            list.Add(new Photo(ContentUris.WithAppendedId(root, cursor.GetLong(0)), cursor.GetString(1) ?? "Lainnya"));
        return list;
    }

    public static ImageData Load(Context c, AUri uri, int maxSide)
    {
        try
        {
            var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
            using (var s = c.ContentResolver.OpenInputStream(uri)) BitmapFactory.DecodeStream(s, null, bounds);

            int sample = 1;
            while (Math.Max(bounds.OutWidth, bounds.OutHeight) / sample > maxSide) sample *= 2;

            var options = new BitmapFactory.Options { InSampleSize = sample, InPreferredConfig = Bitmap.Config.Argb8888 };
            Bitmap bmp;
            using (var s = c.ContentResolver.OpenInputStream(uri)) bmp = BitmapFactory.DecodeStream(s, null, options);
            if (bmp == null) throw new InvalidImageException("Format foto tidak didukung.");

            var pixels = new int[bmp.Width * bmp.Height];
            bmp.GetPixels(pixels, 0, bmp.Width, 0, 0, bmp.Width, bmp.Height);
            var image = new ImageData(bmp.Width, bmp.Height, pixels);
            bmp.Recycle();
            return Orient(c, uri, image);
        }
        catch (Java.IO.IOException)
        {
            throw new InvalidImageException("Foto tidak bisa dibuka.");
        }
    }

    // Foto kamera sering menyimpan rotasi di EXIF.
    static ImageData Orient(Context c, AUri uri, ImageData image)
    {
        using var s = c.ContentResolver.OpenInputStream(uri);
        int o = new ExifInterface(s).GetAttributeInt(ExifInterface.TagOrientation, 1);
        int turns = o switch { 3 => 2, 6 => 1, 8 => 3, _ => 0 };
        for (int i = 0; i < turns; i++) image = new RotateOperation().Apply(image);
        return image;
    }

    public static Bitmap ToBitmap(ImageData d) =>
        Bitmap.CreateBitmap(d.CopyPixels(), d.Width, d.Height, Bitmap.Config.Argb8888);

    public static void Save(Context c, ImageData image)
    {
        var values = new ContentValues();
        values.Put("_display_name", $"edit_{DateTime.Now:yyyyMMdd_HHmmss_fff}.jpg");
        values.Put("mime_type", "image/jpeg");
        values.Put("relative_path", "Pictures/" + ExportAlbum);
        var uri = c.ContentResolver.Insert(MediaStore.Images.Media.ExternalContentUri, values)
                  ?? throw new IOException("Galeri menolak file baru.");
        try
        {
            using var stream = c.ContentResolver.OpenOutputStream(uri);
            using var bmp = ToBitmap(image);
            if (!bmp.Compress(Bitmap.CompressFormat.Jpeg, 95, stream))
                throw new IOException("Gagal menulis foto.");
        }
        catch
        {
            c.ContentResolver.Delete(uri, null, null);
            throw;
        }
    }
}
