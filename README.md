# BALANCEBOUND

A local two-player seesaw game for Unity **6000.6.4f1**, playable on Windows.
Open this outer `laglaganlagalagan` folder in Unity Hub. The nested `laglagan`
folder is an incomplete earlier extraction. Original recovery files and backups
are in `Recovery`.

## Start a game

1. Open `Assets/_BalanceBound/Scenes/MainMenu.unity` and press Unity's Play button,
   or launch `Builds/Windows/BALANCEBOUND.exe`.
2. Select **Play** on the home screen.
3. Choose **Classic** or **Competitive**, a difficulty, and the round count.
4. Choose **Continue**, then choose one of **11 arenas** or **Random**.
5. Continue to player setup, select each player's device, and ready both players.
6. Select **Start game**.

For a **single-file Windows handoff**, copy only
`Builds/Portable/BALANCEBOUND-Portable.exe`. It contains the full Windows game,
unpacks to the user's temporary folder when opened, and removes that copy after
the game closes. The recipient needs Windows with .NET Framework 4.5 or newer
and enough free temporary disk space for the unpacked game (about 240 MB).
Rebuild it from the current Windows player with
`powershell -NoProfile -ExecutionPolicy Bypass -File Tools/BuildPortableExe.ps1`.
The Windows player opens at the display's native size in borderless fullscreen.
Use **Settings > Fullscreen** to switch between fullscreen and a window.

Home mode cards are informational. **Game modes** opens the Classic and
Competitive guides; those guides never launch a game or change the selected mode.
The scene also displays the complete menu or arena in the Game view outside Play
mode. Scene previews are excluded from the player and removed before gameplay.

Menus, instructions and HUD text use the original Balance Text pixel body font,
paired with Balance Pixel headings and buttons. Arena selection reads
"Pick your battleground. Watch your footing." Both players start facing the
center; Player 2 also faces left after respawning or restarting.

## Controls

| Action | Blue / Player 1 | Green / Player 2 | Gamepad |
| --- | --- | --- | --- |
| Move | A / D | Left / Right | Left stick / D-pad |
| Jump | W / Space | Up / Right Ctrl | South face button |
| Pause | Escape | Escape | Start / Menu |

Hold jump for a higher jump. Menus support mouse, arrows/stick, Enter/Z to
select, and Escape/X to go back. Settings includes player-specific keyboard
remapping and separate master/music/effects volumes. A disconnected controller
falls back to keyboard and pauses an active round.

## Lives and recovery

Each player has **three lives**, represented by three full hearts. Falling or
breaking a bubble costs **one** life. A surviving player completes the hurt
animation and respawns above their side of the current plank; the other player
keeps playing. Respawn provides 2.5 seconds of impact protection. The separate
bubble percentage indicates how close a heavy impact is to breaking that life;
ordinary jumps and light contacts cause no damage.

**+ hearts** fall periodically in both modes. Catching one restores one
life, up to three, and repairs the current bubble. A full-life player leaves the
pickup available. The first heart appears after 12 seconds of active play;
later hearts appear every 17/20/23/26 seconds for the four difficulties.

## Classic

Cooperate through a selected run of 1, 3, 5, 7 or 10 rounds, or choose Endless.
Both players must keep at least one life. Round durations are:

| Round | Duration | Total elapsed at clear |
| --- | --- | --- |
| 1 | 30 seconds | 0:30 |
| 2 | 45 seconds | 1:15 |
| 3 | 60 seconds | 2:15 |
| 4 | 75 seconds | 3:30 |
| 5 | 90 seconds | 5:00 |

Each subsequent round lasts 15 seconds longer than the previous one.
**ROUND CLEAR** appears while play continues: lives, player positions, the
plank's rotation, and physical momentum carry into the next round. Every round
increases hazard pressure and musical tension. Clearing the selected final round
shows **ALL ROUNDS CLEAR / TEAM VICTORY**. Exhausting either player's lives ends
the run and shows rounds cleared, survival time, and the best survival time.

## Competitive

Choose best of 1, 3, 5, 7 or 9. Each round starts with three lives per player.
Eliminating the rival's final life wins the round. The result shows **K.O.**, the
round winner and current score; the next round begins automatically. The first
to a majority of round wins takes the match. A simultaneous elimination is a draw
and replays the round without adding a score.

The final screen announces **PLAYER 1 WINS!** or **PLAYER 2 WINS!**, identifies
VICTORY and DEFEAT, shows the final round score, and offers **Rematch** and
**Main menu**. Rematch resets both scores and all lives.

