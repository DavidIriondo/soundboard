namespace Soundboard.Core;

/// <summary>
/// Une dos relojes de hardware distintos: el micrófono escribe a su ritmo y la salida
/// lee al suyo. Aunque ambos digan "48000 Hz", difieren en decenas de ppm y sin corregir
/// el búfer se vaciaría (cortes) o crecería (retraso).
///
/// Mide cuánto audio hay en espera y ajusta la velocidad de lectura con un control
/// proporcional-integral para que la espera se quede en el objetivo. La corrección
/// es de unas pocas partes por millón, imposible de oír.
/// </summary>
internal sealed class DriftCompensatedBuffer
{
    // Tiempo de respuesta de unos 5 s, con amortiguamiento crítico (Ki = Kp² / 4).
    private const double Kp = 0.2;
    private const double Ki = Kp * Kp / 4;
    private const double SmoothingSeconds = 1.0;

    private const double MaxExcessSeconds = 0.150;
    private const double MaxExtrapolationSeconds = 0.050;
    private const int FadeFrames = 240;
    private const int ChunkFrames = 512;

    private readonly Lock _lock = new();
    private readonly TimeProvider _time;
    private readonly SincKernel _kernel;
    private readonly int _inputRate;
    private readonly double _nominalStep, _targetSamples, _maxCorrection;

    // Compartido entre los dos hilos, bajo _lock.
    private readonly float[] _ring;
    private readonly int _mask;
    private long _written;
    private long _lastWriteTime;

    // Solo del hilo lector.
    private readonly float[] _window;
    private long _readIndex;
    private double _readFraction;
    private bool _running;
    private int _fadeIn;
    private long _lastReadTime;
    private double _smoothedLevel, _integral;

    private double _publishedLevel, _publishedCorrection;
    private int _underruns, _resyncs;

    public DriftCompensatedBuffer(int inputRate, int outputRate, TimeSpan target,
        TimeProvider? time = null, double maxCorrectionPpm = 3000)
    {
        _time = time ?? TimeProvider.System;
        _inputRate = inputRate;
        _kernel = new SincKernel(inputRate, outputRate);
        _nominalStep = (double)inputRate / outputRate;
        _targetSamples = target.TotalSeconds * inputRate;
        _maxCorrection = maxCorrectionPpm * 1e-6;

        int capacity = 1;
        while (capacity < inputRate) capacity *= 2;
        _ring = new float[capacity];
        _mask = capacity - 1;
        _window = new float[(int)Math.Ceiling(ChunkFrames * _nominalStep * (1 + _maxCorrection)) + _kernel.Taps + 2];

        // Un poco de silencio inicial para que el filtro siempre tenga pasado.
        _written = _kernel.Taps;
        _readIndex = _kernel.Half - 1;
        _lastWriteTime = _time.GetTimestamp();
    }

    /// <summary>Retraso medio que añade este búfer.</summary>
    public TimeSpan Level => TimeSpan.FromSeconds(Volatile.Read(ref _publishedLevel) / _inputRate);

    /// <summary>Corrección de velocidad aplicada. Positiva si el micro va más rápido que la salida.</summary>
    public double CorrectionPpm => Volatile.Read(ref _publishedCorrection) * 1e6;

    /// <summary>Veces que el audio del micro no llegó a tiempo.</summary>
    public int Underruns => Volatile.Read(ref _underruns);

    /// <summary>Veces que hubo que descartar audio atrasado de golpe.</summary>
    public int Resyncs => Volatile.Read(ref _resyncs);

    public void Write(ReadOnlySpan<float> samples)
    {
        long now = _time.GetTimestamp();
        lock (_lock)
        {
            if (samples.Length > _ring.Length)
            {
                _written += samples.Length - _ring.Length;
                samples = samples[^_ring.Length..];
            }
            int start = (int)(_written & _mask);
            int first = Math.Min(samples.Length, _ring.Length - start);
            samples[..first].CopyTo(_ring.AsSpan(start));
            samples[first..].CopyTo(_ring);
            _written += samples.Length;
            _lastWriteTime = now;
        }
    }

