namespace FotoEditor.Core;

// Interface (Strategy Pattern): filter bisa diganti tanpa mengubah kode utama.
public interface IFilterStrategy
{
    string Name { get; }
    ImageData Apply(ImageData source);
    int Intensity { get; set; }
}

public abstract class Filter : PixelOperation, IFilterStrategy
{
    private int _intensity = 70;

    public int Intensity
    {
        get => _intensity;
        set => _intensity = Math.Clamp(value, 0, 100);
    }

    // Hasil filter dicampur dengan warna asli sesuai intensitas.
    protected override void Transform(ref float r, ref float g, ref float b)
    {
        float nr = r, ng = g, nb = b, t = _intensity / 100f;
        Color(ref nr, ref ng, ref nb);
        r += (nr - r) * t;
        g += (ng - g) * t;
        b += (nb - b) * t;
    }

    protected abstract void Color(ref float r, ref float g, ref float b);
}

public class OriginalFilter : Filter
{
    public override string Name => "Asli";
    protected override void Color(ref float r, ref float g, ref float b) { }
}

public class BrightFilter : Filter
{
    public override string Name => "Cerah";
    protected override void Color(ref float r, ref float g, ref float b)
    {
        float gray = Luma(r, g, b);
        r = (gray + (r - gray) * 1.35f) * 1.08f + 6;
        g = (gray + (g - gray) * 1.35f) * 1.08f + 6;
        b = (gray + (b - gray) * 1.35f) * 1.08f + 6;
    }
}

public class WarmFilter : Filter
{
    public override string Name => "Hangat";
    protected override void Color(ref float r, ref float g, ref float b)
    {
        r = r * 1.12f + 10; g *= 1.03f; b *= 0.82f;
    }
}

public class CoolFilter : Filter
{
    public override string Name => "Dingin";
    protected override void Color(ref float r, ref float g, ref float b)
    {
        r *= 0.84f; g *= 1.01f; b = b * 1.12f + 10;
    }
}

public class MonoFilter : Filter
{
    public override string Name => "Mono";
    protected override void Color(ref float r, ref float g, ref float b) => r = g = b = Luma(r, g, b);
}

public class VintageFilter : Filter
{
    public override string Name => "Vintage";
    protected override void Color(ref float r, ref float g, ref float b)
    {
        float nr = 0.393f * r + 0.769f * g + 0.189f * b;
        float ng = 0.349f * r + 0.686f * g + 0.168f * b;
        float nb = 0.272f * r + 0.534f * g + 0.131f * b;
        r = nr; g = ng; b = nb;
    }
}
