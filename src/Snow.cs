using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using BepInEx;
using NuclearOption.Networking;
using UnityEngine;

namespace NuclearChristmas
{
    // How much snow lies, from bare (0) to full (1): builds up in bad weather, melts in good, and is remembered for each map.
    internal sealed class Snow : MonoBehaviour
    {
        internal static float Amount;      // lying
        internal static float Fall;        // coming down now, 0 to 1
        internal static LevelInfo Sky;     // null outside a mission
        internal static MapSettings Map;
        internal static Snow I;
        internal Cover cover;
        private void Awake() { I = this; }
        private float nextSave, shown = -1f, nextLook;

        private static string FileName { get { return Path.Combine(Paths.ConfigPath, Plugin.Id + ".lying.txt"); } }

#if LAB
        internal static float Worst, WorstLook;
#endif
        private void Update()
        {
#if LAB
            var watch = System.Diagnostics.Stopwatch.StartNew(); bool looked = Time.unscaledTime > nextLook;
            Work();
            float took = (float)watch.Elapsed.TotalMilliseconds; if (looked) WorstLook = Mathf.Max(WorstLook, took); else Worst = Mathf.Max(Worst, took);
#else
            Work();
#endif
        }

        private void Work()
        {
            LevelInfo sky = NetworkSceneSingleton<LevelInfo>.i;
            MapSettings map = sky != null ? sky.LoadedMapSettings : null;
            bool want = map != null && Plugin.On.Value;
            // The game destroys its map when a mission ends, so what tells is the cover, not the map.
            if (cover != null && (!want || map != Map)) End();
            if (cover == null && want) Begin(sky, map);
            if (cover == null) return;

            float hard = Mathf.InverseLerp(Plugin.Threshold.Value, 1f, sky.conditions);
            Fall = Mathf.MoveTowards(Fall, sky.conditions > Plugin.Threshold.Value ? Mathf.Lerp(0.15f, 1f, hard) : 0f, Time.deltaTime * 0.1f);
            if (Fall > 0f) Amount += Fall * Time.deltaTime / (Plugin.BuildUp.Value * 60f);
            else if (Plugin.Melt.Value > 0f && sky.conditions < Plugin.Threshold.Value * 0.85f) Amount -= Mathf.Clamp01(sky.GetAmbientLight()) * Time.deltaTime / (Plugin.Melt.Value * 60f);
            if (Plugin.More.Value.IsDown()) Amount += 0.1f;
            if (Plugin.Less.Value.IsDown()) Amount -= 0.1f;
            Amount = Mathf.Clamp01(Amount);

            if (Time.unscaledTime > nextLook) { nextLook = Time.unscaledTime + (cover.Looks < 3 ? 5f : 45f); cover.Look(); shown = -1f; }
            cover.Tick();
            // Small steps: the eye does not see them and the painting is not done every frame.
            if (Mathf.Abs(Amount - shown) > 0.004f || Amount != shown && (Amount == 0f || Amount == 1f)) { shown = Amount; cover.Show(Amount); }
            if (Time.unscaledTime > nextSave) { nextSave = Time.unscaledTime + 60f; Save(); }
        }

        private void Begin(LevelInfo sky, MapSettings map)
        {
            Sky = sky; Map = map; Fall = 0f; shown = -1f; nextLook = 0f; nextSave = Time.unscaledTime + 60f;
            switch (Plugin.Start.Value)
            {
                case StartSnow.Bare: Amount = 0f; break;
                case StartSnow.Light: Amount = 0.25f; break;
                case StartSnow.Half: Amount = 0.55f; break;
                case StartSnow.Full: Amount = 1f; break;
                default: float was; Amount = Read().TryGetValue(Name(map), out was) ? was : Plugin.First.Value; break;
            }
            cover = new Cover(sky, map);
            Plugin.Log.LogInfo("snow on " + Name(map) + " starts at " + Amount.ToString("0.00", CultureInfo.InvariantCulture));
        }

        private void End()
        {
            Save();
            if (cover != null) cover.Restore();
            cover = null; Map = null; Sky = null; Fall = 0f; Amount = 0f;
        }

        private void OnApplicationQuit() { if (cover != null) Save(); }
        private void OnDestroy() { if (cover != null) End(); }

        // The game's names carry "(Clone)" while loaded.
        private static string savedName;
        private static string Name(MapSettings map) { if (map != null) savedName = map.name.Replace("(Clone)", "").Trim(); return savedName; }

        private static Dictionary<string, float> Read()
        {
            Dictionary<string, float> all = new Dictionary<string, float>();
            try
            {
                if (File.Exists(FileName)) foreach (string line in File.ReadAllLines(FileName))
                {
                    int at = line.LastIndexOf('='); float v;
                    if (at > 0 && float.TryParse(line.Substring(at + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0f && v <= 1f) all[line.Substring(0, at)] = v;
                }
            }
            catch (Exception ex) { Plugin.Log.LogWarning("could not read how much snow lay: " + ex.Message); }
            return all;
        }

        private static void Save()
        {
            try
            {
                Dictionary<string, float> all = Read();
                all[Name(Map)] = Amount;
                List<string> lines = new List<string>();
                foreach (var p in all) lines.Add(p.Key + "=" + p.Value.ToString("0.000", CultureInfo.InvariantCulture));
                File.WriteAllLines(FileName, lines.ToArray());
            }
            catch (Exception ex) { Plugin.Log.LogWarning("could not save how much snow lies: " + ex.Message); }
        }
    }
}
