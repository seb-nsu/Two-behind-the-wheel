using System;
using System.Buffers.Binary;
using System.Numerics;

namespace ZweiAmSteuer.Core.Input;

/// <summary>
/// Rollen-neutrale Tasten eines Eingabegeräts (GDD 15.2). Was eine Taste bewirkt,
/// entscheidet erst der Host anhand des Sitzplatzes (siehe <see cref="ControlInterpreter"/>).
/// </summary>
[Flags]
public enum InputButtons : ushort
{
    None = 0,
    Drift = 1 << 0,
    Hook = 1 << 1,
    Swap = 1 << 2,
    Special = 1 << 3,
    Horn = 1 << 4,
    /// <summary>Ping „Hier lang!“ (11.12.2026): Pad Steuerkreuz links, Tastatur 1.</summary>
    Ping = 1 << 5,
    /// <summary>Schütze: nächste Eissorte.</summary>
    Flavor = 1 << 6,
    /// <summary>Ping „Achtung!“: Pad Steuerkreuz unten, Tastatur 2.</summary>
    PingDanger = 1 << 7,
    /// <summary>Ping „Tanken!“: Pad Steuerkreuz oben, Tastatur 3.</summary>
    PingFuel = 1 << 8,
    /// <summary>Gerät ist Maus + Tastatur (Fahrer gibt dann Gas mit W statt Trigger).</summary>
    KeyboardMouse = 1 << 14,
    /// <summary>Lokale Einstellung Solo-Doppelsteuerung aktiv (GDD 12).</summary>
    Solo = 1 << 15,
}

/// <summary>
/// Neutrales Eingabepaket eines Spielers pro Physik-Tick (GDD 15.2).
/// Lokal wie online dieselbe Strecke:
/// Gerät → Paket → (Netz) → Host ordnet Peer dem Fahrer- oder Schützen-Sitz zu.
/// <para><see cref="Primary"/> ist der rechte Trigger bzw. linke Maustaste, <see cref="Secondary"/>
/// der linke Trigger bzw. rechte Maustaste. Fahrer: Gas/Bremse. Schütze: Feuern/Greifhaken.</para>
/// </summary>
public struct PlayerInputPacket : IEquatable<PlayerInputPacket>
{
    public const int SerializedSize = 4 + 8 + 2 + 2 + 8 + 2;

    public uint Tick;
    /// <summary>Linker Stick bzw. WASD, X rechts positiv, Y unten positiv (wie Godot).</summary>
    public Vector2 StickLeft;
    public float Primary;
    public float Secondary;
    /// <summary>Zielpunkt des Schützen auf der Zielebene (Welt X/Z).</summary>
    public Vector2 AimWorldXZ;
    public InputButtons Buttons;
    /// <summary>Host-Tick, den der Spieler beim Zielen gesehen hat (Gast: verzögerte Anzeige). Für die 150-ms-Rewind-Toleranz.</summary>
    public uint ViewTick;

    public readonly bool Has(InputButtons b) => (Buttons & b) == b;

    /// <summary>Kompakte Binärform für das Netz (Sticks/Trigger auf 16 Bit quantisiert).</summary>
    public readonly void WriteTo(Span<byte> dst)
    {
        if (dst.Length < SerializedSize) throw new ArgumentException("Puffer zu klein", nameof(dst));
        BinaryPrimitives.WriteUInt32LittleEndian(dst, Tick);
        BinaryPrimitives.WriteInt16LittleEndian(dst[4..], QuantizeSigned(StickLeft.X));
        BinaryPrimitives.WriteInt16LittleEndian(dst[6..], QuantizeSigned(StickLeft.Y));
        BinaryPrimitives.WriteUInt32LittleEndian(dst[8..], ViewTick);
        BinaryPrimitives.WriteUInt16LittleEndian(dst[12..], QuantizeUnsigned(Primary));
        BinaryPrimitives.WriteUInt16LittleEndian(dst[14..], QuantizeUnsigned(Secondary));
        BinaryPrimitives.WriteSingleLittleEndian(dst[16..], AimWorldXZ.X);
        BinaryPrimitives.WriteSingleLittleEndian(dst[20..], AimWorldXZ.Y);
        BinaryPrimitives.WriteUInt16LittleEndian(dst[24..], (ushort)Buttons);
    }

    public static PlayerInputPacket ReadFrom(ReadOnlySpan<byte> src)
    {
        if (src.Length < SerializedSize) throw new ArgumentException("Puffer zu klein", nameof(src));
        return new PlayerInputPacket
        {
            Tick = BinaryPrimitives.ReadUInt32LittleEndian(src),
            StickLeft = new Vector2(
                DequantizeSigned(BinaryPrimitives.ReadInt16LittleEndian(src[4..])),
                DequantizeSigned(BinaryPrimitives.ReadInt16LittleEndian(src[6..]))),
            ViewTick = BinaryPrimitives.ReadUInt32LittleEndian(src[8..]),
            Primary = DequantizeUnsigned(BinaryPrimitives.ReadUInt16LittleEndian(src[12..])),
            Secondary = DequantizeUnsigned(BinaryPrimitives.ReadUInt16LittleEndian(src[14..])),
            AimWorldXZ = new Vector2(
                BinaryPrimitives.ReadSingleLittleEndian(src[16..]),
                BinaryPrimitives.ReadSingleLittleEndian(src[20..])),
            Buttons = (InputButtons)BinaryPrimitives.ReadUInt16LittleEndian(src[24..]),
        };
    }

    private static short QuantizeSigned(float v) => (short)MathF.Round(Math.Clamp(v, -1f, 1f) * short.MaxValue);
    private static float DequantizeSigned(short v) => v / (float)short.MaxValue;
    private static ushort QuantizeUnsigned(float v) => (ushort)MathF.Round(Math.Clamp(v, 0f, 1f) * ushort.MaxValue);
    private static float DequantizeUnsigned(ushort v) => v / (float)ushort.MaxValue;

    public readonly bool Equals(PlayerInputPacket o) =>
        Tick == o.Tick && StickLeft == o.StickLeft && Primary.Equals(o.Primary) && Secondary.Equals(o.Secondary)
        && AimWorldXZ == o.AimWorldXZ && Buttons == o.Buttons && ViewTick == o.ViewTick;

    public override readonly bool Equals(object? obj) => obj is PlayerInputPacket p && Equals(p);
    public override readonly int GetHashCode() => HashCode.Combine(Tick, StickLeft, Primary, Secondary, AimWorldXZ, Buttons, ViewTick);
}
