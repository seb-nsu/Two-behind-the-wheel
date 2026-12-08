using System;
using System.Collections.Generic;

namespace ZweiAmSteuer.Core.Clips;

/// <summary>Ein aufgenommenes Bild: Spielzeit in Sekunden, JPEG-Daten und die waagerechte Lage des Wagens im Bild (0 links, 1 rechts).</summary>
public readonly record struct ClipFrame(double Time, byte[] Jpeg, float FocusX);

/// <summary>Inhalt des Puffers im Moment des Tastendrucks: Bilder in zeitlicher Reihenfolge und der Ton dazu.</summary>
public sealed record ClipSnapshot(ClipFrame[] Frames, short[] Audio, int SampleRate)
{
    /// <summary>Länge in Sekunden von erstem bis letztem Bild.</summary>
    public double Duration => Frames.Length < 2 ? 0 : Frames[^1].Time - Frames[0].Time;
}

/// <summary>
/// Replay-Puffer (GDD 13, Plan 5.8): hält die letzten Sekunden als JPEG-Bilder und Stereo-Ton (16 Bit, verschränkt).
/// Alles Ältere fällt hinten heraus. Die Bilder kommen schon komprimiert an, 15 Sekunden mit 30 Bildern brauchen so
/// etwa 20 bis 40 MB statt der 900 Rohbilder (120 MB) aus dem ersten Entwurf.
/// </summary>
public sealed class ClipBuffer
{
    private readonly LinkedList<ClipFrame> _frames = new();
    private short[] _audio;
    private int _audioStart;
    private int _audioCount;
    private long _bytes;

    public ClipBuffer(double seconds, int sampleRate = 44100)
    {
        if (seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        Seconds = seconds;
        SampleRate = sampleRate;
        _audio = new short[Math.Max(2, (int)Math.Ceiling(seconds * sampleRate) * 2)];
    }

    /// <summary>Gehaltene Zeitspanne in Sekunden.</summary>
    public double Seconds { get; }

    public int SampleRate { get; private set; }

    public int FrameCount => _frames.Count;

    /// <summary>Speicher der Bilder in Byte (ohne Ton).</summary>
    public long FrameBytes => _bytes;

    /// <summary>Ton-Abtastpaare im Puffer (je Paar links und rechts).</summary>
    public int AudioFrames => _audioCount / 2;

    /// <summary>Bild anhängen. Bilder mit kleinerer Zeit als das letzte (Neustart der Uhr) leeren den Puffer zuerst.</summary>
    public void Add(ClipFrame frame)
    {
        if (frame.Jpeg == null || frame.Jpeg.Length == 0) return;
        if (_frames.Last is { } last && frame.Time < last.Value.Time) ClearFrames();
        _frames.AddLast(frame);
        _bytes += frame.Jpeg.Length;
        // Ein Bild mehr als die Spanne behalten, damit der Clip wirklich die volle Länge zeigt.
        while (_frames.First!.Next is { } second && frame.Time - second.Value.Time >= Seconds)
        {
            _bytes -= _frames.First.Value.Jpeg.Length;
            _frames.RemoveFirst();
        }
    }

    /// <summary>Ton anhängen: verschränkt links, rechts, links, … Bei anderer Abtastrate beginnt der Ton-Puffer neu.</summary>
    public void AddAudio(ReadOnlySpan<short> interleaved, int sampleRate)
    {
        if (sampleRate <= 0) return;
        if (sampleRate != SampleRate)
        {
            SampleRate = sampleRate;
            _audio = new short[Math.Max(2, (int)Math.Ceiling(Seconds * sampleRate) * 2)];
            _audioStart = _audioCount = 0;
        }
        int cap = _audio.Length;
        if (interleaved.Length >= cap)
        {
            interleaved[^cap..].CopyTo(_audio);
            _audioStart = 0;
            _audioCount = cap;
            return;
        }
        foreach (short s in interleaved)
        {
            int end = (_audioStart + _audioCount) % cap;
            _audio[end] = s;
            if (_audioCount < cap) _audioCount++;
            else _audioStart = (_audioStart + 1) % cap;
        }
    }

    public void Clear()
    {
        ClearFrames();
        _audioStart = _audioCount = 0;
    }

    private void ClearFrames()
    {
        _frames.Clear();
        _bytes = 0;
    }

    /// <summary>
    /// Kopie des Puffers für den Export. Der Ton wird hinten auf die Länge der Bilder (plus ein Bild) gekürzt, damit er
    /// zum letzten Bild endet.
    /// </summary>
    public ClipSnapshot Snapshot(int fps)
    {
        var frames = new ClipFrame[_frames.Count];
        _frames.CopyTo(frames, 0);
        double span = frames.Length == 0 ? 0 : frames[^1].Time - frames[0].Time + 1.0 / Math.Max(1, fps);
        int wantPairs = (int)Math.Round(span * SampleRate);
        int pairs = Math.Min(wantPairs, _audioCount / 2);
        var audio = new short[pairs * 2];
        int from = _audioCount - audio.Length;
        for (int i = 0; i < audio.Length; i++) audio[i] = _audio[(_audioStart + from + i) % _audio.Length];
        return new ClipSnapshot(frames, audio, SampleRate);
    }
}
