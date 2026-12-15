using System;
using BalanceBound.Core;
using UnityEngine;

namespace BalanceBound.Audio
{
    // Original compositions. Each setting has its own tempo, scale, melody, harmony and instrument synthesis.
    public static class MapScore
    {
        private const int Rate = 22050;
        private static readonly int[] progression = { 0,3,4,2 };
        private static readonly AudioClip[,] clips = new AudioClip[MapCatalog.Count, 4];
        private static readonly int[] tempi = { 120,108,84,144,100,132,116,76,92,96,124 };
        private static readonly double[] roots = { 110,146.8324,164.8138,82.4069,130.8128,110,174.6141,98,123.4708,146.8324,130.8128 };
        private static readonly int[][] scales = {
            new[] {0,3,5,7,10,12,15,19}, new[] {0,2,3,7,9,12,14,15},
            new[] {0,4,7,11,12,16,19,23}, new[] {0,1,3,6,7,12,13,15},
            new[] {0,1,4,5,7,8,11,12}, new[] {0,3,7,10,12,15,19,22},
            new[] {0,2,4,7,9,12,14,16}, new[] {0,3,5,7,10,12,15,17},
            new[] {0,2,6,7,11,12,14,18}, new[] {0,2,5,7,9,12,14,17},
            new[] {0,2,4,5,7,9,12,14}
        };
        private static readonly int[][] melodies = {
            new[] {0,2,4,6,4,2,1,2}, new[] {0,2,3,5,4,3,1,2},
            new[] {5,3,2,0,2,4,3,1}, new[] {0,0,3,1,4,3,1,0},
            new[] {0,1,2,4,3,2,1,0}, new[] {0,3,5,2,6,3,1,4},
            new[] {0,2,4,5,6,4,3,2}, new[] {0,3,2,1,4,3,1,2},
            new[] {0,4,2,6,3,5,1,4}, new[] {0,2,3,4,3,2,1,0},
            new[] {0,2,4,2,3,5,4,1}
        };
        public static AudioClip Loop(int map, int layer)
        {
            if (map == 0) return RoundScore.Loop(layer);
            if (clips[map,layer] != null) return clips[map,layer];
            double beatLength = 60.0 / tempi[map], duration = beatLength * 16;
            var samples = new float[(int)(Rate * duration)];
            double filtered = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                double t = (double)i / Rate, beat = t / beatLength, phase = t % beatLength;
                int noteIndex = melodies[map][(int)(beat * (map == 5 || map == 3 ? 2 : 1)) % 8];
                int chord = progression[(int)(beat / 4) % 4];
                double root = roots[map] * Math.Pow(2, scales[map][chord] / 12.0);
                double melody = roots[map] * Math.Pow(2, (12 + scales[map][noteIndex]) / 12.0);
                double noise = Math.Sin((i + map * 17 + 1) * 78.233) * 43758.5453;
                noise = (noise - Math.Floor(noise)) * 2 - 1;
                filtered += (noise - filtered) * (map == 7 ? 0.004 : 0.015);
                double value;
                if (layer == 0)
                {
                    double envelope = Math.Exp(-phase * (map == 2 || map == 7 || map == 8 ? 2.5 : 7));
                    double instrument;
                    switch (map)
                    {
                        case 1: instrument = Math.Sin(t*melody*2*Math.PI) + 0.2*Math.Sin(t*melody*6*Math.PI); break; // wooden flute
                        case 2: instrument = Math.Sin(t*melody*2*Math.PI) + 0.35*Math.Sin(t*melody*2.76*2*Math.PI); break; // celesta
                        case 3: instrument = Math.Tanh(2.5*Math.Sin(t*melody*Math.PI))*0.65; break; // low brass
                        case 4: instrument = Math.Sin(t*melody*2*Math.PI) + 0.35*Math.Sin(t*melody*4*Math.PI) + 0.15*Math.Sin(t*melody*6*Math.PI); break; // oud-like pluck
                        case 5: instrument = Math.Tanh(4*Math.Sin(t*melody*2*Math.PI))*0.7; break; // synth pulse
                        case 6: instrument = Math.Sin(t*melody*2*Math.PI) + 0.25*Math.Sin(t*melody*4.002*Math.PI); break; // airy strings
                        case 7: instrument = Math.Sin(t*melody*2*Math.PI + Math.Sin(t*2)*0.4) + 0.2*Math.Sin(t*melody*2.003*2*Math.PI); break; // submerged glass pad
                        case 8: instrument = Math.Sin(t*melody*2*Math.PI) + 0.4*Math.Sin(t*melody*2.41*2*Math.PI); break; // crystal harmonics
                        case 9: instrument = Math.Sin(t*melody*2*Math.PI) + 0.4*Math.Sin(t*melody*4*Math.PI)*Math.Exp(-phase*20); break; // koto-like attack
                        default: instrument = Math.Sin(t*melody*2*Math.PI) + 0.3*Math.Sin(t*melody*4*Math.PI) + 0.15*Math.Sin(t*melody*6*Math.PI); break; // brass march
                    }
                    value = instrument * envelope * 0.14 + Math.Sin(t*root*2*Math.PI)*0.08;
                }
                else if (layer == 1)
                {
                    double kick = Math.Sin(2*Math.PI*(42*phase + 2*(1-Math.Exp(-phase*30))))*Math.Exp(-phase*24);
                    double snare = (int)beat % 2 == 1 ? noise*Math.Exp(-phase*35)*0.2 : 0;
                    double wooden = Math.Sin(t*(map == 9 ? 220 : 175)*2*Math.PI)*Math.Exp(-phase*34)*0.15;
                    value = kick*(map == 7 || map == 2 ? 0.2 : 0.45) + snare + wooden;
                }
                else if (layer == 2)
                {
                    double step = beatLength / 4, p = t % step;
                    double f = roots[map] * Math.Pow(2, (12+scales[map][(int)(t/step + map)%8])/12.0);
                    value = (Math.Sin(t*f*2*Math.PI) + 0.15*Math.Sin(t*f*4*Math.PI))*Math.Exp(-p*28)*0.22;
                }
                else
                {
                    double breath = 0.6 + 0.4*Math.Sin(t*Math.PI*2/duration);
                    value = filtered*breath*(map == 4 || map == 7 || map == 6 ? 1.5 : 0.6)
                        + Math.Sin(t*root*0.5*2*Math.PI)*0.06;
                }
                double seam = Math.Min(1,t/0.006)*Math.Min(1,(duration-t)/0.006);
                samples[i] = (float)Math.Max(-0.8,Math.Min(0.8,value*seam));
            }
            var clip = AudioClip.Create(MapCatalog.All[map].Music + " / " + new[] {"theme","percussion","urgency","atmosphere"}[layer], samples.Length,1,Rate,false);
            clip.SetData(samples,0); clips[map,layer] = clip;
            return clip;
        }
    }
}
