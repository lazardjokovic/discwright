namespace DiscWright.Linux;

/// <summary>A run of bytes in an image: where it begins, or nowhere for a run of noughts that was never written.</summary>
/// <param name="At">Where in the image, or null for noughts.</param>
/// <param name="Bytes">How long it is.</param>
public readonly record struct APiece(long? At, long Bytes);

/// <summary>One file inside an image.</summary>
/// <param name="RelativePath">Where it is on the disc, with a stroke between the folders.</param>
/// <param name="Bytes">How big it is.</param>
/// <param name="Pieces">Where its bytes are in the image, in their order.</param>
public sealed record AFileInAnImage(string RelativePath, long Bytes, IReadOnlyList<APiece> Pieces);

/// <summary>An image that is not one, or is one nobody here can read.</summary>
public sealed class NotAnImage(string message) : IOException(message);

/// <summary>A file inside an image, read as if it were a file of its own.</summary>
/// <remarks>
/// A file over 4 GiB is in several pieces on an ISO image, and a file on a
/// UDF one may be in as many as Windows felt like. Whoever reads it sees one.
/// </remarks>
public sealed class AFileInAnImageStream(FileStream image, AFileInAnImage file) : Stream
{
    private int _piece;
    private long _into;
    private long _at;

    public override bool CanRead => true;

    public override bool CanSeek => false;

    public override bool CanWrite => false;

    public override long Length => file.Bytes;

    public override long Position
    {
        get => _at;
        set => throw new NotSupportedException();
    }

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        while (_piece < file.Pieces.Count && _into == file.Pieces[_piece].Bytes)
        {
            _piece++;
            _into = 0;
        }

        // The last piece is whole sectors, and the file may end before it does.
        long left = file.Bytes - _at;

        if (_piece == file.Pieces.Count || left <= 0 || buffer.Length == 0)
        {
            return left <= 0 || buffer.Length == 0 ? 0
                : throw new NotAnImage("The image ends in the middle of a file.");
        }

        APiece piece = file.Pieces[_piece];
        Span<byte> wanted = buffer[..(int)Math.Min(buffer.Length, Math.Min(left, piece.Bytes - _into))];
        int got = wanted.Length;

        if (piece.At is long begins)
        {
            image.Position = begins + _into;
            got = image.Read(wanted);

            if (got == 0)
            {
                throw new NotAnImage("The image ends in the middle of a file.");
            }
        }
        else
        {
            wanted.Clear();
        }

        _into += got;
        _at += got;
        return got;
    }

    public override void Flush()
    {
    }

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

    public override void SetLength(long value) => throw new NotSupportedException();

    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            image.Dispose();
        }

        base.Dispose(disposing);
    }
}
