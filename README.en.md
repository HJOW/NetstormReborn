Netstorm - Reborn
-------------------------------------------------------------------------

[한국어](README.md) | **English**

# Overview
This project uses AI to revive    
Netstorm - Islands at War,    
a game developed by Activision in 1997 and abandoned long ago.
    
    
The first priority is for the game to run without bugs on Windows 10 and 11 while offering an experience nearly identical to the original.
    
     
The revival work is split into three subprojects.
- cpppj - Developed in C++. Since the original game is believed to have been written in C++ as well, it follows the original game as closely as possible. Windows only.
- dotnetpj - Developed in C# with MonoGame. Ports the game to the .NET platform using the source code obtained through cpppj, supporting a variety of platforms.
- webpj - Developed in HTML/JavaScript so the campaigns can be enjoyed conveniently on the web. It supports every platform with a web browser, but some features will not be implemented.
    
Play webpj right now ! [https://shuttingstars.pages.dev/etc/netstorm/](https://shuttingstars.pages.dev/etc/netstorm/)

# Current development status

**As of November 29, 2026:** the main line, `cpppj`, is product 1393, displayed as version 11.01; its latest distribution ZIP is unit 1394. It implemented and verified through distribution the Skirmish selection icons (1387), automatic FSR switching by resolution (1389), the Basic/Enhanced output-frame modes (1390) and six languages with German, French and Spanish added (1392–1394). The phase 14 QuickJS modding work (CP-MOD-1–5) is only registered as a requirement; implementation has not started. `dotnetpj` advanced to 1.274 and was then paused at the user's request, and `webpj` completed E1503 (output frames) and E1504 (six languages) and is waiting for an instruction to resume.

| Project | Running and playing | Original parity and remaining scope |
| --- | --- | --- |
| **cpppj — C++ reconstruction** | **Playable.** Includes 31 regular missions and 3 demos, Edit/scenario editing, Skirmish, TCP/IP local multiplayer/Outposts, English/Korean/Japanese/German/French/Spanish, widescreen (up to 1280 wide per aspect ratio), AA, FSR switched automatically by resolution, Basic/Enhanced output frames, difficulty, Reset All and local MCP. The six early missions display the actual next-step condition as text without a background at the lower right. | The latest full 34-route gate remains 1327 on product 1326; the Japanese gate is 1362 and the latest ZIP is 1394 (product 1393, 1,618 entries; the extracted package ran menus/help in the three new languages and six save/restart passes). Production/construction, host takeover and existing-ID recovery passed real TCP tests. Physical LAN, natural playthroughs, full visual/audio parity, native-speaker text review and other hardware still need user checks. Phase 14 modding CP-MOD-1–5 has not started; CD 10.72 remains deferred. |
| **dotnetpj — C# + MonoGame** | `Netstorm.Game`/`Netstorm.exe` is the only executable path. The title screen, intro video, menus, session loading, world collection/tiles, general object drawing and parts of the HUD, minimap and production deck are connected. The last completed unit is 1.274 (the real Editor Session factory and hand-over of the prepared Player/Core); work has been paused at the user's request since November 29, 2026. State transitions, remaining rendering, input and rules are still missing; **it is not playable yet.** | Twelve menu scenes matched cpppj; mission-start parity is 0/34 (1.175; all 34 routes entered and idled with exit code 0). The last regular full regression, 1.272, passed 8,191 tests with no failures (two opt-in Windows audio tests not run). R4 is 2/8 and R5 is 2/5. Tutorial instructions DN-TUT-1–4, resolution/automatic FSR DN-RES-1–4, output frames DN-FR-1–4, six languages DN-LANG-1–4 and modding MOD-2–5 remain. Production-grid alignment DN-GRID-1–2 was completed in 1.230. |
| **webpj — HTML + JavaScript** | **Playable in a browser.** Provides 31 missions, demos, Skirmish with Outposts, English/Korean/Japanese/German/French/Spanish, game menus/chat, production/construction, combat/AI, saved progress, settings/progress JSON copy, WebMCP, mod management and next-step conditions in the six official tutorials. Output frames use only the original-based Basic mode; Enhanced is shown locked (E1503). | All 1,007 baseline port units are complete; of the later cpppj changes (CP1384–1393), only the port-map review of two display files changed by CP1390 is still to be recorded. Comparisons cover Tutorial1 starts at three aspect ratios, Tutorial1–3 completion, allowed later segments and entry/waiting in all 16 campaign missions; real allied-AI tests won 1-1, 1-2, 1-5 and Skirmish. The latest full regression is E1504 on Node 22, 7,058/7,058 (on Node 26, three expectations were corrected and the related 41/41 passed). The user completed Campaign 1-1 to 1-6 in real play (November 29, 2026). M4 user checks, M5 physical display/listening checks, mod conformance once DN and CP are implemented, and reproduction evidence for 14 bugs remain. |

**Tutorial step instructions are required in all three projects.** cpppj (1371–1372) and webpj (E1386–E1389) have implemented and verified the allowed scope. dotnetpj still has four unfinished tasks (DN-TUT-1–4): conditions/text, display, progression/lifetime, and verification/distribution. [Shared contract](docs/tutorial-objectives-porting-20261127.md), [cpppj handover](LEFT_JOBS.md), [dotnetpj handover](LEFT_JOBS.dotnetpj.md), [webpj handover](LEFT_JOBS.webpj.md).

Follow-ups since November 28 are tracked the same way. The Tutorial6 crossbow price variable, blocking difficulty changes during missions and re-evaluating a stationary construction cursor are in all three projects (CP 1382–1383, DN 1.215, WB E1486–E1487), and dotnetpj and webpj also close the F3 chat window while keeping the typed text. The AGENTS.md resolution change for phases 4 and 8 (up to 1280 wide per aspect ratio; FSR output at 1920, 2560 and 3840 wide) is in cpppj 1384 and webpj E1488 (without FSR on the web), and cpppj 1389 turns FSR on and off automatically according to the selected resolution; dotnetpj has only part of the policy (1.229), with DN-RES-1–4 remaining. The CP1386 production-grid fix was aligned in dotnetpj 1.230 and webpj E1491–E1492. The Skirmish selection icons (CP1387) are in webpj E1489; dotnetpj will apply them with its phase 12 work. [Resolution policy](docs/resolution-policy-1280-20261128.md), [user follow-ups](docs/game-user-followups-20261128.md), [CP1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md).

Three user decisions of November 29 are also shared requirements. ① **Output frames:** the numeric FPS cap choice is replaced by two options, Basic (the original 10.78 per-target output; the default) and Enhanced (twice the frames of every dynamic output through interpolation). cpppj 1390 with distribution 1391 and webpj E1503 (Basic only; Enhanced locked) are done; dotnetpj DN-FR-1–4 remain. ② **Six languages:** German, French and Spanish join English, Korean and Japanese. The original German translation is reused; the original French and Spanish files turned out to be test data, so those were newly translated (machine translation followed by terminology corrections; native-speaker review is left to the user). cpppj 1392–1394 and webpj E1504 are done; dotnetpj DN-LANG-1–4 remain. ③ **Modding:** after dotnetpj, cpppj will also expose webpj's shared mod API v0.1.0 through QuickJS (CP-MOD-1–5 and DN MOD-2–5 are not implemented yet). [Output-frame contract](LEFT_JOBS.md#output-frame-quality), [six languages](docs/language-expansion-20261129.md), [cpppj modding plan](docs/exe/cpp-modding-plan-20261129.md).

## Latest C++ reconstruction status (cpppj)

- **Missions and controls:** 6 Early Missions, 9 Priest Training missions, 16 campaign missions and 3 demos, plus Edit/scenario editing and Skirmish. Original-style construction, production, harvesting/transport, combat/rituals, AI, HUD, menus, chat, context menus and edge scrolling are connected, with arrow-key camera movement added.
- **Tutorial instructions, 1371–1372:** 40 stages and 39 keys across six official missions, in English/Korean/Japanese, read the actual gate without changing progression. Lower-right text has no background, hides/restores around windows and menus, and is cleared on restart, transitions and leaving. All 22 focused tests and 19 real GUI paths passed with exit code 0. [Conditions](docs/exe/cpp-tutorial-objectives-1371-20261127.md), [implementation/screens](docs/exe/cpp-tutorial-objective-display-1372-20261127.md).
- **Languages:** English, Korean, Japanese, German, French and Spanish can be selected and saved in Options. Korean uses external Galmuri11 and Japanese uses external Noto Sans JP; German, French and Spanish use the accented glyphs already present in the original bitmap fonts. Japanese UI, 43 official text files and 128 help topics passed gate 1362, and unit 1393 added 129 official text files for the three European languages; each translation table has 579 keys. German reuses the original translation, while French and Spanish were newly translated. Human language review and physical IME/clipboard checks remain. [Six-language evidence](docs/language-expansion-20261129.md).
- **LAN, 1364–1380:** real processes verified lobby/battle start, clocks, server takeover, temples/golems, workshops/bridges and existing-ID restart recovery. The latest run matched 7,305 shared objects, 51 locally derived surfaces and SP; all three processes exited 0. **The user's decision preserves the original scope: no new-ID joining during a battle.** Official-server access and retired client verification remain disabled. [Bot guide](docs/testing/cpp-lan-opponent-guide.md), [latest verification](docs/exe/cpp-original-lan-scope-1380-20261127.md).
- **User data and settings:** settings, progress, custom maps and logs are stored under `%USERPROFILE%\Saved Games\Netstorm\`. Includes scrolling Edit lists, default `.english` creation, scenario editing and confirmation-based Reset All for settings/progress.
- **Display and devices:** since 1384 the default maximum is 1280×720/800/960/1024 depending on the aspect ratio; where FSR 1.0 is available, outputs 1920, 2560 and 3840 wide in four aspect ratios are upscaled from a 1280-wide input of the same ratio. Since 1389 FSR turns on automatically when a supported resolution is selected and off when returning to 1280 or below; there is no separate FSR toggle (old 1366/1600 and unsupported FSR settings are restored automatically). Optional AA and MCP input/PNG/audio-video capture are available. Difficulty, Skirmish and the QuickJS-ng engine are implemented. [Automatic FSR](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md).
- **Output frames, 1390:** the Frame Rate 60/75/120 choice is replaced by **Basic** (the original 10.78 per-target output; the default) and **Enhanced** (interpolating the finished screen to double the frames of every dynamic output). Enhanced keeps logic updates, random numbers, attack resolution and playback speed identical to Basic. 439 related tests and reference state/screen comparisons passed; visual and listening checks on physical displays remain. [1390](docs/exe/cpp-frame-output-1390-20261129.md).
- **Presentation and logs:** includes 11.01 Patch Credits, HJOW/AI attribution and Copyright 2026 HJOW. Unit 1377 added display details and Regular SID/TYPE/frame/event context to user log files; 18/18 tests passed. [Log evidence](docs/exe/cpp-error-context-1377-20261127.md).
- **User requests 1382–1387:** stationary construction cursors re-evaluate energy and space (1382); Tutorial6 exposes the actual windArcher cost (550 in the current data) as `global.crossbowCost`, and Difficulty can no longer be changed during a mission (1383; the main Options menu keeps it); the 1280 resolution policy (1384); a production grid whose parent was deleted no longer deletes an already returned Form number when the panel closes (1386, an intentional difference from the original); and the Skirmish choices for AI count, difficulty, alliance and banned units use the same selection icons as Options (1387). [1382](docs/exe/cpp-stationary-placement-1382-20261128.md), [1383](docs/game-user-followups-20261128.md), [1384](docs/resolution-policy-1280-20261128.md), [1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md), [1387](docs/exe/cpp-skirmish-selection-icon-1387-20261129.md).
- **Latest distribution, 1394:** product 1393, 1,618 entries. Static checks covered CRC/source hashes and the six-language translations, fonts and licenses; the package extracted to a Korean-named path ran menus/help in the three new languages, six save/restart passes and `--help`/`--quickjs-selftest` with exit code 0, and the installed files and protected originals were unchanged afterwards. [Distribution evidence](docs/language-expansion-20261129.md).

The remaining cpppj implementation is phase 14 modding, CP-MOD-1–5 (adopting the shared contract → QuickJS mod runtime lifetime → module loader and host shim → game API bindings → management, LAN and distribution); it has not started. Otherwise only explicit user checks, missing reproduction details and deferred work remain. The [cpppj handover](LEFT_JOBS.md) records all 34 known-bug decisions, CD 10.72 deferred after its menus and Korean sharpness D8. Full gates, focused tests, runtime checks and human review are separate; full original parity is not declared complete.

## Latest C# + MonoGame status (dotnetpj)

The literal host `Netstorm.Game` uses `Netstorm.Client` for the 8-bit logical buffer, Gump UI and world session; MonoGame supplies windows, input, audio and presentation. R4 session assembly is 2/8 and R5 world display is 2/5. Units 1.080–1.229 connected the minimap (difference reduced from 6,000 pixels to 1), GumpForm/production HUD, general object and effect drawing (kinds 0 and 3), object information menus, State UI/Uber, audio/music/options and Scene follow-ups A–G, and applied the user follow-ups (price/difficulty/F3/stationary cursor, 1.215) and part of the 1280 resolution policy (1.229). Units 1.230–1.274 added the CP1386 production-grid alignment (1.230), State cleanup and save devices, the title screen and the English/German intro videos (Smacker decoder) with the default boot path, and the Editor/Fort file install and load path (Subscriber, CoreData/Deck/Territory, World factory, EditorPlayers). Work has been paused at the user's request since 1.274 on November 29, 2026.

On resumption the order is H-1a–g (real file selection/save devices → name and owner sharing → new Fort data → checkpoints → the automatic State parent and Guide loading → cleanup) → H-2 the State7 start body → H-3 replacing the direct entry → R5-4c3c remaining minimap pixel and transition lifetime → R5-4c4 inventory/shared HUD → R5-4d UberRoot panels → R5-3 per-type drawing → R5-5 edge scrolling/34-route L4a → R6 rules/input. Tutorial instructions DN-TUT-1–4, resolution/automatic FSR DN-RES-1–4, output frames DN-FR-1–4, six languages DN-LANG-1–4, modding MOD-2–5, CP LAN fixes DN-MP-02–08, first-run behavior, on-screen Galmuri11 and the window icon check remain. Mission-start parity is still 0/34 and the game remains unplayable; CP verification does not count as DN completion. The last verified distribution ZIP is from 1.251 (with the English and German intros); later units have not been packaged yet. [DN handover](LEFT_JOBS.dotnetpj.md).

## Latest HTML + JavaScript status (webpj)

After “click to start”, the browser runs 31 missions, demos and Skirmish, with menus/chat, English/Korean/Japanese/German/French/Spanish scripts, Galmuri11, Reset All, localStorage progress and settings/progress JSON copy and import. Logical screens go up to 1280×720/800/960/1024 depending on the aspect ratio, and larger windows only scale the CSS/DPR presentation (E1488). The output-frame option in Options offers only the original-based Basic mode, with Enhanced locked (E1503). WebMCP verified real input, PNG and audio-inclusive WebM/downloads in supported Chromium; ordinary play in unsupported browsers was also checked. Edit, User Made Campaigns, multiplayer, the CD intro, resolution/fullscreen settings, FSR and Quit are outside the web scope.

After the E1381–E1488 HUD/State lifetime, tutorial instructions, display performance/high DPI, Japanese, Outposts, shared mod API/management and user follow-ups, E1489 restored the Skirmish selection icons, E1490–E1492 completed the CP1384 menu review and CP1386 production-grid reproduction/fix, E1503 added the Basic/Enhanced output-frame option with Enhanced locked, and E1504 added German, French and Spanish (129 official text files and 579 keys per language; the first briefing of all 31 missions, 93 entries in total, and F1 help were checked at three aspect ratios). The latest full regression is E1504 on Node 22, 7,058/7,058; on Node 26, E1503 passed 7,048/7,048, and E1504 then corrected three expectations and passed the related 41/41.

The E1499 test-only tool supports 1,000,000 starting SP for the ally, Hard difficulty with a further 0.1 cycle multiplier for allied AI, and Easy difficulty with a further 10 multiplier for enemies. It does not change starting funds or rules in the released game. In automated tests both 1-3 and 1-4 ran for 60,000 frames without game errors but did not win; the user then played Campaign 1-1 to 1-6 to completion (all enemy priests sacrificed, mission-complete message shown) on November 29, 2026. The general reconstruction goal is waiting for an instruction to resume. Remaining work comprises recording the port-map review of the two CP1390 display rows (`ClientTitleBitmaps.cpp`, `Screen.cpp`), user verification of Campaigns 2 and 3, Priest Training and later tutorial objectives, and of the Korean and three new-language text (M4), Basic-mode display at physical 60/120 Hz, monitor moves, OS scaling, widescreen combat and listening checks (M5), mod conformance once DN and CP are implemented, and reproduction evidence for 14 known bugs. [WB handover](LEFT_JOBS.webpj.md), [final observations/pause](docs/webpj-supported-autoplay-pause-20261129.md), [WebMCP](docs/webpj-webmcp-20261126.md), [shared mod API](docs/netstorm-common-mod-api-v0-20261128.md), [six languages](docs/webpj-six-languages-20261129.md), [output frames](docs/webpj-frame-output-basic-20261129.md).

# Project layout and development goals

`cpppj` proceeds in this order: **① version 10.78 single-player reconstruction → ② stable operation on Windows 10/11 (including the DirectDraw error fix) → ③ TCP/IP local-network multiplayer and Outposts → ④–⑮ additional requirements**. The additional requirements are:

- **Phase 4:** local MCP (all in-game controls, screen capture and recording with sound, for analysis while developing dotnetpj) and wide (16:9) resolutions up to 1280×720, with heights of 800, 960 or 1024 depending on the aspect ratio (no graphics scaling needed)
- **Phase 5:** move settings and campaign progress to the user's home folder (`Saved Games\Netstorm\Saves\`), and move every file and folder the game creates automatically under `Saved Games\Netstorm\` so that the game works even when installed where files cannot be written without administrator rights. Custom maps are loaded from both the existing folder and `Saved Games\Netstorm\CustomMaps\` (new maps from Edit are saved to the latter), and the Edit map list gains scrolling with no display-count limit.
- **Phase 6:** Korean support
- **Phase 7:** a common structure for error/exception handling and logging. A detailed log from just before an abnormal exit is written to `Saved Games\Netstorm\logs\yyyyMMddHHmmss.log`.
- **Phase 8:** anti-aliasing and FSR 1.0 in Main Menu → Options (off by default). Where FSR is supported, 1920×1080, 2560×1440 and 3840×2160 can be selected; FSR is then turned on automatically and an effective 1280×720 image is upscaled to the target resolution.
- **Phase 9:** a dedicated Edit UI for editing not only maps and placed elements but the scenario itself (the player's starting funds and tech, enemy composition, alliances and so on), plus automatic creation of a default `.english` file for new maps (fixing the exit that occurs when entering Test Battle without an `.english` file)
- **Phase 10:** verifying and fixing the bugs known in the original 10.78
- **Phase 11:** difficulty (Easy, Normal, Hard). On Easy the enemy AI's bridge-building and unit-production cycle is four times longer and it produces half as many resource gatherers; on Hard the cycle is twice as fast.
- **Phase 12:** Skirmish mode: play against any number of AIs on randomly placed islands as in multiplayer, choosing each AI's difficulty and alliance and the banned units.
- **Phase 13:** other languages (Japanese)
- **Phase 14:** embedding the QuickJS engine (how far to integrate it is decided later)
- **Phase 15:** settings reset. A Reset All entry at the bottom of Options asks for confirmation once more, then resets all settings including `options.cfg` and the game progress, and quits the game.

`cpppj` has closed implementation of phases 1–15 for 10.78 (phase 14 covers the engine only; the modding work CP-MOD-1–5 added by the user's decision of November 29 has not started). Phase 13 began with the Japanese UI, all 43 official text files and 128 help topics (through 1362) and, by the user's decision, was extended to German, French and Spanish (1392–1394); the 60/120-frame goal was replaced by the Basic/Enhanced output-frame modes (1390). Phases 4 and 8 were reworked in 1384 to follow the November 28 AGENTS.md resolution change. Natural playthroughs, full parity, physical LAN and other environments remain user checks. It targets Windows x86-64 with Windows 11 ARM considered; official-server access stays disabled. CD 10.72 remains deferred after its menus.

`dotnetpj` uses C# and MonoGame. It began by moving the parts verified by `cpppj` into the existing clone piece by piece (the October 16 porting plan), but because much of the existing implementation differs from the original, the plan was redone on October 28. The former approximate executable was removed on November 22 and the sole `Netstorm.Game` runtime uses `Netstorm.Client` that carries over cpppj's structure (8-bit screen, Gump UI, world session), with the cpppj executable serving as the comparison reference for identical inputs. On November 15, 2026 the remaining work was reorganized, by comparison against the entire cpppj source, into checklists for stages R4–R11. Matching the original behavior comes first; cpppj's phase 4–15 goals are then added as later requirements. For phase 14, by the user's decision of November 23, it will offer the same shared mod API as webpj on top of QuickJS; only the contract (MOD-1) is settled so far. The Windows executable is named `Netstorm.exe`. GUI Linux support (saving under `$HOME/.netstorm/`) and multiplayer have lower priority. Final requirements include fullscreen, 16:9/16:10/4:3 aspect ratios, fullscreen edge scrolling, and six languages starting with English and Korean. Animation first targets the original cadence; the Basic/Enhanced output-frame modes from the user's decision of November 29 follow.

`webpj` uses HTML and JavaScript. Aiming at the original behavior, it ports the single-player scope of `cpppj` file by file: a pinned cpppj baseline is ported first and later changes are judged and re-synced separately. Custom maps (Edit), User Made Campaigns, multiplayer and features that do not fit the web (quitting the game, resolution and fullscreen settings, and so on) are excluded, and required assets are copied into `webpj/www/`. Of cpppj's phase 4–15 goals, those that apply to the web are later requirements (phase 4 as WebMCP, phase 5 with localStorage, phase 7 as browser console output, phase 15 reloading instead of quitting, and including phase 12 Skirmish); phases 8 and 9 are excluded. Phase 14 does not embed QuickJS because the browser already runs JavaScript; by the user's decision of November 23, webpj instead provides the reference implementation of the shared mod API used with dotnetpj and cpppj. For output frames it uses only the original-based Basic mode and keeps Enhanced locked.

| Path | Purpose |
| --- | --- |
| `cpppj/` | C++20/Win32 reconstruction and tests (main line) |
| `dotnetpj/` | C#/MonoGame DesktopGL clone and tests |
| `webpj/` | HTML + JavaScript web clone (`www/`), static web server, tests and asset preparation tools |
| `assets/game-data/` | Clone graphics, maps, missions, music and sound effects |
| `assets/lang/` | Shared translations (Korean, Japanese, German, French and Spanish translation tables and mission/help text). Used by cpppj and webpj; dotnetpj will adopt them later. |
| `fonts/` | Galmuri11 for Korean and Noto Sans fonts for other languages. dotnetpj packages external Galmuri11 files; screen wiring is pending. |
| `docs/` | Analysis evidence, reconstruction, build, gameplay and verification notes |
| `tools/`, `analyzeManager/` | Static analysis, original-game observation and verification tools |
| `originals/`, `originalCD/` | Original version 10.78 and CD version 10.72 analysis material |
| `original1037/`, `originalPatches/` | Original version 10.37 comparison material and the 10.37 → 10.62 patch (NSP1062) |
| `extracted/` | Refined decompilation output and raw build/test logs. Not in Git, so present only on the PC that produced it. |
| `screenShots/`, `playingVideos/`, `originalFanGame/` | Screenshot, recording and fan-game references. Large recordings and fan-game code are excluded from Git and may be absent on a given PC. |

Korean building and unit names follow the [shared naming policy](docs/korean-unit-names.md). Priest, Temple, Bridge, Thrower, Geyser, Altar, Residence and Empty may be translated; other names use Korean phonetic spellings, including Workshop → 워크샾 and Generator → 제네레이터. cpppj's translation table (`xlat.korean`, 579 entries) and dotnetpj's menus and unit titles (the shared 55-entry table) use the same names. cpppj and webpj have translated their menus, help and mission scripts into Korean (a full human review of the text is left to the user); the Korean screens of dotnetpj's new path are wired up in R8 phase 6.

Read [AGENTS.md](AGENTS.md) and each project's handover ([cpppj/shared](LEFT_JOBS.md), [dotnetpj](LEFT_JOBS.dotnetpj.md), [webpj](LEFT_JOBS.webpj.md)) before working. Original-game and separate-window execution follows the [execution-confirmation rules](docs/execution-confirmation.md). Original analysis files are protected; changes to clone data belong in `assets/game-data/`.

# Preparing the development environment

The root preparation scripts let you select tools to install or inspect the current environment. To check without installing:

```powershell
powershell -ExecutionPolicy Bypass -File .\PREPARE.ps1 -CheckOnly
```

```sh
bash ./PREPARE.sh --check-only
```

Omit `-CheckOnly` or `--check-only` to open tool selection and installation. REA is optional and unselected by default, and uses an existing Node.js/npm installation. Preparing Ghidra and REA together connects `GHIDRA_INSTALL_DIR`. None of the three builds requires running the original game or installing REA.

# C++ build and run (cpppj, main line)

You need Windows 10/11, CMake 3.21 or later, and a C++20 compiler (Visual Studio 2022 or later, or the C++ tools in Build Tools). This build uses the Win32 API directly and is Windows only. Run from the repository root:

Run this script to choose **game / combined tests / everything** from a menu. An empty answer cancels.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1
```

| Choice | Arguments to append | What gets compiled |
| --- | --- | --- |
| Game (recommended) | `-Mode Game` | Game executable and required shared code; no test sources |
| Combined tests | `-Mode Tests` | `netstorm_tests`, required shared code and helpers; skips duplicate compilation in separate focused test targets |
| Everything | `-Mode All` | The existing full build: game, combined tests, every focused test target and helper |

For example, build just the game or a single focused test target with the following commands. Builds are incremental. The script compiles without launching the game or running tests.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1 -Mode Game
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1 -Mode Tests -TestTarget netstorm_editor_file_ring_tests
```

Defaults are Release and four parallel jobs. Use `-Configuration Debug`, `-Jobs 2` or `-BuildDirectory cpppj/build-other` to change them; `-DryRun` only prints commands. To skip the menu, use `-Mode Tests` for combined tests or `-Mode All` for the existing full build.

Equivalent direct CMake commands follow. **Tests default to OFF in a new build directory.** An existing cached ON value is preserved unless explicitly changed.

```powershell
# Game only
cmake -S cpppj -B cpppj/build -DCMAKE_BUILD_TYPE=Release -DNETSTORM_BUILD_TESTS=OFF
cmake --build cpppj/build --config Release --target NetstormCpp --parallel 4
# Combined tests only (also compiles required shared code)
cmake -S cpppj -B cpppj/build -DCMAKE_BUILD_TYPE=Release -DNETSTORM_BUILD_TESTS=ON
cmake --build cpppj/build --config Release --target netstorm_tests --parallel 4
# Existing full build (after configuring with tests ON, omit the target)
cmake -S cpppj -B cpppj/build -DCMAKE_BUILD_TYPE=Release -DNETSTORM_BUILD_TESTS=ON
cmake --build cpppj/build --config Release --parallel 4
# Optionally run combined tests separately from compilation
ctest --test-dir cpppj/build --build-config Release --output-on-failure
```

Run CTest after building the combined tests. See the [handover](LEFT_JOBS.md) for the distinction between each unit's focused checks and full-suite results. With the Visual Studio generator, the game executable is `cpppj/build/bin/Release/Netstorm.exe`. Open the reconstruction's main menu in windowed mode with the command below. Choosing Campaign in the main menu and then the first mission of chapter 1, **The War Begins**, starts Campaign 1-1.

```powershell
.\cpppj\build\bin\Release\Netstorm.exe --run originals --window
```

`--run <game-data folder>` runs the C++ reconstruction (it does not run the original game). Adding `--mission <mission key>` skips the menu and opens that mission's briefing (for example, `--mission Tutorial1`; Campaign 1-1 is `--mission TheWarBegins`). `--view fonts`, `--view types`, and `--view TEST01` open font, type and mission inspection scenes. Running without arguments opens the GUI main menu; `--help` prints build information and the available options. Choose a language in Options > Language or start with `--set currentLanguage=korean` (or `japanese`, `german`, `french`, `spanish`). Adding `--mcp` runs the game as a local MCP server (stdio); see the [MCP record](docs/exe/cpp-mcp-server-20261106.md) for registration and the tool list. Live construction, production, bridges, harvesting/transport, combat and automatic execution of the shared strategy AI are connected, while natural playthroughs of every mission and full original-parity verification are left for user verification. See [C++ build](docs/cpp-build.md) for build instructions and the [handover](LEFT_JOBS.md) for current integration status.

## Building and running the distributable archive

Use the script below to create a distributable archive containing the executables, Visual C++ runtime, game data, Korean/Japanese/German/French/Spanish translations, external fonts/licenses, QuickJS/FSR licenses and launchers. Omitting the output path prompts for one; an empty answer cancels. See [C++ build, section 7](docs/cpp-build.md) for layout and options.

On the receiving PC, extract the archive and run `Netstorm.exe`, `Netstorm-SavedMode.bat` (saved display mode) or `Netstorm.bat` (forced windowed mode). Settings, progress and captures are written under `%USERPROFILE%\Saved Games\Netstorm\`, allowing a read-only install folder. Use Reset All in Options to reset settings/progress.

The latest ZIP, unit 1394, contains product 1393 and 1,618 entries. Static checks of CRC/source hashes and the six-language translations, fonts and licenses passed, and the package extracted to a Korean-named path ran menus/help in the three new languages and six save/restart passes with the distribution files unchanged afterwards. The full 34-route gate 1327 remains evidence for its product 1326; Windows 11 and other physical environments still need user checks. [Latest distribution evidence](docs/language-expansion-20261129.md).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File cpppj\package-cpppj.ps1 D:\dist\NetstormReborn-cpppj.zip
```

# C# + MonoGame clone build and run (dotnetpj, in development)

Run the commands below from the project root (`NetstormReborn`). The game is written in C# with MonoGame DesktopGL, and the target framework is `net10.0`. The executable project is `Netstorm.Game` (output `Netstorm.exe`); it currently runs up to the menus and development mission loading, and world gameplay is not available yet.

Windows builds also require CMake 3.21 or later and the Visual Studio 2022 or Build Tools C++ tools alongside the .NET 10 SDK. The existing upstream Smacker C decoder is automatically built as a separate, replaceable `NetstormSmacker.dll`; publishing includes its corresponding source and LGPL license. Players do not need CMake or a compiler. See the [DN 1.247 record](docs/dotnet-canon-1247-20261129.md) for manual decoder builds and verification scope.

Builds, publishing and ZIP packages include the English and German intros. The `englishintro2x.smk` and `germanintro2x.smk` files are read from `assets/game-data/MOVIE` or the protected CD directory `originalCD/MOVIE`. To use another source, pass `-p:MovieSourceDirectory="D:\NetstormMedia"` to `dotnet build`, or `-MovieSourceDirectory "D:\NetstormMedia"` to the packaging script. A supplied `-PublishDir` must already contain both movies and the decoder source and license.

## Prerequisites

- Install the **.NET 10 SDK** and check it with `dotnet --version`. `dotnetpj/global.json` accepts the latest feature band of the .NET 10 SDK, 10.0.100 or later.
- The first build or publish needs an internet connection to download NuGet packages and the runtime for the target OS.
- Check out `assets/game-data/`, the regular and bold Galmuri11 TTFs and `fonts/Galmuri11-LICENSE.txt` together with the repository. The data and fonts are copied to build and publish output automatically.
- The current run/verification target is **Windows 10/11 x64**; GUI Linux support has lower priority. A graphics driver with OpenGL support is required.

The dotnetpj build, tests and runtime use the separate `assets/game-data/` and do not require the original executable. Keep `originals/` separately as protected analysis material. For the layout of the assets and the migration record, see [Clone game data](assets/README.md).

## Development build and run

```sh
dotnet restore dotnetpj/Netstorm.sln
dotnet build dotnetpj/Netstorm.sln -c Release --no-restore
dotnet test dotnetpj/Netstorm.sln -c Release --no-build
dotnet run --project dotnetpj/src/Netstorm.Game -c Release --no-build -- --window --set "currentLanguage=english"
```

Use `--set "currentLanguage=english"` for the current English path. Since 1.228 the OS language is detected before settings load, but Korean screen wiring is still pending; external Galmuri11 files are packaged. Since 1.041, settings and progress are written to `Saves/options.cfg` under the user root (`%USERPROFILE%\Saved Games\Netstorm\Saves\` on Windows, `$HOME/.netstorm/Saves/` on Linux); the install folder is only read. Build output goes to `dotnetpj/src/Netstorm.Game/bin/Release/net10.0/`. A normal build produces an executable for the OS it was built on; to build binaries for another OS, use the `-r` option shown below.

## Distributable binaries with the runtime included

Run `dotnet publish` on the game project. The following commands work in both Windows PowerShell and a Linux shell, and you can build the Windows exe on Linux as well.

```sh
dotnet publish dotnetpj/src/Netstorm.Game/Netstorm.Game.csproj -c Release -r win-x64 --self-contained true -o dist/win-x64
```

| Target | Output folder | Executable |
| --- | --- | --- |
| Windows 10/11 x64 | `dist/win-x64/` | `Netstorm.exe` |

`--self-contained true` bundles the .NET runtime, so the PC that runs the game does not need the .NET SDK or runtime installed. The SDL2 and OpenAL native libraries, `fonts/`, and `game-data/` are also included in the output. The executable uses the DLLs, runtime files, font, and game data generated alongside it, so **distribute the whole output folder**. The OS environment, such as the graphics driver and a GUI on Linux, is still required separately.

If the .NET 10 runtime is already installed on the PC that will run the game, you can make a smaller package. Change `--self-contained true` to `--self-contained false` in the commands above, and use a separate output folder such as `dist/win-x64-fdd` or `dist/linux-x64-fdd`.

Create the distributable zip with the script below. If you omit the output path it prompts for one, and an empty answer cancels. By default the receiving PC must have the .NET 10 runtime installed; add `-SelfContained` to bundle the runtime. It publishes to a temporary folder, so nothing is left in `dist/`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File dotnetpj\package-dotnetpj.ps1 D:\dist\NetstormReborn-dotnetpj.zip
```

## Bundled game data and running the binaries

On build and publish, `assets/game-data/` is **copied automatically to `game-data/`**. The current Windows distribution layout is:

```text
dist/win-x64/
  Netstorm.exe
  Netstorm.dll
  ... (DLLs, runtime, and configuration files generated alongside)
  fonts/
    Galmuri11Bitmap-Regular-2.40.4.ttf
    Galmuri11Bitmap-Bold-2.40.4.ttf
    Galmuri11-LICENSE.txt
  game-data/
    netstorm.tarc
    d/
    music/
    sound/
```

Run in Windows PowerShell:

```powershell
.\dist\win-x64\Netstorm.exe --window --set "currentLanguage=english"
```

Run on Linux (not verified before the R10 Linux stage):

```sh
chmod +x dist/linux-x64/Netstorm
./dist/linux-x64/Netstorm --window --set "currentLanguage=english"
```

A normal run finds the bundled data automatically. To use data from another location for development or verification, set `NETSTORM_DATA` to the **absolute path of the folder that contains `netstorm.tarc`**. The search order is a valid `NETSTORM_DATA`, then `game-data/` or `assets/game-data/` in the executable folder, the working folder, and their parent folders.

```powershell
$env:NETSTORM_DATA = "D:\Games\NetstormReborn\game-data"
.\dist\win-x64\Netstorm.exe --window --set "currentLanguage=english"
```

```sh
NETSTORM_DATA="/absolute/path/game-data" ./dist/linux-x64/Netstorm --window --set "currentLanguage=english"
```

# Running the web clone (HTML + JavaScript)

Use Node.js 22.13+ within the 22.x line, or Node.js 24+. Install build and test dependencies with `npm --prefix webpj ci`. The required assets are committed in `webpj/www/data/`. From the repository root, start the static web server and open `http://localhost:9803/` in a browser:

```sh
npm --prefix webpj start
```

Run ESLint with `npm --prefix webpj run lint`, production builds with `npm --prefix webpj run build`, and development builds with `npm --prefix webpj run build:dev`. Before generating output, webpack waits for the full ESLint check; errors or warnings stop the build and preserve the existing bundle. Automatic regeneration and direct webpack calls use the same check. See the [configuration and existing-code exception policy](docs/webpj-eslint-20261127.md).

Choose and save English, Korean, Japanese, German, French or Spanish in Options ▸ Language. Japanese fonts use Google Fonts CDN; failed loading falls back to English. German, French and Spanish use the original bitmap glyphs, so they need no extra fonts or external access ([six languages](docs/webpj-six-languages-20261129.md)). See [Japanese support and validation](docs/webpj-japanese-browser-support-20261127.md) and [external access](docs/webpj-external-access-20261105.md#9-일본어-google-fonts-경계-2026-11-27-wb04-e1412). Options also has mod management (shared mod API v0.1.0, off by default) and rows to copy and import settings/progress as JSON ([mod usage](docs/webpj-mod-options-20261128.md), [JSON](docs/game-user-followups-20261128.md)).

Run the automated tests with `npm --prefix webpj test`. If the original data in `assets/game-data/` changes, rebuild `webpj/www/data/` with `npm --prefix webpj run prepare-assets` and check the copies with `npm --prefix webpj run check-assets`. For development you can combine the URL parameters `?lang=ko` (Korean), `?lang=ja` (Japanese), `?lang=de`, `?lang=fr` or `?lang=es`, `?mute` (no sound) and `?aspect=16:9` (aspect ratio); `?map=savetheisland` opens a development view that shows only the terrain, without game rules.

# Key documents

- [C++/shared handover](LEFT_JOBS.md) / [C# handover](LEFT_JOBS.dotnetpj.md) / [web handover](LEFT_JOBS.webpj.md): current state and upcoming work. Detailed history of earlier units is in [LEFT_JOBS.old.md](LEFT_JOBS.old.md) (cpppj/shared), [LEFT_JOBS.dotnetpj.old.md](LEFT_JOBS.dotnetpj.old.md) (dotnetpj) and [LEFT_JOBS.webpj.old.md](LEFT_JOBS.webpj.old.md) (webpj).
- [cpppj M8 final distribution gate report](docs/exe/cpp-m8-final-gate-1327-20261122.md): build, ZIP, distribution run and external-access audit results for product 1326 (the earlier product 1310 gate is in the [1311 report](docs/exe/cpp-m8-final-gate-1310-20261114.md))
- [Resolution policy](docs/resolution-policy-1280-20261128.md): the shared rules for the AGENTS.md phase 4/8 change (1280-wide cap per aspect ratio and FSR outputs) and the cpppj 1384 evidence
- [Shared mod API v0](docs/netstorm-common-mod-api-v0-20261128.md): the phase 14 modding contract implemented first by webpj and to be followed by dotnetpj and cpppj through QuickJS ([cpppj plan](docs/exe/cpp-modding-plan-20261129.md))
- [Six-language expansion](docs/language-expansion-20261129.md): findings on the original CD/10.78 translations, the shared German/French/Spanish translation assets and the cpppj 1392–1394 evidence
- `tools/port_inventory.py`: a tool that tallies, per area, how much of the cpppj source remains to be ported to dotnetpj and webpj (`python -X utf8 tools/port_inventory.py`). It regenerates the per-stage remaining-work tables in the two handovers.
- [TODO.md](TODO.md): the goal prompts for cpppj and dotnetpj (instructions to carry each handover's work through to the end, and which tests to skip)
- [C++ roadmap](docs/cpp-roadmap.md) / [playable reconstruction plan](docs/cpp-playable-plan.md): development stages and reconstruction plans
- [cpppj → dotnetpj porting plan](docs/dotnet-cpp-port-plan-20261016.md): porting units (W numbers) and the evidence list. The current order (R0–R11) and stage checklists in section 1 of the [dotnetpj handover](LEFT_JOBS.dotnetpj.md) take precedence.
- [Clone game data](assets/README.md): asset layout, provenance and build inclusion
- [Original-game/separate-window execution rules](docs/execution-confirmation.md): execution conditions for AI work

# License

MIT License
Copyright (c) 2026 HJOW
