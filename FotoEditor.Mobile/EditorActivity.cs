using Android.App;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;
using FotoEditor.Core;

namespace FotoEditor.Mobile;

[Activity(ScreenOrientation = ScreenOrientation.Portrait, Theme = "@android:style/Theme.Material.NoActionBar")]
public class EditorActivity : Activity
{
    enum Tab { Adjust, Filter, Crop }

    readonly EditSession _session = new();
    ImageData _preview;
    Adjustment _current;
    Tab _tab = Tab.Adjust;
    int _version;
    bool _saving;
    readonly SemaphoreSlim _renderLock = new(1, 1);
    ImageView _image;
    TextView _title;
    LinearLayout _panel, _nav;

    protected override void OnCreate(Bundle savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _current = _session.Adjustments[1];

        var root = Ui.Box(this, Orientation.Vertical);
        root.SetBackgroundColor(Color.Black);
        root.SetFitsSystemWindows(true);

        var bar = Ui.Box(this, Orientation.Horizontal);
        bar.SetPadding(Ui.Dp(this, 8), Ui.Dp(this, 12), Ui.Dp(this, 8), Ui.Dp(this, 8));
        var cancel = Ui.Text(this, "Batal", 16, Color.White);
        cancel.Click += (_, _) => Finish();
        _title = Ui.Text(this, "Asli", 16, Ui.Gray, true);
        _title.Touch += (_, e) =>   // tahan untuk melihat foto asli
        {
            if (_preview == null) return;
            if (e.Event.Action == MotionEventActions.Down) { _version++; _image.SetImageBitmap(PhotoLibrary.ToBitmap(_preview)); }
            else if (e.Event.Action is MotionEventActions.Up or MotionEventActions.Cancel) Render();
            e.Handled = true;
        };
        var done = Ui.Text(this, "Selesai", 16, Color.Black, true);
        done.Background = Ui.Round(this, Ui.Yellow, 16);
        done.Click += (_, _) => Save();
        bar.AddView(cancel);
        bar.AddView(_title, Ui.Weight());
        bar.AddView(done);
        root.AddView(bar, Ui.Fill());

        _image = new ImageView(this);
        root.AddView(_image, new LinearLayout.LayoutParams(-1, 0, 1f));

        _panel = Ui.Box(this, Orientation.Vertical);
        root.AddView(_panel, Ui.Fill());

        _nav = Ui.Box(this, Orientation.Horizontal);
        foreach (var tab in Enum.GetValues<Tab>())
        {
            var t = Ui.Text(this, tab.ToString(), 15, Ui.Gray, true);
            t.SetPadding(0, Ui.Dp(this, 16), 0, Ui.Dp(this, 20));
            t.Click += (_, _) => { _tab = tab; BuildPanel(); };
            _nav.AddView(t, Ui.Weight());
        }
        root.AddView(_nav, Ui.Fill());
        SetContentView(root);
        LoadPhoto();
    }

    async void LoadPhoto()
    {
        try
        {
            var uri = Intent.Data;
            _preview = await Task.Run(() => PhotoLibrary.Load(this, uri, 1280));
            BuildPanel();
            Render();
        }
        catch (Exception ex) when (ex is InvalidImageException or Java.Lang.Exception or IOException or Java.Lang.OutOfMemoryError)
        {
            Toast.MakeText(this, "Gagal membuka foto: " + ex.Message, ToastLength.Long).Show();
            Finish();
        }
    }

    // Proses di background supaya slider tidak macet; hanya hasil terbaru yang ditampilkan.
    async void Render()
    {
        if (_preview == null) return;
        int version = ++_version;
        await _renderLock.WaitAsync();
        try
        {
            if (version != _version) return;
            var result = await Task.Run(() => _session.Render(_preview));
            if (version == _version) _image.SetImageBitmap(PhotoLibrary.ToBitmap(result));
        }
        finally { _renderLock.Release(); }
    }

    void BuildPanel()
    {
        if (_preview == null) return;
        _panel.RemoveAllViews();
        _title.Text = _tab == Tab.Filter ? "Filter" : "Asli";
        for (int i = 0; i < _nav.ChildCount; i++)
            ((TextView)_nav.GetChildAt(i)).SetTextColor(i == (int)_tab ? Ui.Yellow : Ui.Gray);

        if (_tab == Tab.Adjust) BuildAdjust();
        else if (_tab == Tab.Filter) BuildFilter();
        else BuildCrop();
    }

