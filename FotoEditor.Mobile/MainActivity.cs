using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;
using AUri = Android.Net.Uri;

namespace FotoEditor.Mobile;

[Activity(Label = "Image Adjuster", MainLauncher = true, ScreenOrientation = ScreenOrientation.Portrait,
          Theme = "@android:style/Theme.Material.NoActionBar")]
public class MainActivity : Activity
{
    const int PickRequest = 1, PermissionRequest = 2;
    readonly string[] _tabs = { "Galeri", "Album", "Ekspor" };
    List<Photo> _photos = new();
    int _tab;
    string _album;
    TextView _title, _hint;
    GridView _grid;
    ListView _albums;
    LinearLayout _nav;

    static string ReadPermission => OperatingSystem.IsAndroidVersionAtLeast(33)
        ? "android.permission.READ_MEDIA_IMAGES" : "android.permission.READ_EXTERNAL_STORAGE";

    protected override void OnCreate(Bundle savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var root = Ui.Box(this, Orientation.Vertical);
        root.SetBackgroundColor(Color.Black);
        root.SetFitsSystemWindows(true);

        var header = Ui.Box(this, Orientation.Horizontal);
        header.SetPadding(Ui.Dp(this, 4), Ui.Dp(this, 16), Ui.Dp(this, 12), 0);
        _title = Ui.Text(this, "Galeri", 30, Color.White, true);
        _title.Gravity = GravityFlags.Left;
        var pick = Ui.Text(this, "Pilih", 16, Ui.Yellow, true);
        pick.Background = Ui.Round(this, Ui.Panel, 18);
        pick.Click += (_, _) => Pick();
        header.AddView(_title, Ui.Weight());
        header.AddView(pick);
        root.AddView(header, Ui.Fill());

        _hint = Ui.Text(this, "", 14, Ui.Gray);
        _hint.Gravity = GravityFlags.Left;
        root.AddView(_hint, Ui.Fill());

        var content = new FrameLayout(this);
        _grid = new GridView(this) { NumColumns = 3 };
        _grid.SetHorizontalSpacing(Ui.Dp(this, 2));
        _grid.SetVerticalSpacing(Ui.Dp(this, 2));
        _albums = new ListView(this);
        _albums.ItemClick += (_, e) => { _album = _albums.Adapter.GetItem(e.Position).ToString(); Show(); };
        content.AddView(_grid);
        content.AddView(_albums);
        root.AddView(content, new LinearLayout.LayoutParams(-1, 0, 1f));

        _nav = Ui.Box(this, Orientation.Horizontal);
        _nav.SetBackgroundColor(Ui.Panel);
        for (int i = 0; i < _tabs.Length; i++)
        {
            int index = i;
            var t = Ui.Text(this, _tabs[i], 15, Ui.Gray, true);
            t.SetPadding(0, Ui.Dp(this, 20), 0, Ui.Dp(this, 20));
            t.Click += (_, _) => { _tab = index; _album = null; Show(); };
            _nav.AddView(t, Ui.Weight());
        }
        root.AddView(_nav, Ui.Fill());
        SetContentView(root);

        if (CheckSelfPermission(ReadPermission) != Permission.Granted)
            RequestPermissions(new[] { ReadPermission }, PermissionRequest);
    }

    protected override void OnResume()
    {
        base.OnResume();
        Reload();
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults) => Reload();

    void Reload()
    {
        try { _photos = PhotoLibrary.All(this); }
        catch (Java.Lang.SecurityException) { _photos = new(); }
        Show();
    }

    void Show()
    {
        for (int i = 0; i < _tabs.Length; i++)
            ((TextView)_nav.GetChildAt(i)).SetTextColor(i == _tab ? Ui.Yellow : Ui.Gray);

        bool albumList = _tab == 1 && _album == null;
        _title.Text = _tab == 1 && _album != null ? _album : _tabs[_tab];
        _albums.Visibility = albumList ? ViewStates.Visible : ViewStates.Gone;
        _grid.Visibility = albumList ? ViewStates.Gone : ViewStates.Visible;

        if (albumList)
        {
            var names = _photos.Select(p => p.Album).Distinct().OrderBy(n => n).ToList();
            _albums.Adapter = new ArrayAdapter<string>(this, Android.Resource.Layout.SimpleListItem1, names);
            _hint.Text = "Pilih album";
            return;
        }

        var shown = _tab switch
        {
            1 => _photos.Where(p => p.Album == _album).ToList(),
            2 => _photos.Where(p => p.Album == PhotoLibrary.ExportAlbum).ToList(),
            _ => _photos
        };
        _grid.Adapter = new PhotoAdapter(this, shown, Open);
        _hint.Text = shown.Count == 0 ? "Belum ada foto. Ketuk Pilih untuk membuka foto." : "Ketuk foto untuk mulai mengedit";
    }

    void Pick()
    {
        var intent = new Intent(Intent.ActionOpenDocument);
        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("image/*");
        StartActivityForResult(intent, PickRequest);
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == PickRequest && resultCode == Result.Ok && data?.Data != null) Open(data.Data);
    }

    void Open(AUri uri)
    {
        var intent = new Intent(this, typeof(EditorActivity));
        intent.SetData(uri);
        intent.AddFlags(ActivityFlags.GrantReadUriPermission);
        StartActivity(intent);
    }
}

class PhotoAdapter : BaseAdapter
{
    readonly Activity _activity;
    readonly List<Photo> _items;
    readonly Action<AUri> _open;

    public PhotoAdapter(Activity activity, List<Photo> items, Action<AUri> open)
    {
        _activity = activity; _items = items; _open = open;
    }

    public override int Count => _items.Count;
    public override Java.Lang.Object GetItem(int position) => null;
    public override long GetItemId(int position) => position;

    public override View GetView(int position, View convertView, ViewGroup parent)
    {
        var view = convertView as ImageView;
        if (view == null)
        {
            int side = _activity.Resources.DisplayMetrics.WidthPixels / 3;
            view = new ImageView(_activity) { LayoutParameters = new AbsListView.LayoutParams(-1, side) };
            view.SetScaleType(ImageView.ScaleType.CenterCrop);
            view.Click += (s, _) => _open(_items.First(p => p.Uri.ToString() == ((View)s).Tag.ToString()).Uri);
        }

        var uri = _items[position].Uri;
        string key = uri.ToString();
        view.Tag = key;
        view.SetImageBitmap(null);
        Task.Run(() =>
        {
            try
            {
                var thumb = _activity.ContentResolver.LoadThumbnail(uri, new Android.Util.Size(320, 320), null);
                _activity.RunOnUiThread(() => { if (view.Tag?.ToString() == key) view.SetImageBitmap(thumb); });
            }
            catch (Java.IO.IOException) { /* thumbnail gagal: kotak dibiarkan kosong */ }
        });
        return view;
    }
}
