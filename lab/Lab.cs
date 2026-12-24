using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using NuclearOption.Networking;
using NuclearOption.SavedMission;
using UnityEngine;

namespace Whiteout
{
    // Test tool, never shipped: runs a list of situations and photographs each from fixed viewpoints. Idle without the SNOW_JOB environment variable.
    [BepInPlugin("ragessler.whiteoutlab", "Whiteout Lab", "0.1.0")]
    [BepInDependency(Plugin.Id)]
    public class LabPlugin : BaseUnityPlugin
    {
        internal static string Folder;
        private void Awake()
        {
            Folder = Environment.GetEnvironmentVariable("SNOW_JOB");
            if (string.IsNullOrEmpty(Folder)) return;
            Application.runInBackground = true;
            Harmony h = new Harmony("ragessler.whiteoutlab"); h.PatchAll(typeof(NoSteam)); h.PatchAll(typeof(NoSteamName));
            GameObject go = new GameObject("WhiteoutLab"); go.hideFlags = HideFlags.HideAndDontSave; DontDestroyOnLoad(go); go.AddComponent<Lab>();
        }
    }
    [HarmonyPatch(typeof(SteamManager), "ClientInit")]
    internal static class NoSteam { private static bool Prefix(ref bool __result) { __result = false; return false; } }
    [HarmonyPatch(typeof(StringHelper), "GetSanitizeSteamName")]
    internal static class NoSteamName { private static bool Prefix(ref string __0, ref string __1) { __0 = __1 = "Test pilot"; return false; } }

    [DefaultExecutionOrder(32000)]
    internal sealed class Lab : MonoBehaviour
    {
        private sealed class View { public string Name; public GlobalPosition At, Look; public float Fov = 55f; }
        private static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        private readonly List<View> views = new List<View>();
        private View now;
        private float fly; private Vector3 flown;
        private Dictionary<string, string> k;
        private float F(string key, float normal) { string v; return k.TryGetValue(key, out v) ? float.Parse(v, Plain) : normal; }

