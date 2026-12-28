using CoreGraphics;
using Foundation;
using Photos;
using UIKit;

namespace FotoEditor.Mobile;

class PhotoCell : UICollectionViewCell
{
    public UIImageView Image { get; }
    public string AssetId { get; set; }

    [Export("initWithFrame:")]
    public PhotoCell(CGRect frame) : base(frame)
    {
        Image = new UIImageView(ContentView.Bounds)
        {
            ContentMode = UIViewContentMode.ScaleAspectFill,
            ClipsToBounds = true,
            AutoresizingMask = UIViewAutoresizing.FlexibleDimensions
        };
        ContentView.AddSubview(Image);
    }
}

class GridController : UICollectionViewController
{
    const string CellId = "photo";
    readonly Func<List<PHAsset>> _source;
    List<PHAsset> _items = new();

    public GridController(string title, Func<List<PHAsset>> source)
        : base(new UICollectionViewFlowLayout { MinimumInteritemSpacing = 2, MinimumLineSpacing = 2 })
    {
        Title = title;
        _source = source;
    }

    public override void ViewDidLoad()
    {
        base.ViewDidLoad();
        CollectionView.BackgroundColor = UIColor.Black;
        CollectionView.RegisterClassForCell(typeof(PhotoCell), CellId);
        NavigationItem.RightBarButtonItem = new UIBarButtonItem("Pilih", UIBarButtonItemStyle.Plain, (_, _) => Pick());
    }

    public override async void ViewWillAppear(bool animated)
    {
        base.ViewWillAppear(animated);
        await PHPhotoLibrary.RequestAuthorizationAsync(PHAccessLevel.ReadWrite);
        _items = _source();
        var side = (View.Bounds.Width - 4) / 3;
        ((UICollectionViewFlowLayout)CollectionView.CollectionViewLayout).ItemSize = new CGSize(side, side);
        CollectionView.ReloadData();
    }

    public override nint GetItemsCount(UICollectionView collectionView, nint section) => _items.Count;

    public override UICollectionViewCell GetCell(UICollectionView collectionView, NSIndexPath indexPath)
    {
        var cell = (PhotoCell)collectionView.DequeueReusableCell(CellId, indexPath);
        var asset = _items[(int)indexPath.Item];
        cell.AssetId = asset.LocalIdentifier;
        cell.Image.Image = null;
        PHImageManager.DefaultManager.RequestImageForAsset(asset, new CGSize(320, 320), PHImageContentMode.AspectFill, null,
            (image, info) => { if (cell.AssetId == asset.LocalIdentifier) cell.Image.Image = image; });
        return cell;
    }

    public override async void ItemSelected(UICollectionView collectionView, NSIndexPath indexPath)
    {
        Open(await PhotoLibrary.Load(_items[(int)indexPath.Item]));
    }

    void Pick()
    {
        var picker = new UIImagePickerController { SourceType = UIImagePickerControllerSourceType.PhotoLibrary };
        picker.Canceled += (_, _) => picker.DismissViewController(true, null);
        picker.FinishedPickingMedia += (_, e) =>
        {
            var image = e.OriginalImage;
            picker.DismissViewController(true, () => Open(image));
        };
        PresentViewController(picker, true, null);
    }

    void Open(UIImage image)
    {
        var editor = new EditorController(image) { ModalPresentationStyle = UIModalPresentationStyle.FullScreen };
        editor.Saved = () => { _items = _source(); CollectionView.ReloadData(); };
        PresentViewController(editor, true, null);
    }
}

class AlbumController : UITableViewController
{
    readonly List<PHAssetCollection> _albums = new();

    public AlbumController() { Title = "Album"; }

    public override async void ViewWillAppear(bool animated)
    {
        base.ViewWillAppear(animated);
        await PHPhotoLibrary.RequestAuthorizationAsync(PHAccessLevel.ReadWrite);
        _albums.Clear();
        var result = PHAssetCollection.FetchAssetCollections(PHAssetCollectionType.Album, PHAssetCollectionSubtype.Any, null);
        for (nint i = 0; i < result.Count; i++)
            if (result.ObjectAt(i) is PHAssetCollection c) _albums.Add(c);
        TableView.ReloadData();
    }

    public override nint RowsInSection(UITableView tableView, nint section) => _albums.Count;

    public override UITableViewCell GetCell(UITableView tableView, NSIndexPath indexPath)
    {
        var cell = tableView.DequeueReusableCell("album") ?? new UITableViewCell(UITableViewCellStyle.Default, "album");
        cell.TextLabel.Text = _albums[indexPath.Row].LocalizedTitle;
        return cell;
    }

    public override void RowSelected(UITableView tableView, NSIndexPath indexPath)
    {
        var album = _albums[indexPath.Row];
        NavigationController.PushViewController(new GridController(album.LocalizedTitle, () => PhotoLibrary.InAlbum(album)), true);
    }
}
