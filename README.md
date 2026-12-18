# **[DewardianDevs's MOAR](https://hub.sp-tarkov.com/files/file/1059-moar-bagels-ultra-lite-spawn-mod/#overview) - The lite spawn mod (client)**

Client (BepInEx) plugin for **SPT 4.1.x (Single Player Tushonka) / EFT 0.16.9**.
This is the companion plugin to the [MOAR server mod](../MOAR) — install both.
It provides the in-game settings menu and the spawn-point editing hotkeys,
and applies a handful of client-side AI/spawn patches so the server's waves
behave as intended in the raid. Without the server mod it still loads, using
embedded defaults, but does nothing useful.

What it does:

- In-game settings (ConfigurationManager, F1): preset selection, wave
  quantities/distributions, bot caps, boss/raider/rogue/zombie options and
  PMC/scav difficulty. Changes are pushed to the server over its `/moar/*`
  routes; the server's `config/` files remain the defaults.
- Preset announce on raid start (and with the Announce hotkey, End by default).
- Faction aggression patch: AI PMCs of the same faction (USEC/BEAR groups)
  do not engage each other unless enabled in settings. Client-side only.
- No-teleport patch: bots are never teleported to their destination point,
  they walk there.
- Spawn-zone fixups on `SpawnPointsCollection.FixSpawns`: zone-less and
  sniper markers are assigned to bot zones, and PMC (`BotPmc`) spawn points
  get the nearest scene AI core-point id. The server's PMC points originate
  from player/coop points whose core id is 0; in 0.16.9 an unmatched id
  makes PMC cover search throw and the bot freezes — this fixup prevents it.
- Optional dev spawn-point overlay (off by default; see Configuration).

## Requirements

- SPT 4.1.6 / EFT 0.16.9 with BepInEx (bundled with SPT).
- The MOAR **server** mod (`DewardianDev-MOAR` in `SPT_Runtime/user/mods/`).
- Optional: ConfigurationManager for the F1 settings GUI, and Fika for
  co-op (soft dependency — see Configuration).

## Install

1. Copy `MOAR.dll` into `BepInEx/plugins/` (or extract the release zip into
   the game folder; it has the `BepInEx/plugins/` layout).
2. Make sure the server mod is installed (see its README in `../MOAR`).
3. Start the server, then the game.
4. Settings live in `BepInEx/config/com.dewardiandev.moar.cfg`. Edit them in-game
   with ConfigurationManager (F1) and press **Save** ("2. Custom game
   Settings") to push them to the server; changing values switches the
   preset to **Custom** automatically. **Reset** restores server defaults.

## Configuration

Sections in `com.dewardiandev.moar.cfg` / the F1 menu:

| Section | Purpose |
| --- | --- |
| `1. Main Settings` | Preset (server presets + `Random`/`Custom`), preset announce + hotkey, faction aggression, starting PMCs, random spawns, spawn smoothing, PMC/scav difficulty (0–1.5, works with SAIN or SPT) |
| `2. Custom game Settings` | Wave quantity/distribution multipliers (PMC/scav/zombie), max bot cap / per-zone cap, group chances and max group sizes, bosses (disable, chance buff, invasions, open zones), random raider/rogue groups, zombie health — plus the **Save**/**Reset** buttons |
| `3.Debug` | `debug On/Off` — server debug output (leave off unless asked) |
| `4. Advanced` | Spawn-point editing hotkeys (unbound by default) and the dev spawn-point overlay toggle (requires restart) |

Notes:

- **Starting PMCs** forces `randomSpawns` on and `spawnSmoothing` off.
- **Fika:** if Fika is detected, press **"FIKA DETECTED: ALWAYS PRESS THIS
  FIRST…"** (Pull settings from server) before changing anything, so your
  settings match the server's.
- Spawn editing hotkeys add/delete the nearest player/PMC/scav/sniper spawn
  at your position in a raid; edits are stored server-side
  (`config/Spawns/*.json` in the server mod folder) and apply from the
  next raid.

## Building

Requires the .NET SDK (net472 target) and an SPT 4.1.6 install. The project
references the game/BepInEx/SPT client assemblies via relative paths, so it
expects the standard layout `<SPT>\projects\MOAR-Client` (game files at
`..\..`).

```powershell
# from this folder; copies MOAR.dll into BepInEx/plugins/ automatically
dotnet build -c Release
```

- Release builds also produce
  `ReleaseZip/DewardianDev-MOAR-Client-<version>.zip` with the
  `BepInEx/plugins/` layout.
- Keep `<Version>` in `MOAR.csproj` in sync with the
  `BepInPlugin("com.dewardiandev.moar", "MOAR", "<version>")` version in
  `Plugin.cs` and with the server mod version (`4.0.1`). The plugin GUID
  must stay identical on both sides: `com.dewardiandev.moar` here and as
  `ModGuid` in the server's `ModMetadata.cs` (also the GUID entered when
  uploading to the Forge).

## Building the server mod

See the separate `MOAR` solution in `../MOAR` (SPT 4.x C# server mod,
.NET 10). The client alone cannot spawn bots — the server mod builds the
waves and spawn points.
