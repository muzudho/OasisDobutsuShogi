using System.Drawing.Drawing2D;
using Beech;
using Microsoft.Xna.Framework.Graphics;
using XColor = Microsoft.Xna.Framework.Color;
using XRectangle = Microsoft.Xna.Framework.Rectangle;

namespace OasisDobutsuShogi;

/// <summary>MonoGame renders the board into a native child window; match logic stays on the UI thread.</summary>
internal sealed class BeechBoard : Control
{
    private GraphicsDevice? device;
    private SpriteBatch? sprites;
    private Texture2D? wood;
    private readonly Dictionary<char, Texture2D> animals = [];
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 33 };
    internal Position Position = new();
    internal int Selected = -2;
    internal HashSet<int> Targets = [];
    internal event Action<int>? SquareClicked;

    public BeechBoard()
    {
        SetStyle(ControlStyles.Opaque | ControlStyles.UserPaint, true);
        timer.Tick += (_, _) => Invalidate();
        AccessibleName = "どうぶつしょうぎの盤。A1からC4。";
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.Reach,
            new PresentationParameters { DeviceWindowHandle = Handle, BackBufferWidth = Width,
                BackBufferHeight = Height, IsFullScreen = false, PresentationInterval = PresentInterval.Immediate });
        sprites = new SpriteBatch(device);
        using var grain = MakeWood();
        wood = Texture(grain);
        foreach (char kind in "LGECH")
        {
            using var face = PieceArt.Create(kind);
            animals.Add(kind, Texture(face));
        }
        timer.Start();
    }

    private Texture2D Texture(Bitmap bitmap)
    {
        using var stream = new MemoryStream();
        bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
        stream.Position = 0;
        return Texture2D.FromStream(device!, stream);
    }

    private static Bitmap MakeWood()
    {
        var image = new Bitmap(360, 400);
        using var g = Graphics.FromImage(image);
        g.Clear(Color.FromArgb(227, 193, 147));
        var random = new Random(318);
        for (int i = 0; i < 340; i++)
        {
            float x = random.Next(360), y = random.Next(400);
            using var pen = new Pen(Color.FromArgb(random.Next(10, 38), 132, 89, 49), .7f);
            g.DrawBezier(pen, x, y, x + 6, y + 25, x - 7, y + 60, x + 1, y + random.Next(65, 155));
        }
        return image;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (device == null || sprites == null || wood == null) return;
        device.Clear(new XColor(85, 65, 46));
        sprites.Begin(blendState: BlendState.NonPremultiplied, samplerState: SamplerState.LinearClamp,
            transformMatrix: Microsoft.Xna.Framework.Matrix.CreateScale(Width / 376f, Height / 396f, 1));
        sprites.Draw(wood, new XRectangle(0, 0, 376, 396), new XColor(176, 146, 110));
        for (int i = 0; i < 12; i++)
        {
            int x = 10 + i % 3 * 120, y = 10 + i / 3 * 94;
            var tint = Selected == i ? new XColor(255, 226, 125) : Targets.Contains(i)
                ? new XColor(151, 218, 178) : XColor.White;
            sprites.Draw(wood, new XRectangle(x, y, 116, 90), tint);
            char piece = Position.Board[i];
            if (piece == '.') continue;
            bool first = char.IsUpper(piece);
            sprites.Draw(animals[char.ToUpperInvariant(piece)],
                new Microsoft.Xna.Framework.Vector2(x + 58, y + 45), null, XColor.White,
                first ? 0 : MathF.PI, new Microsoft.Xna.Framework.Vector2(64), .66f,
                SpriteEffects.None, 0);
        }
        sprites.End();
        device.Present();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button != MouseButtons.Left) return;
        int x = (int)(e.X * 376f / Width) - 10, y = (int)(e.Y * 396f / Height) - 10;
        if (x >= 0 && y >= 0 && x < 360 && y < 376 && x % 120 < 116 && y % 94 < 90)
            SquareClicked?.Invoke(y / 94 * 3 + x / 120);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        timer.Stop();
        foreach (var texture in animals.Values) texture.Dispose();
        animals.Clear();
        wood?.Dispose(); sprites?.Dispose(); device?.Dispose();
        device = null;
        base.OnHandleDestroyed(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Original animal illustrations, shared by MonoGame pieces and reserve buttons.</summary>
internal static class PieceArt
{
    internal static Bitmap Create(char kind)
    {
        var bitmap = new Bitmap(128, 128);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var outline = new Pen(Color.FromArgb(77, 57, 41), 3);
        void Oval(Color color, float x, float y, float w, float h)
        {
            using var brush = new SolidBrush(color);
            g.FillEllipse(brush, x, y, w, h); g.DrawEllipse(outline, x, y, w, h);
        }
        using (var shadow = new SolidBrush(Color.FromArgb(65, 49, 30, 14))) g.FillEllipse(shadow, 12, 15, 106, 108);
        Oval(Color.FromArgb(251, 226, 179), 10, 6, 106, 108);
        var yellow = Color.FromArgb(249, 197, 70);
        var cream = Color.FromArgb(255, 236, 171);
        switch (kind)
        {
            case 'L':
                Oval(Color.FromArgb(172, 101, 52), 23, 24, 80, 76);
                Oval(yellow, 29, 27, 20, 20); Oval(yellow, 79, 27, 20, 20);
                Oval(yellow, 34, 36, 60, 57); break;
            case 'G':
                Oval(cream, 36, 22, 12, 25); Oval(cream, 79, 22, 12, 25);
                Oval(yellow, 23, 36, 24, 17); Oval(yellow, 82, 36, 24, 17);
                Oval(yellow, 39, 34, 50, 63);
                Oval(Color.FromArgb(184, 116, 59), 44, 47, 11, 14);
                Oval(Color.FromArgb(184, 116, 59), 73, 63, 10, 13); break;
            case 'E':
                var grey = Color.FromArgb(153, 188, 190);
                Oval(grey, 20, 36, 32, 50); Oval(grey, 76, 36, 32, 50);
                Oval(grey, 36, 28, 57, 64); Oval(grey, 55, 65, 20, 36); break;
            default:
                if (kind == 'H')
                {
                    Oval(Color.Coral, 47, 20, 16, 25); Oval(Color.Coral, 61, 17, 16, 27);
                    Oval(Color.Coral, 73, 23, 13, 22);
                }
                Oval(kind == 'H' ? Color.Ivory : yellow, 30, 35, 69, 62);
                using (var beak = new SolidBrush(Color.FromArgb(229, 122, 49)))
                    g.FillPolygon(beak, [new Point(56, 67), new Point(74, 67), new Point(65, 79)]);
                break;
        }
        using var ink = new SolidBrush(Color.FromArgb(64, 49, 37));
        g.FillEllipse(ink, 48, 54, 6, 9); g.FillEllipse(ink, 76, 54, 6, 9);
        if (kind == 'L') { g.FillEllipse(ink, 60, 67, 10, 7); g.DrawArc(outline, 55, 67, 20, 15, 15, 150); }
        using var blush = new SolidBrush(Color.FromArgb(100, 235, 121, 91));
        g.FillEllipse(blush, 39, 66, 12, 7); g.FillEllipse(blush, 81, 66, 12, 7);
        // Dots around the rim teach the movement pattern. The upper side is forward.
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
        {
            bool move = kind switch { 'L' => dx != 0 || dy != 0, 'G' => Math.Abs(dx) + Math.Abs(dy) == 1,
                'E' => dx != 0 && dy != 0, 'C' => dx == 0 && dy == -1,
                _ => (dx != 0 || dy != 0) && !(dy == 1 && dx != 0) };
            if (move) g.FillEllipse(ink, 61 + dx * 46, 58 + dy * 46, 6, 6);
        }
        return bitmap;
    }
}