    public void Read(Span<float> output)
    {
        long now = _time.GetTimestamp(), written, writeTime;
        lock (_lock)
        {
            written = _written;
            writeTime = _lastWriteTime;
        }

        // El micro entrega paquetes de ~10 ms. Sumando el tiempo desde el último, el nivel
        // es continuo; si no, su diente de sierra se confundiría con la deriva.
        double sinceWrite = Math.Clamp(_time.GetElapsedTime(writeTime, now).TotalSeconds, 0, MaxExtrapolationSeconds);
        double available = written - _kernel.Half - _readIndex - _readFraction;
        double level = available + sinceWrite * _inputRate;

        if (!_running)
        {
            // Exigir audio real, no solo extrapolado, evita rearrancar con el micro parado.
            if (level < _targetSamples || available < _targetSamples / 2)
            {
                output.Clear();
                return;
            }
            JumpToTarget(level);
            _running = true;
        }
        else if (level > _targetSamples + MaxExcessSeconds * _inputRate)
        {
            JumpToTarget(level);
            Volatile.Write(ref _resyncs, _resyncs + 1);
        }
        else
        {
            double dt = _time.GetElapsedTime(_lastReadTime, now).TotalSeconds;
            _smoothedLevel += (1 - Math.Exp(-dt / SmoothingSeconds)) * (level - _smoothedLevel);
            double error = (_smoothedLevel - _targetSamples) / _inputRate;
            _integral = Math.Clamp(_integral + Ki * error * dt, -_maxCorrection, _maxCorrection);
            Volatile.Write(ref _publishedCorrection,
                Math.Clamp(Kp * error + _integral, -_maxCorrection, _maxCorrection));
        }
        _lastReadTime = now;
        Volatile.Write(ref _publishedLevel, _smoothedLevel);

        double step = _nominalStep * (1 + _publishedCorrection);
        available = written - _kernel.Half - _readIndex - _readFraction;
        int frames = (int)Math.Clamp(available / step, 0, output.Length);

        for (int done = 0; done < frames;)
        {
            int count = Math.Min(ChunkFrames, frames - done);
            Render(output.Slice(done, count), step);
            done += count;
        }

        for (int i = 0; i < frames && _fadeIn > 0; i++, _fadeIn--)
            output[i] *= 1 - (float)_fadeIn / FadeFrames;

        if (frames < output.Length)
        {
            int fade = Math.Min(frames, FadeFrames);
            for (int i = 1; i <= fade; i++) output[frames - i] *= (float)(i - 1) / fade;
            output[frames..].Clear();
            _running = false; // Silencio hasta volver a tener el margen completo.
            Volatile.Write(ref _underruns, _underruns + 1);
        }
    }

    private void Render(Span<float> output, double step)
    {
        long start = _readIndex - (_kernel.Half - 1);
        int length = (int)(_readFraction + (output.Length - 1) * step) + _kernel.Taps + 1;
        lock (_lock)
        {
            length = (int)Math.Min(length, _written - start);
            int from = (int)(start & _mask);
            int first = Math.Min(length, _ring.Length - from);
            _ring.AsSpan(from, first).CopyTo(_window);
            _ring.AsSpan(0, length - first).CopyTo(_window.AsSpan(first));
        }

        int offset = 0;
        double fraction = _readFraction;
        for (int i = 0; i < output.Length; i++)
        {
            output[i] = _kernel.Interpolate(_window.AsSpan(offset), fraction);
            fraction += step;
            int whole = (int)fraction;
            offset += whole;
            fraction -= whole;
        }
        _readIndex += offset;
        _readFraction = fraction;
    }

    private void JumpToTarget(double level)
    {
        _readIndex += (long)(level - _targetSamples);
        _smoothedLevel = _targetSamples;
        _fadeIn = FadeFrames;
    }
}
