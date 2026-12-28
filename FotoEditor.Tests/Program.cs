using FotoEditor.Core;

int failed = 0;
void Check(string name, bool ok) { Console.WriteLine($"{(ok ? "OK  " : "GAGAL")} {name}"); if (!ok) failed++; }
static int Rgb(int r, int g, int b) => unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
static ImageData One(int r, int g, int b) => new(1, 1, new[] { Rgb(r, g, b) });

var s = new EditSession();
var src = new ImageData(4, 2, Enumerable.Range(0, 8).Select(i => Rgb(i * 30, 100, 200)).ToArray());
Check("tanpa edit = asli", s.Render(src).Pixels.SequenceEqual(src.Pixels));

var br = new BrightnessAdjustment { Value = 35 };
Check("kecerahan +35", br.Apply(One(100, 100, 100)).Pixels[0] == Rgb(135, 135, 135));
br.Value = 999;
Check("nilai dibatasi 100", br.Value == 100);
Check("piksel dibatasi 255", br.Apply(One(250, 250, 250)).Pixels[0] == Rgb(255, 255, 255));
Check("eksposur +100 = 2x", new ExposureAdjustment { Value = 100 }.Apply(One(60, 60, 60)).Pixels[0] == Rgb(120, 120, 120));
Check("kontras -100 = abu", new ContrastAdjustment { Value = -100 }.Apply(One(10, 200, 90)).Pixels[0] == Rgb(128, 128, 128));

int gray = new SaturationAdjustment { Value = -100 }.Apply(One(10, 200, 90)).Pixels[0];
Check("saturasi -100 = abu", ((gray >> 16) & 255) == (gray & 255) && ((gray >> 8) & 255) == (gray & 255));
Check("kehangatan", new WarmthAdjustment { Value = 100 }.Apply(One(100, 100, 100)).Pixels[0] == Rgb(140, 100, 60));
Check("filter intensitas 0 = asli", new MonoFilter { Intensity = 0 }.Apply(src).Pixels.SequenceEqual(src.Pixels));

var sq = new CropOperation("1:1", 1, 1).Apply(src);
Check("crop 1:1", sq.Width == 2 && sq.Height == 2 && sq.Pixels[0] == src.Pixels[1]);
var rot = new RotateOperation().Apply(src);
Check("putar 90", rot.Width == 2 && rot.Height == 4 && rot.Pixels[1] == src.Pixels[0]);
var four = rot;
for (int i = 0; i < 3; i++) four = new RotateOperation().Apply(four);
Check("putar 4x = asli", four.Pixels.SequenceEqual(src.Pixels));
Check("balik 2x = asli", new FlipOperation().Apply(new FlipOperation().Apply(src)).Pixels.SequenceEqual(src.Pixels));

bool thrown = false;
try { _ = new ImageData(2, 2, new int[3]); } catch (InvalidImageException) { thrown = true; }
Check("exception data rusak", thrown);

Console.WriteLine(failed == 0 ? "SEMUA LOLOS" : $"{failed} gagal");
return failed;
