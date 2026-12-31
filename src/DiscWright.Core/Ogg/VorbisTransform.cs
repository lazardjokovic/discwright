namespace DiscWright.Core.Ogg;

/// <summary>
/// From how loud each pitch is to the sound itself, for blocks of one size.
/// </summary>
/// <remarks>
/// The inverse transform the format is made of, by way of a Fourier transform
/// of a quarter its size: the plain sum takes minutes for a song.
/// </remarks>
internal sealed class VorbisTransform
{
    private readonly int _half;
    private readonly int _points;
    private readonly float[] _beforeRe;
    private readonly float[] _beforeIm;
    private readonly float[] _afterRe;
    private readonly float[] _afterIm;
    private readonly float[] _turnRe;
    private readonly float[] _turnIm;
    private readonly int[] _shuffled;
    private readonly float[] _re;
    private readonly float[] _im;
    private readonly float[] _folded;

    /// <param name="size">How many samples a block is, a power of two.</param>
    internal VorbisTransform(int size)
    {
        _half = size / 2;
        _points = size / 4;
        _beforeRe = new float[_points];
        _beforeIm = new float[_points];
        _afterRe = new float[_points];
        _afterIm = new float[_points];
        _turnRe = new float[_points / 2];
        _turnIm = new float[_points / 2];
        _shuffled = new int[_points];
        _re = new float[_points];
        _im = new float[_points];
        _folded = new float[_half];

        for (int each = 0; each < _points; each++)
        {
            (_beforeRe[each], _beforeIm[each]) = Turned(((4 * each) + 1) / (4.0 * _half));
            (_afterRe[each], _afterIm[each]) = Turned(each / (double)_half);
            _shuffled[each] = (_shuffled[each >> 1] >> 1) | ((each & 1) != 0 ? _points >> 1 : 0);
        }

        for (int each = 0; each < _turnRe.Length; each++)
        {
            (_turnRe[each], _turnIm[each]) = Turned(2.0 * each / _points);
        }
    }

    private static (float Re, float Im) Turned(double halfTurns) =>
        ((float)Math.Cos(Math.PI * halfTurns), (float)-Math.Sin(Math.PI * halfTurns));

    /// <summary>Half a block of pitches in, a whole block of sound out.</summary>
    internal void Run(ReadOnlySpan<float> pitches, Span<float> sound)
    {
        for (int each = 0; each < _points; each++)
        {
            float re = pitches[2 * each];
            float im = pitches[_half - 1 - (2 * each)];
            int to = _shuffled[each];
            _re[to] = (re * _beforeRe[each]) - (im * _beforeIm[each]);
            _im[to] = (re * _beforeIm[each]) + (im * _beforeRe[each]);
        }

        Fourier();

        for (int each = 0; each < _points; each++)
        {
            _folded[2 * each] = (_re[each] * _afterRe[each]) - (_im[each] * _afterIm[each]);
            _folded[_half - 1 - (2 * each)] = -((_re[each] * _afterIm[each]) + (_im[each] * _afterRe[each]));
        }

        int quarter = _half / 2;

        for (int each = 0; each < quarter; each++)
        {
            sound[each] = _folded[quarter + each];
            sound[quarter + each] = -_folded[_half - 1 - each];
            sound[_half + each] = -_folded[quarter - 1 - each];
            sound[_half + quarter + each] = -_folded[each];
        }
    }

    private void Fourier()
    {
        for (int half = 1; half < _points; half *= 2)
        {
            int step = _points / (2 * half);

            for (int from = 0; from < _points; from += 2 * half)
            {
                for (int each = 0; each < half; each++)
                {
                    int low = from + each;
                    int high = low + half;
                    float turnRe = _turnRe[each * step];
                    float turnIm = _turnIm[each * step];
                    float re = (_re[high] * turnRe) - (_im[high] * turnIm);
                    float im = (_re[high] * turnIm) + (_im[high] * turnRe);
                    _re[high] = _re[low] - re;
                    _im[high] = _im[low] - im;
                    _re[low] += re;
                    _im[low] += im;
                }
            }
        }
    }
}
