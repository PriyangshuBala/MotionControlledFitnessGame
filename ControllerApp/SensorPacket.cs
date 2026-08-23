using System;

namespace LaserFit.Networking
{
    /// <summary>
    /// WHY THIS EXISTS: the single source of truth for what travels over the wire.
    /// The phone serializes one of these ~60 times/second; the PC parses it.
    /// An identical copy of this file lives in the controller project — if you
    /// ever change the layout, change BOTH copies and bump ProtocolVersion.
    ///
    /// Fixed 34-byte little-endian layout:
    ///   [0]      byte  protocol version
    ///   [1]      byte  flags (bit 0 = recenter request)
    ///   [2..5]   uint  sequence number (newest-wins; stale packets are dropped)
    ///   [6..21]  4x float  orientation quaternion (x, y, z, w) — RAW device values;
    ///                      all coordinate conversion happens on the PC so there is
    ///                      exactly one place to tune it.
    ///   [22..33] 3x float  accelerometer (x, y, z) — unused by MVP gameplay, but
    ///                      streamed now so future features (calories, swing force)
    ///                      need no protocol change.
    /// </summary>
    public struct SensorPacket
    {
        public const byte ProtocolVersion = 1;
        public const int ByteSize = 34;
        public const byte FlagRecenter = 1 << 0;

        public byte Flags;
        public uint Sequence;
        public float Qx, Qy, Qz, Qw;
        public float Ax, Ay, Az;

        public bool HasFlag(byte flag) => (Flags & flag) != 0;

        public byte[] ToBytes()
        {
            var b = new byte[ByteSize];
            b[0] = ProtocolVersion;
            b[1] = Flags;
            WriteUInt(b, 2, Sequence);
            WriteFloat(b, 6, Qx);
            WriteFloat(b, 10, Qy);
            WriteFloat(b, 14, Qz);
            WriteFloat(b, 18, Qw);
            WriteFloat(b, 22, Ax);
            WriteFloat(b, 26, Ay);
            WriteFloat(b, 30, Az);
            return b;
        }

        public static bool TryParse(byte[] data, out SensorPacket p)
        {
            p = default;
            if (data == null || data.Length != ByteSize || data[0] != ProtocolVersion)
                return false;

            p.Flags = data[1];
            p.Sequence = BitConverter.ToUInt32(data, 2);
            p.Qx = BitConverter.ToSingle(data, 6);
            p.Qy = BitConverter.ToSingle(data, 10);
            p.Qz = BitConverter.ToSingle(data, 14);
            p.Qw = BitConverter.ToSingle(data, 18);
            p.Ax = BitConverter.ToSingle(data, 22);
            p.Ay = BitConverter.ToSingle(data, 26);
            p.Az = BitConverter.ToSingle(data, 30);
            return true;
        }

        // Both Windows (x86-64) and Android (ARM) are little-endian, so plain
        // BitConverter round-trips correctly between the two.
        static void WriteUInt(byte[] buffer, int offset, uint value)
        {
            var tmp = BitConverter.GetBytes(value);
            Buffer.BlockCopy(tmp, 0, buffer, offset, 4);
        }

        static void WriteFloat(byte[] buffer, int offset, float value)
        {
            var tmp = BitConverter.GetBytes(value);
            Buffer.BlockCopy(tmp, 0, buffer, offset, 4);
        }
    }
}
