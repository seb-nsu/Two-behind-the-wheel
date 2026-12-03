using System;
using System.Buffers.Binary;
using System.Numerics;
using System.Text;

namespace ZweiAmSteuer.Core.Net;

/// <summary>Wachsender Schreibpuffer, Little Endian. Wird pro Nachricht wiederverwendet (<see cref="Clear"/>).</summary>
public sealed class ByteWriter
{
    private byte[] _buffer;

    public ByteWriter(int capacity = 1024) => _buffer = new byte[capacity];

    public int Length { get; private set; }
    public ReadOnlySpan<byte> Written => _buffer.AsSpan(0, Length);
    public byte[] ToArray() => Written.ToArray();
    public void Clear() => Length = 0;

    private Span<byte> Take(int n)
    {
        if (Length + n > _buffer.Length) Array.Resize(ref _buffer, Math.Max(_buffer.Length * 2, Length + n));
        var span = _buffer.AsSpan(Length, n);
        Length += n;
        return span;
    }

    public void Byte(byte v) => Take(1)[0] = v;
    public void Bool(bool v) => Byte(v ? (byte)1 : (byte)0);
    public void UShort(ushort v) => BinaryPrimitives.WriteUInt16LittleEndian(Take(2), v);
    public void Short(short v) => BinaryPrimitives.WriteInt16LittleEndian(Take(2), v);
    public void UInt(uint v) => BinaryPrimitives.WriteUInt32LittleEndian(Take(4), v);
    public void Int(int v) => BinaryPrimitives.WriteInt32LittleEndian(Take(4), v);
    public void Float(float v) => BinaryPrimitives.WriteSingleLittleEndian(Take(4), v);
    public void Half(float v) => BinaryPrimitives.WriteHalfLittleEndian(Take(2), (System.Half)v);
    public void Vec2(Vector2 v) { Float(v.X); Float(v.Y); }
    public void Bytes(ReadOnlySpan<byte> data) => data.CopyTo(Take(data.Length));

    /// <summary>Überschreibt einen vorher reservierten Zähler (z. B. Anzahl erst nach dem Filtern bekannt).</summary>
    public void PatchUShort(int offset, ushort v) => BinaryPrimitives.WriteUInt16LittleEndian(_buffer.AsSpan(offset, 2), v);

    /// <summary>Weltposition auf 1 cm quantisiert (±327 m, die Arena ist ±175 m).</summary>
    public void Pos(Vector2 p)
    {
        Short(Quantize(p.X));
        Short(Quantize(p.Y));
    }

    public static short Quantize(float meters) => (short)Math.Clamp(MathF.Round(meters * 100f), short.MinValue, short.MaxValue);

    public void String(string s)
    {
        int n = Encoding.UTF8.GetByteCount(s);
        if (n > 255) throw new ArgumentException("Text zu lang", nameof(s));
        Byte((byte)n);
        Encoding.UTF8.GetBytes(s, Take(n));
    }
}

/// <summary>Lesegegenstück zu <see cref="ByteWriter"/>. Wirft <see cref="FormatException"/> bei zu kurzen Daten.</summary>
public ref struct ByteReader
{
    private readonly ReadOnlySpan<byte> _data;
    private int _pos;

    public ByteReader(ReadOnlySpan<byte> data)
    {
        _data = data;
        _pos = 0;
    }

    public readonly int Remaining => _data.Length - _pos;

    private ReadOnlySpan<byte> Take(int n)
    {
        if (_pos + n > _data.Length) throw new FormatException("Nachricht zu kurz");
        var s = _data.Slice(_pos, n);
        _pos += n;
        return s;
    }

    public byte Byte() => Take(1)[0];
    public bool Bool() => Byte() != 0;
    public ushort UShort() => BinaryPrimitives.ReadUInt16LittleEndian(Take(2));
    public short Short() => BinaryPrimitives.ReadInt16LittleEndian(Take(2));
    public uint UInt() => BinaryPrimitives.ReadUInt32LittleEndian(Take(4));
    public int Int() => BinaryPrimitives.ReadInt32LittleEndian(Take(4));
    public float Float() => BinaryPrimitives.ReadSingleLittleEndian(Take(4));
    public float Half() => (float)BinaryPrimitives.ReadHalfLittleEndian(Take(2));
    public Vector2 Vec2() => new(Float(), Float());
    public ReadOnlySpan<byte> Bytes(int n) => Take(n);
    public Vector2 Pos() => new(Short() / 100f, Short() / 100f);
    public string String() => Encoding.UTF8.GetString(Take(Byte()));
}
