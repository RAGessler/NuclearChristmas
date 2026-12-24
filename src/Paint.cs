using System.Collections.Generic;
using UnityEngine;

namespace NuclearChristmas
{
    // A copy of one of the game's pictures with snow painted over it. The picture itself is never changed.
    internal sealed class Paint
    {
        internal static long Bytes;
        private static Material brush;
        private static readonly int Src = Shader.PropertyToID("_SrcBlend"), Dst = Shader.PropertyToID("_DstBlend");
        private readonly Texture source;
        private readonly bool patchy;
        private float drawn = -1f;
        internal readonly RenderTexture Copy;

        internal static bool Ready
        {
            get
            {
                if (brush != null) return true;
                Shader s = Shader.Find("Hidden/Internal-Colored");
                if (s == null) return false;
                brush = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
                brush.SetInt(Src, (int)UnityEngine.Rendering.BlendMode.One);
                brush.SetInt(Dst, (int)UnityEngine.Rendering.BlendMode.OneMinusSrcColor); // towards white, leaving the cut-outs of leaves alone
                brush.SetInt("_Cull", 0); brush.SetInt("_ZWrite", 0); brush.SetInt("_ZTest", 8);
                return true;
            }
        }

        internal Paint(Texture source, bool patchy)
        {
            this.source = source; this.patchy = patchy;
            int w = source.width, h = source.height;
            while (w > 2048 || h > 2048) { w /= 2; h /= 2; }
            Copy = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { useMipMap = true, autoGenerateMips = false, wrapModeU = source.wrapModeU, wrapModeV = source.wrapModeV, filterMode = source.filterMode, anisoLevel = source.anisoLevel, mipMapBias = source.mipMapBias, name = source.name + " with snow", hideFlags = HideFlags.HideAndDontSave };
            Copy.Create();
            Bytes += (long)w * h * 16 / 3;
        }

        internal void Draw(float white)
        {
            if (Mathf.Abs(white - drawn) < 0.004f && Copy.IsCreated()) return;
            drawn = white;
            RenderTexture was = RenderTexture.active;
            Graphics.Blit(source, Copy);
            RenderTexture.active = Copy;
            GL.PushMatrix();
            GL.LoadOrtho();
            brush.SetPass(0);
            GL.Begin(GL.QUADS);
            int n = patchy ? 64 : 1;
            for (int x = 0; x < n; x++) for (int y = 0; y < n; y++) { Corner(x, y, n, white); Corner(x, y + 1, n, white); Corner(x + 1, y + 1, n, white); Corner(x + 1, y, n, white); }
            GL.End();
            GL.PopMatrix();
            Copy.GenerateMips();
            RenderTexture.active = was;
        }

        internal bool Fresh { get { return drawn >= 0f && Copy.IsCreated(); } }

        private static readonly float[] patches = Patches();
        private static float[] Patches() { float[] f = new float[64 * 64]; for (int x = 0; x < 64; x++) for (int y = 0; y < 64; y++) f[y * 64 + x] = 0.55f + 0.9f * Noise(x / 64f, y / 64f); return f; }

        private void Corner(int x, int y, int n, float white)
        {
            float w = white;
            if (patchy) w = Mathf.Clamp01(white * patches[y % n * n + x % n]);
            GL.Color(new Color(w * 0.93f, w * 0.96f, w, 0f));
            GL.Vertex3(x / (float)n, y / (float)n, 0f);
        }

        // The same on opposite edges, so that repeated pictures show no seams.
        private static float Noise(float u, float v)
        {
            float a = Raw(u, v), b = Raw(u - 1f, v), c = Raw(u, v - 1f), d = Raw(u - 1f, v - 1f);
            return Mathf.Clamp01(Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v));
        }
        private static float Raw(float u, float v) { return 0.65f * Mathf.PerlinNoise(u * 7f + 31f, v * 7f + 47f) + 0.35f * Mathf.PerlinNoise(u * 19f + 83f, v * 19f + 11f); }

        internal void Free() { Bytes -= (long)Copy.width * Copy.height * 16 / 3; Copy.Release(); Object.Destroy(Copy); }
    }
}
