Netstorm - Reborn
-------------------------------------------------------------------------

[한국어](README.md) | **English**

# Overview
This project uses AI to revive    
Netstorm - Islands at War,    
a game developed by Activision in 1997 and abandoned long ago.
    
    
The first priority is for the game to run without bugs on Windows 10 and 11 while offering an experience nearly identical to the original.
    
     
The revival work is split into four subprojects.
- cpppj - Developed in C++. Since the original game is believed to have been written in C++ as well, it follows the original game as closely as possible. Windows only.
- dotnetpj - Developed in C# with MonoGame. Ports the game to the .NET platform using the source code obtained through cpppj, supporting a variety of platforms.
- webpj - Developed in HTML/JavaScript so the campaigns can be enjoyed conveniently on the web. It supports every platform with a web browser, but some features will not be implemented.
- elecpj - Developed with Electron, using webpj's source.
    
Play webpj right now ! [https://shuttingstars.pages.dev/etc/netstorm/](https://shuttingstars.pages.dev/etc/netstorm/)

# Current development status

**As of 2026-12-17.** Progress is summarized by the two criteria in AGENTS.md: whether the game runs and can be played, and how closely it matches the original. Per-unit implementation and verification records and the details of the remaining work are in the handoff documents ([cpppj and shared](LEFT_JOBS.md), [dotnetpj](LEFT_JOBS.dotnetpj.md), [webpj and elecpj](LEFT_JOBS.webpj.md)) and the unit documents under `docs/`.

| Project | Running and playing | Parity with the original |
| --- | --- | --- |
| **cpppj** — C++ reconstruction (main line) | **Playable.** Supports the 31 single-player missions (6 Early Missions, 9 Priest Training, 16 campaign) and 3 demos, Edit with scenario editing, Skirmish, and TCP/IP local multiplayer (including Outposts). Every AGENTS.md requirement from stage 1 to 15 and the later user requests are implemented. | Reconstructed from a decompilation of the original 10.78 and verified against observations of the original running. Natural playthroughs, full screen/audio parity and real LAN play are at the user-confirmation stage. Intentional differences approved by the user (such as the AI's energy recheck right before placement and at least two production deck columns when there are many units) are recorded separately in the handoff document. |
| **dotnetpj** — C# + MonoGame | **Not playable yet.** The title, intro videos, main menu, Options, the Edit list with map open/save, mission loading and login, the multiplayer waiting map (metamap) and part of the LAN connection are wired up. Inside missions the enemy AI runs every frame, and the top in-game menu (every sub-command used in single missions), ESC, arrow-key camera, selection shortcuts, help (F1), the knowledge screen, mission win/loss, a priest building a temple through the world object menu (right-click), Tutorial 1–6 hint progression with the next-step condition display (including mission end, re-entry and window resizing), Korean glyph output (Galmuri11) with Korean mission text and screens, placement of building-type units in campaign forts, the final mission-loading step with production panel updates, and handling of carrier-unit move and salvage commands are connected, much of it confirmed in a real window. The remaining gameplay rules such as combat and audio, and matching the production deck display, remain. | Ports the cpppj structure (8-bit screen, Gump UI, world session) as is and uses the cpppj executable as the comparison reference. The 12 menu scenes match cpppj; mission start states match in 0 of 34 paths. |
| **webpj** — HTML + JavaScript | **Playable in the browser.** The 31 missions, demos and Skirmish can be [played right now](https://shuttingstars.pages.dev/etc/netstorm/). The user has personally finished campaigns 1-1 to 3-1, 3-3 and 3-4 and eight Priest Training stages (all but "Secret"). | Everything in the fixed cpppj baseline has been ported, and the menu, tutorial and campaign checkpoint screens match cpppj to the pixel. Edit, multiplayer, quitting the game and resolution settings are outside the web scope. |
| **elecpj** — Electron | **In development (created 2026-12-01).** In a desktop window that runs webpj's game source as is, single-player missions, Skirmish, Edit (map and scenario editing), user-made campaigns, resolution/fullscreen switching with FSR 1.0 high-resolution upscaling, file-based saves/logs and local MCP are available, and the Windows x64 distribution ZIP and the Linux x64 ZIP run right after extraction. A macOS packaging script has also been written but not yet run on macOS. For LAN multiplayer, the built-in local server is verified with two real windows from the lobby Start through moving, building, producing and battle orders to reconnecting after the host fails. The remote-income scene recorded in three cpppj windows (storm power gained when another player's golem delivers resources) now matches when replayed with the same inputs. The in-match Players list (F9) and finding other PCs' names on the same network without external DNS were also checked in two real windows. The lobby network information window (NSInfo), needed while replaying new three-window cpppj recordings to match the remaining values outside the game-state dump, was ported to the real screen, and work stopped at the user's request on 2026-12-17 while the multiplayer waiting map (metamap) scene was being ported and compared with cpppj (there is no real path into the metamap yet). | Its game core is the same code as webpj, so it shares webpj's parity checks. The settings file, Edit map files, LAN progress save files, local server and LAN packets were checked against the cpppj formats (including a round trip where cpppj opens and saves a map saved by Electron and Electron opens it again, and a cross-check where Electron reads LAN progress files actually saved by cpppj). The start of a LAN match was replayed with the real inputs recorded from three cpppj windows, confirming that the full game state of all three participants matches cpppj (long-lived values outside the game-state dump are being matched one by one with the same real inputs, and some remain, such as the cause of a UI number difference on the lobby progress screen). In the Electron window too, campaign 1-1 was won with the allied AI and progress saving and restarting were checked in both the development run and the distribution ZIP; a playthrough by a person is not confirmed yet. The FSR 1.0 upscaled image was compared with cpppj pixel by pixel: the real menu screen (1080p, 1440p, 4K) shows zero difference on the same GPU, and the differences remaining in other scenes and on other GPUs are being investigated. |

## Feature status by edition

✅ done · ◐ partial · ✕ not yet · — outside that edition's scope

| Feature | cpppj | dotnetpj | webpj | elecpj |
| --- | --- | --- | --- | --- |
| Single-player missions (campaigns, tutorials, demos) | ✅ | ◐ up to mission entry, the in-game menu, the world object menu and Tutorial 1–6 hints | ✅ | ✅ shared web core |
| Edit and scenario editing | ✅ | ◐ list, open, save | — | ◐ usable, some checks remain |
| Skirmish | ✅ | ✕ | ✅ | ✅ |
| TCP/IP local multiplayer | ✅ | ◐ part of connection and waiting map | — | ◐ battles, reconnection and the Players list in two real windows; full restoration and metamap remain |
| Six languages (English, Korean, Japanese, German, French, Spanish) | ✅ | ◐ English and Korean (Korean mission text and screens; Japanese, German, French and Spanish not yet) | ✅ | ✅ |
| Widescreen resolutions, fullscreen, FSR | ✅ | ◐ | fits the window (settings outside the web scope) | ◐ FSR 1.0 and high resolutions connected (zero difference from cpppj on the real menu); checks of other scenes, GPUs and multiple monitors remain |
| User-folder saves, logs, Reset All | ✅ | ◐ save paths and error logs (no Reset All yet) | ✅ browser storage | ✅ |
| Common mod API modding | ✅ QuickJS | ✕ port plan only | ✅ reference implementation | ✅ |
| Basic/Enhanced output frames | ✅ | ✕ | Basic only (Enhanced locked) | Basic only (Enhanced locked) |
| Tutorial next-step hints | ✅ | ◐ display, progression, end/re-entry, window resizing and Korean text (aspect-ratio/fullscreen checks and distribution check remain) | ✅ | ✅ |
| Hold left button for right-click | ✅ | ◐ UI, Options and the world (metamap remains) | ✅ | ◐ metamap remains |
| At least two production deck columns (over 24 units) | ✅ | ◐ rule and product wiring (real-screen check after Edit is ported) | ✅ | ✅ |

## Remaining work

- **cpppj:** No required implementation remains. User confirmation (natural playthroughs, real LAN, physical display/sound, translated text) and known bugs that need reproduction material remain; restoring the CD 10.72 build, Korean text sharpness and a hold-to-click substitute for piece rotation are on hold. The latest distribution ZIP check is 1431; later fixes (such as the two-column production deck, the LAN golem delivery and priest movement fixes, and the startup screen and Edit storage path fixes) go into the next ZIP.
- **dotnetpj:** The enemy AI runs every frame (2026-12-13), and the top in-game menu, input, help, mission win/loss, Tutorial 1–6 hint progression with the next-step hint display, Korean glyph output (Galmuri11), the world object menu (right-click) and placement of building-type units in campaign forts are connected (2026-12-14). On 2026-12-15 the remaining in-game menu commands, Korean mission text and the Korean screens, and mission-lifecycle and window-resize handling of tutorial hints were finished. On 2026-12-16 the automated tests that left save files in the user's real folder were isolated, and the two-column production deck rule, the final mission-loading step with production panel updates, and carrier-unit move and salvage command handling were connected (matching the production deck display and checking two real columns on a deck with many units are deferred until the world state matches and Edit is ported). Next come applying the latest cpppj fix (moving the Edit storage path) and comparing the startup loading screen → the remaining gameplay rules and audio → remaining world-session and screen work with full missions, Edit and distribution → local multiplayer → the lower-priority requirements (resolution/FSR, six languages, Reset All, output frames and others). The user decides when modding and the stage-16 DLSS 4.5 review start, and the checks of user reports (Send All, AI energy) come last.
- **webpj:** Holding the left button for right-click and the two-column production deck are done (the piece-rotation substitute is on hold, as in cpppj), and at the user's request on 2026-12-16 the loading screen now appears right after a mission is chosen (shared with elecpj). What remains is user confirmation of campaigns 3-2 and 3-5, Priest Training "Secret", the later tutorials and the translated text, and physical display/sound checks; new cpppj changes are re-applied when they appear.
- **elecpj:** The two-column production deck, a 1-1 win with progress saving in the Electron window (development run and distribution ZIP), FSR 1.0 with 1080p–4K high-resolution upscaling (zero difference from cpppj on the real menu), user-made campaigns and fixes for five known editor bugs of the original, security checks (content security policy, navigation/permissions, external-access documentation), the executable and tool usage guide with in-game technical help, the Linux and macOS packaging scripts (macOS not yet run on a Mac), LAN progress saving (cross-checked with files saved by cpppj), the same-input replay of the remote income recorded in three cpppj windows, an actual Linux x64 run (Debian), the lobby network information window (NSInfo) on the real screen, the in-match Players list (F9) with finding PC names on the same network without external DNS, and keeping the Edit list after moving the install or user folder (the cpppj fix from a user report) are done. Work stopped at the user's request on 2026-12-17. On resuming, after the regular full regression, the real path into the metamap (challenge) scene is connected and the metamap drafts made in the meantime are moved into the product one by one; then the cause of the UI number difference on the lobby progress screen, where the three-window cpppj replay stopped, is found, the LAN start-scene comparison is extended to the remaining long-lived values, naturally saved decks and other starting conditions, full state restoration on LAN reconnection is finished, followed by the remaining two-window checks and the known multiplayer bugs, FSR differences in other scenes and GPUs, performance and multi-monitor checks, actual runs on Windows and Linux ARM64 and on macOS, comparing the editor with the original, and the final security re-audit (the user personally checks unit and bridge placement in the editor, other devices and the physical screen).

## Recent shared fixes

- **Moving the Edit storage path and the startup screen (reported 2026-12-16):** Entering Edit after moving the install folder or the user storage ended in an error; this was fixed in cpppj (the edit list ledger is fully verified and then only the current path is updated). elecpj applies the same fix, checked with a real distribution build; dotnetpj still needs it (webpj has no Edit, so it is not affected). From the same report, cpppj also fixed the startup splash appearing late in the enhanced output mode and the initial loading picture missing when installed without the original executable. [Cause and tests](docs/exe/cpp-startup-editor-fixes-1472-20261216.md)
- **LAN golem resource delivery (found 2026-12-15):** While comparing LAN play in elecpj, two reconstruction errors in cpppj that kept a remote player's golem from delivering resources for storm power were found and fixed (a move request went out through an empty sender captured before connection, and a non-server player entered server-only handling and ended the game). The fix is applied to cpppj and the webpj/elecpj shared code; dotnetpj already reads the current values, and a cross-check confirmed it does not have the defect. Priest movement and path cleanup, which likewise read the server authority and the battle/loading state from copies made at creation, were then fixed the same way to read the current values (a cross-check confirmed dotnetpj does not have the defect). [Cause and tests](docs/exe/cpp-carrier-arrival-authority-1468-20261215.md) · [Priest movement](docs/exe/cpp-motion-current-authority-1470-20261215.md)
- **At least two production deck columns (decided 2026-12-12):** The original shrinks the production deck to a single column on tall screens or with a small bridge area, even when there are many units. By the user's decision, all four editions now use at least two columns when more than 24 units are shown (done in cpppj, webpj and elecpj; dotnetpj has the rule and product wiring, with the real-screen check after Edit is ported). [Shared rule](docs/production-deck-columns-20261212.md)
- **Arc Spire beam exception (reported 2026-12-02):** A reconstruction error that froze campaign 3-3 when a 0×0 unit became a beam target is fixed in all four editions (dotnetpj's check of the actual scene follows the Arc Spire port). [Cause and tests](docs/arc-spire-zero-footprint-20261202.md)
- **Send All and AI build sites (reported 2026-12-10):** webpj's broken "Send All" port is fixed, and the AI building where energy is insufficient — behavior also present in the original — is now prevented by an energy check right before placement, by the user's decision (cpppj, webpj, elecpj; dotnetpj has ported only the recheck right before placement, and the rest is checked once it is playable). [Shared contract](docs/user-reports-sendall-ai-energy-20261210.md)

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
- **Phase 14:** embedding the QuickJS engine (how far to integrate it is decided later — by the user's decision of November 29 it now extends to modding through the shared mod API)
- **Phase 15:** settings reset. A Reset All entry at the bottom of Options asks for confirmation once more, then resets all settings including `options.cfg` and the game progress, and quits the game.

`cpppj` has closed implementation of phases 1–15 for 10.78 (phase 14 covers the engine plus the modding work CP-MOD-1–5 added by the user's decision of November 29, finished in 1396–1429). Phase 13 began with the Japanese UI, all 43 official text files and 128 help topics (through 1362) and, by the user's decision, was extended to German, French and Spanish (1392–1394); the 60/120-frame goal was replaced by the Basic/Enhanced output-frame modes (1390). Phases 4 and 8 were reworked in 1384 to follow the November 28 AGENTS.md resolution change. Natural playthroughs, full parity, physical LAN and other environments remain user checks. It targets Windows x86-64 with Windows 11 ARM considered; official-server access stays disabled. CD 10.72 remains deferred after its menus.

`dotnetpj` uses C# and MonoGame. It began by moving the parts verified by `cpppj` into the existing clone piece by piece (the October 16 porting plan), but because much of the existing implementation differs from the original, the plan was redone on October 28. The former approximate executable was removed on November 22 and the sole `Netstorm.Game` runtime uses `Netstorm.Client` that carries over cpppj's structure (8-bit screen, Gump UI, world session), with the cpppj executable serving as the comparison reference for identical inputs. On November 15, 2026 the remaining work was reorganized, by comparison against the entire cpppj source, into checklists for stages R4–R11. Matching the original behavior comes first; cpppj's phase 4–15 goals are then added as later requirements. For phase 14, by the user's decision of November 23, it will offer the same shared mod API as webpj on top of QuickJS; only the contract (MOD-1) is settled so far. The Windows executable is named `Netstorm.exe`. GUI Linux (x86-64) and macOS (Apple silicon) support (saving under `$HOME/.netstorm/`) and multiplayer have lower priority. Phase 16, which applies only to dotnetpj, is evaluating DLSS 4.5: if feasible, Options gains an "upscaling method" choice between FSR (default) and DLSS applied above 1280 wide, DLSS frame generation is not used, and the item is hidden where DLSS is unavailable. Final requirements include fullscreen, 16:9/16:10/4:3 aspect ratios, fullscreen edge scrolling, and six languages starting with English and Korean. Animation first targets the original cadence; the Basic/Enhanced output-frame modes from the user's decision of November 29 follow.

`webpj` uses HTML and JavaScript. Aiming at the original behavior, it ports the single-player scope of `cpppj` file by file: a pinned cpppj baseline is ported first and later changes are judged and re-synced separately. Custom maps (Edit), User Made Campaigns, multiplayer and features that do not fit the web (quitting the game, resolution and fullscreen settings, and so on) are excluded, and required assets are copied into `webpj/www/` (the features left out of the web are handled by `elecpj`, which shares the same source). Of cpppj's phase 4–15 goals, those that apply to the web are later requirements (phase 4 as WebMCP, phase 5 with localStorage, phase 7 as browser console output, phase 15 reloading instead of quitting, and including phase 12 Skirmish); phases 8 and 9 are excluded. Phase 14 does not embed QuickJS because the browser already runs JavaScript; by the user's decision of November 23, webpj instead provides the reference implementation of the shared mod API used with dotnetpj and cpppj. For output frames it uses only the original-based Basic mode and keeps Enhanced locked.

`elecpj` is built on Electron and was created on December 1, 2026. It shares webpj's game source (`webpj/www`) as is and adds, in code that lives only under `elecpj/`, what the web leaves out: custom maps (Edit), LAN multiplayer with a built-in local server, quitting the game, resolution/fullscreen, file saving/logs and upscaling. No elecpj-only code goes into `webpj/www`, and any change to the shared source must pass the tests of both projects. Edit and multiplayer are built by analyzing cpppj (no decompiled-source analysis needed), and settings, progress, custom maps and logs are saved as files the cpppj way (on Windows the same `%USERPROFILE%\Saved Games\Netstorm\` paths and formats as cpppj; on Linux and macOS `$HOME/.netstorm/`). Multiplayer covers only TCP/IP local networks; if TCP proves impractical, an alternative transport that works only inside the local network without any external server may be used, targeting play between elecpj instances. Distribution scripts are planned for Windows (x86-64, ARM64), Linux (x86-64, ARM64) and macOS (Apple silicon, ad-hoc signing only). Node.js APIs are not exposed to the renderer or the mod runtime, and Electron features that contact outside services, such as auto-update and crash-report upload, are not used. Its handover is shared with webpj in [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md), and its commits use the WB code.

| Path | Purpose |
| --- | --- |
| `cpppj/` | C++20/Win32 reconstruction and tests (main line) |
| `dotnetpj/` | C#/MonoGame DesktopGL clone and tests |
| `webpj/` | HTML + JavaScript web clone (`www/`), static web server, tests and asset preparation tools |
| `elecpj/` | Electron edition (shares webpj's game source; main process, preload, renderer entry, packaging/Windows and Linux distribution scripts, tests and porting map) |
| `assets/game-data/` | Clone graphics, maps, missions, music and sound effects |
| `assets/lang/` | Shared translations (Korean, Japanese, German, French and Spanish translation tables and mission/help text). Used by cpppj, webpj and elecpj; dotnetpj will adopt them later. |
| `fonts/` | Galmuri11 for Korean and Noto Sans fonts for other languages. dotnetpj packages external Galmuri11 files; screen wiring is pending. |
| `docs/` | Analysis evidence, reconstruction, build, gameplay and verification notes |
| `tools/`, `analyzeManager/` | Static analysis, original-game observation and verification tools |
| `originals/`, `originalCD/` | Original version 10.78 and CD version 10.72 analysis material |
| `originalPatches/` | The 10.37 → 10.62 patch (NSP1062). The original 10.37 comparison material (`original1037/`) was removed from the repository on December 3, 2026; only the analysis documents remain |
| `extracted/` | Refined decompilation output and raw build/test logs. Not in Git, so present only on the PC that produced it. |
| `screenShots/`, `playingVideos/`, `originalFanGame/` | Screenshot, recording and fan-game references. Large recordings and fan-game code are excluded from Git and may be absent on a given PC. |

Korean building and unit names follow the [shared naming policy](docs/korean-unit-names.md). Priest, Temple, Bridge, Thrower, Geyser, Altar, Residence and Empty may be translated; other names use Korean phonetic spellings, including Workshop → 워크샾 and Generator → 제네레이터. cpppj's translation table (`xlat.korean`, 579 entries) and dotnetpj's menus and unit titles (the shared 55-entry table) use the same names. cpppj and webpj have translated their menus, help and mission scripts into Korean (a full human review of the text is left to the user); the Korean screens of dotnetpj's new path are wired up in R8 phase 6.

Read [AGENTS.md](AGENTS.md) and each project's handover ([cpppj/shared](LEFT_JOBS.md), [dotnetpj](LEFT_JOBS.dotnetpj.md), [webpj/elecpj](LEFT_JOBS.webpj.md)) before working. Original-game and separate-window execution follows the [execution-confirmation rules](docs/execution-confirmation.md). Original analysis files are protected; changes to clone data belong in `assets/game-data/`.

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

The latest ZIP, unit 1431, contains product 1428 and 2,136 entries. Every entry's size/SHA-256 was checked, and the package extracted to a Korean-named path ran mod management and error recovery (1429) and the bundled mod example (1431), with the distribution files unchanged afterwards. The six-language menu/help and save/restart checks come from ZIP 1394, and the full 34-route gate 1327 remains evidence for its product 1326; Windows 11 and other physical environments still need user checks. [Latest distribution evidence](docs/exe/cpp-mod-author-guides-1431-20261130.md).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File cpppj\package-cpppj.ps1 D:\dist\NetstormReborn-cpppj.zip
```

# C# + MonoGame clone build and run (dotnetpj, in development)

Run the commands below from the project root (`NetstormReborn`). The game is written in C# with MonoGame DesktopGL, and the target framework is `net10.0`. The executable project is `Netstorm.Game` (output `Netstorm.exe`); it currently runs the menus, mission entry, the in-game menu, the world object menu and Tutorial 1–6 hint progression, and full world gameplay is not available yet.

Windows builds also require CMake 3.21 or later and the Visual Studio 2022 or Build Tools C++ tools alongside the .NET 10 SDK. The existing upstream Smacker C decoder is automatically built as a separate, replaceable `NetstormSmacker.dll`; publishing includes its corresponding source and LGPL license. Players do not need CMake or a compiler. See the [DN 1.247 record](docs/dotnet-canon-1247-20261129.md) for manual decoder builds and verification scope.

Builds, publishing and ZIP packages include the English and German intros. The `englishintro2x.smk` and `germanintro2x.smk` files are read from `assets/game-data/MOVIE` or the protected CD directory `originalCD/MOVIE`. To use another source, pass `-p:MovieSourceDirectory="D:\NetstormMedia"` to `dotnet build`, or `-MovieSourceDirectory "D:\NetstormMedia"` to the packaging script. A supplied `-PublishDir` must already contain both movies and the decoder source and license.

## Prerequisites

- Install the **.NET 10 SDK** and check it with `dotnet --version`. `dotnetpj/global.json` accepts the latest feature band of the .NET 10 SDK, 10.0.100 or later.
- The first build or publish needs an internet connection to download NuGet packages and the runtime for the target OS.
- Check out `assets/game-data/`, the regular and bold Galmuri11 TTFs and `fonts/Galmuri11-LICENSE.txt` together with the repository. The data and fonts are copied to build and publish output automatically.
- The current run/verification target is **Windows 10/11 x64**; GUI Linux and macOS support have lower priority. A graphics driver with OpenGL support is required.

The dotnetpj build, tests and runtime use the separate `assets/game-data/` and do not require the original executable. Keep `originals/` separately as protected analysis material. For the layout of the assets and the migration record, see [Clone game data](assets/README.md).

## Development build and run

```sh
dotnet restore dotnetpj/Netstorm.sln
dotnet build dotnetpj/Netstorm.sln -c Release --no-restore
dotnet test dotnetpj/Netstorm.sln -c Release --no-build
dotnet run --project dotnetpj/src/Netstorm.Game -c Release --no-build -- --window --set "currentLanguage=english"
```

Use `--set "currentLanguage=english"` for the current English path. Since 1.228 the OS language is detected before settings load, and Korean screens and Korean mission text are drawn with the externally packaged Galmuri11 font. Since 1.041, settings and progress are written to `Saves/options.cfg` under the user root (`%USERPROFILE%\Saved Games\Netstorm\Saves\` on Windows, `$HOME/.netstorm/Saves/` on Linux); the install folder is only read. Build output goes to `dotnetpj/src/Netstorm.Game/bin/Release/net10.0/`. A normal build produces an executable for the OS it was built on; to build binaries for another OS, use the `-r` option shown below.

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

# Running the Electron edition (elecpj, in development)

It needs the same Node.js as webpj (22.13 or later on 22.x, or 24 or later). Because it borrows webpj's webpack and ESLint, install webpj's dependencies first. Opening an Electron window follows the separate-window execution-confirmation rules in AGENTS.md.

```powershell
npm --prefix webpj ci
npm --prefix elecpj install
npm --prefix elecpj run build
npm --prefix elecpj start
```

The window-free checks are `npm --prefix elecpj test`, `run lint`, `run port-map` and `run boundaries`; `run test:shell`, `test:quit` and `test:display` open real windows and follow the same confirmation rules. Settings, progress and logs are saved under `%USERPROFILE%\Saved Games\Netstorm\` on Windows and `$HOME/.netstorm/` on Linux and macOS, and Electron's own profile also lives there in `ElectronProfile`. Electron is version 45.5.0. Windows distribution ZIPs are built with `elecpj\package-windows-x64.bat` or `elecpj\package-windows-arm64.bat`, passing the save path including the file name as an argument or typing it when asked (an empty value cancels; an existing file with the same name is kept and the script fails); after extraction the game runs directly from `Netstorm.exe` without installing Node.js. The x64 package was run after extraction and the ARM64 package has only been checked statically. Linux ZIPs are built the same way with `elecpj/package-linux-x64.sh` or `elecpj/package-linux-arm64.sh` (Python 3.9 or later is needed; the `zip` command is not), and after extraction the game runs directly from `Netstorm`. The x64 package was run under WSLg and Debian (Wayland and X11) after extraction (where user namespaces are blocked and the setuid helper is needed, extract it to a folder without spaces); an actual run on ARM64 hardware and running the macOS script on a Mac are not done yet (EL-11). [elecpj usage](elecpj/README.md)

# Key documents

- [C++/shared handover](LEFT_JOBS.md) / [C# handover](LEFT_JOBS.dotnetpj.md) / [web/Electron handover](LEFT_JOBS.webpj.md): current state and upcoming work. Detailed history of earlier units is in [LEFT_JOBS.old.md](LEFT_JOBS.old.md) (cpppj/shared), [LEFT_JOBS.dotnetpj.old.md](LEFT_JOBS.dotnetpj.old.md) (dotnetpj) and [LEFT_JOBS.webpj.old.md](LEFT_JOBS.webpj.old.md) (webpj/elecpj).
- [cpppj M8 final distribution gate report](docs/exe/cpp-m8-final-gate-1327-20261122.md): build, ZIP, distribution run and external-access audit results for product 1326 (the earlier product 1310 gate is in the [1311 report](docs/exe/cpp-m8-final-gate-1310-20261114.md))
- [Resolution policy](docs/resolution-policy-1280-20261128.md): the shared rules for the AGENTS.md phase 4/8 change (1280-wide cap per aspect ratio and FSR outputs) and the cpppj 1384 evidence
- [Shared mod API v0](docs/netstorm-common-mod-api-v0-20261128.md): the phase 14 modding contract implemented first by webpj and followed through QuickJS by cpppj (done in 1396–1429) and dotnetpj ([cpppj plan](docs/exe/cpp-modding-plan-20261129.md)). Mod-author guides: [Korean](docs/modding/mod-development.ko.md), [English](docs/modding/mod-development.en.md)
- [elecpj plan](docs/elecpj-plan-20261201.md): the Electron edition's AGENTS.md requirements, folder layout, EL stages and pending decisions. Commands and runtime structure are in [elecpj/README.md](elecpj/README.md)
- [Six-language expansion](docs/language-expansion-20261129.md): findings on the original CD/10.78 translations, the shared German/French/Spanish translation assets and the cpppj 1392–1394 evidence
- `tools/port_inventory.py`: a tool that tallies, per area, how much of the cpppj source remains to be ported to dotnetpj and webpj (`python -X utf8 tools/port_inventory.py`). It regenerates the per-stage remaining-work tables in the two handovers.
- [TODO.md](TODO.md): the goal prompts for cpppj, dotnetpj and webpj/elecpj (instructions to carry each handover's work through to the end, and which tests to skip)
- [C++ roadmap](docs/cpp-roadmap.md) / [playable reconstruction plan](docs/cpp-playable-plan.md): development stages and reconstruction plans
- [cpppj → dotnetpj porting plan](docs/dotnet-cpp-port-plan-20261016.md): porting units (W numbers) and the evidence list. The current order (R0–R11) and stage checklists in section 1 of the [dotnetpj handover](LEFT_JOBS.dotnetpj.md) take precedence.
- [Clone game data](assets/README.md): asset layout, provenance and build inclusion
- [Original-game/separate-window execution rules](docs/execution-confirmation.md): execution conditions for AI work

# License

MIT License
Copyright (c) 2026 HJOW
