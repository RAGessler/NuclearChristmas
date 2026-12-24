# Nuclear Christmas

A Nuclear Option mod that brings winter: snow that builds up on the ground during bad weather and stays there, snowstorms, and Christmas lights at the airbases.

![Overview](docs/overview.jpg)

## What it does

- **Snow on the ground.** It starts on the peaks and works its way down. Fields, trees, bushes, roads, runways and house roofs turn white too. It melts slowly in clear daytime weather.
- **It is remembered.** Each map keeps its snow between missions. A map you have not visited before starts with a good covering.
- **Falling snow** whenever the mission's weather is bad enough, light flurries under broken cloud and thick snow with poor visibility in a storm.
- **Passing snowstorms** in single player: now and then one comes over for 6 to 11 minutes, whatever the mission's weather.
- **Christmas**, from 1 December to 6 January: coloured lights on airbase buildings, city towers, factories and ships, and a decorated tree at each airbase that has room.

![Christmas tree in falling snow](docs/storm/tree-close.gif)

![Build-up](docs/build-up.jpg)

## Good to know

- Runways are not slippery. The snow is only something you see.
- The haze is only your own view. The computer's pilots and radar see as far as ever.
- Passing storms change the mission's weather while they last, and in this game cloud affects heat-seeking missiles. Turn off `PassingStorms` if you do not want that.
- In multiplayer it uses the weather everybody has and brings no storms of its own. Only you see the snow. This has not been tested online yet.
- Snow does not settle on large buildings, hangars and ships.
- The lights are only something you see too. They go out when their building or ship is destroyed.
- There is no thunder or lightning while it snows.

## Install

Needs BepInEx 5. Download [`NuclearChristmas.dll`](https://github.com/RAGessler/NuclearChristmas/releases/latest/download/NuclearChristmas.dll) and put it in `Nuclear Option\BepInEx\plugins\NuclearChristmas\`.

## Settings

In `BepInEx\config\ragessler.nuclearchristmas.cfg`, made the first time you start the game with the mod.

| Setting | Normal | What it does |
|---|---|---|
| `Enabled` | true | Turns the whole mod on or off |
| `StartWith` | Remember | How much snow lies at the start: Remember, Bare, Light, Half or Full |
| `FirstVisit` | 0.75 | Snow on a map you have not been to yet |
| `BuildUpMinutes` | 20 | From bare to full in the worst weather |
| `MeltMinutes` | 90 | From full to bare in clear daytime weather. 0: never |
| `SnowsAbove` | 0.45 | How bad the weather has to be before it snows, 0 to 1 |
| `MoreSnowKey`, `LessSnowKey` | none | Keys to add or remove a tenth |
| `Trees`, `Fields`, `Bushes` | true | What the snow covers |
| `Brightness` | 0.5 | How bright the snow is. Lower it if it glares in the sun |
| `Paved`, `Roofs` | 0.45, 0.75 | How white roads and runways, and house roofs, get |
| `PassingStorms`, `MinutesBetween` | true, 25 | Snowstorms in single player, and how often |
| `FallingSnow`, `Flakes` | true, 5000 | Falling snow. Fewer flakes if it costs you frames |
| `VisibilityKm` | 6 | How far you see in the worst storm. 0: the game's own haze |
| `Decorations`, `Tree` | December, true | Christmas: Off, December or Always |
| `LightBrightness` | 1 | How strongly the Christmas lights shine |
| `BigBuildings`, `Ships` | true | Lights on towers and factories, and on ships |

## Build

`build.ps1` builds `dist\NuclearChristmas.dll` against your own copy of the game. No Unity and no .NET SDK needed.
