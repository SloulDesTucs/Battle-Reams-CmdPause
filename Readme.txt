================================================================================
                    BATTLE REALMS - CMDPAUSE | README
================================================================================
TABLE OF CONTENTS

 No. | Section
-----+-------------------------------------------------
 1 | FEATURES
 a |----- Tactical pause
 b |----- Startup logos
 c |----- Display and resolutions
 d |----- Dragon campaign
 e |----- Garrin: Call Horse
 f |----- Unit stats (Legacy)
 g |----- Peasant Hut defaults (Legacy)
 h |----- Group battle gear (Legacy)
 i |----- Peasant horse indicator (Legacy)
 2 | INSTALL INSTRUCTIONS
 3 | REQUIREMENTS
 4 | USING THE LAUNCHER
 5 | CREDITS, RIGHTS & DISCLAIMER


--------------------------------------------------------------------------------
1. FEATURES
--------------------------------------------------------------------------------
 a |----- Tactical pause
- Issue orders while the game is paused using the game's configured pause key.
- Tactical pause is single-player only. Network multiplayer retains normal pause
  input behavior; paused foundations are not created immediately.
- When upgrading an existing Legacy installation, click Update CmdPause once.
  Zen Edition receives the change on its next launch through this launcher.
- Building foundations appear during pause and their cost is deducted when placed.
  Workers start building after unpausing without charging the cost again.

 b |----- Startup logos
- Skip startup logos when launching the game (enabled by default).

 c |----- Display and resolutions
- Legacy: select 1600 x 900, 1680 x 1050, 1920 x 1080, 1920 x 1200,

  2048 x 1080, 2048 x 1152, 2560 x 1080 or 2560 x 1440 in the launcher.
- Choose In-game resolution to let Legacy use its own resolution setting.

- The selected resolution must be supported by your display and graphics driver.
- For Legacy resolutions above 2048 pixels, the launcher automatically applies
  a graphics compatibility fix at startup. Windows system files are not changed.
- Zen Edition uses its native resolution settings; the launcher hides its resolution control.

 d |----- Dragon campaign
- Optionally play both Arah and Garrin recruitment missions, in either order.
- Both recruited heroes join the starting party in later Dragon missions.
- Added heroes accompany the party during supported mission entrances.
- They follow Kenji, or Shinja in the three mission 8 branches.
- The option starts unchecked and remembers each user's choice.

 e |----- Garrin: Call Horse
- Horse fallback is single-player only and is automatically disabled in network
  multiplayer, even if checked. Calling existing horses remains unchanged.
- Optional: Garrin can call a horse even when no wild horse is available on the map.
- A horse appears near the closest reachable map edge and runs to Garrin.
- The ability keeps its normal stamina cost. Existing wild horses are called first.
- Enable this feature in the launcher before launching the game.
- The option starts unchecked and remembers each user's choice.


 f |----- Unit stats (Legacy)
- Unit portraits inside Watchtowers also show the occupant's live stats.
- Current / maximum health appears immediately below the unit name.
  Maximum health includes research upgrades; positive fractional HP rounds up.
- Hover a selected unit's HUD portrait for melee and ranged damage, damage types,
  and alphabetically sorted, color-coded resistances.
- Uses the game's effective stat calculations, including research and effects.
- Queued toggle gear can be previewed without unpausing. The tooltip labels these
  values "Queued gear setting (on resume)"; gameplay and stamina remain frozen.
- Mounted-unit queued previews are not yet supported; their live stats remain
  displayed. Instant-use abilities are not simulated by this preview.
- Resistances show numeric incoming-damage multipliers, e.g. 0.5x means taking
  half damage; 1x is normal damage; 1.25x means taking 25% extra damage.
  Lower means stronger resistance. Colors follow these thresholds:
  Very high <= 0.50: pale blue; High <= 0.75: pale green;
  Medium <= 1.00: yellow; Low <= 1.50: orange; Very low > 1.50: red.
- Damage is weapon damage, not DPS or damage after a target's resistance.
  Target-specific height and situational modifiers are not predicted.
