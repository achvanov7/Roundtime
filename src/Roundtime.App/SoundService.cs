using System;
using System.IO;
using System.Media;
using Roundtime.Core;

namespace Roundtime.App
{
    internal sealed class SoundService : IDisposable
    {
        private const int SampleRate = 22050;
        private readonly SoundPlayer player = new SoundPlayer();
        private MemoryStream stream;

        public bool Play(AlertKind kind, OvertimeSound sound, int volume)
        {
            Stop();
            if (volume == 0) return true;
            try
            {
                stream = CreateAlert(kind, sound, volume);
                player.Stream = stream;
                // Short sounds play asynchronously; they never block the meeting clock.
                player.Play();
                return true;
            }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }

        public void Stop()
        {
            if (stream == null) return;
            player.Stop();
            player.Stream = null;
            stream.Dispose();
            stream = null;
        }

        internal static MemoryStream CreateAlert(AlertKind kind, OvertimeSound sound, int volume)
        {
            double gain = volume / 100.0;
            if (kind == AlertKind.SharedExpired)
                return CreateTone(new[] { 440.0, 440.0, 330.0 }, 0.22, gain);

            switch (sound)
            {
                case OvertimeSound.GlassChime:
                    return CreateTone(new[] { 523.25, 783.99, 1046.5 }, 0.2, gain * 0.65);
                case OvertimeSound.MorningAlarm:
                    return CreateTone(new[] { 950.0, 1250.0, 950.0, 1250.0, 950.0, 1250.0, 950.0, 1250.0 },
                        0.14, gain, buzzy: true);
                case OvertimeSound.JingleBells:
                    return CreateJingleBells(gain);
                default:
                    return CreateTone(new[] { 660.0, 880.0 }, 0.16, gain);
            }
        }

        private static MemoryStream CreateJingleBells(double gain)
        {
            const double c = 523.25, d = 587.33, e = 659.25, g = 783.99;
            const int beat = (int)(SampleRate * 0.16);
            const int ringSamples = 4 * beat;
            var notes = new[] { e, e, e, 0, e, e, e, 0, e, g, c, d, e };
            var samples = new double[(notes.Length - 1) * beat + ringSamples];
            // Let each strike ring across later beats. The bright partials fade faster than the fundamental.
            for (int n = 0; n < notes.Length; n++)
            {
                if (notes[n] == 0) continue;
                for (int i = 0; i < ringSamples; i++)
                {
                    double time = (double)i / SampleRate;
                    double phase = 2 * Math.PI * notes[n] * time;
                    double envelope = Math.Min(1, time / 0.003) * Math.Exp(-8 * time);
                    envelope *= Math.Min(1, (ringSamples - i) / (SampleRate * 0.02));
                    double shimmer = 0.30 * Math.Sin(2.01 * phase) + 0.22 * Math.Sin(2.76 * phase)
                        + 0.12 * Math.Sin(5.43 * phase);
                    samples[n * beat + i] += envelope * (Math.Sin(phase) + envelope * shimmer);
                }
            }
            return CreateWave(samples, gain);
        }

        private static MemoryStream CreateTone(double[] notes, double seconds, double gain, bool buzzy = false)
        {
            int noteSamples = (int)(SampleRate * seconds);
            int gapSamples = (int)(SampleRate * 0.06);
            var samples = new double[notes.Length * (noteSamples + gapSamples)];
            int start = 0;
            foreach (double frequency in notes)
            {
                for (int i = 0; i < noteSamples; i++)
                {
                    double envelope = Math.Min(1, i / (SampleRate * 0.012)) * Math.Min(1, (noteSamples - i) / (SampleRate * 0.04));
                    double phase = i * 2 * Math.PI * frequency / SampleRate;
                    double sample = Math.Sin(phase);
                    if (buzzy) sample = 0.65 * sample + 0.25 * Math.Sin(3 * phase) + 0.1 * Math.Sin(5 * phase);
                    samples[start + i] = sample * envelope;
                }
                start += noteSamples + gapSamples;
            }
            return CreateWave(samples, gain);
        }

        private static MemoryStream CreateWave(double[] samples, double gain)
        {
            var stream = new MemoryStream(44 + samples.Length * 2);
            var writer = new BinaryWriter(stream);
            writer.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
            writer.Write(36 + samples.Length * 2);
            writer.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
            writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(SampleRate); writer.Write(SampleRate * 2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' }); writer.Write(samples.Length * 2);
            foreach (double sample in samples) writer.Write((short)(sample * 6500 * gain));
            writer.Flush(); stream.Position = 0;
            return stream;
        }

        public void Dispose()
        {
            Stop();
            player.Dispose();
        }
    }
}
