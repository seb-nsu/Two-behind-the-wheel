using System;
using System.Threading.Tasks;
using Godot;

namespace ZweiAmSteuer.UI;

/// <summary>
/// Duo-Statistik als teilbares Bild (GDD 11.4, Plan 5.5, 07.12.2026): eine Karte im Querformat 1200×630 (passt für
/// Discord, Steam und Social Media), gezeichnet in einem eigenen SubViewport und als PNG unter <c>user://bilder/</c>
/// gespeichert. Ohne Fenster (headless) gibt es kein Bild; dann liefert <see cref="Save"/> null.
/// </summary>
public static class DuoCard
{
    public static readonly Vector2I Size = new(1200, 630);
    private const string Folder = "user://bilder";

    private static readonly Color Background = new(0.10f, 0.08f, 0.14f);
    private static readonly Color Pink = new(1f, 0.62f, 0.72f);
    private static readonly Color Cream = new(1f, 0.98f, 0.94f);
    private static readonly Color Mint = new(0.72f, 0.88f, 0.48f);

    /// <summary>Balken aus Blöcken für den Fahranteil (20 Zeichen, links Spieler 1).</summary>
    public static string Bar(int percentP1)
    {
        int left = Math.Clamp((int)MathF.Round(percentP1 / 5f), 0, 20);
        return new string('█', left) + new string('░', 20 - left);
    }

    /// <summary>Karte zeichnen und speichern. Gibt den <c>user://</c>-Pfad zurück oder null, wenn kein Bild entstand.</summary>
    public static async Task<string?> Save(Node host, string[] lines, string title)
    {
        if (DisplayServer.GetName() == "headless") return null;
        var viewport = new SubViewport
        {
            Size = Size,
            TransparentBg = false,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
            Disable3D = true,
        };
        viewport.AddChild(Build(lines, title));
        host.AddChild(viewport);
        try
        {
            // Zwei Bilder warten: eins zum Aufbauen (Container-Layout), eins zum Zeichnen.
            for (int i = 0; i < 2; i++)
            {
                viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
                await host.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            }
            var image = viewport.GetTexture()?.GetImage();
            if (image == null || image.IsEmpty()) return null;
            DirAccess.MakeDirRecursiveAbsolute(Folder);
            string path = $"{Folder}/duo-{DateTime.Now:yyyyMMdd-HHmmss}.png";
            return image.SavePng(path) == Error.Ok ? path : null;
        }
        finally
        {
            viewport.QueueFree();
        }
    }

    private static Control Build(string[] lines, string title)
    {
        var root = new Control { Size = Size };
        root.AddChild(new ColorRect { Color = Background, Size = Size });
        // Rosa Streifen oben wie die Markise des Eiswagens.
        for (int x = 0; x < Size.X; x += 80)
            root.AddChild(new ColorRect { Color = (x / 80) % 2 == 0 ? Pink : Cream, Position = new Vector2(x, 0), Size = new Vector2(80, 26) });

        var box = new VBoxContainer { Position = new Vector2(70, 70), Size = new Vector2(Size.X - 140, Size.Y - 120) };
        box.AddThemeConstantOverride("separation", 18);
        root.AddChild(box);
        box.AddChild(MakeLabel(title, 54, Pink));
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 6) });
        foreach (string line in lines)
            box.AddChild(MakeLabel(line, 28, Cream));
        box.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
        box.AddChild(MakeLabel(DateTime.Now.ToString("dd.MM.yyyy"), 20, Mint));
        return root;
    }

    private static Label MakeLabel(string text, int size, Color color)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", color);
        l.AddThemeColorOverride("font_outline_color", Background);
        l.AddThemeConstantOverride("outline_size", 6);
        return l;
    }
}
