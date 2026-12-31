namespace DiscWright.Core.Ogg;

/// <summary>The bits of one packet, the lowest of each byte first.</summary>
/// <remarks>
/// Read past the end it gives noughts and says so. A packet that ends early
/// is allowed, and means that the rest of it is silence.
/// </remarks>
internal sealed class VorbisBits
{
    private byte[] _bytes = [];
    private int _at;
    private ulong _held;
    private int _bits;

    internal bool Over { get; private set; }

    internal void Begin(byte[] packet, int at = 0)
    {
        _bytes = packet;
        _at = at;
        _held = 0;
        _bits = 0;
        Over = false;
    }

    internal bool Bit() => Read(1) != 0;

    internal uint Read(int bits)
    {
        if (bits == 0)
        {
            return 0;
        }

        Hold();
        uint read = (uint)(_held & ((1UL << bits) - 1));
        Pass(bits);
        return read;
    }

    /// <summary>The next bits without taking them, for a code whose length is not known yet.</summary>
    internal uint Peek(int bits)
    {
        Hold();
        return (uint)(_held & ((1UL << bits) - 1));
    }

    internal void Pass(int bits)
    {
        if (bits > _bits)
        {
            Over = true;
            _held = 0;
            _bits = 0;
            return;
        }

        _held >>= bits;
        _bits -= bits;
    }

    private void Hold()
    {
        while (_bits <= 56 && _at < _bytes.Length)
        {
            _held |= (ulong)_bytes[_at++] << _bits;
            _bits += 8;
        }
    }

    /// <summary>How many bits a number up to this one takes.</summary>
    internal static int BitsFor(int number) => number <= 0 ? 0 : 32 - System.Numerics.BitOperations.LeadingZeroCount((uint)number);
}