    SeekBar Slider(int min, int max, int value, Action<int> changed)
    {
        var s = new SeekBar(this) { Max = max };
        s.Min = min;
        s.Progress = value;
        s.ProgressTintList = Android.Content.Res.ColorStateList.ValueOf(Ui.Yellow);
        s.ThumbTintList = Android.Content.Res.ColorStateList.ValueOf(Color.White);
        s.SetPadding(Ui.Dp(this, 24), Ui.Dp(this, 8), Ui.Dp(this, 24), Ui.Dp(this, 8));
        s.ProgressChanged += (_, e) => { if (e.FromUser) { changed(e.Progress); Render(); } };
        return s;
    }

    static string Signed(int v) => v > 0 ? "+" + v : v.ToString();

    void AddRow(LinearLayout row)
    {
        var scroll = new HorizontalScrollView(this) { FillViewport = true };
        scroll.AddView(row);
        _panel.AddView(scroll, Ui.Fill());
    }

    TextView Chip(string text, bool selected, Action click)
    {
        var chip = Ui.Text(this, text, 13, selected ? Ui.Yellow : Color.White);
        chip.Background = Ui.Round(this, Ui.Panel, 24);
        chip.Click += (_, _) => click();
        return chip;
    }

    LinearLayout.LayoutParams Spaced()
    {
        var p = Ui.Weight();
        p.SetMargins(Ui.Dp(this, 4), Ui.Dp(this, 8), Ui.Dp(this, 4), Ui.Dp(this, 4));
        return p;
    }

    void BuildAdjust()
    {
        var name = Ui.Text(this, _current.Name, 15, Color.White, true);
        var value = Ui.Text(this, Signed(_current.Value), 22, Ui.Yellow);
        _panel.AddView(name, Ui.Fill());
        _panel.AddView(value, Ui.Fill());
        var target = _current;
        _panel.AddView(Slider(Adjustment.Min, Adjustment.Max, target.Value,
            v => { target.Value = v; value.Text = Signed(v); }), Ui.Fill());

        var row = Ui.Box(this, Orientation.Horizontal);
        foreach (var a in _session.Adjustments)
            row.AddView(Chip(a.Name, a == _current, () => { _current = a; BuildPanel(); }), Spaced());
        AddRow(row);
    }

    void BuildFilter()
    {
        var filter = _session.Filter;
        var label = Ui.Text(this, "Intensitas  " + filter.Intensity, 14, Ui.Gray);
        _panel.AddView(label, Ui.Fill());
        _panel.AddView(Slider(0, 100, filter.Intensity,
            v => { filter.Intensity = v; label.Text = "Intensitas  " + v; }), Ui.Fill());

        var row = Ui.Box(this, Orientation.Horizontal);
        foreach (var f in _session.Filters)
            row.AddView(Chip(f.Name, f == filter, () => { _session.Filter = f; BuildPanel(); Render(); }), Spaced());
        AddRow(row);
    }

    void BuildCrop()
    {
        var tools = Ui.Box(this, Orientation.Horizontal);
        tools.AddView(Chip("Putar", false, () => { _session.Rotate(); Render(); }), Spaced());
        tools.AddView(Chip("Balik", false, () => { _session.Flip(); Render(); }), Spaced());
        AddRow(tools);

        var row = Ui.Box(this, Orientation.Horizontal);
        foreach (var c in _session.Crops)
            row.AddView(Chip(c.Name, c == _session.Crop, () => { _session.Crop = c; BuildPanel(); Render(); }), Spaced());
        AddRow(row);
    }

    async void Save()
    {
        if (_preview == null || _saving) return;
        _saving = true;
        Toast.MakeText(this, "Menyimpan...", ToastLength.Short).Show();
        try
        {
            var uri = Intent.Data;
            await Task.Run(() => PhotoLibrary.Save(this, _session.Render(PhotoLibrary.Load(this, uri, 2560))));
            Toast.MakeText(this, "Tersimpan di Pictures/FotoEditor", ToastLength.Long).Show();
            Finish();
        }
        catch (Exception ex) when (ex is InvalidImageException or Java.Lang.Exception or IOException or Java.Lang.OutOfMemoryError)
        {
            Toast.MakeText(this, "Gagal menyimpan: " + ex.Message, ToastLength.Long).Show();
            _saving = false;
        }
    }
}
