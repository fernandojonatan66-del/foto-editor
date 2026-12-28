namespace FotoEditor.Core;

// Potong tengah sesuai rasio lebar:tinggi.
public class CropOperation : ImageOperation
{
    public override string Name { get; }
    public int RatioWidth { get; }
    public int RatioHeight { get; }

    public CropOperation(string name, int ratioWidth, int ratioHeight)
    {
        Name = name;
        RatioWidth = ratioWidth;
        RatioHeight = ratioHeight;
    }

    public override ImageData Apply(ImageData source)
    {
        if (RatioWidth <= 0 || RatioHeight <= 0) return source;

        int width = source.Width;
        int height = (int)((long)width * RatioHeight / RatioWidth);
        if (height > source.Height)
        {
            height = source.Height;
            width = (int)((long)height * RatioWidth / RatioHeight);
        }
        width = Math.Max(1, width);
        height = Math.Max(1, height);

        int left = (source.Width - width) / 2, top = (source.Height - height) / 2;
        int[] result = new int[width * height];
        for (int y = 0; y < height; y++)
            source.Pixels.Slice((top + y) * source.Width + left, width).CopyTo(result.AsSpan(y * width, width));
        return new ImageData(width, height, result);
    }
}

public class RotateOperation : ImageOperation
{
    public override string Name => "Putar";

    // Putar 90 derajat searah jarum jam.
    public override ImageData Apply(ImageData source)
    {
        int w = source.Width, h = source.Height;
        int[] result = new int[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                result[x * h + (h - 1 - y)] = source.Pixels[y * w + x];
        return new ImageData(h, w, result);
    }
}

public class FlipOperation : ImageOperation
{
    public override string Name => "Balik";

    public override ImageData Apply(ImageData source)
    {
        int w = source.Width, h = source.Height;
        int[] result = new int[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                result[y * w + (w - 1 - x)] = source.Pixels[y * w + x];
        return new ImageData(w, h, result);
    }
}
