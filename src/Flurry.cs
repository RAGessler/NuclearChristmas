using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;

namespace NuclearChristmas
{
    // Falling snow. The flakes live in a box that goes with the camera: one that leaves on one side comes in on the other, so it works at any speed.
    [DefaultExecutionOrder(32100)]
    internal sealed class Flurry : MonoBehaviour
    {
        private const float Box = 44f, Near = 3.5f;
        private ParticleSystem system;
        private ParticleSystemRenderer drawer;
        private ParticleSystem.Particle[] flakes = new ParticleSystem.Particle[0];
        private Vector3[] seeds;
        private float[] fall, size;
        private Vector3 drift;
        private Vector3 lastCamera; private bool had;
        private Material look;
        private float roof, nextRoof;
        internal static string Used = "";

        private bool Prepare()
        {
            if (system != null) return true;
            look = See(false);
            if (look == null) { if (Used == "") { Used = "none"; Plugin.Log.LogWarning("found nothing to draw falling snow with"); } return false; }
            GameObject go = new GameObject("NuclearChristmas flakes");
            go.transform.SetParent(transform, false);
            system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = 12000; main.playOnAwake = false; main.startLifetime = 1000f; main.simulationSpeed = 0f;
            var emission = system.emission; emission.enabled = false;
            var shape = system.shape; shape.enabled = false;
            drawer = go.GetComponent<ParticleSystemRenderer>();
            drawer.sharedMaterial = look;
            drawer.renderMode = ParticleSystemRenderMode.Stretch;
            drawer.velocityScale = 0.012f; drawer.lengthScale = 1f; drawer.cameraVelocityScale = 0f;
            drawer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; drawer.receiveShadows = false;
            drawer.maxParticleSize = 0.05f;
            return true;
        }

