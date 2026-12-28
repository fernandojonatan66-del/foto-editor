using FotoEditor.Core;
using UIKit;

namespace FotoEditor.Mobile;

class EditorController : UIViewController
{
    static readonly UIColor Yellow = UIColor.FromRGB(255, 214, 10);

    readonly EditSession _session = new();
    readonly UIImage _source;
    readonly SemaphoreSlim _renderLock = new(1, 1);
    ImageData _preview;
    Adjustment _current;
    int _tab, _version;
    bool _saving;
    UIImageView _image;
    UIStackView _panel;

    public Action Saved { get; set; }

    public EditorController(UIImage source)
    {
        _source = source;
        _current = _session.Adjustments[1];
    }

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();
        View.BackgroundColor = UIColor.Black;

        var cancel = Button("Batal", UIColor.White, () => DismissViewController(true, null));
        var compare = Button("Tahan: Asli", UIColor.LightGray, null);
        compare.TouchDown += (_, _) =>
        {
            if (_preview == null) return;
            _version++;
            _image.Image = PhotoLibrary.ToImage(_preview);
        };
        compare.TouchUpInside += (_, _) => Render();
        compare.TouchUpOutside += (_, _) => Render();
        compare.TouchCancel += (_, _) => Render();
        var done = Button("Selesai", Yellow, Save);

        var bar = Row(cancel, compare, done);
        _image = new UIImageView { ContentMode = UIViewContentMode.ScaleAspectFit };
        _image.SetContentHuggingPriority(1, UILayoutConstraintAxis.Vertical);
        _image.SetContentCompressionResistancePriority(1, UILayoutConstraintAxis.Vertical);
        _panel = new UIStackView { Axis = UILayoutConstraintAxis.Vertical, Spacing = 8 };

        var tabs = new UISegmentedControl("Adjust", "Filter", "Crop") { SelectedSegment = 0 };
        tabs.ValueChanged += (_, _) => { _tab = (int)tabs.SelectedSegment; BuildPanel(); };

