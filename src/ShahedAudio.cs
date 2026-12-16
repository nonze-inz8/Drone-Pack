using System;
using UnityEngine;

namespace AtlasShahed
{
    public static class ShahedAudio
    {
        static AudioClip propLoop;
        static AudioClip electricLoop;
        static AudioClip jetLoop;
        static AudioClip catapultLaunch;

        public static AudioClip JetLoop()
        {
            if (jetLoop != null) return jetLoop;
            const int sr = 44100;
            const float dur = 2.0f;
            int n = (int)(sr * dur);
            float[] rawNoise = new float[n];
            var rng = new System.Random(1337);
            float lp1 = 0f, lp2 = 0f, lp3 = 0f;
            for (int i = 0; i < n; i++)
            {
                float r = (float)rng.NextDouble() * 2f - 1f;
                lp1 = Mathf.Lerp(lp1, r, 0.045f);
                lp2 = Mathf.Lerp(lp2, lp1, 0.065f);
                lp3 = Mathf.Lerp(lp3, lp2, 0.09f);
                rawNoise[i] = lp3;
            }
            float[] buf = new float[n];
            int fade = (int)(sr * 0.20f);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                // Warm low-to-mid turbojet roar (no high-pitched whistle!) with seamless 0.2s crossfade
                float roar = rawNoise[i];
                if (i < fade)
                {
                    float a = i / (float)fade;
                    roar = Mathf.Lerp(rawNoise[n - fade + i], rawNoise[i], a);
                }
                float rumble = 0.14f * Mathf.Sin(2f * Mathf.PI * 110f * t)
                             + 0.08f * Mathf.Sin(2f * Mathf.PI * 220f * t)
                             + 0.025f * Mathf.Sin(2f * Mathf.PI * 440f * t);
                buf[i] = Mathf.Clamp((roar * 1.15f + rumble) * 0.48f, -0.95f, 0.95f);
            }
            jetLoop = AudioClip.Create("SHD_JetLoop", n, 1, sr, false);
            jetLoop.SetData(buf, 0);
            return jetLoop;
        }

        public static AudioClip PropLoop()
        {
            if (propLoop != null) return propLoop;
            const int sr = 44100;
            const float dur = 2.0f;
            int n = (int)(sr * dur);
            float[] buf = new float[n];
            // Seamless 2-stroke piston / moped drone buzz (92 Hz fundamental + harmonics + soft pulse)
            float f0 = 92f;
            var rng = new System.Random(42);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float env = 0.82f + 0.18f * Mathf.Sin(2f * Mathf.PI * 12f * t);
                float sig = 0.48f * Mathf.Sin(2f * Mathf.PI * f0 * t)
                          + 0.30f * Mathf.Sin(2f * Mathf.PI * (f0 * 2f) * t)
                          + 0.16f * Mathf.Sin(2f * Mathf.PI * (f0 * 3f) * t)
                          + 0.08f * Mathf.Sin(2f * Mathf.PI * (f0 * 5f) * t);
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.09f;
                buf[i] = Mathf.Clamp((sig * env + noise) * 0.45f, -0.95f, 0.95f);
            }
            propLoop = AudioClip.Create("SHD_PropLoop", n, 1, sr, false);
            propLoop.SetData(buf, 0);
            return propLoop;
        }

        public static AudioClip ElectricLoop()
        {
            if (electricLoop != null) return electricLoop;
            const int sr = 44100;
            const float dur = 2.0f;
            int n = (int)(sr * dur);
            float[] buf = new float[n];
            // Seamless brushless electric UAV hum (420 Hz + 840 Hz + subtle blade modulation)
            var rng = new System.Random(77);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float mod = 0.88f + 0.12f * Mathf.Sin(2f * Mathf.PI * 28f * t);
                float sig = 0.45f * Mathf.Sin(2f * Mathf.PI * 420f * t)
                          + 0.25f * Mathf.Sin(2f * Mathf.PI * 840f * t)
                          + 0.10f * Mathf.Sin(2f * Mathf.PI * 1260f * t);
                float air = ((float)rng.NextDouble() * 2f - 1f) * 0.06f;
                buf[i] = Mathf.Clamp((sig * mod + air) * 0.35f, -0.95f, 0.95f);
            }
            electricLoop = AudioClip.Create("SHD_ElectricLoop", n, 1, sr, false);
            electricLoop.SetData(buf, 0);
            return electricLoop;
        }

        public static AudioClip CatapultLaunch()
        {
            if (catapultLaunch != null) return catapultLaunch;
            const int sr = 44100;
            const float dur = 0.7f;
            int n = (int)(sr * dur);
            float[] buf = new float[n];
            var rng = new System.Random(101);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sr;
                float thumpEnv = Mathf.Exp(-t * 14f);
                float freq = Mathf.Lerp(110f, 45f, Mathf.Clamp01(t / 0.22f));
                float thump = Mathf.Sin(2f * Mathf.PI * freq * t) * thumpEnv * 0.75f;

                float rawNoise = (float)rng.NextDouble() * 2f - 1f;
                lp = Mathf.Lerp(lp, rawNoise, 0.16f);
                float airEnv = Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-t * 5.5f);
                float whoosh = lp * airEnv * 0.65f;

                buf[i] = Mathf.Clamp(thump + whoosh, -0.95f, 0.95f);
            }
            catapultLaunch = AudioClip.Create("SHD_CatapultLaunch", n, 1, sr, false);
            catapultLaunch.SetData(buf, 0);
            return catapultLaunch;
        }
    }
}
