using System;
using UnityEngine;

namespace BalanceBound.Audio
{
    // Original synthesized score: aligned stems let the round intensity change without a music restart.
    public static class RoundScore
    {
        private const int Rate = 22050;
        private static readonly AudioClip[] loops = new AudioClip[4];
        private static AudioClip clear, start, pickup;
        public static AudioClip Loop(int layer)
        {
            if (loops[layer] != null) return loops[layer];
            var samples = new float[Rate * 8];
            double filtered = 0;
            double[] bass = { 110, 130.8128, 98, 146.8324 };
            int[] scale = { 0, 7, 12, 15, 12, 7, 3, 7 };
            for (int i = 0; i < samples.Length; i++)
            {
                double t = (double)i / Rate, beat = t % 0.5, eighth = t % 0.25;
                double frequency = bass[(int)(t / 2) % 4];
                double noise = Math.Sin((i + 1) * 78.233) * 43758.5453;
                noise = (noise - Math.Floor(noise)) * 2 - 1;
                filtered += (noise - filtered) * 0.012;
                double value;
                if (layer == 0)
                {
                    double swell = 0.65 + 0.15 * Math.Sin(t * Math.PI / 2);
                    value = (Math.Sin(t * frequency * Math.PI * 2) * 0.16
                        + Math.Sin(t * frequency * 1.5 * Math.PI * 2) * 0.07
                        + Math.Sin(t * frequency * 2.002 * Math.PI * 2) * 0.035) * swell;
                }
                else if (layer == 1)
                {
                    double kick = Math.Sin(2 * Math.PI * (48 * beat + 3 * (1 - Math.Exp(-beat * 32)))) * Math.Exp(-beat * 22);
                    double snare = ((int)(t * 2) % 2 == 1 ? noise * Math.Exp(-beat * 28) * 0.35 : 0);
                    value = kick * 0.5 + snare + noise * Math.Exp(-eighth * 100) * 0.12;
                }
                else if (layer == 2)
                {
                    double f = frequency * Math.Pow(2, scale[(int)(t * 8) % scale.Length] / 12.0);
                    double phase = t % 0.125;
                    value = (Math.Sin(t * f * Math.PI * 2) + Math.Sin(t * f * Math.PI * 4) * 0.2) * Math.Exp(-phase * 24) * 0.25;
                }
                else value = filtered * (0.8 + 0.2 * Math.Sin(t * Math.PI / 2)) + noise * Math.Exp(-(t % 0.125) * 100) * 0.1;
                samples[i] = (float)Math.Max(-0.9, Math.Min(0.9, value));
            }
            return loops[layer] = Clip(new[] { "Castle tension", "Round war drums", "Urgency arpeggio", "Storm rhythm" }[layer], samples);
        }
        public static AudioClip Cue(bool complete)
        {
            if (complete && clear != null) return clear;
            if (!complete && start != null) return start;
            var samples = new float[(int)(Rate * 1.3)];
            int[] notes = complete ? new[] { 0, 4, 7, 12, 16 } : new[] { 0, 3, 7, 12, 12 };
            for (int i = 0; i < samples.Length; i++)
            {
                double t = (double)i / Rate, phase = t % 0.16;
                int note = notes[Math.Min(4, (int)(t / 0.16))];
                double f = 261.6256 * Math.Pow(2, note / 12.0);
                samples[i] = (float)((Math.Sin(t * f * Math.PI * 2) + 0.25 * Math.Sin(t * f * Math.PI * 4))
                    * Math.Exp(-phase * 15) * Math.Min(1, (1.3 - t) * 2) * 0.25);
            }
            var result = Clip(complete ? "Round clear fanfare" : "Round start sting", samples);
            if (complete) clear = result; else start = result;
            return result;
        }
        public static AudioClip Pickup()
        {
            if (pickup != null) return pickup;
            var samples = new float[Rate / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                double t = (double)i / Rate, f = t < 0.12 ? 659.25 : t < 0.24 ? 830.61 : 1318.51;
                samples[i] = (float)(Math.Sin(t * f * Math.PI * 2) * Math.Exp(-(t % 0.12) * 18) * (0.5 - t) * 0.5);
            }
            return pickup = Clip("Life recovery chime", samples);
        }
        private static AudioClip Clip(string name, float[] samples)
        { var clip = AudioClip.Create(name, samples.Length, 1, Rate, false); clip.SetData(samples, 0); return clip; }
    }
}
