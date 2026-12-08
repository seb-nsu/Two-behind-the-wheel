using System;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;
using ZweiAmSteuer.Core.Clips;
using ZweiAmSteuer.Core.Streaming;

namespace ZweiAmSteuer.Core.Tests;

/// <summary>Replay-Taste und Streamer-Modus (Plan 5.8): Puffer, Zeitachse, Hochformat-Ausschnitt, AVI, Datenschutz.</summary>
public class ClipTests
{
    private static ClipFrame Frame(double t, int size = 10, float focus = 0.5f) => new(t, new byte[size], focus);

    [Fact]
    public void Buffer_KeepsOnlyTheLastSeconds()
    {
        var b = new ClipBuffer(15.0);
        for (int i = 0; i <= 30 * 20; i++) b.Add(Frame(i / 30.0, 100));
        var snap = b.Snapshot(30);
        Assert.InRange(snap.Duration, 14.9, 15.0);
        Assert.Equal(20.0, snap.Frames[^1].Time, 6);
        Assert.Equal(snap.Frames.Length * 100L, b.FrameBytes);
        Assert.True(snap.Frames.Zip(snap.Frames.Skip(1)).All(p => p.First.Time < p.Second.Time));
    }

    [Fact]
    public void Buffer_IgnoresEmptyFramesAndRestartsWhenClockGoesBack()
    {
        var b = new ClipBuffer(15.0);
        b.Add(new ClipFrame(0, Array.Empty<byte>(), 0.5f));
        Assert.Equal(0, b.FrameCount);
        b.Add(Frame(5));
        b.Add(Frame(6));
        b.Add(Frame(1)); // neue Uhr (z. B. Neustart)
        Assert.Equal(1, b.FrameCount);
        b.Clear();
        Assert.Equal(0, b.FrameCount);
        Assert.Equal(0, b.FrameBytes);
    }

    [Fact]
    public void Buffer_AudioRingKeepsTailAndMatchesVideoLength()
    {
        var b = new ClipBuffer(2.0, sampleRate: 100);
        var chunk = new short[2 * 50];
        for (int round = 0; round < 10; round++)
        {
            for (int i = 0; i < chunk.Length; i++) chunk[i] = (short)(round * 1000 + i);
            b.AddAudio(chunk, 100);
        }
        Assert.Equal(200, b.AudioFrames); // 2 s × 100 Paare
        for (int i = 0; i <= 30; i++) b.Add(Frame(i / 30.0)); // 1 s Bild
        var snap = b.Snapshot(30);
        Assert.Equal(2 * 103, snap.Audio.Length); // 1 s + 1 Bild ≈ 103 Paare
        Assert.Equal((short)(9000 + 99), snap.Audio[^1]); // endet mit dem neuesten Ton
        Assert.Equal(100, snap.SampleRate);
    }

