using ZweiAmSteuer.Core.Audio;

// Hörproben des Eiswagen-Leitmotivs (Gutachten 18.12.2026, Punkt 24): jede Variante als WAV, die Bimmel zusätzlich
// in der Tonart jedes Bioms. Aufruf: dotnet run --project tools/Leitmotiv -- [--ziel=ORDNER] [--rate=44100]
string target = "leitmotiv";
int rate = 44100;
foreach (var a in args)
{
    if (a.StartsWith("--ziel=")) target = a["--ziel=".Length..];
    else if (a.StartsWith("--rate=")) rate = int.Parse(a["--rate=".Length..]);
}
Directory.CreateDirectory(target);

void Write(string name, MotifVariant v, float tonic)
{
    var buf = MotifSynth.Render(v, tonic, rate);
    string path = Path.Combine(target, name + ".wav");
    File.WriteAllBytes(path, MotifSynth.ToWav(buf, rate));
    Console.WriteLine($"{path}  {buf.Length / (float)rate:0.00} s, Grundton {tonic:0} Hz");
}

var menuKey = MusicCatalog.Menu;
foreach (var v in Enum.GetValues<MotifVariant>())
{
    float tonic = v == MotifVariant.Menu ? Leitmotiv.TonicFor(v, menuKey.RootHz, menuKey.Minor) : Leitmotiv.DefaultTonic;
    Write($"{(int)v}_{v.ToString().ToLowerInvariant()}", v, tonic);
}
foreach (var set in MusicCatalog.Sets)
{
    Write($"bimmel_{set.Prefix}", MotifVariant.Bimmel, Leitmotiv.TonicFor(MotifVariant.Bimmel, set.RootHz, set.Minor));
    Write($"boss_{set.Prefix}", MotifVariant.Boss, Leitmotiv.TonicFor(MotifVariant.Boss, set.RootHz, set.Minor));
}
