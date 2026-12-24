using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using NuclearOption.Effects;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NuclearChristmas
{
    // Everything that turns white, and how to turn it back.
    internal sealed class Cover
    {
        private static readonly int Level = Shader.PropertyToID("_snow_level"), Mask = Shader.PropertyToID("_snowmask");

        private static readonly Color Frost = new Color(0.72f, 0.78f, 0.84f, 1f);

        private sealed class Old { public Material On; public int Name; public Texture Picture; public Color Tint; public float Number; public char Kind; }
        private sealed class Tinted { public Material On; public int Name; public Color From, To; public Func<float> Share; }
        private sealed class Hung { public Paint Paint; public Func<float> Share; }

        private readonly Dictionary<long, Old> old = new Dictionary<long, Old>();
        private readonly Dictionary<string, Hung> paints = new Dictionary<string, Hung>();
        private readonly List<Tinted> tints = new List<Tinted>();
        private readonly HashSet<Material> known = new HashSet<Material>();
        private readonly List<Material> ground = new List<Material>();
        private readonly List<KeyValuePair<Material, KeyValuePair<int, Hung>>> hangings = new List<KeyValuePair<Material, KeyValuePair<int, Hung>>>();
        private readonly Dictionary<GrassRenderer, GrassRenderer.GrassConfig[]> grass = new Dictionary<GrassRenderer, GrassRenderer.GrassConfig[]>();
        private readonly HeightMask heights;
        private readonly bool early; // Inverno's lowlands turn white long before those of the other two
        internal int Looks;
        private float white;

        internal Cover(LevelInfo sky, MapSettings map) { heights = new HeightMask(); early = map.name.Contains("inland"); }

        // Paved ground and roofs, by the game's own names for them.
        private static readonly string[] PavedNames = { "road_2lane", "road_4lane", "roads1", "asphalt", "asphalt_dirtedge", "runway1", "blocks_city1", "cityblocks1", "blocks_suburbs2", "industrial1" };
        private static readonly string[] RoofNames = { "residential_roofs", "lowrise1_roofs" };

        internal void Look()
        {
            Looks++;
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (m == null || m.shader == null || !known.Add(m)) continue;
                string shader = m.shader.name, name = m.name.Replace(" (Instance)", "");
                if (m.HasProperty(Level)) { if (shader == "Shader Graphs/TerrainShader2") { Keep(m, Level, 'n'); Keep(m, Mask, 'p'); ground.Add(m); Ground(m); } continue; }
                if (m.HasProperty("_ColorLush") && m.HasProperty("_ColorAltitude"))
                {
                    // Only a dusting on the leaves' own picture: more, and they turn into flat shapes wherever the sun is not on them.
                    Func<float> share = () => Plugin.Trees.Value ? 0.6f : 0f, dust = () => Plugin.Trees.Value ? 0.42f : 0f;
                    Hang(m, "_BaseMap", dust, true);
                    Tint(m, "_ColorLush", Frost, share); Tint(m, "_ColorAltitude", Frost, share); Tint(m, "_BaseColor", Frost, share);
                }
                else if (shader == "Shader Graphs/Fields1")
                {
                    Func<float> share = () => Plugin.Fields.Value ? 0.86f : 0f;
                    Hang(m, "_Crops_basecolor", share, true); Hang(m, "_Dirt_basecolor", share, true); Hang(m, "_Macro_basecolor", share, false);
                    Tint(m, "_Crops_color", Color.white, share); Tint(m, "_Edge_color", Color.white, share);
                }
                else if (shader == "Shader Graphs/Field")
                {
                    Func<float> share = () => Plugin.Fields.Value ? 0.86f : 0f;
                    Hang(m, "_Basecolor", share, true); Tint(m, "_ColorFactor", Color.white, share);
                }
                else if (shader == "Shader Graphs/DirtRoad") { foreach (string p in Pictures(m)) Hang(m, p, () => Mathf.Min(0.9f, Plugin.Paved.Value * 1.6f), true); }
                else if (name == "hedgerow") { foreach (string p in Pictures(m)) Hang(m, p, () => Plugin.Bushes.Value ? 0.75f : 0f, false); }
                else if (PavedNames.Contains(name)) { foreach (string p in Pictures(m)) Hang(m, p, () => Plugin.Paved.Value, true); }
                else if (RoofNames.Contains(name)) { foreach (string p in Pictures(m)) Hang(m, p, () => Plugin.Roofs.Value, false); }
            }
            foreach (GrassRenderer g in Object.FindObjectsByType<GrassRenderer>(FindObjectsSortMode.None)) if (g.config != null && !grass.ContainsKey(g)) grass[g] = (GrassRenderer.GrassConfig[])g.config.Clone();
        }

        // The game's own ground snow is the purest white there is, which glares in the sun and hides the shape of the land, and nothing in its shader makes it darker. So it only does the peaks and the first patches; the rest is painted.
        private static readonly string[] Soil = { "_tile_basecolor", "_layer0_macro_b", "_layer0_micro_b", "_layer1_macro_b", "_layer1_micro_b", "_grass_macro_b", "_grass_micro_b", "_rocky_macro_b", "_rocky_micro_b", "_cliff_macro_b", "_veg_color" };
        private void Ground(Material m)
        {
            foreach (string p in Soil) Hang(m, p, Soiled, false, false, 1024); // under snow there is little left to see of them
            Hang(m, "_grass_splat", Grown, false, true, 512); // where grass grows it is green whatever its picture
            Tint(m, "_shrub_tint", Color.white, Soiled); Tint(m, "_rock_tint", Color.white, Soiled);
        }
        private static float Soiled() { return 0.93f; }
        private static float Grown() { return 1f; }

        // The colour pictures of a material, whatever its shader calls them.
        private static IEnumerable<string> Pictures(Material m)
        {
            foreach (string p in new[] { "_BaseMap", "_BaseColor", "_Basecolor", "_basecolor", "_BaseColorDetail" })
            {
                int i = m.shader.FindPropertyIndex(p);
                if (i >= 0 && m.shader.GetPropertyType(i) == UnityEngine.Rendering.ShaderPropertyType.Texture) yield return p;
            }
        }

        private void Hang(Material m, string property, Func<float> share, bool patchy, bool wipe = false, int most = 2048)
        {
            int id = Shader.PropertyToID(property);
            if (!m.HasProperty(id)) return;
            Texture t = m.GetTexture(id);
            if (t == null || !(t is Texture2D)) return;
            Keep(m, id, 'p');
            string key = t.GetInstanceID() + (patchy ? "p" : "") + (wipe ? "w" : "") + share.Method.Name;
            Hung h;
            if (!paints.TryGetValue(key, out h)) paints[key] = h = new Hung { Share = share };
            if (h.Paint == null && Paint.Ready) h.Paint = new Paint(t, patchy, wipe, most);
            if (h.Paint != null) hangings.Add(new KeyValuePair<Material, KeyValuePair<int, Hung>>(m, new KeyValuePair<int, Hung>(id, h)));
        }

        private void Tint(Material m, string property, Color to, Func<float> share)
        {
            int id = Shader.PropertyToID(property);
            if (!m.HasProperty(id)) return;
            Keep(m, id, 'c');
            Color from = m.GetColor(id); to.a = from.a;
            tints.Add(new Tinted { On = m, Name = id, From = from, To = to, Share = share });
        }

        private static long Key(Material m, int name) { return ((long)m.GetInstanceID() << 32) ^ (uint)name; }

        private void Keep(Material m, int name, char kind)
        {
            long key = Key(m, name);
            if (old.ContainsKey(key)) return;
            Old o = new Old { On = m, Name = name, Kind = kind };
            if (kind == 'p') o.Picture = m.GetTexture(name); else if (kind == 'c') o.Tint = m.GetColor(name); else o.Number = m.GetFloat(name);
            old[key] = o;
        }

        private readonly Queue<Hung> waiting = new Queue<Hung>();
        private float lowNow;
        internal void Tick()
        {
            if (white > 0f && heights.Work()) Show(white);
            if (waiting.Count > 0) { Hung h = waiting.Dequeue(); float w = lowNow * h.Share(); if (w > 0f) h.Paint.Draw(w); }
        }

        // Peaks first, then everything, then the steep sides: how the game's own number has to run for that.
        private static readonly AnimationCurve Run = new AnimationCurve(new Keyframe(0f, 0f, 0f, 1f), new Keyframe(0.25f, 0.24f, 0.8f, 0.8f), new Keyframe(0.5f, 0.42f, 0.7f, 0.7f), new Keyframe(0.75f, 0.62f, 1.2f, 1.2f), new Keyframe(1f, 1.5f, 5f, 0f));

        internal void Show(float amount)
        {
            white = amount;
            float low = Mathf.SmoothStep(0f, 1f, early ? Mathf.InverseLerp(0.08f, 0.35f, amount) : Mathf.InverseLerp(0.5f, 0.8f, amount));
            foreach (Material m in ground)
            {
                if (m == null) continue;
                Old o = old[Key(m, Level)];
                m.SetFloat(Level, o.Number + Run.Evaluate(amount) * (1f - low));
                if (heights.Picture != null && HeightMask.Replaces(old[Key(m, Mask)].Picture)) m.SetTexture(Mask, amount > 0f ? heights.Picture : old[Key(m, Mask)].Picture);
            }
            // The rest lies mostly in the lowlands: it follows once the ground round it turns white.
            lowNow = low;
            // The first time all at once, after that one picture a frame.
            foreach (Hung h in paints.Values) if (h.Paint != null && low * h.Share() > 0f) { if (!h.Paint.Fresh) h.Paint.Draw(low * h.Share()); else if (!waiting.Contains(h)) waiting.Enqueue(h); }
            foreach (var p in hangings) if (p.Key != null) p.Key.SetTexture(p.Value.Key, low * p.Value.Value.Share() > 0f ? p.Value.Value.Paint.Copy : old[Key(p.Key, p.Value.Key)].Picture);
            foreach (Tinted t in tints) if (t.On != null) t.On.SetColor(t.Name, Color.Lerp(t.From, t.To, low * t.Share()));
            Bushes(Plugin.Bushes.Value ? low : 0f);
        }

        private sealed class Leaves { public RenderTexture All; public Paint[] Each; }
        private readonly Dictionary<GrassRenderer, Leaves> leaves = new Dictionary<GrassRenderer, Leaves>();
        private static readonly System.Reflection.FieldInfo Pictured = AccessTools.Field(typeof(GrassRenderer), "mainTextures"), Stacked = AccessTools.Field(typeof(GrassRenderer), "mainTextureArray");
        // The game keeps its bushes' pictures in one stack; the painted ones go in there, and the plain ones again when the snow goes.
        private void Dust(GrassRenderer g, float low)
        {
            Leaves l;
            RenderTexture all = Stacked.GetValue(g) as RenderTexture;
            Texture2D[] own = Pictured.GetValue(g) as Texture2D[];
            if (all == null || own == null || !Paint.Ready) return;
            if (!leaves.TryGetValue(g, out l) || l.All != all) { if (low <= 0f) return; leaves[g] = l = new Leaves { All = all, Each = own.Select(t => new Paint(t, false)).ToArray() }; }
            RenderTexture was = RenderTexture.active;
            for (int i = 0; i < l.Each.Length && i < all.volumeDepth; i++)
            {
                l.Each[i].Draw(low * 0.8f);
                Graphics.Blit(l.Each[i].Copy, all, 0, i);
            }
            if (all.useMipMap && !all.autoGenerateMips) all.GenerateMips();
            RenderTexture.active = was;
        }

        private static readonly System.Reflection.MethodInfo Refresh = AccessTools.Method(typeof(GrassRenderer), "UpdateConfigBuffer");
        private void Bushes(float low)
        {
            foreach (var p in grass)
            {
                if (p.Key == null || !p.Key.IsActive || p.Key.config == null || p.Key.config.Length != p.Value.Length) continue;
                for (int i = 0; i < p.Value.Length; i++)
                {
                    GrassRenderer.GrassConfig c = p.Value[i];
                    c.BaseColor = Color.Lerp(c.BaseColor, new Color(0.8f, 0.82f, 0.84f, c.BaseColor.a), low);
                    c.Y_Scale *= 1f - 0.45f * low;
                    p.Key.config[i] = c;
                }
                Refresh.Invoke(p.Key, null);
                Dust(p.Key, low);
            }
        }

        internal void Restore()
        {
            foreach (Old o in old.Values)
            {
                if (o.On == null) continue;
                if (o.Kind == 'p') o.On.SetTexture(o.Name, o.Picture); else if (o.Kind == 'c') o.On.SetColor(o.Name, o.Tint); else o.On.SetFloat(o.Name, o.Number);
            }
            Bushes(0f);
            foreach (Hung h in paints.Values) if (h.Paint != null) h.Paint.Free();
            foreach (Leaves l in leaves.Values) foreach (Paint p in l.Each) p.Free();
            heights.Free();
        }

        internal string Count() { return ground.Count + " grounds, " + hangings.Count + " pictures on " + paints.Count + " copies (" + Paint.Bytes / 1048576 + " MB), " + tints.Count + " tints, " + grass.Count + " kinds of grass"; }
    }

    // Ignus comes with an empty snow map, which would put snow on its beaches first and its volcano last. This makes one from the height of the ground.
    // Its islands are packed into one picture, each in its own corner, so the place of every point is taken from the islands' own meshes.
    internal sealed class HeightMask
    {
        private const int Size = 512;
        private readonly float[] height = new float[Size * Size];
        private List<MeshRenderer> islands;
        internal Texture2D Picture;

        internal static bool Replaces(Texture was) { return was == null || was.name == "splat_null"; }

        // One island each frame; true once, when it is ready.
        internal bool Work()
        {
            if (Picture != null) return false;
            if (islands == null) islands = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("terrain_naval_island") && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_snowmask") && Replaces(r.sharedMaterial.GetTexture("_snowmask"))).ToList();
            if (islands.Count == 0) return false;
            MeshRenderer next = islands[islands.Count - 1];
            try { if (next != null) Island(next); } catch (Exception ex) { Plugin.Log.LogWarning("could not read the shape of " + next.name + ": " + ex.Message); }
            islands.RemoveAt(islands.Count - 1);
            if (islands.Count > 0) return false;
            for (int pass = 0; pass < 6; pass++) Spread();
            float most = height.Max();
            if (most < 50f) { Plugin.Log.LogWarning("no height to make a snow map from"); return false; }
            Color32[] c = new Color32[height.Length];
            for (int i = 0; i < c.Length; i++) { byte g = (byte)(Mathf.Pow(Mathf.Clamp01(height[i] / most), 0.8f) * 155f); c[i] = new Color32(g, g, g, 255); }
            Picture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true) { name = "snow by height", hideFlags = HideFlags.HideAndDontSave };
            Picture.SetPixels32(c); Picture.Apply(true, true);
            Plugin.Log.LogInfo("made a snow map from the ground's height, highest " + most.ToString("0") + " m");
            return true;
        }

        private void Island(MeshRenderer r)
        {
            Mesh m = r.GetComponent<MeshFilter>().sharedMesh;
            int stream = m.GetVertexAttributeStream(VertexAttribute.Position), uv = m.GetVertexAttributeOffset(VertexAttribute.TexCoord0) / 4, place = m.GetVertexAttributeOffset(VertexAttribute.Position) / 4;
            if (uv < 0 || m.GetVertexAttributeStream(VertexAttribute.TexCoord0) != stream || m.GetVertexAttributeFormat(VertexAttribute.Position) != VertexAttributeFormat.Float32 || m.GetVertexAttributeFormat(VertexAttribute.TexCoord0) != VertexAttributeFormat.Float32) return;
            using (GraphicsBuffer b = m.GetVertexBuffer(stream))
            {
                int wide = b.stride / 4;
                float[] d = new float[b.count * wide];
                b.GetData(d);
                Matrix4x4 to = r.transform.localToWorldMatrix;
                float sea = Datum.LocalSeaY;
                for (int i = 0; i + wide <= d.Length; i += wide)
                {
                    float y = to.m10 * d[i + place] + to.m11 * d[i + place + 1] + to.m12 * d[i + place + 2] + to.m13 - sea;
                    int at = Mathf.Clamp((int)(Mathf.Repeat(d[i + uv + 1], 1f) * Size), 0, Size - 1) * Size + Mathf.Clamp((int)(Mathf.Repeat(d[i + uv], 1f) * Size), 0, Size - 1);
                    if (y > height[at]) height[at] = y;
                }
            }
        }

        // Fills the gaps between points.
        private void Spread()
        {
            float[] was = (float[])height.Clone();
            for (int y = 1; y < Size - 1; y++) for (int x = 1; x < Size - 1; x++)
            {
                int i = y * Size + x;
                if (was[i] > 0f) continue;
                float sum = 0f; int n = 0;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { float h = was[i + dy * Size + dx]; if (h > 0f) { sum += h; n++; } }
                if (n > 0) height[i] = sum / n;
            }
        }

        internal void Free() { if (Picture != null) Object.Destroy(Picture); Picture = null; }
    }
}
