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

**As of 2026-12-22.** Summarized by the two AGENTS.md criteria: whether it runs and can be played, and how faithful it is to the original. Per-unit implementation and verification records and the detailed remaining work are in the [cpppj/shared](LEFT_JOBS.md), [dotnetpj](LEFT_JOBS.dotnetpj.md) and [webpj/elecpj](LEFT_JOBS.webpj.md) handover documents and the unit documents under `docs/`.

| Project | Running and playing | Fidelity to the original |
| --- | --- | --- |
| **cpppj** — C++ restoration | **Playable.** 31 single-player missions (6 Early Missions, 9 Priest Training, 16 campaign) and 3 demos, Edit and scenario editing, skirmish, five difficulty levels, and local TCP/IP multiplayer (including Outpost). | Restored by decompiling the original 10.78 and compared with observations of the running original. The failures recorded by the 2026-12-18 full regression were all fixed by 2026-12-21 and the whole default automated test suite passes; the permitted automated work is finished. A natural full playthrough, full screen and sound, and a physical LAN still need the user's check. |
| **dotnetpj** — C# + MonoGame | **Playable (with known defects).** Campaign, tutorial, user-made missions and skirmish can be entered from the menus, with building and combat; saving, settings, language selection, five difficulty levels, Edit, resolution changes and the choice of display output (Vulkan or DirectX 12) work. The untranslated Options menu and the bridge-building shortcut keys that did nothing inside missions, both found in the distribution build, are fixed, and the distribution build was run side by side with cpppj to confirm the main menu and the first mission behave the same. Translations in some right-click menus and the in-game Options, and shortcut keys in skirmish and LAN battles, are not checked yet. No mission has been won through to the end yet. LAN multiplayer reached the start of a two-player battle in a normal run (using a test build that runs two copies on one PC), but a defect that shows wrong connection notices remains, and it has not been tried on two PCs. Work is paused at the user's request as of 2026-12-22. | Ports cpppj's structure and behavior and uses the cpppj executable as the comparison baseline. The opening screens of the official missions and demos were compared side by side and visible differences fixed, but state and screens do not match exactly, and shortcut keys and menus still differ in places. On 2026-12-22 the whole source and every game feature were compared with cpppj again and the remaining differences split into work items. |
| **webpj** — HTML + JavaScript | **Playable in the browser.** The 31 missions, demos and skirmish can be [played right away](https://shuttingstars.pages.dev/etc/netstorm/), including the ending after the last mission. | Everything in the pinned cpppj baseline has been ported, with screens and progression compared. Natural completion of some missions, sound and physical display, and translated sentences are not checked yet. Edit, multiplayer, quitting and resolution settings are outside the web scope. |
| **elecpj** — Electron | **Playable (in development).** Single player, skirmish, Edit and LAN battles work in the development run and the Windows and Linux x64 ZIPs. It has not been run on macOS or ARM64 yet. | It shares the game core with webpj, and save files, the local server and LAN packets are checked against cpppj's formats. Replaying the same input as three current cpppj windows, the start of a LAN battle reaches matching state. The remaining LAN meta-scene observations, full reconnect restore, cross-play with cpppj and direct screen comparison with cpppj are left. |

## Status by feature

✅ done · ◐ partial · ✕ not yet · — outside that edition's scope

| Feature | cpppj | dotnetpj | webpj | elecpj |
| --- | --- | --- | --- | --- |
| Single-player missions (campaign, tutorial, demo) | ✅ | ◐ enter and play; completion not verified | ✅ | ✅ |
| Edit and scenario editing | ✅ | ✅ map and scenario editing, Test Battle | — | ◐ usable; unit and bridge placement left to the user's check |
| Skirmish | ✅ | ◐ setup, start and enemy AI; combat and outcome not verified | ✅ | ✅ |
| Local TCP/IP multiplayer | ✅ | ◐ start of a two-player battle in a normal run; connection-notice defect, reconnecting and waiting room remain | — | ◐ two-window battle and reconnect; full reconnect restore, meta scene and cross-play with cpppj remain |
| Six languages (English, Korean, Japanese, German, French, Spanish) | ✅ | ◐ can be selected and saved; main-menu Options translation fixed; some right-click menus and in-game Options not checked | ✅ | ✅ |
| Five difficulty levels (including unlocking the hidden ones) | ✅ | ✅ unlocking through actual mission results not seen on screen yet | ✅ | ✅ |
| Wide resolutions, full screen, FSR | ✅ | ✅ physical display and 4K not checked | ✅ fits the window (no settings) | ◐ FSR 1.0 and AA done; other GPUs and multi-monitor not checked |
| Graphics API choice (Vulkan, DirectX 12) | — | ✅ Vulkan (default) and DirectX 12; other GPUs and ARM64 not checked | — | — |
| User-folder saves, logs, Reset All | ✅ | ✅ | ✅ browser storage | ✅ |
| Modding with the shared mod API | ✅ QuickJS | ✕ porting plan only | ✅ reference implementation | ✅ |
| Output frames: basic/enhanced | ✅ | ✅ | basic only (enhanced locked) | basic only (enhanced locked) |
| Tutorial next-step guidance | ✅ | ◐ checked at each aspect ratio; distribution build and full screen not checked | ✅ | ✅ |
| Long press as right click | ✅ | ◐ UI, Options and world (meta map remains) | ✅ including the piece-rotation button | ✅ rotation button not yet checked in a real window |
| At least two production-deck columns (over 24 units) | ✅ | ◐ checked in the editor; mission deck not checked | ✅ | ✅ |
| Final victory ending | ✅ | ✅ natural completion not verified | ✅ | ✅ |
| Enhanced assets (upscaled graphic assets) | — | ✕ planned | — | ✕ planned (shares dotnetpj's assets) |

## Remaining work

- **cpppj:** All permitted automated work is finished. The user's checks remain (natural playthrough, physical LAN, physical screen and sound, translated sentences, the Explorer icon, remote HP bars in natural combat). Investigating whether the enemy AI produces units without enough storm power, and checking AI production costs, wait for the user's go-ahead. Running CD 10.72, Korean glyph sharpness and a long-press substitute for piece rotation are on hold.
- **dotnetpj:** the LAN connection-notice defect where work paused comes first, then the overdue regular full regression (when to run it is the user's call), then the phase 17–18 image-upscaling tool and enhanced assets (choosing the upscaling method is the user's decision). After that: the remaining translations and shortcut keys, rechecking languages, input and screens in the distribution build, finishing LAN multiplayer (reconnecting, the waiting room), screen and state parity with cpppj, a local MCP, and running on Linux and macOS. Modding, the DLSS 4.5 and FSR 3.1 study and the investigation of enemy-AI production funds (started when the user says so), and the user's play checks also remain.
- **webpj:** regenerating the web copies of the shared translations (resolution text), settling the mapping-table entries for recent cpppj changes and checking a new public deployment, comparing modding results with dotnetpj, and the user's checks (completion of some missions, translated sentences, physical display and sound, real touch devices).
- **elecpj:** full state restore on LAN reconnect (paused mid-replay at the user's request on 2026-12-22), meta-scene observations, cross-play with cpppj, the phase 18 enhanced assets (after dotnetpj's asset set exists), FSR on other GPUs and multiple monitors, running on macOS and ARM64, and the user's checks.

## Recent shared fixes

- **Five difficulty levels (2026-12-21, all four editions):** Very Easy and Very Hard join Easy, Normal and Hard. The two new levels stay hidden until set campaign results unlock them permanently (losing an early campaign, clearing Final Confrontation), and Reset All hides them again. The harder levels lower geyser storm power and give the enemy AI more starting funds and resource gatherers.
- **Unit production costs (2026-12-21, all four editions):** the Sun disc Thrower now costs 200 SP instead of 300 and the Stone Tower 300 SP instead of 400. The values live in the existing unit definition files (`.type`). webpj and elecpj also stop the enemy AI from producing when it lacks storm power (cpppj and dotnetpj wait for the go-ahead to investigate).
- **Known multiplayer bugs (2026-12-21 to 12-22, cpppj → elecpj and dotnetpj):** acid barricade rotation on remote screens, the SP paid for crystals dropped by bulfs, keeping the fort record when the host quits, and remote HP bars were checked over real two-player connections and either fixed or found not to reproduce any more.
- **Fonts and touch input (2026-12-21 to 12-22):** Korean and Japanese screens now use regular-weight text instead of bold (cpppj, dotnetpj), and a button for rotating pieces on touch screens was added (webpj, elecpj).

# Project layout and development goals

`cpppj` proceeds in this order: **① version 10.78 single-player reconstruction → ② stable operation on Windows 10/11 (including the DirectDraw error fix) → ③ TCP/IP local-network multiplayer and Outposts → ④–⑮ additional requirements**. The additional requirements are:

- **Phase 4:** local MCP (all in-game controls, screen capture and recording with sound, for analysis while developing dotnetpj) and wide (16:9) resolutions up to 1280×720, with heights of 800, 960 or 1024 depending on the aspect ratio (no graphics scaling needed)
- **Phase 5:** move settings and campaign progress to the user's home folder (`Saved Games\Netstorm\Saves\`), and move every file and folder the game creates automatically under `Saved Games\Netstorm\` so that the game works even when installed where files cannot be written without administrator rights. Custom maps are loaded from both the existing folder and `Saved Games\Netstorm\CustomMaps\` (new maps from Edit are saved to the latter), and the Edit map list gains scrolling with no display-count limit.
- **Phase 6:** Korean support
- **Phase 7:** a common structure for error/exception handling and logging. A detailed log from just before an abnormal exit is written to `Saved Games\Netstorm\logs\yyyyMMddHHmmss.log`.
- **Phase 8:** anti-aliasing and FSR 1.0 in Main Menu → Options (off by default). Where FSR is supported, 1920×1080, 2560×1440 and 3840×2160 can be selected; FSR is then turned on automatically and an effective 1280×720 image is upscaled to the target resolution.
- **Phase 9:** a dedicated Edit UI for editing not only maps and placed elements but the scenario itself (the player's starting funds and tech, enemy composition, alliances and so on), plus automatic creation of a default `.english` file for new maps (fixing the exit that occurs when entering Test Battle without an `.english` file)
- **Phase 10:** verifying and fixing the bugs known in the original 10.78
- **Phase 11:** five difficulty levels (Very Easy, Easy, Normal, Hard, Very Hard; Normal by default). Easy and Very Easy make the enemy AI's bridge-building and unit-production cycle two and four times longer and reduce its resource gatherers (Very Easy also raises the geysers' maximum storm power to 4000); Hard and Very Hard lower that maximum to 2000 and give the enemy AI extra starting funds (+1000, +2000) and one more resource gatherer (Very Hard also makes the cycle twice as fast). Very Easy and Very Hard are hidden from the list until set campaign results unlock them permanently.
- **Phase 12:** Skirmish mode: play against any number of AIs on randomly placed islands as in multiplayer, choosing each AI's difficulty and alliance and the banned units.
- **Phase 13:** other languages (Japanese)
- **Phase 14:** embedding the QuickJS engine (how far to integrate it is decided later — by the user's decision of November 29 it now extends to modding through the shared mod API)
- **Phase 15:** settings reset. A Reset All entry at the bottom of Options asks for confirmation once more, then resets all settings including `options.cfg` and the game progress, and quits the game.
- **Phase 20:** an improved computer AI. The original AI is kept as is; enemy AIs on Hard and Very Hard (and the test-only allied AI) use the improved strategy. It pushes bridges forward to better positions even while already fighting, spends less on targets that are already taking enough damage, prefers workshops, temples and priests, holds back when outgunned or losing too much, and goes first for the rescue of its own captured priest. (In all four editions since 2026-12-24. Automated play samples have not yet shown that it wins more often than the original AI.)

`cpppj` has closed implementation of phases 1–15 for 10.78 (phase 14 covers the engine plus the modding work CP-MOD-1–5 added by the user's decision of November 29, finished in 1396–1429). Phase 13 began with the Japanese UI, all 43 official text files and 128 help topics (through 1362) and, by the user's decision, was extended to German, French and Spanish (1392–1394); the 60/120-frame goal was replaced by the Basic/Enhanced output-frame modes (1390). Phases 4 and 8 were reworked in 1384 to follow the November 28 AGENTS.md resolution change. Natural playthroughs, full parity, physical LAN and other environments remain user checks. It targets Windows x86-64 with Windows 11 ARM considered; official-server access stays disabled. CD 10.72 remains deferred after its menus.

`dotnetpj` uses C# and MonoGame. It began by moving the parts verified by `cpppj` into the existing clone piece by piece (the October 16 porting plan), but because much of the existing implementation differs from the original, the plan was redone on October 28. The former approximate executable was removed on November 22 and the sole `Netstorm.Game` runtime uses `Netstorm.Client` that carries over cpppj's structure (8-bit screen, Gump UI, world session), with the cpppj executable serving as the comparison reference for identical inputs. On November 15, 2026 the remaining work was reorganized, by comparison against the entire cpppj source, into checklists for stages R4–R11. Matching the original behavior comes first; cpppj's phase 4–15 goals are then added as later requirements. For phase 14, by the user's decision of November 23, it will offer the same shared mod API as webpj on top of QuickJS; only the contract (MOD-1) is settled so far. The Windows executable is named `Netstorm.exe`. GUI Linux (x86-64) and macOS (Apple silicon) support (saving under `$HOME/.netstorm/`) and multiplayer have lower priority. For display output it prefers Vulkan for portability and also supports DirectX 12; only dotnetpj lets the player choose between them with the "Graphics mode" item in Options. Phases 16–18 apply only to dotnetpj. Phase 16 evaluates DLSS 4.5 and FSR 3.1 and adopts them where feasible (Options gains an "upscaling method" choice between FSR (default) and DLSS applied above 1280 wide, DLSS frame generation is not used, and the item is hidden where DLSS is unavailable). Phase 17 is an image-upscaling tool for phase 18 (not game content), and phase 18 ships a set of upscaled graphic assets — the assets themselves, not runtime upscaling — alongside the original assets, chosen with "Use enhanced assets" in Options (elecpj includes it; webpj does not). Final requirements include fullscreen, 16:9/16:10/4:3 aspect ratios, fullscreen edge scrolling, and six languages starting with English and Korean. Animation first targets the original cadence; the Basic/Enhanced output-frame modes from the user's decision of November 29 follow.

`webpj` uses HTML and JavaScript. Aiming at the original behavior, it ports the single-player scope of `cpppj` file by file: a pinned cpppj baseline is ported first and later changes are judged and re-synced separately. Custom maps (Edit), User Made Campaigns, multiplayer and features that do not fit the web (quitting the game, resolution and fullscreen settings, and so on) are excluded, and required assets are copied into `webpj/www/` (the features left out of the web are handled by `elecpj`, which shares the same source). Of cpppj's phase 4–15 goals, those that apply to the web are later requirements (phase 4 as WebMCP, phase 5 with localStorage, phase 7 as browser console output, phase 15 reloading instead of quitting, and including phase 12 Skirmish); phases 8 and 9 are excluded. Phase 14 does not embed QuickJS because the browser already runs JavaScript; by the user's decision of November 23, webpj instead provides the reference implementation of the shared mod API used with dotnetpj and cpppj. For output frames it uses only the original-based Basic mode and keeps Enhanced locked. dotnetpj's phase 18 (enhanced assets) is not included.

`elecpj` is built on Electron and was created on December 1, 2026. It shares webpj's game source (`webpj/www`) as is and adds, in code that lives only under `elecpj/`, what the web leaves out: custom maps (Edit), LAN multiplayer with a built-in local server, quitting the game, resolution/fullscreen, file saving/logs, upscaling, and dotnetpj's phase 18 enhanced assets (sharing the asset set dotnetpj produces). No elecpj-only code goes into `webpj/www`, and any change to the shared source must pass the tests of both projects. Edit and multiplayer are built by analyzing cpppj (no decompiled-source analysis needed), and settings, progress, custom maps and logs are saved as files the cpppj way (on Windows the same `%USERPROFILE%\Saved Games\Netstorm\` paths and formats as cpppj; on Linux and macOS `$HOME/.netstorm/`). Multiplayer covers only TCP/IP local networks; if TCP proves impractical, an alternative transport that works only inside the local network without any external server may be used, targeting play between elecpj instances. Distribution scripts are planned for Windows (x86-64, ARM64), Linux (x86-64, ARM64) and macOS (Apple silicon, ad-hoc signing only). Node.js APIs are not exposed to the renderer or the mod runtime, and Electron features that contact outside services, such as auto-update and crash-report upload, are not used. Its handover is shared with webpj in [LEFT_JOBS.webpj.md](LEFT_JOBS.webpj.md), and its commits use the WB code.

| Path | Purpose |
| --- | --- |
| `cpppj/` | C++20/Win32 reconstruction and tests (main line) |
| `dotnetpj/` | C#/MonoGame clone (MonoGame DesktopGL for the window and input, Vulkan or DirectX 12 for display output) and tests |
| `webpj/` | HTML + JavaScript web clone (`www/`), static web server, tests and asset preparation tools |
| `elecpj/` | Electron edition (shares webpj's game source; main process, preload, renderer entry, packaging and Windows/Linux/macOS distribution scripts, tests and porting map) |
| `assets/game-data/` | Clone graphics, maps, missions, music and sound effects |
| `assets/enhanced/` | High-resolution assets upscaled from the original graphics, with how they were made (the menu title in RGB; the phase 18 enhanced asset set is planned) |
| `assets/lang/` | Shared translations (Korean, Japanese, German, French and Spanish translation tables and mission/help text). Used by all four editions. |
| `fonts/` | Galmuri11 for Korean and Noto Sans fonts for other languages. dotnetpj ships Galmuri11 in its external `fonts/` folder and uses it for Korean and Japanese. |
| `docs/` | Analysis evidence, reconstruction, build, gameplay and verification notes |
| `tools/`, `analyzeManager/` | Static analysis, original-game observation and verification tools |
| `originals/`, `originalCD/` | Original version 10.78 and CD version 10.72 analysis material |
| `originalPatches/` | The 10.37 → 10.62 patch (NSP1062). The original 10.37 comparison material (`original1037/`) was removed from the repository on December 3, 2026; only the analysis documents remain |
| `extracted/` | Refined decompilation output and raw build/test logs. Not in Git, so present only on the PC that produced it. |
| `screenShots/`, `playingVideos/`, `originalFanGame/` | Screenshot, recording and fan-game references. Large recordings and fan-game code are excluded from Git and may be absent on a given PC. |

Korean building and unit names follow the [shared naming policy](docs/korean-unit-names.md). Priest, Temple, Bridge, Thrower, Geyser, Altar, Residence and Empty may be translated; other names use Korean phonetic spellings, including Workshop → 워크샾 and Generator → 제네레이터. cpppj's translation table (`xlat.korean`, 625 entries) and dotnetpj's menus and unit titles (the shared 55-entry table) use the same names. cpppj and webpj have translated their menus, help and mission scripts into Korean (a full human review of the text is left to the user); dotnetpj also shows Korean screens and Korean mission text.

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

Run the commands below from the project root (`NetstormReborn`). The game is written in C# with MonoGame DesktopGL (window, input and sound), its display output uses Vulkan (default) or DirectX 12, and the target framework is `net10.0`. The executable project is `Netstorm.Game` (output `Netstorm.exe`); it can currently be played through the menus, campaign, tutorials, skirmish and Edit; see the development status above for known defects and remaining work.

Windows builds also require CMake 3.21 or later and the Visual Studio 2022 or Build Tools C++ tools alongside the .NET 10 SDK. The existing upstream Smacker C decoder is automatically built as a separate, replaceable `NetstormSmacker.dll`; publishing includes its corresponding source and LGPL license. Players do not need CMake or a compiler. See the [DN 1.247 record](docs/dotnet-canon-1247-20261129.md) for manual decoder builds and verification scope.

Builds, publishing and ZIP packages include the English and German intros. The `englishintro2x.smk` and `germanintro2x.smk` files are read from `assets/game-data/MOVIE` or the protected CD directory `originalCD/MOVIE`. To use another source, pass `-p:MovieSourceDirectory="D:\NetstormMedia"` to `dotnet build`, or `-MovieSourceDirectory "D:\NetstormMedia"` to the packaging script. A supplied `-PublishDir` must already contain both movies and the decoder source and license.

## Prerequisites

- Install the **.NET 10 SDK** and check it with `dotnet --version`. `dotnetpj/global.json` accepts the latest feature band of the .NET 10 SDK, 10.0.100 or later.
- The first build or publish needs an internet connection to download NuGet packages and the runtime for the target OS.
- Check out `assets/game-data/`, the regular and bold Galmuri11 TTFs and `fonts/Galmuri11-LICENSE.txt` together with the repository. The data and fonts are copied to build and publish output automatically.
- The current run/verification target is **Windows 10/11 x64**; GUI Linux and macOS support have lower priority. A graphics driver with Vulkan or DirectX 12 support is required. Choose between them in main menu Options ▸ Graphics Mode (`graphicsApi` in `options.cfg`, Vulkan by default; changing it restarts the game); if neither can be initialized, the game runs on OpenGL and says so.

The dotnetpj build, tests and runtime use the separate `assets/game-data/` and do not require the original executable. Keep `originals/` separately as protected analysis material. For the layout of the assets and the migration record, see [Clone game data](assets/README.md).

## Development build and run

```sh
dotnet restore dotnetpj/Netstorm.sln
dotnet build dotnetpj/Netstorm.sln -c Release --no-restore
dotnet test dotnetpj/Netstorm.sln -c Release --no-build
dotnet run --project dotnetpj/src/Netstorm.Game -c Release --no-build -- --window --set "currentLanguage=english"
```

The game follows the OS language at first, and Options ▸ Language in the main menu switches between the six languages (`--set "currentLanguage=english"` also works). Korean and Japanese are drawn with the externally packaged Galmuri11 font. Settings and progress are written to `Saves/options.cfg` under the user root (`%USERPROFILE%\Saved Games\Netstorm\Saves\` on Windows, `$HOME/.netstorm/Saves/` on Linux); the install folder is only read. Build output goes to `dotnetpj/src/Netstorm.Game/bin/Release/net10.0/`. A normal build produces an executable for the OS it was built on; to build binaries for another OS, use the `-r` option shown below.

## Distributable binaries with the runtime included

Run `dotnet publish` on the game project. The following commands work in both Windows PowerShell and a Linux shell, and you can build the Windows exe on Linux as well.

```sh
dotnet publish dotnetpj/src/Netstorm.Game/Netstorm.Game.csproj -c Release -r win-x64 --self-contained true -o dist/win-x64
```

| Target | Output folder | Executable |
| --- | --- | --- |
| Windows 10/11 x64 | `dist/win-x64/` | `Netstorm.exe` |

`--self-contained true` bundles the .NET runtime, so the PC that runs the game does not need the .NET SDK or runtime installed. The SDL2 and OpenAL native libraries, the Vulkan and DirectX 12 bindings (Vortice) with the shader compiler (shaderc), `fonts/`, and `game-data/` are also included in the output. The executable uses the DLLs, runtime files, font, and game data generated alongside it, so **distribute the whole output folder**. The OS environment, such as the graphics driver and a GUI on Linux, is still required separately.

If the .NET 10 runtime is already installed on the PC that will run the game, you can make a smaller package. Change `--self-contained true` to `--self-contained false` in the commands above, and use a separate output folder such as `dist/win-x64-fdd` or `dist/linux-x64-fdd`.

Create the distributable zip with the script below. If you omit the output path it prompts for one, and an empty answer cancels. By default the receiving PC must have the .NET 10 runtime installed; add `-SelfContained` to bundle the runtime. It publishes to a temporary folder, so nothing is left in `dist/`. The zip also contains `R.exe`, the local multiplayer server built from cpppj Release (`-ServerExe` sets its location, `-WithoutServer` leaves it out; [server usage, in Korean](docs/dotnet-server-usage.md)).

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

Run the automated tests with `npm --prefix webpj test`. If the original data in `assets/game-data/` or the shared translations in `assets/lang/` change, rebuild `webpj/www/data/` with `npm --prefix webpj run prepare-assets` and check the copies with `npm --prefix webpj run check-assets`. For development you can combine the URL parameters `?lang=ko` (Korean), `?lang=ja` (Japanese), `?lang=de`, `?lang=fr` or `?lang=es`, `?mute` (no sound) and `?aspect=16:9` (aspect ratio); `?map=savetheisland` opens a development view that shows only the terrain, without game rules.

# Running the Electron edition (elecpj, in development)

It needs the same Node.js as webpj (22.13 or later on 22.x, or 24 or later). Because it borrows webpj's webpack and ESLint, install webpj's dependencies first. Opening an Electron window follows the separate-window execution-confirmation rules in AGENTS.md.

```powershell
npm --prefix webpj ci
npm --prefix elecpj install
npm --prefix elecpj run build
npm --prefix elecpj start
```

The window-free checks are `npm --prefix elecpj test`, `run lint`, `run port-map` and `run boundaries`; `run test:shell`, `test:quit` and `test:display` open real windows and follow the same confirmation rules. Settings, progress and logs are saved under `%USERPROFILE%\Saved Games\Netstorm\` on Windows and `$HOME/.netstorm/` on Linux and macOS, and Electron's own profile also lives there in `ElectronProfile`. Electron is version 45.5.0. Windows distribution ZIPs are built with `elecpj\package-windows-x64.bat` or `elecpj\package-windows-arm64.bat`, passing the save path including the file name as an argument or typing it when asked (an empty value cancels; an existing file with the same name is kept and the script fails); after extraction the game runs directly from `Netstorm.exe` without installing Node.js. The x64 package was run after extraction and the ARM64 package has only been checked statically. Linux ZIPs are built the same way with `elecpj/package-linux-x64.sh` or `elecpj/package-linux-arm64.sh` (Python 3.9 or later is needed; the `zip` command is not), and after extraction the game runs directly from `Netstorm`. The x64 package was run under WSLg and Debian (Wayland and X11) after extraction (where user namespaces are blocked and the setuid helper is needed, if it was extracted to a folder with spaces, move the folder or install the helper in a system path as `run-netstorm.sh` explains); an actual run on ARM64 hardware and running the macOS script on a Mac are not done yet (EL-11). The steps for checking LAN play by hand are in the [LAN check procedure](docs/elecpj-lan-user-check-20261222.md) (when running two copies on one PC, the participant's game port must be changed). [elecpj usage](elecpj/README.md)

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
