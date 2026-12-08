using NAudio.Wave;
using Solstice.Core.Models;
using Solstice.Core.Services;

namespace Solstice.Engine.Audio;

/// <summary>
/// Synthesizes original, gentle, non-repetitive WAV ambient loops and sound effects locally on first run.
/// </summary>
public static class ProceduralAudioSynthesizer
{
    private const int SampleRate = 22050;

    public static void EnsureAudioAssets()
    {
        AppPaths.EnsureDirectories();
        EnsureFile("winter_wind.wav", 6.0f, GenerateWinterWind);
        EnsureFile("rain_ambience.wav", 6.0f, GenerateRain);
        EnsureFile("autumn_wind.wav", 6.0f, GenerateAutumnWind);
        EnsureFile("spring_birds.wav", 6.0f, GenerateSpringBirds);
        EnsureFile("thunder.wav", 2.5f, GenerateThunder);
        EnsureFile("sleigh_bells.wav", 1.8f, GenerateSleighBells);
        EnsureFile("firework_pop.wav", 1.1f, GenerateFireworkPop);
    }

    public static string GetAssetPath(string fileName) => Path.Combine(AppPaths.AudioCacheDir, fileName);

    private static void EnsureFile(string fileName, float durationSeconds, Func<float[], float[]> generator)
    {
        string path = GetAssetPath(fileName);
        if (File.Exists(path)) return;
        try
        {
            int samples = (int)(SampleRate * durationSeconds);
            var buffer = generator(new float[samples]);
            // Apply gentle fade in/out for seamless looping
            int fade = Math.Min(SampleRate / 4, samples / 8);
            for (int i = 0; i < fade; i++)
            {
                float gain = i / (float)fade;
                buffer[i] *= gain;
                buffer[samples - 1 - i] *= gain;
            }

            using var writer = new WaveFileWriter(path, WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, 1));
            writer.WriteSamples(buffer, 0, buffer.Length);
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Failed to synthesize audio asset '{fileName}'", ex);
        }
    }

    private static float[] GenerateWinterWind(float[] buf)
    {
        var rng = new Random(11);
        float lp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            float cutoff = 0.015f + 0.012f * MathF.Sin(t * 0.9f);
            lp += (white - lp) * cutoff;
            buf[i] = Math.Clamp(lp * 1.4f, -0.45f, 0.45f);
        }
        return buf;
    }

    private static float[] GenerateRain(float[] buf)
    {
        var rng = new Random(22);
        float lp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.14f;
            buf[i] = Math.Clamp(lp * 0.55f, -0.4f, 0.4f);
        }
        return buf;
    }

    private static float[] GenerateAutumnWind(float[] buf)
    {
        var rng = new Random(33);
        float lp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            float sway = 0.03f + 0.025f * MathF.Sin(t * 1.3f);
            lp += (white - lp) * sway;
            buf[i] = Math.Clamp(lp * 0.95f, -0.4f, 0.4f);
        }
        return buf;
    }

    private static float[] GenerateSpringBirds(float[] buf)
    {
        var rng = new Random(44);
        float lp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.01f;
            float sample = lp * 0.25f;

            // Gentle periodic bird chirps
            float cycle = t % 2.0f;
            if (cycle > 0.3f && cycle < 0.48f)
            {
                float ct = (cycle - 0.3f) / 0.18f;
                float freq = 2200f + MathF.Sin(ct * MathF.PI) * 900f;
                sample += MathF.Sin(MathF.Tau * freq * t) * MathF.Sin(ct * MathF.PI) * 0.12f;
            }
            else if (cycle > 0.55f && cycle < 0.68f)
            {
                float ct = (cycle - 0.55f) / 0.13f;
                float freq = 2700f + ct * 600f;
                sample += MathF.Sin(MathF.Tau * freq * t) * MathF.Sin(ct * MathF.PI) * 0.10f;
            }
            buf[i] = Math.Clamp(sample, -0.4f, 0.4f);
        }
        return buf;
    }

    private static float[] GenerateThunder(float[] buf)
    {
        var rng = new Random(55);
        float lp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float p = i / (float)buf.Length;
            float env = MathF.Pow(1f - p, 1.8f) * MathF.Min(1f, p * 12f);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.018f;
            buf[i] = Math.Clamp(lp * env * 3.8f, -0.8f, 0.8f);
        }
        return buf;
    }

    private static float[] GenerateSleighBells(float[] buf)
    {
        float[] freqs = { 2637f, 3136f, 3520f, 4186f };
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float pulse = MathF.Pow(MathF.Max(0f, MathF.Sin(t * MathF.PI * 5f)), 2f);
            float env = MathF.Exp(-t * 1.4f) * (0.35f + 0.65f * pulse);
            float s = 0f;
            foreach (float f in freqs)
                s += MathF.Sin(MathF.Tau * f * t);
            buf[i] = Math.Clamp(s * 0.06f * env, -0.5f, 0.5f);
        }
        return buf;
    }

    private static float[] GenerateFireworkPop(float[] buf)
    {
        var rng = new Random(77);
        float lp = 0f;
        for (int i = 0; i < buf.Length; i++)
        {
            float t = i / (float)SampleRate;
            float env = MathF.Exp(-t * 5.2f);
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (white - lp) * 0.16f;
            float boom = MathF.Sin(MathF.Tau * 75f * t) * MathF.Exp(-t * 14f) * 0.5f;
            buf[i] = Math.Clamp((lp * 0.9f + boom) * env, -0.7f, 0.7f);
        }
        return buf;
    }
}