    [Fact]
    public void Buffer_AudioLongerThanRingAndRateChange()
    {
        var b = new ClipBuffer(1.0, sampleRate: 10);
        b.AddAudio(Enumerable.Range(0, 100).Select(i => (short)i).ToArray(), 10);
        Assert.Equal(10, b.AudioFrames);
        b.AddAudio(new short[4], 20);
        Assert.Equal(20, b.SampleRate);
        Assert.Equal(2, b.AudioFrames);
        b.AddAudio(new short[4], 0); // ungültig, ignoriert
        Assert.Equal(2, b.AudioFrames);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ClipBuffer(0));
    }

    [Fact]
    public void Resample_FillsGapsAndDropsExtraFrames()
    {
        // Lücke zwischen 0.02 und 0.2 wird mit Bild 1 gefüllt; zu dichte Bilder (0.01, 0.02) fallen weg.
        Assert.Equal(new[] { 0, 1, 2 }, ClipTimeline.Resample(new[] { 0.0, 0.02, 0.2, 0.21 }, 10));
        Assert.Equal(new[] { 0, 3 }, ClipTimeline.Resample(new[] { 0.0, 0.01, 0.02, 0.1 }, 10));
        Assert.Empty(ClipTimeline.Resample(Array.Empty<double>(), 30));
        Assert.Equal(new[] { 0 }, ClipTimeline.Resample(new[] { 3.0 }, 30));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClipTimeline.Resample(new[] { 0.0 }, 0));
    }

    [Fact]
    public void Portrait_CropIsEvenAndStaysInsideFrame()
    {
        Assert.Equal(304, ClipTimeline.PortraitWidth(960, 540));
        Assert.Equal(0, ClipTimeline.CropLeft(960, 304, 0f));
        Assert.Equal(656, ClipTimeline.CropLeft(960, 304, 1f));
        Assert.Equal(328, ClipTimeline.CropLeft(960, 304, 0.5f));
        Assert.Equal(328, ClipTimeline.CropLeft(960, 304, float.NaN));
        Assert.Equal(100, ClipTimeline.PortraitWidth(101, 540)); // schmaler als 9:16: ganzes Bild, gerade
    }

    [Fact]
    public void SmoothFocus_IsCalmAndSymmetric()
    {
        var raw = new float[60];
        for (int i = 30; i < 60; i++) raw[i] = 1f; // Sprung von links nach rechts
        var s = ClipTimeline.SmoothFocus(raw, 0.85f);
        for (int i = 1; i < s.Length; i++) Assert.True(s[i] >= s[i - 1] - 1e-5f);
        Assert.InRange(s[30] - s[29], 0f, 0.2f);
        Assert.Equal(raw.Length, s.Length);
        Assert.Empty(ClipTimeline.SmoothFocus(Array.Empty<float>(), 0.5f));
        Assert.Equal(0.3f, ClipTimeline.SmoothFocus(new[] { 0.3f }, 0f)[0], 5);
    }

    [Fact]
    public void Avi_HasHeadersFramesAudioAndIndex()
    {
        var frames = Enumerable.Range(0, 30).Select(i => new byte[] { 0xFF, 0xD8, (byte)i, 0xFF, 0xD9 }).ToList(); // ungerade Länge
        var audio = new short[2 * 4410]; // 0,1 s bei 44,1 kHz
        using var ms = new MemoryStream();
        MjpegAvi.Write(ms, 304, 540, 30, frames, audio, 44100);
        var bytes = ms.ToArray();
        Assert.Equal("RIFF", Ascii(bytes, 0));
        Assert.Equal(bytes.Length - 8, BitConverter.ToInt32(bytes, 4));
        Assert.Equal("AVI ", Ascii(bytes, 8));
        int avih = Find(bytes, "avih");
        Assert.Equal(33333, BitConverter.ToInt32(bytes, avih + 8));
        Assert.Equal(30, BitConverter.ToInt32(bytes, avih + 8 + 16)); // TotalFrames
        Assert.Equal(2, BitConverter.ToInt32(bytes, avih + 8 + 24)); // Streams
        Assert.Equal(304, BitConverter.ToInt32(bytes, avih + 8 + 32));
        Assert.Equal(540, BitConverter.ToInt32(bytes, avih + 8 + 36));
        Assert.Equal(2 * 30, Count(bytes, "00dc")); // Block und Index-Eintrag je Bild
        int movi = Find(bytes, "movi");
        int idx = Find(bytes, "idx1");
        int entries = BitConverter.ToInt32(bytes, idx + 4) / 16;
        int audioBytes = 0, audioChunks = 0;
        for (int e = 0; e < entries; e++)
        {
            int at = idx + 8 + e * 16;
            string id = Ascii(bytes, at);
            int off = BitConverter.ToInt32(bytes, at + 8);
            int size = BitConverter.ToInt32(bytes, at + 12);
            Assert.Equal(id, Ascii(bytes, movi + off)); // Offsets zeigen auf die Blöcke
            Assert.Equal(size, BitConverter.ToInt32(bytes, movi + off + 4));
            if (id == "01wb") { audioBytes += size; audioChunks++; }
        }
        Assert.InRange(audioChunks, 2, 30);
        Assert.Equal(audio.Length * 2, audioBytes);
    }

    [Fact]
    public void Avi_WithoutAudioHasOneStream()
    {
        using var ms = new MemoryStream();
        MjpegAvi.Write(ms, 8, 8, 30, new[] { new byte[] { 1, 2 } }, null, 0);
        var bytes = ms.ToArray();
        Assert.Equal(1, BitConverter.ToInt32(bytes, Find(bytes, "avih") + 8 + 24));
        Assert.Equal(-1, Find(bytes, "01wb"));
        Assert.Throws<ArgumentException>(() => MjpegAvi.Write(new MemoryStream(), 8, 8, 30, Array.Empty<byte[]>(), null, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MjpegAvi.Write(new MemoryStream(), 8, 8, 0, new[] { new byte[1] }, null, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => MjpegAvi.Write(new MemoryStream(), 0, 8, 30, new[] { new byte[1] }, null, 0));
    }

    [Fact]
    public void Export_NamesAndFfmpegArguments()
    {
        var t = new DateTime(2026, 12, 8, 19, 4, 33);
        Assert.Equal("zwei-am-steuer_2026-12-08_19-04-33_hoch", ClipExport.BaseName(t, ClipShape.Portrait));
        Assert.EndsWith("_quer", ClipExport.BaseName(t, ClipShape.Landscape));
        var a = ClipExport.FfmpegArgs("in.avi", "out.mp4", ClipShape.Portrait, hasAudio: true);
        Assert.Contains("scale=1080:1920:flags=neighbor", a);
        Assert.Contains("aac", a);
        Assert.Equal("out.mp4", a[^1]);
        var b = ClipExport.FfmpegArgs("in.avi", "out.mp4", ClipShape.Landscape, hasAudio: false);
        Assert.Contains("scale=1920:1080:flags=neighbor", b);
        Assert.Contains("-an", b);
    }

    [Fact]
    public void Privacy_MasksAddressesAndNames()
    {
        string s = StreamerPrivacy.Redact("Verbunden mit Anna-Lena (192.168.1.20:7777) und Anna, Host [fe80::1ff:fe23:4567:890a]:7777", new[] { "Anna", "Anna-Lena", "", "x" });
        Assert.DoesNotContain("192.168", s);
        Assert.DoesNotContain("Anna", s);
        Assert.DoesNotContain("fe80", s);
        Assert.Equal("Schicht 12:34:56 · Welle 3", StreamerPrivacy.Redact("Schicht 12:34:56 · Welle 3", null));
        Assert.Equal("Rest 14:59", StreamerPrivacy.Redact("Rest 14:59", null));
        Assert.Equal("", StreamerPrivacy.Redact("", null));
        Assert.Equal("an •••", StreamerPrivacy.Redact("an 10.0.0.1", null));
    }

    private static string Ascii(byte[] b, int at) => Encoding.ASCII.GetString(b, at, 4);

    private static int Find(byte[] b, string fcc)
    {
        var p = Encoding.ASCII.GetBytes(fcc);
        for (int i = 0; i + 4 <= b.Length; i++) if (b.AsSpan(i, 4).SequenceEqual(p)) return i;
        return -1;
    }

    private static int Count(byte[] b, string fcc)
    {
        var p = Encoding.ASCII.GetBytes(fcc);
        int n = 0;
        for (int i = 0; i + 4 <= b.Length; i++) if (b.AsSpan(i, 4).SequenceEqual(p)) n++;
        return n;
    }
}
