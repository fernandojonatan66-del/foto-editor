namespace FotoEditor.Core;

// Composition: menyimpan semua pengaturan untuk satu foto yang sedang diedit.
public class EditSession
{
    public IReadOnlyList<Adjustment> Adjustments { get; } = new Adjustment[]
    {
        new ExposureAdjustment(), new BrightnessAdjustment(), new ContrastAdjustment(),
        new SaturationAdjustment(), new WarmthAdjustment()
    };

    public IReadOnlyList<IFilterStrategy> Filters { get; } = new IFilterStrategy[]
    {
        new OriginalFilter(), new BrightFilter(), new WarmFilter(),
        new CoolFilter(), new MonoFilter(), new VintageFilter()
    };

    public IReadOnlyList<CropOperation> Crops { get; } = new[]
    {
        new CropOperation("Asli", 0, 0), new CropOperation("1:1", 1, 1), new CropOperation("4:5", 4, 5),
        new CropOperation("3:4", 3, 4), new CropOperation("16:9", 16, 9)
    };

    // Putar dan balik disimpan berurutan supaya hasilnya sama di preview dan ekspor.
    private readonly List<ImageOperation> _transforms = new();

    public IFilterStrategy Filter { get; set; }
    public CropOperation Crop { get; set; }

    public EditSession()
    {
        Filter = Filters[0];
        Crop = Crops[0];
    }

    public void Rotate() => _transforms.Add(new RotateOperation());
    public void Flip() => _transforms.Add(new FlipOperation());

    public ImageData Render(ImageData source)
    {
        ImageData result = source;
        foreach (var t in _transforms.ToArray()) result = t.Apply(result);
        result = Crop.Apply(result);
        foreach (var a in Adjustments)
            if (a.Value != 0) result = a.Apply(result);
        if (Filter is not OriginalFilter) result = Filter.Apply(result);
        return result;
    }
}
