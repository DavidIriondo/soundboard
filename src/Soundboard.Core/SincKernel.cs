using System.Numerics;
using System.Runtime.InteropServices;

namespace Soundboard.Core;

/// <summary>
/// Interpolador de seno cardinal con ventana de Kaiser. Permite leer una señal en
/// posiciones fraccionarias, y por tanto cambiar su velocidad de forma continua.
/// </summary>
internal sealed class SincKernel
{
    private const int Phases = 256;
    private const double KaiserBeta = 8;
    private readonly float[] _table;

    public SincKernel(int inputRate, int outputRate)
    {
        // Al bajar de frecuencia hay que recortar agudos para no crear aliasing.
        double scale = Math.Min(1.0, (double)outputRate / inputRate);
        Half = (int)Math.Ceiling(24 / scale);
        Taps = Half * 2;
        double cutoff = 0.9 * scale;

        _table = new float[(Phases + 1) * Taps];
        var row = new double[Taps];
        for (int phase = 0; phase <= Phases; phase++)
        {
            double fraction = (double)phase / Phases, sum = 0;
            for (int i = 0; i < Taps; i++)
            {
                double x = i - (Half - 1) - fraction;
                double t = x / Half;
                double window = Math.Abs(t) >= 1 ? 0 : BesselI0(KaiserBeta * Math.Sqrt(1 - t * t));
                double sinc = x == 0 ? 1 : Math.Sin(Math.PI * cutoff * x) / (Math.PI * cutoff * x);
                sum += row[i] = window * sinc;
            }
            for (int i = 0; i < Taps; i++) _table[phase * Taps + i] = (float)(row[i] / sum);
        }
    }

    /// <summary>Muestras necesarias a partir de la posición de lectura.</summary>
    public int Half { get; }
    public int Taps { get; }

    /// <summary>
    /// Valor en la posición <c>Half - 1 + fraction</c> de <paramref name="window"/>,
    /// que debe tener al menos <see cref="Taps"/> muestras. fraction está en [0, 1).
    /// </summary>
    public float Interpolate(ReadOnlySpan<float> window, double fraction)
    {
        double scaled = fraction * Phases;
        int phase = (int)scaled;
        float blend = (float)(scaled - phase);
        window = window[..Taps];
        float a = Dot(window, _table.AsSpan(phase * Taps, Taps));
        float b = Dot(window, _table.AsSpan((phase + 1) * Taps, Taps));
        return a + (b - a) * blend;
    }

    private static float Dot(ReadOnlySpan<float> x, ReadOnlySpan<float> y)
    {
        var vx = MemoryMarshal.Cast<float, Vector<float>>(x);
        var vy = MemoryMarshal.Cast<float, Vector<float>>(y);
        var acc = Vector<float>.Zero;
        for (int i = 0; i < vx.Length; i++) acc += vx[i] * vy[i];
        float sum = Vector.Sum(acc);
        for (int i = vx.Length * Vector<float>.Count; i < x.Length; i++) sum += x[i] * y[i];
        return sum;
    }

    private static double BesselI0(double x)
    {
        double sum = 1, term = 1;
        for (int k = 1; k < 50; k++)
        {
            term *= x / (2 * k) * (x / (2 * k));
            sum += term;
        }
        return sum;
    }
}