        var root = new UIStackView(new UIView[] { bar, _image, _panel, tabs })
        {
            Axis = UILayoutConstraintAxis.Vertical,
            Spacing = 12,
            TranslatesAutoresizingMaskIntoConstraints = false
        };
        View.AddSubview(root);
        var safe = View.SafeAreaLayoutGuide;
        NSLayoutConstraint.ActivateConstraints(new[]
        {
            root.TopAnchor.ConstraintEqualTo(safe.TopAnchor, 8),
            root.BottomAnchor.ConstraintEqualTo(safe.BottomAnchor, -8),
            root.LeadingAnchor.ConstraintEqualTo(safe.LeadingAnchor, 12),
            root.TrailingAnchor.ConstraintEqualTo(safe.TrailingAnchor, -12)
        });
        LoadPhoto();
    }

    async void LoadPhoto()
    {
        try
        {
            _preview = PhotoLibrary.ToData(_source, 1280);
            BuildPanel();
            Render();
        }
        catch (InvalidImageException ex)
        {
            await System.Threading.Tasks.Task.Yield();
            Alert("Gagal membuka foto", ex.Message);
        }
    }

    // Proses di background; hanya hasil terbaru yang ditampilkan.
    async void Render()
    {
        if (_preview == null) return;
        int version = ++_version;
        await _renderLock.WaitAsync();
        try
        {
            if (version != _version) return;
            var result = await Task.Run(() => _session.Render(_preview));
            if (version == _version) _image.Image = PhotoLibrary.ToImage(result);
        }
        finally { _renderLock.Release(); }
    }

    static UIButton Button(string title, UIColor color, Action click)
    {
        var b = UIButton.FromType(UIButtonType.System);
        b.SetTitle(title, UIControlState.Normal);
        b.SetTitleColor(color, UIControlState.Normal);
        if (click != null) b.TouchUpInside += (_, _) => click();
        return b;
    }

    static UIStackView Row(params UIView[] views) => new(views)
    {
        Axis = UILayoutConstraintAxis.Horizontal,
        Distribution = UIStackViewDistribution.EqualSpacing,
        Spacing = 8
    };

    static UILabel Label(string text, UIColor color) =>
        new() { Text = text, TextColor = color, TextAlignment = UITextAlignment.Center };

    static UISlider Slider(int min, int max, int value)
    {
        var s = new UISlider { MinValue = min, MaxValue = max };
        s.Value = value;
        return s;
    }

    static string Signed(int v) => v > 0 ? "+" + v : v.ToString();

    void BuildPanel()
    {
        foreach (var view in _panel.ArrangedSubviews) view.RemoveFromSuperview();

        if (_tab == 0)
        {
            var target = _current;
            var value = Label(Signed(target.Value), Yellow);
            var slider = Slider(Adjustment.Min, Adjustment.Max, target.Value);
            slider.ValueChanged += (_, _) => { target.Value = (int)slider.Value; value.Text = Signed(target.Value); Render(); };
            _panel.AddArrangedSubview(Label(target.Name, UIColor.White));
            _panel.AddArrangedSubview(value);
            _panel.AddArrangedSubview(slider);
            AddChips(_session.Adjustments.Select(a =>
                Button(a.Name, a == _current ? Yellow : UIColor.White, () => { _current = a; BuildPanel(); })));
        }
        else if (_tab == 1)
        {
            var filter = _session.Filter;
            var label = Label("Intensitas  " + filter.Intensity, UIColor.LightGray);
            var slider = Slider(0, 100, filter.Intensity);
            slider.ValueChanged += (_, _) => { filter.Intensity = (int)slider.Value; label.Text = "Intensitas  " + filter.Intensity; Render(); };
            _panel.AddArrangedSubview(label);
            _panel.AddArrangedSubview(slider);
            AddChips(_session.Filters.Select(f =>
                Button(f.Name, f == filter ? Yellow : UIColor.White, () => { _session.Filter = f; BuildPanel(); Render(); })));
        }
        else
        {
            AddChips(new[]
            {
                Button("Putar", UIColor.White, () => { _session.Rotate(); Render(); }),
                Button("Balik", UIColor.White, () => { _session.Flip(); Render(); })
            });
            AddChips(_session.Crops.Select(c =>
                Button(c.Name, c == _session.Crop ? Yellow : UIColor.White, () => { _session.Crop = c; BuildPanel(); Render(); })));
        }
    }

    void AddChips(IEnumerable<UIButton> buttons)
    {
        var row = Row(buttons.ToArray<UIView>());
        row.Spacing = 18;
        row.TranslatesAutoresizingMaskIntoConstraints = false;
        var scroll = new UIScrollView { ShowsHorizontalScrollIndicator = false };
        scroll.AddSubview(row);
        var content = scroll.ContentLayoutGuide;
        var frame = scroll.FrameLayoutGuide;
        NSLayoutConstraint.ActivateConstraints(new[]
        {
            row.TopAnchor.ConstraintEqualTo(content.TopAnchor),
            row.BottomAnchor.ConstraintEqualTo(content.BottomAnchor),
            row.LeadingAnchor.ConstraintEqualTo(content.LeadingAnchor),
            row.TrailingAnchor.ConstraintEqualTo(content.TrailingAnchor),
            row.HeightAnchor.ConstraintEqualTo(frame.HeightAnchor),
            scroll.HeightAnchor.ConstraintEqualTo(44)
        });
        _panel.AddArrangedSubview(scroll);
    }

    async void Save()
    {
        if (_preview == null || _saving) return;
        _saving = true;
        try
        {
            var full = PhotoLibrary.ToData(_source, 2560);
            var result = await Task.Run(() => _session.Render(full));
            await PhotoLibrary.Save(PhotoLibrary.ToImage(result));
            DismissViewController(true, Saved);
        }
        catch (Exception ex) when (ex is InvalidImageException or IOException)
        {
            _saving = false;
            Alert("Gagal menyimpan", ex.Message);
        }
    }

    void Alert(string title, string message)
    {
        var alert = UIAlertController.Create(title, message, UIAlertControllerStyle.Alert);
        alert.AddAction(UIAlertAction.Create("OK", UIAlertActionStyle.Default, null));
        PresentViewController(alert, true, null);
    }
}