        private void Start() { StartCoroutine(Guard()); }
        private IEnumerator Guard()
        {
            IEnumerator run = Run();
            while (true) { object step; try { if (!run.MoveNext()) break; step = run.Current; } catch (Exception ex) { Plugin.Log.LogError("lab stopped: " + ex); break; } yield return step; }
            File.WriteAllText(Path.Combine(LabPlugin.Folder, "done.txt"), "done");
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        private IEnumerator Run()
        {
            float begun = Time.realtimeSinceStartup;
            while (NetworkSceneSingleton<LevelInfo>.i == null || NetworkSceneSingleton<LevelInfo>.i.LoadedMapSettings == null || !MissionManager.IsRunning || Snow.Map == null) { if (Time.realtimeSinceStartup - begun > 60f) throw new Exception("the mission did not start"); yield return new WaitForSecondsRealtime(0.5f); }
            yield return new WaitForSecondsRealtime(5f);
            AudioListener.volume = 0f;
            LevelInfo sky = NetworkSceneSingleton<LevelInfo>.i;
            AccessTools.Field(typeof(LevelInfo), "conditionsRandomRange").SetValue(sky, 0f);
            AccessTools.Field(typeof(LevelInfo), "windRandomRange").SetValue(sky, 0f);
            Viewpoints(sky);
            CameraStateManager m = SceneSingleton<CameraStateManager>.i;
            m.SwitchState(m.freeState);
            now = views[0];
            Cover cover = Snow.I.cover;
            Notes(sky, cover);
            foreach (string line in File.ReadAllLines(Path.Combine(LabPlugin.Folder, "job.txt")))
            {
                if (line.Trim().Length == 0 || line.StartsWith("#")) continue;
                k = line.Split(';').Select(p => p.Split('=')).Where(p => p.Length == 2).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
                sky.SetTimeOfDay(F("hour", 11f));
                float weather = F("weather", 0.1f);
                AccessTools.Method(typeof(LevelInfo), "SetWeather").Invoke(sky, new object[] { weather, 0.1f });
                AccessTools.Field(typeof(LevelInfo), "conditions").SetValue(sky, weather);
                sky.SetWindHeading(F("heading", 60f), 0.1f); sky.SetWindSpeed(F("wind", 3f), 0.1f); sky.SetWindTurbulence(F("gusts", 0f));
                foreach (string p in k.Keys.Where(x => x.StartsWith("cfg."))) { var e = Entry(p.Substring(4)); if (e != null) e.SetSerializedValue(k[p]); }
                if (k.ContainsKey("amount")) Snow.Amount = F("amount", 0f);
                Snow.Fall = weather > Plugin.Threshold.Value ? Mathf.Lerp(0.25f, 1f, Mathf.InverseLerp(Plugin.Threshold.Value, 1f, weather)) : 0f;
                if (k.ContainsKey("level")) { Snow.I.enabled = false; foreach (Material x in Resources.FindObjectsOfTypeAll<Material>()) if (x.HasProperty("_snow_level") && x.shader.name == "Shader Graphs/TerrainShader2") { x.SetFloat("_snow_level", F("level", 0.5f)); if (k.ContainsKey("mask")) x.SetTexture("_snowmask", Grey(F("mask", 0f))); if (k.ContainsKey("split")) x.SetTexture("_snowmask", Split((int)F("split", 0f))); } }
                else Snow.I.enabled = true;
                fly = F("fly", 0f);
                float wait = F("wait", 1.2f), was = Snow.Amount, from = Time.time;
                foreach (View v in views)
                {
                    if (k.ContainsKey("views") && !k["views"].Split(',').Contains(v.Name)) continue;
                    now = v; flown = Vector3.zero;
                    yield return new WaitForSecondsRealtime(wait);
                    if (k.ContainsKey("time")) { yield return Measure(k["name"] + " " + v.Name, F("time", 3f)); continue; }
                    ScreenCapture.CaptureScreenshot(Path.Combine(LabPlugin.Folder, k["name"] + "_" + v.Name + ".png"));
                    yield return new WaitForSecondsRealtime(0.25f);
                }
                Say(string.Format(Plain, "STEP {0}: weather {1:0.00} falling {2:0.00} snow {3:0.000} to {4:0.000} in {5:0.0} s, fog {6:0.000000} {7}, cloud base {8:0}", k["name"], sky.conditions, Snow.Fall, was, Snow.Amount, Time.time - from, RenderSettings.fogDensity, RenderSettings.fogMode, sky.cloudHeight));
            }
            foreach (Material x in Resources.FindObjectsOfTypeAll<Material>()) if (x.name.StartsWith("Terrain_naval") && x.HasProperty("_snowmask")) Say("MASK " + x.name + " / " + x.shader.name + " " + x.GetTexture("_snowmask") + " level " + x.GetFloat("_snow_level") + " divisions " + (x.HasProperty("_divisions") ? x.GetVector("_divisions").ToString() : "") + " offset " + (x.HasProperty("_offset") ? x.GetVector("_offset").ToString() : "") + " st " + x.GetTextureScale("_snowmask") + x.GetTextureOffset("_snowmask"));
            Say("COVER " + cover.Count() + " | flakes " + Flurry.Used);
        }

        private static Texture2D Grey(float g) { Texture2D t = new Texture2D(4, 4, TextureFormat.RGBA32, false, true); t.SetPixels(Enumerable.Repeat(new Color(g, g, g, 1f), 16).ToArray()); t.Apply(); return t; }
        // One white strip across the map's picture, to see where the game puts it.
        private static Texture2D Split(int row) { Texture2D t = new Texture2D(32, 32, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point }; for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++) { float g = y == row ? 1f : 0f; t.SetPixel(x, y, new Color(g, g, g, 1f)); } t.Apply(); return t; }

        private static BepInEx.Configuration.ConfigEntryBase Entry(string name)
        {
            foreach (FieldInfo f in typeof(Plugin).GetFields(BindingFlags.Static | BindingFlags.NonPublic)) { var e = f.GetValue(null) as BepInEx.Configuration.ConfigEntryBase; if (e != null && e.Definition.Key == name) return e; }
            return null;
        }

        private IEnumerator Measure(string name, float seconds)
        {
            int cap = Application.targetFrameRate, sync = QualitySettings.vSyncCount;
            GameManager.OverrideTargetFrameRate = null; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            yield return new WaitForSecondsRealtime(0.4f);
            List<float> all = new List<float>();
            float till = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < till) { all.Add(Time.unscaledDeltaTime * 1000f); yield return null; }
            all.Sort();
            Say(string.Format(Plain, "TIME {0}: median {1:0.00} ms, worst twentieth {2:0.00} ms, {3} frames", name, all[all.Count / 2], all[all.Count * 19 / 20], all.Count));
            Application.targetFrameRate = cap; QualitySettings.vSyncCount = sync;
        }

        private static void Say(string s) { Plugin.Log.LogInfo(s); File.AppendAllText(Path.Combine(LabPlugin.Folder, "notes.txt"), s + "\n"); }

