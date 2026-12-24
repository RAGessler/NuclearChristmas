using HarmonyLib;
using UnityEngine;

namespace NuclearChristmas
{
    // Few of the game's missions have weather bad enough for a proper snowstorm, so now and then one passes over. Single player only: in multiplayer the weather is everybody's.
    internal sealed class Storms : MonoBehaviour
    {
        private static readonly System.Reflection.FieldInfo target = AccessTools.Field(typeof(LevelInfo), "targetConditions");
        private static float Target(LevelInfo l) { return (float)target.GetValue(l); }
        internal static Storms I;
        private void Awake() { I = this; }
        private LevelInfo sky;
        internal float Left;          // until the storm comes, or while it is there until it goes
        internal bool Here;
        private float before, ours;

        private void Update()
        {
            LevelInfo now = Snow.Sky;
            if (now != sky) { sky = now; Here = false; Left = Plugin.Between.Value * 60f * Random.Range(0.25f, 0.6f); } // the first one comes sooner
            if (sky == null) return;
            bool may = Plugin.Passing.Value && GameManager.gameState == GameState.SinglePlayer;
            if (Here && Mathf.Abs(Target(sky) - ours) > 0.001f) { Here = false; Left = Plugin.Between.Value * 60f; return; } // the mission has weather of its own in mind
            if (Here && !may) { End(); return; }
            if (!may) return;
            Left -= Time.deltaTime;
            if (Left > 0f) return;
            if (Here) { End(); return; }
            Left = Plugin.Between.Value * 60f * Random.Range(0.7f, 1.3f);
            if (Target(sky) > 0.8f) return; // stormy enough as it is
            before = Target(sky);
            ours = Random.Range(0.82f, 1f);
            Here = true;
            Left = Random.Range(6f, 11f) * 60f;
            sky.SetWeather(ours, 45f);
            Plugin.Log.LogInfo("a snowstorm is coming, weather " + before.ToString("0.00") + " to " + ours.ToString("0.00"));
        }

        private void End()
        {
            Here = false;
            Left = Plugin.Between.Value * 60f * Random.Range(0.7f, 1.3f);
            sky.SetWeather(before, 60f);
            Plugin.Log.LogInfo("the snowstorm passes, weather back to " + before.ToString("0.00"));
        }
    }

    // Snow without thunder. The game's lightning is only light and sound and hits nothing.
    [HarmonyPatch(typeof(Lightning), "GenerateStrike")]
    internal static class NoThunder { private static bool Prefix() { return Snow.Fall <= 0f; } }
}
