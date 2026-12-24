using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace NuclearChristmas
{
    public enum Season { Off, December, Always }

    // Christmas: coloured lights along the roofs of airbases and big buildings and on ships, and a decorated tree at each airbase. Nothing here can be hit or bumped into.
    internal sealed class Festive : MonoBehaviour
    {
        private sealed class Bulb { public Vector3 At; public Color32 Colour; public float Size, Beat; public Component House; }
        private sealed class Place { public string Name; public Airbase Base; public Ship Ship; public float Far = Reach; public Vector3 Centre; public List<Bulb> Bulbs = new List<Bulb>(); public ParticleSystem System; public ParticleSystem.Particle[] Now; public float Next; public Transform Frame; public int Lit = -1; }

        private const float Reach = 6000f; // no need to light what cannot be seen
        private readonly List<Place> places = new List<Place>();
        private MapSettings map; private bool up;
        private Transform root;
        private Material glow;
        private readonly List<Object> made = new List<Object>();
        private Queue<Action> work;
        private readonly System.Diagnostics.Stopwatch clock = new System.Diagnostics.Stopwatch();
        private float ready, nextShips; private bool told;
        private readonly HashSet<Ship> ships = new HashSet<Ship>();
        private readonly List<KeyValuePair<float, Ship>> fresh = new List<KeyValuePair<float, Ship>>();
        internal static string Note = "";
        internal static readonly List<GlobalPosition> Trees = new List<GlobalPosition>();

        private static readonly Color32[] Colours = { new Color32(232, 72, 50, 255), new Color32(255, 196, 128, 255), new Color32(84, 184, 92, 255), new Color32(240, 158, 74, 255), new Color32(78, 128, 224, 255) }; // painted glass over a warm bulb, not neon

        internal static bool InSeason()
        {
            if (Plugin.Christmas.Value == Season.Always) return true;
            DateTime d = DateTime.Now;
            return Plugin.Christmas.Value == Season.December && (d.Month == 12 || d.Month == 1 && d.Day <= 6);
        }

#if LAB
        internal static float Worst; internal static string Last = "";
        private void Update() { var w = System.Diagnostics.Stopwatch.StartNew(); Work(); if (work != null && root != null) Worst = Mathf.Max(Worst, (float)w.Elapsed.TotalMilliseconds); }
#else
        private void Update() { Work(); }
#endif
        private void Work()
        {
            bool want = Snow.Map != null && Plugin.On.Value && InSeason();
            if (up && (!want || Snow.Map != map)) Clear();
            if (!want) return;
            if (!up) { up = true; map = Snow.Map; ready = Time.unscaledTime + 4f; return; } // the airbases register themselves first
            if (Time.unscaledTime < ready) return;
            if (work == null) Plan();
            if (root == null) return;
            if (Plugin.Ships.Value && Time.unscaledTime > nextShips) { nextShips = Time.unscaledTime + 3f; Muster(); }
            // A little every frame.
            clock.Reset(); clock.Start();
            while (work.Count > 0 && clock.Elapsed.TotalMilliseconds < 1.5) { try { work.Dequeue()(); } catch (Exception ex) { Plugin.Log.LogWarning("a decoration failed: " + ex.Message); } }
#if LAB
            if (clock.Elapsed.TotalMilliseconds > 5) Plugin.Log.LogInfo("SLOW " + clock.Elapsed.TotalMilliseconds.ToString("0.0") + " ms, last " + Last);
#endif
            if (work.Count > 0) { }
            else if (!told)
            {
                told = true;
                Note = places.Sum(p => p.Bulbs.Count) + " lights: " + places.Count(p => p.Base != null) + " airbases, " + places.Where(p => p.Base == null && p.Ship == null).Sum(p => p.Bulbs.Select(q => q.House).Distinct().Count()) + " big buildings, " + places.Count(p => p.Ship != null) + " ships; " + Trees.Count + " trees";
                Plugin.Log.LogInfo(Note);
            }
            glow.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0f) * (3.3f * Plugin.Glow.Value) + new Color(0f, 0f, 0f, 1f));
            Camera c = Camera.main;
            if (c != null) foreach (Place p in places) Twinkle(p, c.transform.position);
        }

        // Ships sail, roll and sink; their lights go along, after the ships have moved and before the picture is drawn.
        private void LateUpdate()
        {
            for (int i = places.Count - 1; i >= 0; i--)
            {
                Place p = places[i];
                if (ReferenceEquals(p.Ship, null)) continue;
                if (p.Ship == null || p.Ship.disabled) { if (p.Frame != null) Destroy(p.Frame.gameObject); places.RemoveAt(i); continue; }
                p.Frame.SetPositionAndRotation(p.Ship.transform.position, p.Ship.transform.rotation);
            }
        }

        // Ships that were not there before: missions send for more as they go.
        private void Muster()
        {
            ships.RemoveWhere(x => x == null);
            for (int i = fresh.Count - 1; i >= 0; i--) if (Time.unscaledTime >= fresh[i].Key) { Ship ripe = fresh[i].Value; fresh.RemoveAt(i); work.Enqueue(() => Dress(ripe)); }
            foreach (Unit u in UnitRegistry.allUnits)
            {
                Ship one = u as Ship;
                if (one == null || one.disabled || !ships.Add(one)) continue;
                if (told) fresh.Add(new KeyValuePair<float, Ship>(Time.unscaledTime + 5f, one)); // time to settle in the water
                else work.Enqueue(() => Dress(one));
            }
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
            HashSet<Building> lit = new HashSet<Building>();
            foreach (Airbase a in Object.FindObjectsByType<Airbase>(FindObjectsSortMode.None))
            {
                if (a.GetComponentInParent<Ship>() != null || a.runways == null || a.buildings == null) continue;
                Place p = new Place { Base = a, Name = a.name };
                foreach (Building b in a.buildings.Where(b => b != null && !b.disabled).Take(60).ToList()) { Building one = b; lit.Add(b); work.Enqueue(() => String(p, one, 0f)); }
                if (Plugin.Tree.Value) work.Enqueue(() => Tree(p));
                work.Enqueue(() => Hang(p));
            }
            if (!Plugin.Big.Value) return;
            // Towers, factories and the like, a neighbourhood at a time.
            Dictionary<Vector2Int, Place> quarters = new Dictionary<Vector2Int, Place>();
            List<Component> tall = Object.FindObjectsByType<MapBuilding>(FindObjectsSortMode.None).Where(m => !m.name.Contains("_block") && !m.name.StartsWith("pylon") && !m.name.StartsWith("turbine") && !m.name.StartsWith("TreeRow")).Cast<Component>().ToList();
            tall.AddRange(Object.FindObjectsByType<Building>(FindObjectsSortMode.None).Where(b => !b.disabled && !lit.Contains(b)).Cast<Component>());
            foreach (Component m in tall)
            {
                Vector3 g = root.InverseTransformPoint(m.transform.position);
                Vector2Int square = new Vector2Int(Mathf.FloorToInt(g.x / 1000f), Mathf.FloorToInt(g.z / 1000f));
                Place q; if (!quarters.TryGetValue(square, out q)) quarters[square] = q = new Place { Name = "quarter " + square, Far = 12000f };
                Component one = m; Place into = q;
                work.Enqueue(() => String(into, one, one is Building ? 9f : 38f));
            }
            work.Enqueue(() => { foreach (Place q in quarters.Values) Hang(q); });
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

        // The box round something as it stands itself, not as the compass does.
        private static bool Box(Transform t, Component of, out Vector3 low, out Vector3 high)
        {
            low = Vector3.one * 1e9f; high = Vector3.one * -1e9f;
            foreach (MeshRenderer r in of.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                Bounds l = r.localBounds; Matrix4x4 to = t.worldToLocalMatrix * r.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++) { Vector3 q = to.MultiplyPoint3x4(l.center + Vector3.Scale(l.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))); low = Vector3.Min(low, q); high = Vector3.Max(high, q); }
            }
            return high.x > low.x;
        }

        private static HashSet<Collider> Solid(Component of, out int layers)
        {
            HashSet<Collider> own = new HashSet<Collider>(of.GetComponentsInChildren<Collider>().Where(c => c.enabled && !c.isTrigger));
            layers = 0; foreach (Collider c in own) layers |= 1 << c.gameObject.layer;
            return own;
        }

        // Along the edge of a building's roof, wherever a look straight down really finds that building. With a least height: only what is that tall, and down its corners as well.
        private void String(Place p, Component b, float least)
        {
            if (b == null) return;
#if LAB
            Last = b.name;
#endif
            int layers; HashSet<Collider> own = Solid(b, out layers);
            Transform t = b.transform; Vector3 low, high;
            if (own.Count == 0 || !Box(t, b, out low, out high)) return;
            Vector3 size = Vector3.Scale(high - low, t.lossyScale);
            if (size.x < 5f || size.z < 5f || size.y < 2.5f || size.x > 400f || size.z > 400f) return;
            Vector3 middle = t.TransformPoint((low + high) / 2f);
            RaycastHit hit;
            float floor = t.position.y + 2.2f, bulb = 0.55f, apart = Mathf.Max(2.2f, (size.x + size.z) * 2f / 90f), deep = 0.35f, top = 0f, tall = 0f;
            if (least > 0f)
            {
                // How high the roof is: the greater part of what stands there, not a mast.
                List<float> tops = new List<float>();
                for (int i = 1; i < 8; i++) for (int j = 1; j < 8; j++)
                    if (Physics.Raycast(t.TransformPoint(new Vector3(Mathf.Lerp(low.x, high.x, i / 8f), high.y, Mathf.Lerp(low.z, high.z, j / 8f))) + Vector3.up * 3f, Vector3.down, out hit, size.y + 3f, layers) && own.Contains(hit.collider) && hit.point.y > t.position.y + least) tops.Add(hit.point.y);
                if (tops.Count < 3) return;
                tops.Sort(); top = tops[tops.Count * 3 / 4];
                tall = top - t.position.y;
                if (tall > 45f) { floor = t.position.y + tall * 0.75f; deep = 0.5f; }
                bulb = Mathf.Lerp(0.7f, 1.3f, tall / 200f); apart = Mathf.Max(3f, (size.x + size.z) * 2f / 70f);
            }
            Vector3[] corners = { new Vector3(low.x, high.y, low.z), new Vector3(high.x, high.y, low.z), new Vector3(high.x, high.y, high.z), new Vector3(low.x, high.y, high.z) };
            int n = 0;
            for (int k = 0; k < 4; k++)
            {
                Vector3 a = t.TransformPoint(corners[k]), e = t.TransformPoint(corners[(k + 1) % 4]);
                float length = Vector3.Distance(a, e);
                for (float d = apart / 2f; d < length; d += apart)
                {
                    Vector3 q = Vector3.Lerp(a, e, d / length), inward = new Vector3(middle.x - q.x, 0f, middle.z - q.z).normalized;
                    // Feel inwards for the edge.
                    for (float into = 0.3f; into < Mathf.Max(4f, Mathf.Min(size.x, size.z) * deep); into += 0.9f)
                    {
                        if (!Physics.Raycast(q + inward * into + Vector3.up * 3f, Vector3.down, out hit, size.y + 3f, layers) || !own.Contains(hit.collider)) continue;
                        if (hit.point.y < floor || hit.normal.y < 0.2f) continue;
                        Add(p, hit.point + Vector3.up * bulb * 0.27f, bulb, n++, b);
                        break;
                    }
                }
                if (tall < 45f) continue;
                // Down the corner, feeling in from outside at every height.
                Vector3 foot = new Vector3(a.x, 0f, a.z), axis = new Vector3(middle.x, 0f, middle.z), way = (axis - foot).normalized;
                float reach = Vector3.Distance(foot, axis), step = Mathf.Max(6f, tall / 32f);
                for (float y = top - step; y > t.position.y + 8f; y -= step)
                    if (Physics.Raycast(foot - way * 2f + Vector3.up * y, way, out hit, reach * 0.8f + 2f, layers) && own.Contains(hit.collider)) Add(p, hit.point - way * bulb * 0.4f, bulb, n++, b);
            }
        }

        private void Add(Place p, Vector3 at, float size, int n, Component house) { p.Bulbs.Add(new Bulb { At = root.InverseTransformPoint(at), Colour = Colours[n % Colours.Length], Size = size, Beat = n * 0.61f, House = house }); }

        // A ship: along both edges of the deck, and unless aircraft land on it, a string from the bow over the mast to the stern.
        private void Dress(Ship s)
        {
            if (s == null || s.disabled) return;
#if LAB
            Last = s.name;
#endif
            int layers; HashSet<Collider> own = Solid(s, out layers);
            Transform t = s.transform; Vector3 low, high;
            if (own.Count == 0 || !Box(t, s, out low, out high)) return;
            // Where the solid ship is just now, which the drawn one trails by a little.
            Matrix4x4 here = s.rb != null ? Matrix4x4.TRS(s.rb.position, s.rb.rotation, Vector3.one) : Matrix4x4.TRS(t.position, t.rotation, Vector3.one), back = here.inverse;
            Vector3 up = here.MultiplyVector(Vector3.up);
            float length = high.z - low.z, apart = Mathf.Clamp(length / 80f, 0.9f, 3.5f), size = Mathf.Clamp(length / 300f, 0.28f, 0.6f), deep = high.y - low.y + 3f;
            Place p = new Place { Ship = s, Name = s.name };
            int n = 0; RaycastHit hit;
            foreach (int side in new[] { -1, 1 })
                for (float z = low.z + apart * 0.5f; z < high.z; z += apart)
                {
                    float edge = side < 0 ? low.x : high.x;
                    for (float x = Mathf.Abs(edge) - 0.05f; x > 0f; x -= 0.4f)
                    {
                        if (!Physics.Raycast(here.MultiplyPoint3x4(new Vector3(x * side, high.y + 3f, z)), -up, out hit, deep, layers) || !own.Contains(hit.collider)) continue;
                        if (hit.point.y < Datum.LocalSeaY + 1.2f || Vector3.Dot(hit.normal, up) < 0.35f) continue;
                        p.Bulbs.Add(new Bulb { At = back.MultiplyPoint3x4(hit.point + up * size * 0.4f), Colour = Colours[n % Colours.Length], Size = size, Beat = n++ * 0.61f, House = hit.collider.GetComponentInParent<UnitPart>() });
                        break;
                    }
                }
            ShipDefinition kind = s.definition as ShipDefinition;
            if (kind == null || kind.shipType != ShipType.CV && kind.shipType != ShipType.LHA && kind.shipType != ShipType.LFD) Rig(s, p, own, layers, here, back, low, high, apart, size, ref n);
            Hang(p);
        }

        private static void Rig(Ship s, Place p, HashSet<Collider> own, int layers, Matrix4x4 here, Matrix4x4 back, Vector3 low, Vector3 high, float apart, float size, ref int n)
        {
            // The ship's outline from the side.
            Vector3 up = here.MultiplyVector(Vector3.up); RaycastHit hit;
            const float step = 0.75f;
            List<Vector3> line = new List<Vector3>(); List<UnitPart> parts = new List<UnitPart>();
            for (float z = low.z; z <= high.z; z += step)
            {
                Vector3 best = Vector3.zero; UnitPart part = null; float most = float.MinValue;
                for (float x = -1.5f; x <= 1.5f; x += 0.5f)
                    if (Physics.Raycast(here.MultiplyPoint3x4(new Vector3(x, high.y + 3f, z)), -up, out hit, high.y - low.y + 3f, layers) && own.Contains(hit.collider)) { Vector3 q = back.MultiplyPoint3x4(hit.point); if (q.y > most) { most = q.y; best = q; part = hit.collider.GetComponentInParent<UnitPart>(); } }
                if (most > float.MinValue) { line.Add(best); parts.Add(part); }
            }
            if (line.Count < 8) return;
            int mast = 0; for (int i = 0; i < line.Count; i++) if (line[i].y > line[mast].y) mast = i;
            // Helicopters land behind the superstructure: the string stops short of the pad.
            int stern = 0;
            foreach (Airbase a in s.GetComponentsInChildren<Airbase>()) if (a.verticalLandingPoints != null) foreach (var v in a.verticalLandingPoints)
            {
                if (v == null || v.point == null) continue;
                float pad = s.transform.InverseTransformPoint(v.point.position).z;
                for (int i = 0; i < mast; i++) if (line[i].z < pad + 13f && pad < line[mast].z) stern = Mathf.Max(stern, i + 1);
            }
            foreach (int end in new[] { line.Count - 1, stern })
            {
                if (Mathf.Abs(end - mast) < 5) continue;
                Vector3 a = line[mast] + Vector3.up * 0.3f, b = line[end] + Vector3.up * 0.6f; float far = Vector3.Distance(a, b);
                for (float d = 0f; d < far; d += apart)
                {
                    float f = d / far; Vector3 q = Vector3.Lerp(a, b, f); q.x = Mathf.Lerp(a.x, b.x, f); q.y -= far * 0.12f * f * (1f - f) * 4f * 0.5f;
                    int near = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(mast, end, f)), 0, line.Count - 1);
                    q.y = Mathf.Max(q.y, line[near].y + 0.4f);
                    p.Bulbs.Add(new Bulb { At = q, Colour = Colours[n % Colours.Length], Size = size, Beat = n++ * 0.61f, House = parts[near] });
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
            tree.transform.rotation = Quaternion.Euler(0f, foot.x * 37f % 360f, 0f); // the same tree everywhere, but not standing the same way
            if (fir == null) fir = Fir(tall);
            if (bark != null) { tree.AddComponent<MeshFilter>().sharedMesh = fir; MeshRenderer draw = tree.AddComponent<MeshRenderer>(); draw.sharedMaterial = bark; draw.shadowCastingMode = ShadowCastingMode.On; }
            // Round and round, each on the nearest free end of a twig.
            HashSet<int> taken = new HashSet<int>();
            for (int i = 0; i < 150; i++)
            {
                float up = Mathf.Pow(i / 150f, 0.85f), y = Mathf.Lerp(0.9f, tall - 0.8f, up), turn = i * 0.42f, r = Mathf.Lerp(4.6f, 0.3f, up);
                Vector3 want = new Vector3(Mathf.Sin(turn) * r, y, Mathf.Cos(turn) * r); int best = -1; float least = float.MaxValue;
                for (int k = 0; k < tips.Count; k++) { float far = (tips[k] - want).sqrMagnitude; if (far < least && !taken.Contains(k)) { least = far; best = k; } }
                if (best < 0) break;
                taken.Add(best);
                p.Bulbs.Add(new Bulb { At = root.InverseTransformPoint(tree.transform.TransformPoint(tips[best] + Vector3.up * 0.16f + new Vector3(tips[best].x, 0f, tips[best].z).normalized * 0.2f)), Colour = Colours[i % Colours.Length], Size = 0.36f, Beat = i * 1.7f });
            }
            p.Bulbs.Add(new Bulb { At = root.InverseTransformPoint(foot + Vector3.up * (tall + 0.7f)), Colour = new Color32(255, 205, 125, 16), Size = 2.4f, Beat = -1f });
            Star(tree.transform, tall + 0.75f);
            Trees.Add(foot.ToGlobalPosition());
        }

        private Material gold;
        // Five points, thick in the middle, seen from every side.
        private void Star(Transform on, float up)
        {
            if (gold == null) { gold = Plain(new Color(1f, 0.78f, 0.2f)); if (gold == null) return; gold.EnableKeyword("_EMISSION"); gold.SetColor("_EmissionColor", new Color(1.5f, 1.05f, 0.4f)); }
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

        private Mesh fir; private Material bark;
        private readonly List<Vector3> tips = new List<Vector3>();

        // A fir branch seen from above, needle by needle: once bare and once with snow caught in it, and a strip of plain dark green and bark.
        private Texture2D Branch()
        {
            const int w = 512, h = 512, row = 240;
            Color32[] c = new Color32[w * h];
            for (int i = 0; i < c.Length; i++) c[i] = i / w >= 480 ? i % w < 256 ? new Color32(26, 38, 24, 255) : new Color32(58, 44, 32, 255) : new Color32(46, 66, 38, 0);
            System.Random dice = new System.Random(7);
            Func<float, float, float> any = (lo, hi) => lo + (hi - lo) * (float)dice.NextDouble();
            Action<Vector2, Vector2, float, Color, int> line = (from, to, thick, colour, half) =>
            {
                int steps = Mathf.CeilToInt((to - from).magnitude * 1.5f);
                for (int i = 0; i <= steps; i++)
                {
                    float f = i / (float)Mathf.Max(1, steps), r = thick * (1f - 0.6f * f); Vector2 q = Vector2.Lerp(from, to, f);
                    for (int y = Mathf.FloorToInt(q.y - r); y <= q.y + r; y++) for (int x = Mathf.FloorToInt(q.x - r); x <= q.x + r; x++)
                        if (x >= 0 && x < w && y >= 1 && y < row - 1) { Color k = colour * (0.85f + 0.3f * f); k.a = 1f; c[(y + half * row) * w + x] = k; }
                }
            };
            for (int half = 0; half < 2; half++)
            {
                line(new Vector2(0f, row / 2f), new Vector2(w - 26f, row / 2f), 3f, new Color(0.24f, 0.18f, 0.12f), half);
                for (int k = 0; k <= 26; k++) for (int side = -1; side <= 1; side += 2)
                {
                    float f = k / 26f; Vector2 root = new Vector2(Mathf.Lerp(14f, w - 40f, f), row / 2f), way = new Vector2(any(0.62f, 0.85f), side).normalized;
                    float length = Mathf.Lerp(128f, 26f, Mathf.Pow(f, 1.2f)) * any(0.78f, 1.08f) * Mathf.Min(1f, 0.45f + f * 4f);
                    if (k == 26) way = new Vector2(1f, side * 0.3f).normalized;
                    line(root, root + way * length, 1.8f, new Color(0.22f, 0.20f, 0.12f), half);
                    float tone = any(0.8f, 1.2f); bool white = half == 1 && any(0f, 1f) < 0.75f;
                    for (float d = 3f; d < length + 3f; d += 2.6f) for (int o = -1; o <= 1; o += 2)
                    {
                        Vector2 q = root + way * Mathf.Min(d, length), across = new Vector2(-way.y, way.x) * o;
                        Color green = new Color(0.205f, 0.275f, 0.175f) * tone * any(0.75f, 1.25f); green.b += 0.03f * any(0f, 1f);
                        line(q, q + (way * any(0.6f, 1f) + across).normalized * any(8f, 14f), 1.1f, green, half);
                    }
                    // Snow lies in clumps, more towards the ends, not along every twig.
                    if (white) for (int clump = 0; clump < 3; clump++)
                    {
                        if (any(0f, 1f) < 0.35f) continue;
                        Vector2 heart = root + way * length * any(0.15f, 0.95f); float spread = any(6f, 15f);
                        for (int z = 0; z < 16; z++) { Vector2 q = heart + way * any(-1f, 1f) * spread + new Vector2(any(-1f, 1f), any(-1f, 1f)) * spread * 0.45f; float grey = any(0.68f, 0.84f); line(q, q + way * any(2f, 7f), any(1.2f, 3.6f), new Color(grey * 0.96f, grey * 0.98f, grey * 1.02f), half); }
                    }
                }
            }
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            t.SetPixels32(c); t.Apply(true);
            // Seen from afar the needles would thin out to nothing.
            for (int m = 1; m < t.mipmapCount; m++) { Color32[] small = t.GetPixels32(m); float more = 1f + 0.35f * m; for (int i = 0; i < small.Length; i++) small[i].a = (byte)Mathf.Min(255f, small[i].a * more); t.SetPixels32(small, m); }
            t.Apply(false, true);
            made.Add(t);
            return t;
        }

        // A fir grown bough by bough, in drooping whorls round a dark middle.
        private Mesh Fir(float tall)
        {
            bark = Plain(Color.white);
            if (bark != null)
            {
                bark.SetTexture("_BaseMap", Branch()); bark.SetFloat("_Smoothness", 0f); bark.SetFloat("_Cull", 0f);
                bark.EnableKeyword("_ALPHATEST_ON"); bark.SetFloat("_AlphaClip", 1f); bark.SetFloat("_Cutoff", 0.4f); bark.renderQueue = 2450;
            }
            tips.Clear();
            System.Random dice = new System.Random(24);
            Func<float, float, float> any = (lo, hi) => lo + (hi - lo) * (float)dice.NextDouble();
            List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); List<Vector2> u = new List<Vector2>(); List<int> t = new List<int>();
            // Lit as part of a round, soft crown rather than as flat blades.
            Action<Vector3, Vector2, float> point = (q, at, up) => { v.Add(q); u.Add(at); n.Add((new Vector3(q.x, 0f, q.z).normalized + Vector3.up * up).normalized); };
            Action<float, float, float, float, float> cone = (wide, from, to, tip, x) =>
            {
                for (int i = 0; i < 12; i++)
                {
                    int k = v.Count; Vector2 at = new Vector2(x, 0.97f);
                    for (int j = 0; j < 2; j++) { float a = (i + j) * Mathf.PI / 6f; Vector3 o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)); point(o * wide + Vector3.up * from, at, 0.1f); point(o * tip + Vector3.up * to, at, 0.1f); }
                    t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
                }
            };
            cone(0.32f, -0.5f, tall - 0.5f, 0.04f, 0.75f);
            cone(1.7f, 1.9f, tall - 1.5f, 0.05f, 0.25f);
            for (float y = 1.7f; y < tall - 0.25f; )
            {
                float up = Mathf.InverseLerp(1.7f, tall, y), reach = Mathf.Lerp(4.9f, 0.5f, Mathf.Pow(up, 0.9f)), first = any(0f, 6.28f);
                int boughs = Mathf.RoundToInt(Mathf.Lerp(15f, 6f, up));
                for (int i = 0; i < boughs; i++)
                {
                    float turn = first + (i + any(-0.3f, 0.3f)) * 2f * Mathf.PI / boughs, length = reach * any(0.8f, 1.1f), lift = Mathf.Lerp(0.05f, 0.9f, up * up), droop = Mathf.Lerp(0.34f, 0.05f, up) * any(0.7f, 1.3f), root = y + any(-0.2f, 0.2f), broad = Mathf.Max(0.22f, length * any(0.24f, 0.31f));
                    Vector3 ahead = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)), side = new Vector3(ahead.z, 0f, -ahead.x);
                    // Out and down, with the tip turning up again.
                    Func<float, Vector3> at = f => ahead * length * f + Vector3.up * (root + length * (lift * f - droop * f * f * (1.55f - 0.55f * f * f)));
                    float low = any(0f, 1f) < 0.7f ? 240f / 512f : 0f;
                    // One spray lying flat with its sides hanging, and one on edge under it for thickness.
                    for (int card = 0; card < 2; card++)
                    {
                        Vector3 over = card == 0 ? side : (side * any(-0.7f, 0.7f) + Vector3.up).normalized; float hang = card == 0 ? any(0.15f, 0.4f) : 0f, full = card == 0 ? broad : broad * 0.55f, from = card == 0 ? low : 0f;
                        int k = v.Count;
                        for (int j = 0; j <= 4; j++)
                        {
                            float f = j / 4f; Vector3 q = at(f);
                            for (int e = -1; e <= 1; e++) point(q + over * e * full - Vector3.up * (e == 0 ? 0f : hang * full), new Vector2(f * 0.98f, from + (120f + e * 116f) / 512f), 0.55f);
                        }
                        for (int j = 0; j < 4; j++) for (int e = 0; e < 2; e++) { int q = k + j * 3 + e; t.AddRange(new[] { q, q + 3, q + 1, q + 1, q + 3, q + 4 }); }
                    }
                    tips.Add(at(0.9f)); tips.Add(at(0.6f) + side * broad * 0.5f);
                }
                y += Mathf.Lerp(0.72f, 0.36f, up);
            }
            Mesh m = new Mesh { name = "NuclearChristmas fir", hideFlags = HideFlags.HideAndDontSave };
            m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds();
            made.Add(m);