        private static void Notes(LevelInfo sky, Cover cover)
        {
            Say("COVER " + cover.Count());
            foreach (WeatherSet w in sky.volumetricCloudSettings.weatherSets) Say("WEATHER " + w.displayName + " up to " + w.coverage.ToString(Plain) + " lightning " + w.lightning + " fog " + w.volumetricClouds.ambientFog.ToString(Plain));
            foreach (Material m in new Material[0]) Say("PARTICLE " + m.name + " | " + m.shader.name + " | " + m.renderQueue + " | " + string.Join(" ", m.shaderKeywords));
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>().Where(x => x.shader != null && (x.HasProperty("_ColorLush") || x.HasProperty("_Crops_color"))))
                Say("TINT " + m.name + " / " + m.shader.name + " " + string.Join(" ", new[] { "_ColorLush", "_ColorAltitude", "_BaseColor", "_BlastColor", "_ColorFactor", "_Crops_color", "_Edge_color" }.Where(p => m.HasProperty(p)).Select(p => p + m.GetColor(p)).ToArray()));
            foreach (NuclearOption.Effects.GrassRenderer g in FindObjectsByType<NuclearOption.Effects.GrassRenderer>(FindObjectsSortMode.None)) if (g.config != null) foreach (var c in g.config) Say("GRASS " + g.name + " active " + g.IsActive + " base " + c.BaseColor + " y " + c.Y_Scale + " size " + c.ScaleMin + "-" + c.ScaleMax);
        }

        private static float Ground(float x, float z) { RaycastHit hit; return Physics.Raycast(new GlobalPosition(x, 9000f, z).ToLocalPosition(), Vector3.down, out hit, 12000f, PhysicsLayers.StaticsMask) ? Mathf.Max(0f, hit.point.ToGlobalPosition().y) : 0f; }

        private void Viewpoints(LevelInfo sky)
        {
            var best = FindObjectsByType<Airbase>(FindObjectsSortMode.None).Where(a => a.runways != null && a.GetComponentInParent<Ship>() == null).SelectMany(a => a.runways.Where(r => r != null && r.Start != null && r.End != null)).OrderByDescending(r => Vector3.Distance(r.Start.position, r.End.position)).First();
            GlobalPosition s = best.Start.position.ToGlobalPosition();
            Vector3 dir = best.End.position - best.Start.position; dir.y = 0f; dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            Add("runway", s.x - dir.x * 900f + side.x * 350f, s.z - dir.z * 900f + side.z * 350f, 260f, new GlobalPosition(s.x + dir.x * 700f, s.y, s.z + dir.z * 700f), 55f);
            Add("beside", s.x + dir.x * 250f + side.x * 70f, s.z + dir.z * 250f + side.z * 70f, 5f, new GlobalPosition(s.x + dir.x * 900f, s.y + 10f, s.z + dir.z * 900f), 60f);
            Add("low", s.x + dir.x * 1500f + side.x * 1100f, s.z + dir.z * 1500f + side.z * 1100f, 90f, new GlobalPosition(s.x + dir.x * 1100f, s.y, s.z + dir.z * 1100f), 60f);
            Vector2 size = sky.LoadedMapSettings.MapSize;
            float hx = 0f, hz = 0f, high = -1f;
            for (int i = 1; i < 80; i++) for (int j = 1; j < 80; j++) { float x = (i / 80f - 0.5f) * size.x, z = (j / 80f - 0.5f) * size.y, y = Ground(x, z); if (y > high) { high = y; hx = x; hz = z; } }
            Vector2 inward = new Vector2(-hx, -hz).normalized;
            views.Add(new View { Name = "peak", At = new GlobalPosition(hx + inward.x * 3500f, Mathf.Max(high + 250f, Ground(hx + inward.x * 3500f, hz + inward.y * 3500f) + 100f), hz + inward.y * 3500f), Look = new GlobalPosition(hx, high * 0.8f, hz) });
            views.Add(new View { Name = "map", At = new GlobalPosition(0f, 9000f, -size.y * 0.42f), Look = new GlobalPosition(0f, 0f, -size.y * 0.08f), Fov = 60f });
        }
        private void Add(string name, float x, float z, float above, GlobalPosition look, float fov) { views.Add(new View { Name = name, At = new GlobalPosition(x, Mathf.Max(Ground(x, z), look.y) + above, z), Look = look, Fov = fov }); }

        private void LateUpdate()
        {
            if (now == null) return;
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.enabled) c.enabled = false;
            CameraStateManager m = SceneSingleton<CameraStateManager>.i;
            if (m == null || m.mainCamera == null) return;
            Vector3 at = now.At.ToLocalPosition(), way = (now.Look.ToLocalPosition() - at).normalized;
            flown += new Vector3(way.x, 0f, way.z).normalized * fly * Time.deltaTime;
            at += flown;
            Quaternion facing = Quaternion.LookRotation(way);
            m.transform.SetPositionAndRotation(at, facing);
            if (m.cameraPivot != null) m.cameraPivot.SetPositionAndRotation(at, facing);
            m.mainCamera.transform.SetPositionAndRotation(at, facing);
            m.mainCamera.fieldOfView = now.Fov;
        }
    }
}
