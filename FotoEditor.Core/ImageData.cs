namespace FotoEditor.Core;

// Encapsulation: ukuran dan piksel hanya bisa diisi lewat constructor.
public class ImageData
{
    private readonly int[] _pixels;   // format ARGB

    public int Width { get; }
    public int Height { get; }
    public ReadOnlySpan<int> Pixels => _pixels;

    public ImageData(int width, int height, int[] pixels)
    {
        if (width <= 0 || height <= 0)
            throw new InvalidImageException("Ukuran gambar tidak valid.");
        if (pixels == null || pixels.Length != width * height)
            throw new InvalidImageException("Data piksel tidak sesuai ukuran gambar.");
        Width = width;
        Height = height;
        _pixels = pixels;
    }

    public int[] CopyPixels() => (int[])_pixels.Clone();
}

public class InvalidImageException : Exception
{
    public InvalidImageException(string message) : base(message) { }
}
