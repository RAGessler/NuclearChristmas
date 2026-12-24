using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace NuclearChristmas
{
    public enum StartSnow { Remember, Bare, Light, Half, Full }

    [BepInPlugin(Id, "Nuclear Christmas", "0.2.1")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Id = "ragessler.nuclearchristmas";
        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> On, Trees, Fields, Bushes, Falling, Tree, Big, Ships, Passing;
        internal static ConfigEntry<Season> Christmas;
        internal static ConfigEntry<StartSnow> Start;
        internal static ConfigEntry<float> BuildUp, Melt, Threshold, First, Between, Paved, Roofs, Bright, Glow, Sight;
        internal static ConfigEntry<int> Flakes;
        internal static ConfigEntry<KeyboardShortcut> More, Less;

        private void Awake()
        {
            Log = Logger;
            On = Config.Bind("Snow", "Enabled", true, "Snow builds up on the ground during bad weather.");
            Start = Config.Bind("Snow", "StartWith", StartSnow.Remember, "How much snow lies when a mission starts. Remember: what was there when you last left this map.");
            First = Config.Bind("Snow", "FirstVisit", 0.75f, new ConfigDescription("How much snow lies on a map the first time you go there, with StartWith on Remember. 0: bare, 1: full.", new AcceptableValueRange<float>(0f, 1f)));
            BuildUp = Config.Bind("Snow", "BuildUpMinutes", 20f, new ConfigDescription("Minutes of the worst weather it takes to go from bare ground to full snow.", new AcceptableValueRange<float>(0.5f, 240f)));
            Melt = Config.Bind("Snow", "MeltMinutes", 90f, new ConfigDescription("Minutes of clear daytime weather it takes to melt full snow. 0: it never melts.", new AcceptableValueRange<float>(0f, 600f)));
            Threshold = Config.Bind("Snow", "SnowsAbove", 0.45f, new ConfigDescription("It snows when the mission's weather is worse than this, 0 being clear and 1 the worst storm. The worse the weather, the more snow.", new AcceptableValueRange<float>(0f, 0.95f)));
            More = Config.Bind("Snow", "MoreSnowKey", new KeyboardShortcut(KeyCode.None), "Adds a tenth of full snow. Not set by default.");
            Less = Config.Bind("Snow", "LessSnowKey", new KeyboardShortcut(KeyCode.None), "Takes a tenth away. Not set by default.");
            Trees = Config.Bind("Cover", "Trees", true, "Snow on trees.");
            Fields = Config.Bind("Cover", "Fields", true, "Snow on farm fields.");
            Bushes = Config.Bind("Cover", "Bushes", true, "Snow on grass and bushes, which also sink into it.");
            Paved = Config.Bind("Cover", "Paved", 0.45f, new ConfigDescription("How white roads, runways and city ground get, 0 being cleared and 1 buried.", new AcceptableValueRange<float>(0f, 1f)));
            Roofs = Config.Bind("Cover", "Roofs", 0.75f, new ConfigDescription("How white house roofs get. Large buildings use one picture for walls and roof and stay as they are.", new AcceptableValueRange<float>(0f, 1f)));
            Bright = Config.Bind("Cover", "Brightness", 0.5f, new ConfigDescription("How bright lying snow is. Lower it if the snow glares in sunlight, raise it for purer white.", new AcceptableValueRange<float>(0.2f, 1f)));
            Passing = Config.Bind("Storm", "PassingStorms", true, "Brings a snowstorm now and then, whatever the mission's weather, and puts the weather back afterwards. Single player only.");
            Between = Config.Bind("Storm", "MinutesBetween", 25f, new ConfigDescription("About how long it stays quiet between passing storms.", new AcceptableValueRange<float>(3f, 180f)));
            Falling = Config.Bind("Storm", "FallingSnow", true, "Falling snow round the camera while it snows.");
            Flakes = Config.Bind("Storm", "Flakes", 5000, new ConfigDescription("How many flakes at the height of a storm.", new AcceptableValueRange<int>(200, 12000)));
            Sight = Config.Bind("Storm", "VisibilityKm", 6f, new ConfigDescription("How far you can see at the height of a storm. Only your own view: the computer's pilots and radar are not affected. 0: leave the game's own haze.", new AcceptableValueRange<float>(0f, 40f)));

            Christmas = Config.Bind("Christmas", "Decorations", Season.December, "Coloured lights on buildings and ships, and a tree at every airbase. December: from 1 December to 6 January.");
            Tree = Config.Bind("Christmas", "Tree", true, "A decorated tree at airbases with room for one. It is only a picture: nothing can hit it.");
            Glow = Config.Bind("Christmas", "LightBrightness", 1f, new ConfigDescription("How strongly the Christmas lights shine.", new AcceptableValueRange<float>(0.2f, 3f)));
            Big = Config.Bind("Christmas", "BigBuildings", true, "Lights on city towers, factories and other big buildings away from the airbases.");
            Ships = Config.Bind("Christmas", "Ships", true, "Lights on ships. They go out when the ship is sunk.");

            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) { Logger.LogInfo("no graphics, nothing to do"); return; }
            Harmony h = new Harmony(Id); h.PatchAll(typeof(Haze)); h.PatchAll(typeof(NoThunder));
            GameObject go = new GameObject("NuclearChristmas");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            go.AddComponent<Snow>();
            go.AddComponent<Storms>();
            go.AddComponent<Flurry>();
            go.AddComponent<Festive>();
        }
    }
}