Round/match terminology follows the public [Tekken battle guide](https://tk8.tekken-official.jp/en/battle/basic_operations.php).
The game uses its own artwork, wording layout, and synthesized audio.

## Difficulties and hazards

| Difficulty | Pressure |
| --- | --- |
| Balanced (Easy) | Gentle wind, occasional small rocks, frequent recovery hearts |
| Wobbly (Medium) | Stronger gusts, more rocks, larger physical disturbances |
| Volatile (Hard) | Heavy wind, fast rock showers, fewer recovery hearts |
| Extreme (Super Duper Hard) | Violent gusts, heavy rock barrages, relentless escalation |

Rocks have a pulsing landing warning before spawning. Gust warnings appear in
the HUD. Wind applies forces to the actual player bodies; stones physically
strike the players and plank. Every new round increases wind strength, rock
frequency and impulse strength. Competitive also increases pressure during a
long round, every 30 seconds. Both players always use the same movement physics.

Falling hazards have a bright rim with a dark outline, a pulsing arrow that stays
visible, a dotted fall path and a landing marker that follows the tilted plank.
Map hazards use amber warning outlines, bright active floor markers and larger effect
particles. Strong winds have visible moving streaks. A separate HUD alert calls
out approaching and active hazards. These visual cues follow the existing hazard
timing and collision rules.

The soundtrack adds synchronized original war-drum, arpeggio and storm stems as
the difficulty and round increase, with round-start stings, round-clear fanfares,
and recovery-heart chimes. All music follows the volume and pause settings.

## Arenas

The arena roster keeps the original Moonlit Castle and adds all ten settings
from the supplied reference sheet. Every arena has a different soundtrack and
hazards in both Classic and Competitive. Random chooses uniformly from the 11
maps at match start, keeps that map through all rounds, and draws again on
Restart/Rematch. **Change arena** in player setup returns to the roster.

| Arena | Main hazard | Original music |
| --- | --- | --- |
| Moonlit Castle | Strong gusts and falling stones | Castle Tension |
| Forest Ruins | Jump over low thorn sweeps; falling branches | Canopy Dance |
| Snow Mountains | Ice reduces control and braking; falling icicles | Frostbound Waltz |
| Lava Volcano | Move out of warned lava vents; falling cinders | Molten Heart |
| Desert Canyon | Brace against alternating sandstorm fronts; rubble | Dunes of Time |
| Night City | Jump over charging electric zones; falling scrap | Neon Circuit |
| Sky Islands | Steer through updraft columns and crosswinds | Above the Clouds |
| Underwater Ruins | Lower gravity, water drag and reversing currents | Sunken Echoes |
| Cave Crystals | Earthquake impulses and falling crystal shards | Prism Resonance |
| Temple Shrine | Jump over sweeping spirits; floating paper charms | Lanterns at Dusk |
| Airship Port | Propeller blasts, turbulence and falling cargo | Brass Horizon |

Map hazards give a 1.2-second visual and text warning before activating.
Difficulty and round progression increase their pressure. They stop while
paused, reset between Competitive rounds, and preserve the same rules for both
players. Hearts still spawn in every arena. The background scenery is artwork;
the foreground seesaw, bubbles, pickups and hazards provide the gameplay.

The ten new backgrounds are full-screen expansions of the corresponding panels
in `Documentation/MapArtReference.png`, created with the built-in image generator.
The PNGs are in `Assets/_BalanceBound/Art/Maps/Resources/Maps`; exact prompts and
destinations are recorded in `Documentation/MapArtPrompts.json`.
`Documentation/MapDesign.md` records the design rationale and research sources.

Every arena also has a matching platform and round support, including water and
coral in Underwater Ruins, glacier ice in Snow Mountains, molten basalt in Lava
Volcano, and a neon reactor in Night City. The original transparent atlases are
in `Assets/_BalanceBound/Art/ArenaSurfaces/Resources/ArenaSurfaces`.
`Documentation/ArenaSurfaceDesign.md` records all eleven material pairs, web
references, import instructions and the exact prompt manifest. These sprites
preserve the existing seesaw physics. Arena labels show only the arena name;
soundtrack titles are hidden.

## Editing and building

Gameplay is composed by `GameBootstrap`; no manual dragging of runtime references
is required. Original character sprite crops, animations, medieval art, fonts,
physics prefabs and input actions remain in `Assets/_BalanceBound`.

- **BalanceBound > Validate complete project** checks imported references.
- **BalanceBound > QA > Run EditMode suite / Run PlayMode suite** runs the tests.
- **BalanceBound > Refresh saved scene previews** refreshes previews outside Play.
- **BalanceBound > Maps > Prepare map backgrounds** imports the ten arena PNGs as sprites.
- **BalanceBound > Maps > Prepare arena surfaces** imports all eleven platform/support pairs.
- **BalanceBound > Build > Windows x64** writes `Builds/Windows/BALANCEBOUND.exe`.

Keep the executable, data directory, and accompanying DLLs together when copying
the build. Windows Build Support for Unity 6000.6.4f1 is installed on this PC.
The Mac architecture API is guarded so the Windows Editor does not need the
Mac build extension.

Automated native acceptance is opt-in:

```powershell
& ./Builds/Windows/BALANCEBOUND.exe --balancebound-qa "$PWD/Documentation/QA/WindowsExecutable.json" -logFile "$PWD/Documentation/QA/WindowsExecutable.log"
```

Evidence is saved in `Documentation/QA`: test XML/status files, scene-preview
status, screenshots of menus/setup/gameplay/results, Windows build status, and
native executable reports. `Documentation/WindowsDeliveryStatus.json` records the
original Windows recovery. `Documentation/GameplayUpdateStatus.json` records the
current feature update. Older Mac and Phase 1 evidence is historical.
`Documentation/MapExpansionStatus.json` records the arena expansion and its
Windows acceptance results.
`Documentation/ReadabilityUpdateStatus.json` records the pixel body font,
rewritten arena copy, clearer hazards and Player 2 facing update, with current
Windows executable acceptance and screenshot evidence.
The latest report, `Documentation/ArenaSurfacesUpdateStatus.json`, records the
eleven matching platform/support pairs, name-only arena labels, 37 passing Unity
tests and 1,701 passing Windows executable checks.

Physical gamepad hardware and subjective audio/play-feel still require human
playtesting; automated device tests use virtual input devices.
