using Soundboard.Core;

namespace Soundboard.Core.Tests;

public class DriftTests
{
    private sealed class FakeTime : TimeProvider
    {
        public double Seconds;
        public override long TimestampFrequency => 1_000_000_000;
        public override long GetTimestamp() => (long)(Seconds * 1e9);
    }

    private sealed record Result(int Underruns, int Resyncs, double MinMs, double MaxMs, double Ppm, float MaxJump);

    /// <summary>
    /// Simula dos relojes independientes: el micro entrega paquetes de 10 ms de un tono de 440 Hz
    /// y el cable los pide a otro ritmo. Los hilos se despiertan con hasta 3 ms de retraso.
    /// </summary>
    private static Result Simulate(double minutes, double micPpm, double cablePpm,
        int micRate = 48000, int cableRate = 48000, double maxCorrectionPpm = 3000)
    {
        var time = new FakeTime();
        var random = new Random(1);
        var buffer = new DriftCompensatedBuffer(micRate, cableRate, TimeSpan.FromMilliseconds(40), time, maxCorrectionPpm);
        var input = new float[micRate / 100];
        var output = new float[cableRate / 100];
        double micPeriod = 0.01 / (1 + micPpm * 1e-6), cablePeriod = 0.01 / (1 + cablePpm * 1e-6);
        long micCount = 0, cableCount = 0, sample = 0;
        double Jitter() => random.NextDouble() * 0.003;
        double nextMic = Jitter(), nextCable = 0.004 + Jitter();
        double min = double.MaxValue, max = 0;
        float previous = 0, maxJump = 0;

        while (time.Seconds < minutes * 60)
        {
            if (nextMic <= nextCable)
            {
                time.Seconds = nextMic;
                for (int i = 0; i < input.Length; i++)
                    input[i] = 0.5f * (float)Math.Sin(2 * Math.PI * 440 * (sample++ % micRate) / micRate);
                buffer.Write(input);
                nextMic = ++micCount * micPeriod + Jitter();
            }
            else
            {
                time.Seconds = nextCable;
                buffer.Read(output);
                foreach (float x in output)
                {
                    maxJump = Math.Max(maxJump, Math.Abs(x - previous));
                    previous = x;
                }
                if (time.Seconds > 60)
                {
                    min = Math.Min(min, buffer.Level.TotalMilliseconds);
                    max = Math.Max(max, buffer.Level.TotalMilliseconds);
                }
                nextCable = ++cableCount * cablePeriod + 0.004 + Jitter();
            }
        }
        return new Result(buffer.Underruns, buffer.Resyncs, min, max, buffer.CorrectionPpm, maxJump);
    }

    [Theory]
    [InlineData(100, -100, 48000, 48000)]
    [InlineData(-100, 100, 48000, 48000)]
    [InlineData(500, -500, 48000, 48000)]
    [InlineData(80, -40, 44100, 48000)]
    [InlineData(-80, 40, 16000, 48000)]
    [InlineData(60, 0, 96000, 44100)]
    public void Treinta_minutos_sin_cortes_ni_retraso_acumulado(double micPpm, double cablePpm, int micRate, int cableRate)
    {
        var r = Simulate(30, micPpm, cablePpm, micRate, cableRate);

        Assert.Equal(0, r.Underruns);
        Assert.Equal(0, r.Resyncs);
        Assert.InRange(r.MinMs, 38, 42);
        Assert.InRange(r.MaxMs, 38, 42);
        Assert.InRange(r.Ppm, micPpm - cablePpm - 60, micPpm - cablePpm + 60);
        // La pendiente máxima de un tono de 440 Hz; un salto mayor sería un chasquido.
        Assert.True(r.MaxJump < 0.5 * 2 * Math.PI * 440 / cableRate * 1.05, $"Salto de {r.MaxJump}");
    }

    [Theory]
    [InlineData(-100, 100)]
    [InlineData(100, -100)]
    public void Sin_compensacion_la_misma_simulacion_falla(double micPpm, double cablePpm)
    {
        var r = Simulate(30, micPpm, cablePpm, maxCorrectionPpm: 0);
        Assert.True(r.Underruns + r.Resyncs > 0);
    }

    [Fact]
    public void Si_el_micro_se_para_hay_silencio_y_luego_se_recupera()
    {
        var time = new FakeTime();
        var buffer = new DriftCompensatedBuffer(48000, 48000, TimeSpan.FromMilliseconds(40), time);
        var input = new float[480];
        var output = new float[480];
        Array.Fill(input, 0.5f);
        void Run(int blocks, bool micAlive)
        {
            for (int i = 0; i < blocks; i++)
            {
                time.Seconds += 0.01;
                if (micAlive) buffer.Write(input);
                buffer.Read(output);
            }
        }

        Run(100, true);
        Assert.Equal(0.5f, output[^1], 0.001f);
        Run(100, false);
        Assert.All(output, x => Assert.Equal(0, x));
        Assert.Equal(1, buffer.Underruns);
        Run(100, true);
        Assert.Equal(0.5f, output[^1], 0.001f);
        Assert.InRange(buffer.Level.TotalMilliseconds, 35, 45);
    }

    [Fact]
    public void Si_la_salida_se_atasca_se_descarta_el_retraso()
    {
        var time = new FakeTime();
        var buffer = new DriftCompensatedBuffer(48000, 48000, TimeSpan.FromMilliseconds(40), time);
        var block = new float[480];
        for (int i = 0; i < 500; i++)
        {
            time.Seconds += 0.01;
            buffer.Write(block);
            if (i is < 100 or > 400) buffer.Read(block);
        }
        Assert.Equal(1, buffer.Resyncs);
        Assert.InRange(buffer.Level.TotalMilliseconds, 35, 45);
    }
}