- The launcher enables the tooltip automatically for Legacy only.
  The tooltip does not change game files or saves.


 g |----- Peasant Hut defaults (Legacy)
- In single-player Legacy, your first completed Peasant Hut starts On.
- Further huts start Off when construction finishes if another completed hut
  remains. You can enable those huts manually whenever you want.
- The game's existing fallback keeps peasant production available when the last
  active hut is destroyed, including when only one hut remains.
- Existing hut settings and saved hut settings are preserved. This default does
  not apply to AI players or network multiplayer.


 h |----- Group battle gear (Legacy)
- The battle-gear hotkey activates eligible selected units whose toggleable gear
  is Off, while keeping already active gear On. When all eligible units are On,
  pressing again switches their gear Off.
- Units unable to activate do not block switching Off. Queued settings are
  respected during tactical pause. Individual portrait buttons stay independent.
- This change is disabled in network multiplayer.

 i |----- Peasant horse indicator (Legacy)
- A small yellow dot above-right identifies your peasants using a horse.
- The dot follows the peasant, including while paused or not selected.


--------------------------------------------------------------------------------
2. INSTALL INSTRUCTIONS
--------------------------------------------------------------------------------
1. Extract the launcher files to a writable location.
2. Double-click BattleRealms-CmdPause.exe.
3. Select Legacy or Zen Edition. The launcher checks common GOG and Steam
   installation locations. Use Browse if the game folder is not found.
4. Legacy: click Install CmdPause and accept the administrator prompt.
   Zen Edition: no separate installation is needed; patches apply on launch.
5. Select the desired options and click Play Battle Realms.
   Zen Edition launches through Steam; keep Steam available and signed in.

--------------------------------------------------------------------------------
3. REQUIREMENTS
--------------------------------------------------------------------------------
Windows and one of these supported installations are required:
- Legacy: the supported GOG Battle Realms Complete executable.
- Zen Edition: Steam build 26851037 (the executable is verified by the launcher).
Steam is required to launch Zen Edition. Other builds may need a mod update.
Administrator approval is requested for installation and launch-time patching.
Cheat Engine and Ghidra are not required to use the mod.

--------------------------------------------------------------------------------
4. USING THE LAUNCHER
--------------------------------------------------------------------------------
Zen Edition is selected by default. The launcher remembers your game edition
choice for subsequent launches. Select the game edition first. For Legacy, choose 1600 x 900, 1680 x 1050, 1920 x 1080, 1920 x 1200,

  2048 x 1080, 2048 x 1152, 2560 x 1080 or 2560 x 1440, or select In-game
resolution to let the game use its own setting. The selected resolution is
applied when you click Play.

The checked-by-default Skip startup logos option skips the opening logos.
Uncheck it to leave the opening screens alone.

The game's configured pause key activates tactical pause. Issue orders while the
game is paused, then press the configured pause key again to resume. Paused
foundations appear and their cost is deducted when placed. Right-click confirms
building placement.

The "Allow playing both Arah & Garrin missions (Dragon Campaign)" checkbox
lets you choose the other recruitment mission after winning the first. Enable
it before loading the campaign; its checked or unchecked state is remembered.
Campaign progress is recorded through the game's normal save system.

For Legacy, close the game and click Restore original game to remove CmdPause. The launcher
keeps a verified backup of the original game executable. Existing save files are not directly edited by the launcher. Close the game before installing, updating or restoring.

For Zen Edition, patches are applied in memory and end when the game closes.
Launch directly through Steam to play without the mod.
Unsupported executable versions are rejected by the launcher.

--------------------------------------------------------------------------------
5. CREDITS, RIGHTS & DISCLAIMER
--------------------------------------------------------------------------------
CREDITS
Created by Sloul Des Tucs with assistance from OpenAI Codex.
Legacy high-resolution compatibility technique documented by UCyborg:
https://github.com/UCyborg/LegacyD3DResolutionHack

RIGHTS
Battle Realms and its original game content remain the property of their
respective rights holders. CmdPause is an unofficial community mod and is not
affiliated with or endorsed by them.

DISCLAIMER
This software is provided "as is" without warranty. Use it at your own risk.