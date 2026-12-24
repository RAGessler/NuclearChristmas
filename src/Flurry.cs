using HarmonyLib;
using NuclearOption.Networking;
using UnityEngine;

namespace NuclearChristmas
{
    // Falling snow. The flakes live in a box that goes with the camera: one that leaves on one side comes in on the other, so it works at any speed.
    [DefaultExecutionOrder(32100)]
    internal sealed class Flurry : MonoBehaviour
    {
        private const float Box = 30f, Shutter = 1f / 60f; // a streak is as long as the way a flake goes while a camera's shutter is open
        private ParticleSystem system;
        private ParticleSystemRenderer drawer;
        private ParticleSystem.Particle[] flakes = new ParticleSystem.Particle[0];
        private Vector3[] seeds;
        private float[] fall, size, faint, turn;
        private readonly Veils veils = new Veils();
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
            drawer.velocityScale = Shutter; drawer.lengthScale = 1f; drawer.cameraVelocityScale = 0f;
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
            for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++) dot.SetPixel(x, y, new Color(1f, 1f, 1f, shining ? Mathf.SmoothStep(1f, 0f, new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f) : Tuft(x, y)));
            dot.Apply();
            copy.SetTexture("_BaseMap", dot);
            if (!shining && copy.HasProperty("_Blend")) Used += " / blend " + copy.GetFloat("_Blend");
            if (copy.HasProperty("_EmissionColor")) copy.SetColor("_EmissionColor", Color.black);
            if (shining) { copy.name = "NuclearChristmas light"; copy.SetColor("_BaseColor", new Color(6f, 6f, 6f, 1f)); }
            return copy;
        }

        // A flake is a loose tuft, thick here and thin there, not a disc.
        private static float Tuft(int x, int y)
        {
            float far = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f;
            return Mathf.Clamp01(Mathf.Exp(-far * far * 4.5f) * (0.55f + 0.9f * Mathf.PerlinNoise(x * 0.21f + 3f, y * 0.21f + 9f)) - 0.02f);
        }

        private void LateUpdate()
        {
            float fall01 = Snow.Map != null && Plugin.Falling.Value ? Snow.Fall : 0f;
            CameraStateManager m = fall01 > 0f ? SceneSingleton<CameraStateManager>.i : null;
            if (m == null || m.mainCamera == null || !Prepare()) { if (system != null && system.particleCount > 0) system.Clear(); veils.Hide(); had = false; return; }
            Vector3 at = m.mainCamera.transform.position;
            float height = at.ToGlobalPosition().y;
            // None above the clouds or under water, less under a roof.
            fall01 *= Mathf.InverseLerp(Snow.Sky.cloudHeight + 400f, Snow.Sky.cloudHeight - 100f, height);
            if (m.IsUnderwater()) fall01 = 0f;
            if (Time.unscaledTime > nextRoof) { nextRoof = Time.unscaledTime + 0.25f; roof = Physics.Raycast(at, Vector3.up, 80f, PhysicsLayers.StaticsMask) ? 1f : 0f; }
            if (roof > 0f) fall01 = 0f;
            int count = Mathf.RoundToInt(Plugin.Flakes.Value * fall01);
            if (count == 0) { if (system.particleCount > 0) system.Clear(); veils.Hide(); had = false; return; }

            if (flakes.Length < Plugin.Flakes.Value)
            {
                int many = Plugin.Flakes.Value;
                flakes = new ParticleSystem.Particle[many]; seeds = new Vector3[many]; fall = new float[many]; size = new float[many]; faint = new float[many]; turn = new float[many];
                System.Random r = new System.Random(5);
                for (int i = 0; i < many; i++) { seeds[i] = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()) * Box; float big = (float)(r.NextDouble() * r.NextDouble()); size[i] = 0.022f + 0.042f * big; fall[i] = 0.7f + 0.9f * big + 0.5f * (float)r.NextDouble(); faint[i] = 0.35f + 0.65f * (float)r.NextDouble(); turn[i] = (float)r.NextDouble() * 6.28f; }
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
            // A little brighter than the haze behind them, by day and by night.
            Color haze = RenderSettings.fogColor;
            float grey = haze.grayscale;
            Color snow = new Color(Mathf.Lerp(haze.r, grey, 0.6f), Mathf.Lerp(haze.g, grey, 0.6f), Mathf.Lerp(haze.b, grey, 0.6f), 0f);
            look.SetColor("_BaseColor", snow * 2.2f + new Color(0.012f, 0.012f, 0.013f, 1f));
            bool inside = m.currentState == m.cockpitState;
            float near = inside ? 3.5f : 0.9f, pixel = 2f * Mathf.Tan(m.mainCamera.fieldOfView * Mathf.Deg2Rad / 2f) / Mathf.Max(Screen.height, 400) * 2f;
            float bx = Rest(drift.x - camera.x), by = Rest(-camera.y), bz = Rest(drift.z - camera.z);
            int n = 0;
            for (int i = 0; i < count; i++)
            {
                Vector3 s = seeds[i];
                // Every flake wanders in its own way, and neighbours are carried by the same eddies.
                float a1 = turn[i] + t * (0.9f + faint[i]), e1 = s.x * 0.42f + s.y * 0.21f + t * 0.8f, e2 = s.z * 0.42f - s.y * 0.21f + t * 0.63f;
                float s1 = Mathf.Sin(a1), c1 = Mathf.Cos(a1), se1 = Mathf.Sin(e1), ce1 = Mathf.Cos(e1), se2 = Mathf.Sin(e2);
                Vector3 p = new Vector3(
                    Rest(s.x + bx + 0.22f * s1 + 0.9f * se2) - Box / 2f,
                    Rest(s.y + by - fall[i] * t + 0.35f * se1) - Box / 2f,
                    Rest(s.z + bz + 0.22f * c1 + 0.9f * ce1) - Box / 2f);
                float square = p.sqrMagnitude;
                if (square > Box * Box / 4f || square < near * near) continue; // too far to be seen, or in your face
                float away = Mathf.Sqrt(square);
                Vector3 v = new Vector3(
                    wind.x - speed.x + 0.22f * (0.9f + faint[i]) * c1 + 0.57f * Mathf.Cos(e2),
                    -fall[i] - speed.y + 0.28f * ce1,
                    wind.z - speed.z - 0.22f * (0.9f + faint[i]) * s1 - 0.72f * se1);
                // Never thinner than the screen can show, but fainter instead; and a flake drawn out into a streak spreads its light over all of it.
                float real = size[i], drawn = Mathf.Max(real, away * pixel), light = faint[i] * Mathf.Min(1f, 0.5f + real / drawn);
                light *= Mathf.Max(0.24f, Mathf.Sqrt(drawn / (drawn + v.magnitude * Shutter)));
                light *= Mathf.InverseLerp(Box / 2f, Box / 2f - 5f, away) * Mathf.InverseLerp(near, near + 0.8f, away);
                flakes[n].position = at + p;
                flakes[n].velocity = v;
                flakes[n].startSize = drawn;
                flakes[n].startColor = new Color32(255, 255, 255, (byte)(255f * light));
                flakes[n].remainingLifetime = 1000f; flakes[n].startLifetime = 1000f;
                n++;
            }
            system.SetParticles(flakes, n);
            veils.Show(transform, look, snow, at, camera, drift, fall01, t);
        }

        // Further off, single flakes cannot be told apart: there the snow is seen as thin curtains that pass with the wind.
        private sealed class Veils
        {
            private const int Many = 70; private const float Wide = 170f;
            private ParticleSystem system; private Material look;
            private readonly ParticleSystem.Particle[] all = new ParticleSystem.Particle[Many];

            internal void Hide() { if (system != null && system.particleCount > 0) system.Clear(); }

            internal void Show(Transform on, Material flake, Color snow, Vector3 at, Vector3 camera, Vector3 drift, float fall, float t)
            {
                if (system == null)
                {
                    GameObject go = new GameObject("NuclearChristmas veils"); go.transform.SetParent(on, false);
                    system = go.AddComponent<ParticleSystem>(); system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    var main = system.main; main.simulationSpace = ParticleSystemSimulationSpace.World; main.maxParticles = Many; main.playOnAwake = false; main.startLifetime = 1000f; main.simulationSpeed = 0f;
                    var emission = system.emission; emission.enabled = false; var shape = system.shape; shape.enabled = false;
                    look = new Material(flake) { name = "NuclearChristmas veil", hideFlags = HideFlags.HideAndDontSave };
                    Texture2D d = new Texture2D(128, 128, TextureFormat.RGBA32, true) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
                    for (int x = 0; x < 128; x++) for (int y = 0; y < 128; y++)
                    {
                        float far = new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f, thick = 0.6f * Mathf.PerlinNoise(x * 0.045f, y * 0.02f) + 0.4f * Mathf.PerlinNoise(x * 0.12f + 40f, y * 0.05f + 7f);
                        d.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, far) * Mathf.InverseLerp(0.25f, 0.8f, thick)));
                    }
                    d.Apply(); look.SetTexture("_BaseMap", d);
                    ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
                    r.sharedMaterial = look; r.renderMode = ParticleSystemRenderMode.Billboard; r.maxParticleSize = 3f; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                }
                look.SetColor("_BaseColor", snow * 1.25f + new Color(0f, 0f, 0f, 1f));
                for (int i = 0; i < Many; i++)
                {
                    float a = i * 12.9898f, b = i * 78.233f, c = i * 37.719f;
                    Vector3 p = new Vector3(Round(a * 43.7f + drift.x * 1.1f - camera.x), Round(b * 17.3f - t * 1.6f - camera.y) * 0.45f, Round(c * 29.1f + drift.z * 1.1f - camera.z));
                    float away = p.magnitude;
                    all[i].position = at + p;
                    float big = 26f + 22f * Mathf.Repeat(a, 1f);
                    all[i].startSize = big;
                    all[i].rotation = -8f + 16f * Mathf.Repeat(b, 1f);
                    // Clear of the sea, which would cut them off in a straight line.
                    all[i].startColor = new Color32(255, 255, 255, (byte)(255f * 0.13f * fall * Mathf.InverseLerp(big * 0.45f, big * 0.8f, camera.y + p.y) * Mathf.InverseLerp(16f, 34f, away) * Mathf.InverseLerp(Wide / 2f, Wide / 2f - 25f, away)));
                    all[i].remainingLifetime = 1000f; all[i].startLifetime = 1000f;
                }
                system.SetParticles(all, Many);
            }
            private static float Round(float x) { x %= Wide; return (x < 0f ? x + Wide : x) - Wide / 2f; }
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