#if LAB
            Plugin.Log.LogInfo("the fir has " + t.Count / 3 + " leaves, " + v.Count + " points");
#endif
            return m;
        }

        private void Hang(Place p)
        {
            if (p.Bulbs.Count == 0) return;
            GameObject go = new GameObject("lights of " + p.Name);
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
            foreach (Bulb b in p.Bulbs) p.Centre += b.At / p.Bulbs.Count;
            p.Next = Time.unscaledTime + UnityEngine.Random.value * 0.5f; // not all in the same frame
            places.Add(p);
        }

        private void Twinkle(Place p, Vector3 eye)
        {
            if (p.System == null || !ReferenceEquals(p.Base, null) && p.Base == null || Time.unscaledTime < p.Next) return;
            float away = (p.Frame.TransformPoint(p.Centre) - eye).magnitude;
            p.Next = Time.unscaledTime + (away < 1500f ? 0.12f : 1f);
            if (away > p.Far) { if (p.Lit != 0) { p.System.Clear(); p.Lit = 0; } return; }
            int n = 0; float t = Time.time;
            // From afar a bulb is drawn bigger than it is, so as not to vanish: it shines the less for that, or a town would be one white glare.
            Camera view = Camera.main; float wide = view != null ? 2f * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad / 2f) * Mathf.Max(away, 1f) * 0.0012f : 0f;
            foreach (Bulb b in p.Bulbs)
            {
                if (!ReferenceEquals(b.House, null) && Gone(b.House)) continue; // with the building
                float shine = b.Beat < 0f ? 1f : 0.82f + 0.18f * Mathf.Sin(t * 1.3f + b.Beat * 4f);
                if (wide > b.Size) shine *= Mathf.Max(0.12f, b.Size / wide);
                Color32 c = b.Colour; c.a = (byte)(c.a * shine);
                p.Now[n].position = b.At; p.Now[n].startSize = b.Size; p.Now[n].startColor = c; p.Now[n].startLifetime = p.Now[n].remainingLifetime = 1000f;
                n++;
            }
            p.System.SetParticles(p.Now, n);
            p.Lit = n;
        }

        private static bool Gone(Component house)
        {
            if (house == null) return true;
            Unit u = house as Unit; if (!ReferenceEquals(u, null)) return u.disabled;
            UnitPart part = house as UnitPart; return !ReferenceEquals(part, null) && part.IsDetached();
        }

        private void Clear()
        {
            if (root != null) Destroy(root.gameObject);
            foreach (Object o in made) if (o != null) Destroy(o);
            made.Clear(); gold = null; fir = null; bark = null; places.Clear(); ships.Clear(); fresh.Clear(); nextShips = 0f; told = false; Trees.Clear(); work = null; map = null; up = false; root = null; Note = "";
        }
        private void OnDestroy() { Clear(); }
    }
}
