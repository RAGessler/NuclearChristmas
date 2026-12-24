# Build log, night of 23 to 24 December 2026

Everything was tested in a separate copy of the game (`NuclearOption-SnowLab`), unattended. The mod was called Whiteout at the time and got its present name afterwards.

## Tested

| What | Result |
|---|---|
| Build-up at 7 stages on Heartland and Ignus, 5 on Inverno | Snow comes down from the peaks on all three |
| Growing and melting at sped-up settings | At the configured rates |
| Passing storm, sped up | Weather 0 to about 0.95 and back |
| Leaving a mission for another map | Nothing of the mod's left in the game's materials, all its picture memory freed |
| Turning the mod off and on during a mission | Ground looks as in the unmodded game, then white again |
| Cockpit and chase view: Fighter1, CargoJet1, AttackHelo1 | Flakes stay outside the cockpit |
| Both of the game's cloud settings | Works with each |
| Lights when their building is destroyed | Go out |
| The finished file without test tools | Loads, runs, no exceptions |

## Cost, Heartland at 1280 x 720

| | Middle frame time |
|---|---|
| No snow on the ground / full snow | 2.45 / 2.45 ms, repeated 2.20 / 2.22 ms |
| Storm without / with 5000 flakes | 2.06 / 2.81 ms, repeated 2.04 / 2.81 ms |
| Lights on / off / on, Ignus | 2.87 / 2.81 / 2.83 ms |
| Longest moment while snow builds up | 2.5 ms in one frame |

Graphics memory for the snowy pictures: 80 to 230 MB depending on the map.

## Not tested

- Multiplayer.
- A long play session, and together with other mods.
- The missions made for the game's own editor.

## How it works, for later

- The terrain shader has `_snow_level`, and a snow map `_snowmask` is added to it. Ground turns white at a sum of about 1.0, steep rock at about 1.2.
- Ignus has an empty snow map. Its islands are packed into one picture, so the mod reads the islands' meshes back from the graphics card and makes a map from their height.
- Other surfaces have no snow setting. The mod paints snow over a copy of their picture and hangs that up instead.
- Only 2 of the game's roughly 40 built-in missions have weather above 0.6, hence the low `SnowsAbove` and the passing storms.

# 0.2.0, 24 December 2026

| Changed | How it was checked |
|---|---|
| Lights on towers, factories and other big buildings | Pictures by day, dusk and night on Heartland (296 buildings) and Ignus (81) |
| Lights on ships, moving with them | All eight kinds of ship. They go out when the ship is sunk |
| Softer snow with the shape of the land showing, and a brightness setting | All three maps at four or more stages. Noon ground on Heartland went from 244 to about 218 of 255 |
| Falling snow: smaller, uneven flakes that drift each in their own way, faint curtains further off | Before and after, standing, flying, in the cockpit |
| A Christmas tree with real branches | Close up by day, dusk and night |

Cost on Heartland at 1280 x 720, on a computer that was also doing other work: lights within the noise of the measurement; falling snow at the height of a storm about 1 to 1.4 ms, was 0.8. Leaving a mission still gives back all of the mod's picture memory. Graphics memory for the snowy pictures on Heartland: 230 MB.

Not tested: lights on ships that break apart, and everything listed as not tested above.

The game's own ground snow is a fixed pure white that its shader has no setting for. So it now only does the peaks and the first patches; below that the mod paints the ground's own pictures.

# 0.2.1, 24 December 2026

Softer Christmas lights: warmer, less saturated colours, about half the glow, a calmer twinkle, and a `LightBrightness` setting. Compared with 0.2.0 by night and at dusk on the tree, the city from near and far, and a frigate.
