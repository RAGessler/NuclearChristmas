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

namespace NuclearChristmas
{
    // Test tool, never shipped: runs a list of situations and photographs each from fixed viewpoints. Idle without the SNOW_JOB environment variable.
    [BepInPlugin("ragessler.nuclearchristmaslab", "Nuclear Christmas Lab", "0.1.0")]
    [BepInDependency(Plugin.Id)]
    public class LabPlugin : BaseUnityPlugin
    {
        internal static string Folder;
        private void Awake()
        {
            Folder = Environment.GetEnvironmentVariable("SNOW_JOB");
            if (string.IsNullOrEmpty(Folder)) return;
            Application.runInBackground = true;
            Harmony h = new Harmony("ragessler.nuclearchristmaslab"); h.PatchAll(typeof(NoSteam)); h.PatchAll(typeof(NoSteamName));
            GameObject go = new GameObject("NuclearChristmasLab"); go.hideFlags = HideFlags.HideAndDontSave; DontDestroyOnLoad(go); go.AddComponent<Lab>();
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
            Plugin.Passing.Value = false; // the tests choose their own weather
            Viewpoints(sky);
            CameraStateManager m = SceneSingleton<CameraStateManager>.i;
            m.SwitchState(m.freeState);
            now = views[0];
            Cover cover = Snow.I.cover;
            Notes(sky, cover);
            for (int w = 0; w < 40 && Festive.InSeason() && Festive.Note == ""; w++) yield return new WaitForSecondsRealtime(0.5f);
            if (Festive.Trees.Count > 0) { GlobalPosition q = Festive.Trees.OrderBy(x => new Vector3(x.x - views[0].Look.x, 0f, x.z - views[0].Look.z).magnitude).First(); GlobalPosition look = new GlobalPosition(q.x, q.y + 8f, q.z); int nv = 0;
                foreach (float[] o in new[] { new[] { 30f, 14f, 5f }, new[] { -120f, 90f, 45f }, new[] { 11f, 6f, 3f } }) { Vector3 rel = new Vector3(o[0], 0f, o[1]); Add(nv == 0 ? "tree" : nv == 1 ? "base" : "close", q.x + rel.x, q.z + rel.z, o[2], look, 60f); views[views.Count - 1].At = new GlobalPosition(q.x + rel.x, q.y + o[2], q.z + rel.z); nv++; } }
            foreach (string line in File.ReadAllLines(Path.Combine(LabPlugin.Folder, "job.txt")))
            {
                if (line.Trim().Length == 0 || line.StartsWith("#")) continue;
                k = line.Split(';').Select(p => p.Split('=')).Where(p => p.Length == 2).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
                if (k.ContainsKey("leave"))
                {
                    now = null; Say("BEFORE LEAVING " + State());
                    NetworkManagerNuclearOption.i.Stop(true);
                    yield return new WaitForSecondsRealtime(6f);
                    Say("IN THE MENU " + State());
                    var parser = (MonoBehaviour)AccessTools.Field(typeof(NuclearOption.BuildScripts.CommandLineArgParser), "i").GetValue(null);
                    AccessTools.Field(parser.GetType(), "missionName").SetValue(parser, k["leave"]);
                    MethodInfo host = AccessTools.Method(parser.GetType(), "parseAutoHost");
                    host.Invoke(parser, new object[] { Activator.CreateInstance(host.GetParameters()[0].ParameterType) });
                    for (int w = 0; w < 80 && (NetworkSceneSingleton<LevelInfo>.i == null || !MissionManager.IsRunning || Snow.Map == null); w++) yield return new WaitForSecondsRealtime(0.5f);
                    yield return new WaitForSecondsRealtime(4f);
                    sky = NetworkSceneSingleton<LevelInfo>.i; m = SceneSingleton<CameraStateManager>.i; m.SwitchState(m.freeState);
                    views.Clear(); Viewpoints(sky); now = views[0]; cover = Snow.I.cover;
                    Say("ON THE NEXT MAP " + State());
                    if (!k.ContainsKey("views")) continue;
                }
                if (k.ContainsKey("hidden"))
                {
                    foreach (Material x in Resources.FindObjectsOfTypeAll<Material>()) if (x.shader != null && x.shader.name == "Shader Graphs/TerrainShader2") foreach (string q in x.GetTexturePropertyNames()) if (q.StartsWith("_SampleTexture2D") || k["hidden"] == "all")
                    { Texture t = x.GetTexture(q); if (t != null) { RenderTexture small = RenderTexture.GetTemporary(8, 8, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB), was0 = RenderTexture.active; Graphics.Blit(t, small); RenderTexture.active = small; Texture2D read = new Texture2D(8, 8); read.ReadPixels(new Rect(0, 0, 8, 8), 0, 0); Color sum = Color.clear; foreach (Color z in read.GetPixels()) sum += z / 64f; RenderTexture.active = was0; Say("HIDDEN " + x.name + " " + q.Replace("_Texture_1_Texture2D", "") + " = " + t.name + " " + t.width + " " + t.graphicsFormat + " average " + sum); } }
                    continue;
                }
                if (k.ContainsKey("swap")) { Texture2D g = Grey(1f); float v = F("swap", 0.6f); g.SetPixels(Enumerable.Repeat(k.ContainsKey("red") ? new Color(1f, 0f, 0f, F("red", 1f)) : new Color(v, v, v, F("alpha", 1f)), 16).ToArray()); g.Apply(); foreach (Material x in Resources.FindObjectsOfTypeAll<Material>()) if (x.shader != null && x.shader.name == "Shader Graphs/TerrainShader2") foreach (string q in x.GetTexturePropertyNames()) if (k["which"].Split(',').Any(z => q.Contains(z))) x.SetTexture(q, g); }
                foreach (string nm in k.Keys.Where(z => z.StartsWith("mat."))) foreach (Material x in Resources.FindObjectsOfTypeAll<Material>()) if (x.shader != null && x.shader.name == "Shader Graphs/TerrainShader2") x.SetFloat(nm.Substring(4), F(nm, 0f));
                if (k.ContainsKey("cutouts")) { foreach (var g in Resources.FindObjectsOfTypeAll<Material>().Where(x => x.shader != null && (x.IsKeywordEnabled("_ALPHATEST_ON") || x.shader.name.Contains("Tree") || x.shader.name.Contains("Foliage"))).GroupBy(x => x.shader.name + " | " + string.Join(" ", x.shaderKeywords))) Say("CUTOUT " + g.Key + " | " + string.Join(", ", g.Select(x => x.name).Distinct().Take(6).ToArray()) + " | props " + string.Join(" ", Enumerable.Range(0, g.First().shader.GetPropertyCount()).Select(z => g.First().shader.GetPropertyName(z)).Take(40).ToArray())); continue; }
                if (k.ContainsKey("census")) { Census(); continue; }
                if (k.ContainsKey("fleet")) { yield return Fleet(k["fleet"]); continue; }
                if (k.ContainsKey("sink")) { int lit = Lit(); foreach (Ship x in FindObjectsByType<Ship>(FindObjectsSortMode.None)) x.Networkdisabled = true; yield return new WaitForSecondsRealtime(1.5f); Say("SINK lights " + lit + " to " + Lit()); continue; }
                if (k.ContainsKey("legacy")) AccessTools.Method(typeof(LevelInfo), "SetCloudRenderingMode").Invoke(sky, new object[] { k["legacy"] == "0" });
                Snow.Worst = Snow.WorstLook = 0f;
                if (k.ContainsKey("passing"))
                {
                    Plugin.Passing.Value = true; Time.timeScale = 6f; yield return null; Storms.I.Left = 1f;
                    for (int i = 0; i < 14; i++)
                    {
                        if (i == 8) { ScreenCapture.CaptureScreenshot(Path.Combine(LabPlugin.Folder, k["name"] + "_runway.png")); yield return null; Storms.I.Left = 1f; }
                        yield return new WaitForSecondsRealtime(2.5f);
                        Say(string.Format(Plain, "PASSING t {0:0} here {1} weather {2:0.00} falling {3:0.00} snow {4:0.000} state {5}", Time.time, Storms.I.Here, sky.conditions, Snow.Fall, Snow.Amount, GameManager.gameState));
                    }
                    Time.timeScale = 1f; Plugin.Passing.Value = false; continue;
                }
                if (k.ContainsKey("plane"))
                {
                    AircraftDefinition d = Encyclopedia.i.aircraft.First(x => x.jsonKey == k["plane"]);
                    BasePlayer own; GameManager.GetLocalPlayer(out own); Player me = own as Player;
                    FactionHQ hq = me != null && me.HQ != null ? me.HQ : FactionRegistry.GetAllHQs().First();
                    if (me != null && me.HQ == null) me.SetFaction(hq);
                    GlobalPosition p0 = views[2].At; Quaternion face = Quaternion.LookRotation(new Vector3(1f, 0f, 0.3f));
                    Aircraft mine = NetworkSceneSingleton<Spawner>.i.SpawnAircraft(me, d.unitPrefab, d.aircraftParameters.DefaultPlayerLoadout, 0.5f, new LiveryKey(d.aircraftParameters.GetFirstLiveryForFaction(hq.faction)), new GlobalPosition(p0.x, p0.y + 700f, p0.z), face, face * Vector3.forward * 170f, null, hq, "me" + k["name"], 1f, 1f);
                    now = null;
                    yield return new WaitForSecondsRealtime(1f);
                    CameraStateManager cm = SceneSingleton<CameraStateManager>.i;
                    cm.SetFollowingUnit(mine);
                    AccessTools.Method(typeof(LevelInfo), "SetWeather").Invoke(sky, new object[] { F("weather", 0.8f), 0.1f }); AccessTools.Field(typeof(LevelInfo), "conditions").SetValue(sky, F("weather", 0.8f)); Snow.Fall = 0.7f; Snow.Amount = F("amount", 1f);
                    foreach (var st in new Dictionary<string, CameraBaseState> { { "cockpit", cm.cockpitState }, { "chase", cm.chaseState } })
                    {
                        cm.SwitchState(st.Value);
                        yield return new WaitForSecondsRealtime(2f);
                        ScreenCapture.CaptureScreenshot(Path.Combine(LabPlugin.Folder, k["name"] + "_" + st.Key + ".png"));
                        yield return new WaitForSecondsRealtime(0.3f);
                    }
                    Say("PLANE " + mine.name + " speed " + mine.speed.ToString("0") + " player " + (me != null));
                    break; // one aircraft a run: the game does not like losing the one it follows
                }
                if (k.ContainsKey("wreck")) { yield return new WaitForSecondsRealtime(1.2f); int lit = Lit(); foreach (Building b in FindObjectsByType<Building>(FindObjectsSortMode.None)) b.disabled = true; yield return new WaitForSecondsRealtime(1.5f); Say("WRECK lights " + lit + " to " + Lit()); }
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
                    if (k.ContainsKey("film"))
                    {
                        // Every frame of the game a frame of the film, however long it takes to save.
                        Time.captureFramerate = (int)F("rate", 20f);
                        for (int z = 0; z < 6; z++) yield return null;
                        for (int z = 0; z < (int)F("film", 60f); z++) { yield return new WaitForEndOfFrame(); Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(LabPlugin.Folder, "film_" + k["name"] + "_" + v.Name + "_" + z.ToString("000") + ".jpg"), shot.EncodeToJPG(95)); Destroy(shot); yield return null; }
                        Time.captureFramerate = 0; continue;
                    }
                    if (k.ContainsKey("time")) { yield return Measure(k["name"] + " " + v.Name, F("time", 3f)); continue; }
                    ScreenCapture.CaptureScreenshot(Path.Combine(LabPlugin.Folder, k["name"] + "_" + v.Name + ".png"));
                    yield return new WaitForSecondsRealtime(0.25f);
                }
                Say(string.Format(Plain, "STEP {0}: weather {1:0.00} falling {2:0.00} snow {3:0.000} to {4:0.000} in {5:0.0} s, fog {6:0.000000} {7}, cloud base {8:0}, worst frame of ours {9:0.0} ms, looking round {10:0.0} ms", k["name"], sky.conditions, Snow.Fall, was, Snow.Amount, Time.time - from, RenderSettings.fogDensity, RenderSettings.fogMode, sky.cloudHeight, Snow.Worst, Snow.WorstLook));
            }
            foreach (Material x in Resources.FindObjectsOfTypeAll<Material>()) if (x.name.StartsWith("Terrain_naval") && x.HasProperty("_snowmask")) Say("MASK " + x.name + " / " + x.shader.name + " " + x.GetTexture("_snowmask") + " level " + x.GetFloat("_snow_level") + " divisions " + (x.HasProperty("_divisions") ? x.GetVector("_divisions").ToString() : "") + " offset " + (x.HasProperty("_offset") ? x.GetVector("_offset").ToString() : "") + " st " + x.GetTextureScale("_snowmask") + x.GetTextureOffset("_snowmask"));
            Say("FESTIVE " + Festive.Note);
            Say("COVER " + cover.Count() + " | flakes " + Flurry.Used);
        }

        // One ship of each kind in a row beside a carrier, and a look at the tallest part of town.
        private IEnumerator Fleet(string kinds)
        {
            var towers = FindObjectsByType<MapBuilding>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("highrise")).Select(x => x.transform.position.ToGlobalPosition()).ToList();
            if (towers.Count > 0)
            {
                GlobalPosition town = towers.OrderByDescending(x => towers.Count(y => (x - y).magnitude < 700f)).First();
                foreach (float[] o in new[] { new[] { 900f, 420f, 0f }, new[] { 380f, 60f, 1f }, new[] { 5000f, 900f, 2f } })
                    views.Add(new View { Name = o[2] == 0f ? "city" : o[2] == 1f ? "street" : "far", At = new GlobalPosition(town.x + o[0] * 0.7f, town.y + o[1], town.z - o[0] * 0.7f), Look = new GlobalPosition(town.x, town.y + 110f, town.z), Fov = 60f });
            }
            Ship first = FindObjectsByType<Ship>(FindObjectsSortMode.None).OrderByDescending(x => x.definition.length).FirstOrDefault();
            if (first == null) { Say("FLEET no ship here"); yield break; }
            GlobalPosition c = first.transform.position.ToGlobalPosition(); Vector3 ahead = first.transform.forward, side = first.transform.right;
            Vector3 row = new[] { side, -side, ahead, -ahead }.OrderBy(d => Enumerable.Range(1, 13).Sum(j => Ground(c.x + d.x * 250f * j, c.z + d.z * 250f * j) > 0.5f ? 1 : 0)).First(); int i = 1;
            List<Ship> all = new List<Ship>();
            foreach (ShipDefinition d in Encyclopedia.i.ships.Where(x => kinds == "all" || kinds.Split(',').Contains(x.jsonKey)))
            {
                GlobalPosition at = new GlobalPosition(c.x + row.x * 350f * i, d.spawnOffset.y, c.z + row.z * 350f * i); i++;
                Ship made = NetworkSceneSingleton<Spawner>.i.SpawnShip(d.unitPrefab, at, first.transform.rotation, FactionRegistry.GetAllHQs().First(), "lab" + d.jsonKey, 1f, true);
                foreach (Rigidbody rb in made.GetComponentsInChildren<Rigidbody>()) { rb.position = rb.transform.position; rb.rotation = rb.transform.rotation; }
                Physics.SyncTransforms(); all.Add(made);
                Say("FLEET placed " + d.jsonKey + " wanted " + at.x.ToString("0") + " " + at.z.ToString("0") + " got " + made.transform.position.ToGlobalPosition().x.ToString("0") + " " + made.transform.position.ToGlobalPosition().z.ToString("0") + " bodies " + made.GetComponentsInChildren<Rigidbody>().Length + " origin " + new GlobalPosition(0f, 0f, 0f).ToLocalPosition());
                yield return new WaitForFixedUpdate();
            }
            yield return new WaitForSecondsRealtime(10f);
            foreach (Ship x in all)
            {
                if (x == null) { Say("FLEET one is gone"); continue; }
                GlobalPosition at = x.transform.position.ToGlobalPosition(); float l = x.definition.length; Vector3 off = x.transform.forward * l * 0.35f + x.transform.right * l * 0.75f;
                Say("FLEET " + x.definition.jsonKey + " at " + at.x.ToString("0") + " " + at.y.ToString("0.0") + " " + at.z.ToString("0") + " spawned at height " + x.definition.spawnOffset.y + " disabled " + x.disabled + " ground " + Ground(at.x, at.z).ToString("0.0"));
                views.Add(new View { Name = x.definition.jsonKey, At = new GlobalPosition(at.x + off.x, l * 0.2f + 4f, at.z + off.z), Look = new GlobalPosition(at.x, x.definition.height * 0.25f, at.z), Fov = 60f });
            }
            for (int w = 0; w < 40 && Festive.Note == ""; w++) yield return new WaitForSecondsRealtime(0.5f);
            foreach (ParticleSystem x in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("lights of "))) Say("LIT " + x.name + " " + x.main.maxParticles);
            Say("FLEET " + Festive.Note + " worst frame while hanging " + Festive.Worst.ToString("0.0") + " ms");
        }

        // What stands and floats about, by kind, with its size.
        private static void Census()
        {
            foreach (var g in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.bounds.size.y > 12f && Mathf.Max(r.bounds.size.x, r.bounds.size.z) > 12f && r.bounds.size.x < 900f && r.sharedMaterial != null && !r.sharedMaterial.shader.name.Contains("Terrain"))
                .GroupBy(r => { Component o = r.GetComponentInParent<Building>(); if (o == null) o = r.GetComponentInParent<MapBuilding>(); if (o == null) o = r.GetComponentInParent<Scenery>(); if (o == null) o = r.GetComponentInParent<Ship>(); return (o != null ? o.GetType().Name + " " + o.name : "none " + r.transform.root.name + "/" + (r.transform.parent != null ? r.transform.parent.name : "") + "/" + r.name).Replace("(Clone)", "").TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '(', ')'); }).OrderByDescending(g => g.Count()).Take(130))
            { MeshRenderer r = g.OrderByDescending(x => x.bounds.size.y).First(); Building b = r.GetComponentInParent<Building>(); Collider c = r.GetComponentInParent<Collider>(); Say("CENSUS " + g.Count() + " x " + g.Key + " size " + r.bounds.size.ToString("0") + " layer " + LayerMask.LayerToName(r.gameObject.layer) + " collider " + (c != null ? c.GetType().Name + " " + LayerMask.LayerToName(c.gameObject.layer) : "none") + (b != null ? " airbase " + (b.GetComponentInParent<Airbase>() != null) : "") + " mat " + r.sharedMaterial.name); }
            foreach (var x in new Dictionary<string, int> { { "Building", FindObjectsByType<Building>(FindObjectsSortMode.None).Length }, { "MapBuilding", FindObjectsByType<MapBuilding>(FindObjectsSortMode.None).Length }, { "Scenery", FindObjectsByType<Scenery>(FindObjectsSortMode.None).Length }, { "Ship", FindObjectsByType<Ship>(FindObjectsSortMode.None).Length } }) Say("CENSUS total " + x.Key + " " + x.Value);
            foreach (ShipDefinition d in Encyclopedia.i.ships) Say("CENSUS ship " + d.jsonKey + " '" + d.unitName + "' length " + d.length + " width " + d.width + " height " + d.height);
        }

        private static Texture2D Grey(float g) { Texture2D t = new Texture2D(4, 4, TextureFormat.RGBA32, false, true); t.SetPixels(Enumerable.Repeat(new Color(g, g, g, 1f), 16).ToArray()); t.Apply(); return t; }
        // One white strip across the map's picture, to see where the game puts it.
        private static Texture2D Split(int row) { Texture2D t = new Texture2D(32, 32, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point }; for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++) { float g = y == row ? 1f : 0f; t.SetPixel(x, y, new Color(g, g, g, 1f)); } t.Apply(); return t; }

        private static int Lit() { return FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("lights of ")).Sum(x => x.particleCount); }
        // Anything of ours still in the game's own materials?
        private static string State()
        {
            int ours = 0, all = 0; string levels = "";
            foreach (Material x in Resources.FindObjectsOfTypeAll<Material>()) { if (x.shader == null || x.name.StartsWith("NuclearChristmas")) continue; all++; foreach (int id in x.GetTexturePropertyNameIDs()) { Texture t = x.GetTexture(id); if (t != null && (t.name.EndsWith(" with snow") || t.name == "snow by height")) ours++; } if (x.shader.name == "Shader Graphs/TerrainShader2" && x.HasProperty("_snow_level")) levels += " " + x.GetFloat("_snow_level").ToString("0.00", Plain); }
            return "map " + (Snow.Map != null ? Snow.Map.name : "none") + " snow " + Snow.Amount.ToString("0.000", Plain) + ", pictures of ours in use " + ours + " of " + all + " materials, copies " + Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name.EndsWith(" with snow")) + " (" + Paint.Bytes / 1048576 + " MB), ground levels" + levels;
        }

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

        private static FieldInfo night;
        private void LateUpdate()
        {
            if (now == null) return;
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.enabled) c.enabled = false;
            if (NightVision.i != null && night == null) night = AccessTools.Field(typeof(NightVision), "postProcessing");
            if (night != null && NightVision.i != null && ((Behaviour)night.GetValue(NightVision.i)).enabled) NightVision.Toggle(); // keys pressed elsewhere on this computer reach the game too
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