public sealed class AmbientAudioService : IDisposable
{
    private WaveOutEvent? _loopOut;
    private AudioFileReader? _loopReader;
    private WeatherEffectType _currentAmbient = WeatherEffectType.None;
    private bool _disposed;

    public void Initialize()
    {
        ProceduralAudioSynthesizer.EnsureAudioAssets();
    }

    public void SyncState(AppSettings settings, bool isEffectivelyPaused)
    {
        if (_disposed) return;

        bool shouldPlay = settings.Audio.Enabled &&
                          !settings.Audio.Muted &&
                          settings.EffectsEnabled &&
                          !isEffectivelyPaused &&
                          settings.ActiveEffect is not WeatherEffectType.None and not WeatherEffectType.Fireworks;

        if (!shouldPlay)
        {
            StopAmbient();
            return;
        }

        float effectVol = settings.ActiveEffect switch
        {
            WeatherEffectType.WinterSnow => settings.Snow.SoundVolume,
            WeatherEffectType.RainMonsoon => settings.Rain.SoundVolume,
            WeatherEffectType.AutumnLeaves => settings.Autumn.SoundVolume,
            WeatherEffectType.SpringBlossoms => settings.Spring.SoundVolume,
            _ => 0.5f
        };

        float volume = Math.Clamp(settings.Audio.MasterVolume * effectVol, 0f, 1f);

        if (_currentAmbient != settings.ActiveEffect || _loopOut is null)
        {
            StartAmbient(settings.ActiveEffect, volume);
        }
        else if (_loopReader is not null)
        {
            _loopReader.Volume = volume;
        }
    }

    public void PlayOneShot(string assetFileName, AppSettings settings, float effectVolume = 0.7f)
    {
        if (_disposed || !settings.Audio.Enabled || settings.Audio.Muted || settings.IsPaused || !settings.EffectsEnabled)
            return;

        string path = ProceduralAudioSynthesizer.GetAssetPath(assetFileName);
        if (!File.Exists(path)) return;

        Task.Run(() =>
        {
            try
            {
                using var reader = new AudioFileReader(path);
                reader.Volume = Math.Clamp(settings.Audio.MasterVolume * effectVolume, 0f, 1f);
                using var output = new WaveOutEvent();
                output.Init(reader);
                output.Play();
                while (output.PlaybackState == PlaybackState.Playing && !_disposed)
                    Thread.Sleep(50);
            }
            catch { }
        });
    }

    private void StartAmbient(WeatherEffectType effect, float volume)
    {
        StopAmbient();
        string? file = effect switch
        {
            WeatherEffectType.WinterSnow => "winter_wind.wav",
            WeatherEffectType.RainMonsoon => "rain_ambience.wav",
            WeatherEffectType.AutumnLeaves => "autumn_wind.wav",
            WeatherEffectType.SpringBlossoms => "spring_birds.wav",
            _ => null
        };
        if (file is null) return;

        string path = ProceduralAudioSynthesizer.GetAssetPath(file);
        if (!File.Exists(path)) return;

        try
        {
            _loopReader = new AudioFileReader(path) { Volume = volume };
            _loopOut = new WaveOutEvent();
            _loopOut.Init(new LoopWaveStream(_loopReader));
            _loopOut.Play();
            _currentAmbient = effect;
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Could not start ambient audio: {ex.Message}");
            StopAmbient();
        }
    }

    public void StopAmbient()
    {
        try
        {
            _loopOut?.Stop();
            _loopOut?.Dispose();
            _loopReader?.Dispose();
        }
        catch { }
        _loopOut = null;
        _loopReader = null;
        _currentAmbient = WeatherEffectType.None;
    }

    public void Dispose()
    {
        _disposed = true;
        StopAmbient();
    }

    private sealed class LoopWaveStream : WaveStream
    {
        private readonly WaveStream _source;
        public LoopWaveStream(WaveStream source) => _source = source;
        public override WaveFormat WaveFormat => _source.WaveFormat;
        public override long Length => _source.Length;
        public override long Position { get => _source.Position; set => _source.Position = value; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int total = 0;
            while (total < count)
            {
                int read = _source.Read(buffer, offset + total, count - total);
                if (read == 0)
                {
                    if (_source.Position == 0) break;
                    _source.Position = 0;
                }
                total += read;
            }
            return total;
        }
    }
}
