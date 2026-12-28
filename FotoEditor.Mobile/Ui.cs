using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;

namespace FotoEditor.Mobile;

// Helper tampilan (warna dan komponen sesuai desain UI).
static class Ui
{
    public static readonly Color Yellow = Color.ParseColor("#FFD60A");
    public static readonly Color Gray = Color.ParseColor("#9A9AA0");
    public static readonly Color Panel = Color.ParseColor("#1C1C1E");

    public static int Dp(Context c, int v) => (int)(v * c.Resources.DisplayMetrics.Density);

    public static TextView Text(Context c, string text, float size, Color color, bool bold = false)
    {
        var t = new TextView(c) { Text = text, Gravity = GravityFlags.Center };
        t.TextSize = size;
        t.SetTextColor(color);
        if (bold) t.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
        t.SetPadding(Dp(c, 12), Dp(c, 8), Dp(c, 12), Dp(c, 8));
        return t;
    }

    public static Drawable Round(Context c, Color fill, int radius)
    {
        var d = new GradientDrawable();
        d.SetColor(fill.ToArgb());
        d.SetCornerRadius(Dp(c, radius));
        return d;
    }

    public static LinearLayout Box(Context c, Orientation o) => new(c) { Orientation = o };

    public static LinearLayout.LayoutParams Fill() => new(-1, -2);
    public static LinearLayout.LayoutParams Weight() => new(0, -2, 1f);
}