        // The game's own see-through particle material, given a soft white dot.
        internal static Material See(bool shining)
        {
            Material best = null; int score = 0;
            foreach (Material m in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (m == null || m.shader == null || m.renderQueue < 2900 || m.name.StartsWith("NuclearChristmas")) continue;
                int s = m.shader.name == "CloudAware/Particles/Unlit" || m.shader.name == "Universal Render Pipeline/Particles/Unlit" ? 8 : m.shader.name == "Universal Render Pipeline/Particles/Simple Lit" ? 4 : 0;
                if (s == 0 || m.IsKeywordEnabled("_DISTORTION_ON") || m.IsKeywordEnabled("_FLIPBOOKBLENDING_ON") || m.IsKeywordEnabled("_FADING_ON") || m.IsKeywordEnabled("_COLORCOLOR_ON")) continue;
                if (m.HasProperty("_Blend") && m.GetFloat("_Blend") == 0f) s += 8;
                if (s > score) { score = s; best = m; }
            }
            if (best == null) return null;
            if (!shining) Used = best.name + " / " + best.shader.name + " / " + string.Join(" ", best.shaderKeywords);
            Material copy = new Material(best) { name = "NuclearChristmas flake", hideFlags = HideFlags.HideAndDontSave };
            Texture2D dot = new Texture2D(32, 32, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++) dot.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f)));
            dot.Apply();
            copy.SetTexture("_BaseMap", dot);
            if (!shining && copy.HasProperty("_Blend")) Used += " / blend " + copy.GetFloat("_Blend");
            if (copy.HasProperty("_EmissionColor")) copy.SetColor("_EmissionColor", Color.black);
            if (shining) { copy.name = "NuclearChristmas light"; copy.SetColor("_BaseColor", new Color(6f, 6f, 6f, 1f)); }
            return copy;
        }

        private void LateUpdate()
        {
            float fall01 = Snow.Map != null && Plugin.Falling.Value ? Snow.Fall : 0f;
            CameraStateManager m = fall01 > 0f ? SceneSingleton<CameraStateManager>.i : null;
            if (m == null || m.mainCamera == null || !Prepare()) { if (system != null && system.particleCount > 0) system.Clear(); had = false; return; }
            Vector3 at = m.mainCamera.transform.position;
            float height = at.ToGlobalPosition().y;
            // None above the clouds or under water, less under a roof.
            fall01 *= Mathf.InverseLerp(Snow.Sky.cloudHeight + 400f, Snow.Sky.cloudHeight - 100f, height);
            if (m.IsUnderwater()) fall01 = 0f;
            if (Time.unscaledTime > nextRoof) { nextRoof = Time.unscaledTime + 0.25f; roof = Physics.Raycast(at, Vector3.up, 80f, PhysicsLayers.StaticsMask) ? 1f : 0f; }
            if (roof > 0f) fall01 = 0f;
            int count = Mathf.RoundToInt(Plugin.Flakes.Value * fall01);
            if (count == 0) { if (system.particleCount > 0) system.Clear(); had = false; return; }

            if (flakes.Length < Plugin.Flakes.Value)
            {
                int n = Plugin.Flakes.Value;
                flakes = new ParticleSystem.Particle[n]; seeds = new Vector3[n]; fall = new float[n]; size = new float[n];
                System.Random r = new System.Random(5);
                for (int i = 0; i < n; i++) { seeds[i] = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()) * Box; fall[i] = 1.2f + (float)r.NextDouble() * 1.3f; size[i] = 0.04f + 0.07f * (float)(r.NextDouble() * r.NextDouble()); }
            }
            float dt = Time.deltaTime;
            Vector3 wind = Snow.Sky.GetWind();
            drift += wind * dt;
            // The world is moved about under the camera now and then; global places do not notice.
            GlobalPosition g = at.ToGlobalPosition();
            Vector3 camera = new Vector3(g.x, g.y, g.z), speed = had && dt > 0f ? (camera - lastCamera) / dt : Vector3.zero;
            if (speed.magnitude > 2000f) speed = Vector3.zero;
            lastCamera = camera; had = true;
            float t = Time.time;
            // Somewhat brighter than the haze behind them, by day and by night.
            Color haze = RenderSettings.fogColor;
            float grey = haze.grayscale;
            look.SetColor("_BaseColor", new Color(Mathf.Lerp(haze.r, grey, 0.6f), Mathf.Lerp(haze.g, grey, 0.6f), Mathf.Lerp(haze.b, grey, 0.6f), 0f) * 2.4f + new Color(0.004f, 0.004f, 0.004f, 0.9f));
            // Fainter the faster you fly, or the streaks would hide what you are flying at.
            Color32 colour = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.45f, (speed - wind).magnitude / 220f));
            float bx = Rest(drift.x - camera.x), by = Rest(-camera.y), bz = Rest(drift.z - camera.z);
            for (int i = 0; i < count; i++)
            {
                Vector3 s = seeds[i];
                float sway = i * 0.7f + t * 1.3f;
                Vector3 p = new Vector3(Rest(s.x + bx + 0.4f * Mathf.Sin(sway)) - Box / 2f, Rest(s.y + by - fall[i] * t) - Box / 2f, Rest(s.z + bz + 0.4f * Mathf.Cos(sway)) - Box / 2f);
                float away = p.magnitude;
                flakes[i].position = at + p;
                flakes[i].velocity = new Vector3(wind.x - speed.x, -fall[i] - speed.y, wind.z - speed.z);
                flakes[i].startSize = away < Near ? 0f : size[i] * Mathf.InverseLerp(Box / 2f, Box / 2f - 6f, away) * Mathf.Max(1f, away * 0.09f);
                flakes[i].startColor = colour;
                flakes[i].remainingLifetime = 1000f; flakes[i].startLifetime = 1000f;
            }
            system.SetParticles(flakes, count);
        }

        private static float Rest(float x) { x %= Box; return x < 0f ? x + Box : x; }
    }

    // A storm closes in: nearer haze than the game's own.
    [HarmonyPatch]
    internal static class Haze
    {
        [HarmonyPatch(typeof(LevelInfo), "UpdateTimeOfDayLighting"), HarmonyPostfix]
        private static void Closer(LevelInfo __instance)
        {
            if (Snow.Map == null || Snow.Sky != __instance || Snow.Fall <= 0f || Plugin.Sight.Value <= 0f) return;
            Camera c = __instance.GetCurrentCam();
            if (c == null) return;
            float under = Mathf.InverseLerp(__instance.cloudHeight + 300f, __instance.cloudHeight - 200f, c.transform.position.ToGlobalPosition().y);
            float want = (RenderSettings.fogMode == FogMode.ExponentialSquared ? 1.9f : 3.5f) / (Plugin.Sight.Value * 1000f);
            float full = Snow.Fall * under;
            if (want * full > RenderSettings.fogDensity) RenderSettings.fogDensity = want * full;
        }
    }
}
