namespace FotoEditor.Core;

// Abstraction: semua proses edit punya nama dan method Apply.
public abstract class ImageOperation
{
    public abstract string Name { get; }
    public abstract ImageData Apply(ImageData source);
}

// Inheritance: operasi yang mengubah warna per piksel cukup override Transform.
public abstract class PixelOperation : ImageOperation
{
    public override ImageData Apply(ImageData source)
    {
        int[] result = source.CopyPixels();
        for (int i = 0; i < result.Length; i++)
        {
            int c = result[i];
            float r = (c >> 16) & 0xFF, g = (c >> 8) & 0xFF, b = c & 0xFF;
            Transform(ref r, ref g, ref b);
            result[i] = (c & unchecked((int)0xFF000000)) | (Clamp(r) << 16) | (Clamp(g) << 8) | Clamp(b);
        }
        return new ImageData(source.Width, source.Height, result);
    }

    // Polymorphism: tiap turunan menghitung warna dengan caranya sendiri.
    protected abstract void Transform(ref float r, ref float g, ref float b);

    protected static float Luma(float r, float g, float b) => 0.299f * r + 0.587f * g + 0.114f * b;

    private static int Clamp(float v) => v < 0 ? 0 : v > 255 ? 255 : (int)(v + 0.5f);
}
