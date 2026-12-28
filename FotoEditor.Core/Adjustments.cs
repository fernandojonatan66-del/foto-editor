namespace FotoEditor.Core;

public abstract class Adjustment : PixelOperation
{
    public const int Min = -100, Max = 100;
    private int _value;

    // Encapsulation: nilai selalu dijaga di rentang -100..100.
    public int Value
    {
        get => _value;
        set => _value = Math.Clamp(value, Min, Max);
    }

    protected float Amount => _value / 100f;
}

public class ExposureAdjustment : Adjustment
{
    public override string Name => "Eksposur";
    protected override void Transform(ref float r, ref float g, ref float b)
    {
        float factor = MathF.Pow(2f, Amount);
        r *= factor; g *= factor; b *= factor;
    }
}

public class BrightnessAdjustment : Adjustment
{
    public override string Name => "Kecerahan";
    protected override void Transform(ref float r, ref float g, ref float b)
    {
        float offset = Amount * 100f;
        r += offset; g += offset; b += offset;
    }
}

public class ContrastAdjustment : Adjustment
{
    public override string Name => "Kontras";
    protected override void Transform(ref float r, ref float g, ref float b)
    {
        float factor = 1f + Amount;
        r = (r - 128) * factor + 128;
        g = (g - 128) * factor + 128;
        b = (b - 128) * factor + 128;
    }
}

public class SaturationAdjustment : Adjustment
{
    public override string Name => "Saturasi";
    protected override void Transform(ref float r, ref float g, ref float b)
    {
        float gray = Luma(r, g, b), factor = 1f + Amount;
        r = gray + (r - gray) * factor;
        g = gray + (g - gray) * factor;
        b = gray + (b - gray) * factor;
    }
}

public class WarmthAdjustment : Adjustment
{
    public override string Name => "Kehangatan";
    protected override void Transform(ref float r, ref float g, ref float b)
    {
        float shift = Amount * 40f;
        r += shift; b -= shift;
    }
}
