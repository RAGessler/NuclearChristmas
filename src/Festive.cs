using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NuclearChristmas
{
    public enum Season { Off, December, Always }

    // Christmas at the airbases: coloured lights along the roofs and a decorated tree on the grass. Nothing here can be hit or bumped into.
    internal sealed class Festive : MonoBehaviour
    {
        private sealed class Bulb { public Vector3 At; public Color32 Colour; public float Size, Beat; public Building House; }
        private sealed class Place { public Airbase Base; public List<Bulb> Bulbs = new List<Bulb>(); public ParticleSystem System; public ParticleSystem.Particle[] Now; public float Next; public Transform Frame; public int Lit = -1; }

        private const float Reach = 6000f; // no need to light what cannot be seen
        private readonly List<Place> places = new List<Place>();
        private MapSettings map; private bool up;
        private Transform root;
        private Material glow, green, white, brown;
        private readonly List<Object> made = new List<Object>();
        private Queue<Action> work;
        private float ready;
        internal static string Note = "";
        internal static readonly List<GlobalPosition> Trees = new List<GlobalPosition>();

        private static readonly Color32[] Colours = { new Color32(255, 40, 25, 255), new Color32(40, 255, 60, 255), new Color32(255, 170, 40, 255), new Color32(50, 110, 255, 255), new Color32(255, 60, 200, 255) };

        internal static bool InSeason()
        {
            if (Plugin.Christmas.Value == Season.Always) return true;
            DateTime d = DateTime.Now;
            return Plugin.Christmas.Value == Season.December && (d.Month == 12 || d.Month == 1 && d.Day <= 6);
        }

        private void Update()
        {
            bool want = Snow.Map != null && Plugin.On.Value && InSeason();
            if (up && (!want || Snow.Map != map)) Clear();
            if (!want) return;
            if (!up) { up = true; map = Snow.Map; ready = Time.unscaledTime + 4f; return; } // the airbases register themselves first
            if (Time.unscaledTime < ready) return;
            if (work == null) Plan();
            // One building or one tree a frame.
            if (work.Count > 0) { try { work.Dequeue()(); } catch (Exception ex) { Plugin.Log.LogWarning("a decoration failed: " + ex.Message); } if (work.Count == 0) { Note = places.Sum(p => p.Bulbs.Count) + " lights at " + places.Count + " airbases, " + Trees.Count + " trees"; Plugin.Log.LogInfo(Note); } return; }
            Camera c = Camera.main;
            if (c != null) foreach (Place p in places) Twinkle(p, c.transform.position);
        }

        private void Plan()
        {
            work = new Queue<Action>();
            glow = Flurry.See(true);
            if (glow == null || Datum.origin == null) return;
            made.Add(glow);
            root = new GameObject("NuclearChristmas lights").transform;
            root.SetParent(Datum.origin, false); // goes along when the game moves its world about
            root.position = new GlobalPosition(0f, 0f, 0f).ToLocalPosition();
            green = Plain(new Color(0.05f, 0.24f, 0.09f)); white = Plain(new Color(0.85f, 0.89f, 0.95f)); brown = Plain(new Color(0.14f, 0.08f, 0.04f));
            foreach (Airbase a in Object.FindObjectsByType<Airbase>(FindObjectsSortMode.None))
            {
                if (a.GetComponentInParent<Ship>() != null || a.runways == null || a.buildings == null) continue;
                Place p = new Place { Base = a };
                foreach (Building b in a.buildings.Where(b => b != null && !b.disabled).Take(60).ToList()) { Building one = b; work.Enqueue(() => String(p, one)); }
                if (Plugin.Tree.Value) work.Enqueue(() => Tree(p));
                work.Enqueue(() => Hang(p));
            }
        }

        private Material Plain(Color c)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) { Material any = Resources.FindObjectsOfTypeAll<Material>().FirstOrDefault(x => x.shader != null && x.shader.name == "Universal Render Pipeline/Lit" && x.renderQueue < 2400); if (any == null) return null; s = any.shader; }
            Material m = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.15f); m.SetFloat("_Metallic", 0f);
            made.Add(m);
            return m;
        }

        // Along the edge of a building's roof, wherever a look straight down really finds that building.
        private void String(Place p, Building b)
        {
            if (b == null) return;
            Collider[] solid = b.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger).ToArray();
            if (solid.Length == 0) return;
            Transform t = b.transform;
            // Its box as the building itself stands, not as the compass does.
            Vector3 low = Vector3.one * 1e9f, high = Vector3.one * -1e9f;
            foreach (MeshRenderer r in b.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                Bounds l = r.localBounds; Matrix4x4 to = t.worldToLocalMatrix * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++) { Vector3 q = to.MultiplyPoint3x4(l.center + Vector3.Scale(l.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); low = Vector3.Min(low, q); high = Vector3.Max(high, q); }
            }
            Vector3 size = Vector3.Scale(high - low, t.lossyScale);
            if (size.x < 5f || size.z < 5f || size.y < 2.5f || size.x > 400f || size.z > 400f) return;
            HashSet<Collider> own = new HashSet<Collider>(solid);
            Vector3[] corners = { new Vector3(low.x, high.y, low.z), new Vector3(high.x, high.y, low.z), new Vector3(high.x, high.y, high.z), new Vector3(low.x, high.y, high.z) };
            Vector3 middle = t.TransformPoint((low + high) / 2f);
            float apart = Mathf.Max(2.2f, (size.x + size.z) * 2f / 90f);
            int n = 0;
            for (int k = 0; k < 4; k++)
            {
                Vector3 a = t.TransformPoint(corners[k]), e = t.TransformPoint(corners[(k + 1) % 4]);
                float length = Vector3.Distance(a, e);
                for (float d = apart / 2f; d < length; d += apart)
                {
                    Vector3 q = Vector3.Lerp(a, e, d / length), inward = new Vector3(middle.x - q.x, 0f, middle.z - q.z).normalized;
                    // Feel inwards for the edge.
                    for (float into = 0.3f; into < Mathf.Max(4f, Mathf.Min(size.x, size.z) * 0.35f); into += 0.9f)
                    {
                        RaycastHit hit;
                        if (!Physics.Raycast(q + inward * into + Vector3.up * 3f, Vector3.down, out hit, size.y + 3f) || !own.Contains(hit.collider)) continue;
                        if (hit.point.y < t.position.y + 2.2f || hit.normal.y < 0.2f) continue;
                        p.Bulbs.Add(new Bulb { At = root.InverseTransformPoint(hit.point + Vector3.up * 0.15f), Colour = Colours[n % Colours.Length], Size = 0.55f, Beat = n * 0.61f, House = b });
                        n++;
                        break;
                    }
                }
            }
        }

        // A tree of our own making, on the nearest free grass to the hangars, well away from anything that taxies.
        private void Tree(Place p)
        {
            List<Vector3> near = p.Base.buildings.Where(b => b != null).Select(b => b.transform.position).ToList();
            if (near.Count == 0) return;
            Vector3 heart = p.Base.MapTower != null ? p.Base.MapTower.transform.position : near[0];
            Vector3 best = Vector3.zero; float least = float.MaxValue;
            foreach (Vector3 from in near.OrderBy(q => (q - heart).sqrMagnitude).Take(12))
                for (int ring = 0; ring < 5; ring++) for (int i = 0; i < 16; i++)
                {
                    float turn = i * Mathf.PI / 8f + ring * 0.2f, away = 26f + ring * 16f;
                    Vector3 q = from + new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * away;
                    float cost = (q - heart).magnitude;
                    if (cost >= least) continue;
                    Vector3 foot;
                    if (Free(p.Base, q, out foot)) { least = cost; best = foot; }
                }
            if (least == float.MaxValue) { Plugin.Log.LogInfo("no room for a tree at " + p.Base.name); return; }
            Build(p, best);
        }

        private static bool Free(Airbase a, Vector3 q, out Vector3 foot)
        {
            foot = Vector3.zero;
            float low = float.MaxValue, high = float.MinValue;
            // Grass all round, not tarmac, and level.
            for (int i = 0; i < 9; i++)
            {
                Vector3 o = i == 0 ? Vector3.zero : new Vector3(Mathf.Sin(i * Mathf.PI / 4f), 0f, Mathf.Cos(i * Mathf.PI / 4f)) * 13f;
                RaycastHit hit;
                if (!Physics.Raycast(q + o + Vector3.up * 200f, Vector3.down, out hit, 400f) || hit.collider.sharedMaterial != GameAssets.i.terrainMaterial) return false;
                low = Mathf.Min(low, hit.point.y); high = Mathf.Max(high, hit.point.y);
                if (i == 0) foot = hit.point;
            }
            if (high - low > 2.5f || foot.y < Datum.LocalSeaY + 0.5f) return false;
            if (Physics.CheckSphere(foot + Vector3.up * 15f, 11f)) return false;
            foreach (Airbase.Runway r in a.runways)
            {
                if (r == null || r.Start == null || r.End == null) continue;
                Vector3 s = r.Start.position, d = r.End.position - s; d.y = 0f;
                float along = Mathf.Clamp(Vector3.Dot(foot - s, d.normalized), -600f, d.magnitude + 600f);
                Vector3 gap = foot - (s + d.normalized * along); gap.y = 0f;
                if (gap.magnitude < r.GetWidth() * 0.5f + 70f) return false;
            }
            Vector3 here = foot;
            return a.verticalLandingPoints == null || a.verticalLandingPoints.All(v => v == null || v.point == null || (v.point.position - here).magnitude > 60f);
        }

        private void Build(Place p, Vector3 foot)
        {
            const float tall = 16f;
            GameObject tree = new GameObject("NuclearChristmas tree");
            tree.transform.SetParent(root, false);
            tree.transform.position = foot;
            Cones(tree.transform, "needles", green, new[] { new Vector3(4.6f, 1.6f, 7.2f), new Vector3(3.8f, 4.6f, 10.2f), new Vector3(2.9f, 7.8f, 13f), new Vector3(1.9f, 11f, tall) }, 1f);
            Cones(tree.transform, "snow", white, new[] { new Vector3(3.1f, 4.0f, 7.4f), new Vector3(2.5f, 7.0f, 10.4f), new Vector3(1.8f, 10.1f, 13.2f), new Vector3(0.95f, 13.6f, tall + 0.15f) }, 1f);
            Cones(tree.transform, "trunk", brown, new[] { new Vector3(0.6f, -0.5f, 6f) }, 0f);
            for (int i = 0; i < 150; i++)
            {
                float up = Mathf.Pow(i / 150f, 0.85f), y = Mathf.Lerp(1.8f, tall - 0.8f, up), turn = i * 0.42f, r = Mathf.Lerp(4.5f, 0.35f, up) * 0.98f;
                p.Bulbs.Add(new Bulb { At = root.InverseTransformPoint(foot + new Vector3(Mathf.Sin(turn) * r, y, Mathf.Cos(turn) * r)), Colour = Colours[i % Colours.Length], Size = 0.42f, Beat = i * 1.7f });
            }
            p.Bulbs.Add(new Bulb { At = root.InverseTransformPoint(foot + Vector3.up * (tall + 0.7f)), Colour = new Color32(255, 200, 90, 20), Size = 2.8f, Beat = -1f });
            Star(tree.transform, tall + 0.75f);
            Trees.Add(foot.ToGlobalPosition());
        }

        private Material gold;
        // Five points, thick in the middle, seen from every side.
        private void Star(Transform on, float up)
        {
            if (gold == null) { gold = Plain(new Color(1f, 0.78f, 0.2f)); if (gold == null) return; gold.EnableKeyword("_EMISSION"); gold.SetColor("_EmissionColor", new Color(3f, 1.9f, 0.4f)); }
            List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>();
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 5f, b = (i + 1) * Mathf.PI / 5f, ra = i % 2 == 0 ? 1.1f : 0.45f, rb = i % 2 == 0 ? 0.45f : 1.1f;
                Vector3 p = new Vector3(Mathf.Sin(a) * ra, Mathf.Cos(a) * ra, 0f), q = new Vector3(Mathf.Sin(b) * rb, Mathf.Cos(b) * rb, 0f), f = new Vector3(0f, 0f, 0.32f);
                v.AddRange(new[] { p, f, q, q, -f, p });
                for (int k = 0; k < 6; k++) t.Add(i * 6 + k);
            }
            Mesh m = new Mesh { name = "NuclearChristmas star", hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            made.Add(m);
            for (int i = 0; i < 2; i++)
            {
                GameObject go = new GameObject("star");
                go.transform.SetParent(on, false); go.transform.localPosition = Vector3.up * up; go.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = m;
                go.AddComponent<MeshRenderer>().sharedMaterial = gold;
            }
        }

        // Each cone: x its width at the foot, y its foot, z its tip.
        private void Cones(Transform on, string name, Material look, Vector3[] cones, float ragged)
        {
            if (look == null) return;
            const int n = 18;
            List<Vector3> v = new List<Vector3>(); List<int> t = new List<int>();
            foreach (Vector3 c in cones)
            {
                int from = v.Count;
                for (int i = 0; i < n; i++)
                {
                    float r = c.x * (1f + ragged * (i % 2 == 0 ? 0.07f : -0.1f)), r2 = c.x * (1f + ragged * ((i + 1) % 2 == 0 ? 0.07f : -0.1f)), a = i * 2f * Mathf.PI / n, b = (i + 1) * 2f * Mathf.PI / n;
                    Vector3 one = new Vector3(Mathf.Sin(a) * r, c.y - (i % 2 == 0 ? 0.25f * ragged : 0f), Mathf.Cos(a) * r), two = new Vector3(Mathf.Sin(b) * r2, c.y - ((i + 1) % 2 == 0 ? 0.25f * ragged : 0f), Mathf.Cos(b) * r2), tip = new Vector3(0f, c.z, 0f), under = new Vector3(0f, c.y + 0.5f, 0f);
                    v.AddRange(new[] { one, two, tip, two, one, under });
                    for (int k = 0; k < 6; k++) t.Add(from + i * 6 + k);
                }
            }
            Mesh m = new Mesh { name = "NuclearChristmas " + name, hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            made.Add(m);
            GameObject go = new GameObject(name);
            go.transform.SetParent(on, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            MeshRenderer draw = go.AddComponent<MeshRenderer>(); draw.sharedMaterial = look; draw.shadowCastingMode = ShadowCastingMode.On;
        }

        private void Hang(Place p)
        {
            if (p.Bulbs.Count == 0) return;
            GameObject go = new GameObject("lights of " + p.Base.name);
            go.transform.SetParent(root, false);
            p.System = go.AddComponent<ParticleSystem>();
            p.System.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.System.main; main.simulationSpace = ParticleSystemSimulationSpace.Local; main.maxParticles = p.Bulbs.Count; main.playOnAwake = false; main.simulationSpeed = 0f; main.startLifetime = 1000f;
            var emission = p.System.emission; emission.enabled = false;
            var shape = p.System.shape; shape.enabled = false;
            ParticleSystemRenderer d = go.GetComponent<ParticleSystemRenderer>();
            d.sharedMaterial = glow; d.renderMode = ParticleSystemRenderMode.Billboard; d.shadowCastingMode = ShadowCastingMode.Off; d.receiveShadows = false; d.minParticleSize = 0.0012f; d.maxParticleSize = 0.2f;
            p.Now = new ParticleSystem.Particle[p.Bulbs.Count];
            p.Frame = go.transform;
            places.Add(p);
        }

        private void Twinkle(Place p, Vector3 eye)
        {
            if (p.System == null || p.Base == null || Time.unscaledTime < p.Next) return;
            float away = (root.TransformPoint(p.Bulbs[0].At) - eye).magnitude;
            p.Next = Time.unscaledTime + (away < 1500f ? 0.12f : 1f);
            if (away > Reach) { if (p.Lit != 0) { p.System.Clear(); p.Lit = 0; } return; }
            int n = 0; float t = Time.time;
            foreach (Bulb b in p.Bulbs)
            {
                if (!ReferenceEquals(b.House, null) && (b.House == null || b.House.disabled)) continue; // gone with the building
                float shine = b.Beat < 0f ? 1f : 0.55f + 0.45f * Mathf.Sin(t * 2.2f + b.Beat * 4f);
                Color32 c = b.Colour; c.a = (byte)(c.a * shine);
                p.Now[n].position = b.At; p.Now[n].startSize = b.Size; p.Now[n].startColor = c; p.Now[n].startLifetime = p.Now[n].remainingLifetime = 1000f;
                n++;
            }
            p.System.SetParticles(p.Now, n);
            p.Lit = n;
        }

        private void Clear()
        {
            if (root != null) Destroy(root.gameObject);
            foreach (Object o in made) if (o != null) Destroy(o);
            made.Clear(); gold = null; places.Clear(); Trees.Clear(); work = null; map = null; up = false; root = null; Note = "";
        }
        private void OnDestroy() { Clear(); }
    }
}
