using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ZweiAmSteuer.Core.Clips;

/// <summary>
/// Schreibt einen Clip als AVI mit Motion-JPEG-Bildern und unkomprimiertem Stereo-Ton (16 Bit). Das Format braucht
/// keinen Encoder: Die JPEG-Bilder aus dem Replay-Puffer gehen unverändert hinein. VLC, die Windows-Fotos-App, DaVinci
/// Resolve und FFmpeg lesen es. Für TikTok und Shorts wandelt das Spiel die Datei danach in MP4 um, wenn FFmpeg da ist.
/// </summary>
public static class MjpegAvi
{
    private const int AvifHasIndex = 0x10;
    private const int AvifIsInterleaved = 0x100;
    private const int AviifKeyframe = 0x10;
    private const int BlockAlign = 4; // 2 Kanäle × 2 Byte

    /// <summary>
    /// Video schreiben. <paramref name="audio"/> ist verschränkter Stereo-Ton (darf leer oder null sein, dann ohne Tonspur).
    /// Der Strom muss Suchen erlauben (Datei oder MemoryStream).
    /// </summary>
    public static void Write(Stream stream, int width, int height, int fps, IReadOnlyList<byte[]> frames, short[]? audio, int sampleRate)
    {
        if (!stream.CanSeek) throw new ArgumentException("Strom muss Suchen erlauben", nameof(stream));
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (fps <= 0) throw new ArgumentOutOfRangeException(nameof(fps));
        if (frames.Count == 0) throw new ArgumentException("Clip ohne Bilder", nameof(frames));
        int audioPairs = audio == null || sampleRate <= 0 ? 0 : audio.Length / 2;
        bool hasAudio = audioPairs > 0;

        int maxFrame = 0;
        long totalFrameBytes = 0;
        foreach (var f in frames) { maxFrame = Math.Max(maxFrame, f.Length); totalFrameBytes += f.Length; }
        int maxAudioChunk = hasAudio ? (int)Math.Ceiling((double)sampleRate / fps) * BlockAlign + BlockAlign : 0;
        double seconds = (double)frames.Count / fps;
        long bytesPerSec = (long)Math.Ceiling(totalFrameBytes / seconds) + (hasAudio ? sampleRate * BlockAlign : 0);

        var w = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true);
        long riff = Begin(w, "RIFF", "AVI ");
        long hdrl = Begin(w, "LIST", "hdrl");

        long avih = Begin(w, "avih");
        w.Write((int)Math.Round(1_000_000.0 / fps));
        w.Write((int)Math.Min(int.MaxValue, bytesPerSec));
        w.Write(0); // Padding
        w.Write(AvifHasIndex | AvifIsInterleaved);
        w.Write(frames.Count);
        w.Write(0); // InitialFrames
        w.Write(hasAudio ? 2 : 1);
        w.Write(Math.Max(maxFrame, maxAudioChunk) + 8);
        w.Write(width);
        w.Write(height);
        for (int i = 0; i < 4; i++) w.Write(0);
        End(w, avih);

        long strlV = Begin(w, "LIST", "strl");
        long strhV = Begin(w, "strh");
        Fcc(w, "vids");
        Fcc(w, "MJPG");
        w.Write(0); // Flags
        w.Write((short)0); // Priority
        w.Write((short)0); // Language
        w.Write(0); // InitialFrames
        w.Write(1); // Scale
        w.Write(fps); // Rate
        w.Write(0); // Start
        w.Write(frames.Count);
        w.Write(maxFrame + 8);
        w.Write(-1); // Quality
        w.Write(0); // SampleSize
        w.Write((short)0); w.Write((short)0); w.Write((short)width); w.Write((short)height);
        End(w, strhV);
        long strfV = Begin(w, "strf");
        w.Write(40);
        w.Write(width);
        w.Write(height);
        w.Write((short)1); // Planes
        w.Write((short)24); // BitCount
        Fcc(w, "MJPG");
        w.Write(width * height * 3);
        w.Write(0); w.Write(0); w.Write(0); w.Write(0);
        End(w, strfV);
        End(w, strlV);

        if (hasAudio)
        {
            long strlA = Begin(w, "LIST", "strl");
            long strhA = Begin(w, "strh");
            Fcc(w, "auds");
            w.Write(0); // Handler
            w.Write(0); // Flags
            w.Write((short)0);
            w.Write((short)0);
            w.Write(0);
            w.Write(BlockAlign); // Scale
            w.Write(sampleRate * BlockAlign); // Rate: Byte je Sekunde, Rate/Scale = Abtastpaare je Sekunde
            w.Write(0);
            w.Write(audioPairs);
            w.Write(maxAudioChunk);
            w.Write(-1);
            w.Write(BlockAlign); // SampleSize
            w.Write((short)0); w.Write((short)0); w.Write((short)0); w.Write((short)0);
            End(w, strhA);
            long strfA = Begin(w, "strf");
            w.Write((short)1); // PCM
            w.Write((short)2);
            w.Write(sampleRate);
            w.Write(sampleRate * BlockAlign);
            w.Write((short)BlockAlign);
            w.Write((short)16);
            w.Write((short)0); // cbSize
            End(w, strfA);
            End(w, strlA);
        }
        End(w, hdrl);

        var index = new List<(string Id, int Flags, long Offset, int Size)>(frames.Count * 2);
        long movi = Begin(w, "LIST", "movi");
        long moviBase = movi + 8; // Lage der Kennung „movi“, Bezug der Index-Offsets
        int audioDone = 0;
        for (int i = 0; i < frames.Count; i++)
        {
            index.Add(("00dc", AviifKeyframe, stream.Position - moviBase, frames[i].Length));
            long c = Begin(w, "00dc");
            w.Write(frames[i]);
            End(w, c);
            if (!hasAudio) continue;
            int until = i == frames.Count - 1 ? audioPairs : (int)Math.Min(audioPairs, (long)(i + 1) * sampleRate / fps);
            int pairs = until - audioDone;
            if (pairs <= 0) continue;
            index.Add(("01wb", AviifKeyframe, stream.Position - moviBase, pairs * BlockAlign));
            long a = Begin(w, "01wb");
            for (int k = audioDone * 2; k < until * 2; k++) w.Write(audio![k]);
            End(w, a);
            audioDone = until;
        }
        End(w, movi);

        long idx = Begin(w, "idx1");
        foreach (var e in index)
        {
            Fcc(w, e.Id);
            w.Write(e.Flags);
            w.Write((int)e.Offset);
            w.Write(e.Size);
        }
        End(w, idx);
        End(w, riff);
        w.Flush();
    }

    private static void Fcc(BinaryWriter w, string fcc) => w.Write(Encoding.ASCII.GetBytes(fcc));

    /// <summary>Block beginnen: Kennung, Platzhalter für die Größe, bei Listen die Listenart. Gibt die Startlage zurück.</summary>
    private static long Begin(BinaryWriter w, string fcc, string? listType = null)
    {
        long pos = w.BaseStream.Position;
        Fcc(w, fcc);
        w.Write(0);
        if (listType != null) Fcc(w, listType);
        return pos;
    }

    /// <summary>Größe eintragen und auf gerade Länge auffüllen.</summary>
    private static void End(BinaryWriter w, long start)
    {
        w.Flush();
        var s = w.BaseStream;
        long end = s.Position;
        long size = end - start - 8;
        s.Position = start + 4;
        w.Write((int)size);
        w.Flush();
        s.Position = end;
        if ((size & 1) == 1) w.Write((byte)0);
    }
}
