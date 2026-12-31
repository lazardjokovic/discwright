using System.Buffers;
using System.Buffers.Binary;

namespace DiscWright.Core.Ogg;

/// <summary>
/// What an OGG file is on the outside: pages, each with pieces of packets in
/// it, put back together one packet at a time.
/// </summary>
/// <remarks>
/// A page whose checksum is wrong is left out, as every player does, so a
/// file with a bad spot in it plays past the spot. A packet whose beginning
/// was on such a page is left out whole.
/// </remarks>
internal sealed class OggPages(Stream file)
{
    private const int LongestHead = 27;

    // The longest anything in a sound may be. Real packets are a few hundred
    // bytes, and the one with the books in it a few thousand.
    private const int LongestPacket = 16 * 1024 * 1024;

    private static readonly uint[] Sums = TheTableOfSums();

    private readonly byte[] _head = new byte[LongestHead + 255];
    private readonly byte[] _body = new byte[255 * 255];
    private readonly ArrayBufferWriter<byte> _soFar = new();

    private uint _song;
    private bool _following;
    private bool _dropping;
    private bool _ended;

    private long _granule;
    private bool _first;
    private bool _last;
    private int _pieces;
    private int _nextPiece;
    private int _at;

    /// <summary>One packet, and what its page says where it ends.</summary>
    /// <param name="Bytes">What is in it.</param>
    /// <param name="Granule">How far the sound is after this page, when this is the last packet that ends on it. Otherwise -1.</param>
    /// <param name="ASongBegins">Whether it is the first of a sound.</param>
    /// <param name="ASongEnds">Whether its page is the last of one.</param>
    internal readonly record struct Packet(byte[] Bytes, long Granule, bool ASongBegins, bool ASongEnds);

    /// <summary>The next packet of the sound, or nothing at the end of the file.</summary>
    internal Packet? Next()
    {
        while (true)
        {
            if (_nextPiece >= _pieces && !TakeAPage())
            {
                return null;
            }

            while (_nextPiece < _pieces)
            {
                int piece = _head[LongestHead + _nextPiece++];
                _soFar.Write(_body.AsSpan(_at, piece));
                _at += piece;

                if (_soFar.WrittenCount > LongestPacket)
                {
                    throw new InvalidDataException("A part of it is longer than a sound has.");
                }

                if (piece == 255)
                {
                    continue;
                }

                byte[] whole = _soFar.WrittenSpan.ToArray();
                _soFar.ResetWrittenCount();

                if (_dropping)
                {
                    _dropping = false;
                    continue;
                }

                bool begins = _first;
                _first = false;

                return new Packet(whole, NothingElseEndsHere() ? _granule : -1, begins, _last);
            }
        }
    }

    private bool NothingElseEndsHere()
    {
        for (int each = _nextPiece; each < _pieces; each++)
        {
            if (_head[LongestHead + each] != 255)
            {
                return false;
            }
        }

        return true;
    }

    // The next page of the sound being followed. A file may hold others
    // beside it, a film's pictures or its words, and those are passed over.
    private bool TakeAPage()
    {
        while (ReadAPage(out uint song, out bool carriesOn))
        {
            if (_first && !IsVorbis())
            {
                if (_following)
                {
                    continue;
                }

                WhatItIsInstead();
                continue;
            }

            if (_first)
            {
                if (_following && song != _song && !_ended)
                {
                    // Another beside the one being followed, not after it.
                    _first = false;
                    continue;
                }

                _song = song;
                _following = true;
                _soFar.ResetWrittenCount();
                _dropping = false;
            }
            else if (!_following || song != _song)
            {
                continue;
            }

            if (!carriesOn)
            {
                _soFar.ResetWrittenCount();
                _dropping = false;
            }
            else if (_soFar.WrittenCount == 0)
            {
                _dropping = true;
            }

            _ended = _last;
            _nextPiece = 0;
            _at = 0;
            return true;
        }

        return false;
    }

    private bool IsVorbis() => _body.AsSpan().StartsWith("\u0001vorbis"u8);

    private void WhatItIsInstead()
    {
        if (_body.AsSpan().StartsWith("OpusHead"u8))
        {
            throw new InvalidDataException("It is an Opus file, which is another kind of sound under the same name.");
        }
    }

    private bool ReadAPage(out uint song, out bool carriesOn)
    {
        song = 0;
        carriesOn = false;

        while (FindOne())
        {
            if (!Fill(_head, 4, LongestHead - 4) || !Fill(_head, LongestHead, _head[26]))
            {
                return false;
            }

            int pieces = _head[26];
            int bytes = 0;

            for (int each = 0; each < pieces; each++)
            {
                bytes += _head[LongestHead + each];
            }

            if (!Fill(_body, 0, bytes))
            {
                return false;
            }

            uint said = BinaryPrimitives.ReadUInt32LittleEndian(_head.AsSpan(22));
            _head.AsSpan(22, 4).Clear();

            if (said != Sum(_body.AsSpan(0, bytes), Sum(_head.AsSpan(0, LongestHead + pieces), 0)))
            {
                continue;
            }

            carriesOn = (_head[5] & 1) != 0;
            _first = (_head[5] & 2) != 0;
            _last = (_head[5] & 4) != 0;
            _granule = BinaryPrimitives.ReadInt64LittleEndian(_head.AsSpan(6));
            song = BinaryPrimitives.ReadUInt32LittleEndian(_head.AsSpan(14));
            _pieces = pieces;

            if (bytes < 8)
            {
                _body.AsSpan(bytes, 8 - bytes).Clear();
            }

            return true;
        }

        return false;
    }

    // The four letters every page begins with, wherever the next ones are.
    private bool FindOne()
    {
        ReadOnlySpan<byte> mark = "OggS"u8;
        int matched = 0;

        while (matched < mark.Length)
        {
            int one = file.ReadByte();

            if (one < 0)
            {
                return false;
            }

            matched = one == mark[matched] ? matched + 1 : one == mark[0] ? 1 : 0;
        }

        mark.CopyTo(_head);
        return true;
    }

    private bool Fill(byte[] into, int at, int bytes) =>
        file.ReadAtLeast(into.AsSpan(at, bytes), bytes, throwOnEndOfStream: false) == bytes;

    private static uint Sum(ReadOnlySpan<byte> over, uint sum)
    {
        foreach (byte each in over)
        {
            sum = (sum << 8) ^ Sums[(sum >> 24) ^ each];
        }

        return sum;
    }

    private static uint[] TheTableOfSums()
    {
        uint[] table = new uint[256];

        for (uint each = 0; each < 256; each++)
        {
            uint sum = each << 24;

            for (int bit = 0; bit < 8; bit++)
            {
                sum = (sum & 0x80000000) != 0 ? (sum << 1) ^ 0x04C11DB7 : sum << 1;
            }

            table[each] = sum;
        }

        return table;
    }
}
