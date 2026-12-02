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

**As of December 2, 2026:** the main line, `cpppj`, is product 1435, displayed as version 11.01; its latest distribution ZIP is unit 1431 (product 1428). The November 29 user decisions — Basic/Enhanced output frames (1390), six languages (1392–1394) and phase 14 QuickJS modding (CP-MOD-1–5, 1396–1429) plus guides for mod authors (1431) — are done; 1433 fixed the Priest Training completion marks and 1435 scaled the main-menu title to the screen height. On December 2, a user request to show a loading window when the Edit list is first opened (shared by cpppj, dotnetpj and elecpj) was recorded in the documents; implementation awaits a go-ahead. `dotnetpj` resumed on December 2 and, through 1.439, finished the automatic installation and calls of the real game devices and the Fort State wiring (H-1f1, H-1f2), but it is not playable yet; `webpj` has ported everything in its pinned scope and is waiting for user checks (the user has completed campaigns 1-1 through 3-1 in person). The Electron edition `elecpj`, created on December 1, reached opening maps in the real editor, saving/reopening, bridge editing and two-way Fort cross-opening with cpppj (E1602) before being paused at the user's request. The main-menu title scaling is in all four editions.

| Project | Running and playing | Original parity and remaining scope |
| --- | --- | --- |
| **cpppj — C++ reconstruction** | **Playable.** Includes 31 regular missions and 3 demos, Edit/scenario editing, Skirmish, TCP/IP local multiplayer/Outposts, English/Korean/Japanese/German/French/Spanish, widescreen (up to 1280 wide per aspect ratio), AA, FSR switched automatically by resolution, Basic/Enhanced output frames, difficulty, Reset All, local MCP and QuickJS mods (single-player API, mod management, LAN configuration matching). The six early missions display the actual next-step condition as text without a background at the lower right, and the main-menu title is scaled to the screen height (1435). | The latest full 34-route gate remains 1327 on product 1326; the Japanese gate is 1362 and the latest ZIP is 1431 (product 1428, 2,136 entries; the extracted package verified mods off/on, error recovery and the bundled example). Production/construction, host takeover, existing-ID recovery and rejection of mismatched mod configurations passed real TCP tests. Physical LAN, natural playthroughs, full visual/audio parity, native-speaker text review and other hardware still need user checks. The December 2 user request to show a loading window while the first Edit list migrates the custom-campaign files (CP-EDLOAD-1–3) is recorded in the documents and awaits a go-ahead; restoring the CD 10.72 executable and Korean text sharpness (D8) are deferred. |
| **dotnetpj — C# + MonoGame** | The sole runtime is `Netstorm.Game`/`Netstorm.exe`. The title, intro movies, menus, session loading, world collection/tiles, regular object drawing and parts of the HUD/minimap/production deck are wired. Units 1.275–1.414 prepared the real game devices (file selection/saving, spells, damage distribution, Devastation, Kernel registration, CarrierDrop/PriestPrayer, Builder, fixed construction/cargo receivers, carrier avoidance, cost display), 1.415 scaled the main-menu title to the screen height, and after resuming on December 2, units 1.416–1.439 had Game install and call those devices automatically (alliances, fixed receivers, UI/Session registration, the selection object, mana/range displays, natural drops/avoidance, replay objects, the PriestPrayer back end, placement/cursor, Builder), published the single NativeLoaded, and wired the automatic Fort State and Fort Poll gate (H-1f1, H-1f2). The loading UI and Guide (H-1f3) come next; State transitions and the remaining display, input and rule wiring are still missing, so **it is not playable yet.** | Twelve menu scenes match cpppj, and the scaled title area from 1.415 differs by 0 pixels at four screen sizes. Start-state matches are 0/34 (1.175; all 34 routes entered and waited with normal exits). The last periodic full regression is 1.432 with 8,929 passing and 0 failing (two optional Windows audio tests not run); the run due at 1.436 was missed and will be done before the next unit. R4 is 2/8 and R5 2/5; tutorial instructions DN-TUT-1–4, automatic resolution/FSR switching DN-RES-1–4, output frames DN-FR-1–4, six languages DN-LANG-1–4, modding MOD-2–5, the first-Edit loading window DN-EDLOAD-1–2 and the phase 16 DLSS 4.5 evaluation (DN-DLSS-1–3) remain. Production-grid alignment DN-GRID-1–2 was finished in 1.230. |
| **webpj — HTML + JavaScript** | **Playable in the browser.** Offers 31 missions, demos and Skirmish (with Outposts), English/Korean/Japanese/German/French/Spanish, the game menu/chat, production/construction, combat/AI, progress saving, copying settings/progress as JSON, WebMCP, mod management and next-step instructions in the six official tutorials. For output frames it uses only the original-based Basic mode and shows Enhanced as locked (E1503). The title on the main menu and the click-to-start screen is scaled to the screen height (E1541). The user has actually completed campaigns 1-1–1-6, 2-1–2-5 and 3-1 (2-4, 2-5 and 3-1 recorded in E1550) and eight Priest Training stages (all but "Secret"). | All 1,007 units of the baseline port are done, and later cpppj changes have also been judged, leaving 0 rows pending (the three CP1435 rows were applied in E1541; 46 cpppj files outside the map are registered at the next rebaseline). Eight menu scenes (at the original size, before the title scaling), the Tutorial1 start in three aspect ratios, Tutorial1–3 L3 completions with allowed areas and checkpoints in 16 campaign missions match cpppj with 0 differing pixels. The latest periodic full regression is E1600, 7,122/7,122 on both Node 26 and Node 22. M4 user checks (campaigns 3-2–3-5, "Secret", later tutorial steps), M5 physical display/listening, mod conformance checks after DN implements its part, and 14 bugs needing reproduction details remain. |
| **elecpj — Electron** | **In development (created December 1, 2026; paused at the user's request on December 2).** A real window running webpj's game source as is goes from click-to-start through the title and menus into missions. Local fonts (no external requests), `Saves/options.cfg` in cpppj's format, the color cache, `logs/yyyyMMddHHmmss.log`, read-only installs, quitting after Reset All, quitting the game, instant switching between seven resolutions, fullscreen switching with confirmation/rollback and edge scrolling at the monitor edge are wired, and the extracted Windows x64 distribution ZIP runs as `Netstorm.exe` with the original icon. In Edit, existing and new maps from the map list (two-column scrolling) open in the real editor, and Save as with reopening, returning to the main menu, bridge quality, owner changes (SetOwner) and deleting Hard bridges work with the real mouse (E1542–E1602). Moving/placing objects, islands, Test Battle, the scenario UI, LAN multiplayer, FSR and Linux/macOS packages are not done yet. | The game core shares webpj's L2/L3 results (0 differing pixels with the web defaults). What is matched directly against cpppj is the options.cfg round trip, the resolution table, the logging rules, the Edit list/metadata classification and editor parent devices (by original observation or cpppj comparison), two-way cross-opening in which cpppj opens and saves a Fort saved by Electron and Electron reopens it (7,269 assets and 896 bridges match, E1602), and the window icon at 16/32 pixels with 0 differences; cpppj-oracle comparison of the Electron window and win/playthrough checks are still pending. Progress is 5/14 stages (EL-0–4 done, EL-5, 8 and 11 partly). |

**Tutorial step instructions are a shared requirement.** cpppj (1371–1372) and webpj (E1386–E1389; elecpj shares the same source) have implemented and verified the allowed scope. dotnetpj still has four unfinished tasks (DN-TUT-1–4): conditions/text, display, progression/lifetime, and verification/distribution. [Shared contract](docs/tutorial-objectives-porting-20261127.md), [cpppj handover](LEFT_JOBS.md), [dotnetpj handover](LEFT_JOBS.dotnetpj.md), [webpj/elecpj handover](LEFT_JOBS.webpj.md).

Follow-ups since November 28 are tracked the same way. The Tutorial6 crossbow price variable, blocking difficulty changes during missions and re-evaluating a stationary construction cursor are in all three projects (CP 1382–1383, DN 1.215, WB E1486–E1487), and dotnetpj and webpj also close the F3 chat window while keeping the typed text. The AGENTS.md resolution change for phases 4 and 8 (up to 1280 wide per aspect ratio; FSR output at 1920, 2560 and 3840 wide) is in cpppj 1384 and webpj E1488 (without FSR on the web), and cpppj 1389 turns FSR on and off automatically according to the selected resolution; dotnetpj has only part of the policy (1.229), with DN-RES-1–4 remaining. The CP1386 production-grid fix was aligned in dotnetpj 1.230 and webpj E1491–E1492. The Skirmish selection icons (CP1387) are in webpj E1489; dotnetpj will apply them with its phase 12 work. The December 1 user request to scale the main-menu title to the screen height (original aspect ratio, centered horizontally, menu button size and input unchanged) is in all four editions (CP 1435, DN 1.415, WB/EL E1541), and webpj and elecpj use the same background on the click-to-start screen. [Resolution policy](docs/resolution-policy-1280-20261128.md), [user follow-ups](docs/game-user-followups-20261128.md), [CP1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md), [menu title](docs/main-menu-full-height-20261201.md).

Three user decisions of November 29 are also shared requirements. ① **Output frames:** the numeric FPS cap choice is replaced by two options, Basic (the original 10.78 per-target output; the default) and Enhanced (twice the frames of every dynamic output through interpolation). cpppj 1390 with distribution 1391 and webpj E1503 (Basic only; Enhanced locked) are done; dotnetpj DN-FR-1–4 remain. ② **Six languages:** German, French and Spanish join English, Korean and Japanese. The original German translation is reused; the original French and Spanish files turned out to be test data, so those were newly translated (machine translation followed by terminology corrections; native-speaker review is left to the user). cpppj 1392–1394 and webpj E1504 are done; dotnetpj DN-LANG-1–4 remain. ③ **Modding:** after dotnetpj, cpppj also exposes webpj's shared mod API v0.1.0 through QuickJS. cpppj has finished CP-MOD-1–5 (1396–1429) and the guides for mod authors (1431); dotnetpj MOD-2–5 remain. [Output-frame contract](LEFT_JOBS.md#output-frame-quality), [six languages](docs/language-expansion-20261129.md), [cpppj modding plan](docs/exe/cpp-modding-plan-20261129.md).

**December 2, 2026 user request (recorded in the documents only):** the first time Edit (user-made campaigns) is opened from the main menu after the first launch, the game looks frozen for a long time while it moves several hundred map files from the install folder into the user's `CustomMaps` (about 500 measured in elecpj). The loading window used when entering a campaign will be shown during that time. It applies to cpppj (CP-EDLOAD-1–3), dotnetpj (DN-EDLOAD-1–2, after porting the mission loading window) and elecpj (EL-EDLOAD-1–2); webpj has no Edit and is not affected. The list appearing in two columns is the original layout. elecpj will do this first when it resumes, and the shared-source part that lets the loading window appear during menu processing will be done first as webpj work (web behavior unchanged). Implementation awaits a go-ahead. [Shared record](LEFT_JOBS.md#edit-first-load).

## Latest C++ reconstruction status (cpppj)

- **Missions and controls:** 6 Early Missions, 9 Priest Training missions, 16 campaign missions and 3 demos, plus Edit/scenario editing and Skirmish. Original-style construction, production, harvesting/transport, combat/rituals, AI, HUD, menus, chat, context menus and edge scrolling are connected, with arrow-key camera movement added.
- **Tutorial instructions, 1371–1372:** 40 stages and 39 keys across six official missions, in English/Korean/Japanese, read the actual gate without changing progression. Lower-right text has no background, hides/restores around windows and menus, and is cleared on restart, transitions and leaving. All 22 focused tests and 19 real GUI paths passed with exit code 0. [Conditions](docs/exe/cpp-tutorial-objectives-1371-20261127.md), [implementation/screens](docs/exe/cpp-tutorial-objective-display-1372-20261127.md).
- **Languages:** English, Korean, Japanese, German, French and Spanish can be selected and saved in Options. Korean uses external Galmuri11 and Japanese uses external Noto Sans JP; German, French and Spanish use the accented glyphs already present in the original bitmap fonts. Japanese UI, 43 official text files and 128 help topics passed gate 1362, and unit 1393 added 129 official text files for the three European languages; each translation table has 579 keys. German reuses the original translation, while French and Spanish were newly translated. Human language review and physical IME/clipboard checks remain. [Six-language evidence](docs/language-expansion-20261129.md).
- **LAN, 1364–1380:** real processes verified lobby/battle start, clocks, server takeover, temples/golems, workshops/bridges and existing-ID restart recovery. The latest run matched 7,305 shared objects, 51 locally derived surfaces and SP; all three processes exited 0. **The user's decision preserves the original scope: no new-ID joining during a battle.** With mods enabled, a LAN game compares configuration hashes so every participant runs the same mods, and mismatches are rejected in the lobby, on game entry and during existing-ID recovery (1411–1428). Official-server access and retired client verification remain disabled. [Bot guide](docs/testing/cpp-lan-opponent-guide.md), [latest verification](docs/exe/cpp-original-lan-scope-1380-20261127.md).
- **User data and settings:** settings, progress, custom maps and logs are stored under `%USERPROFILE%\Saved Games\Netstorm\`. Includes scrolling Edit lists, default `.english` creation, scenario editing and confirmation-based Reset All for settings/progress.
- **Display and devices:** since 1384 the default maximum is 1280×720/800/960/1024 depending on the aspect ratio; where FSR 1.0 is available, outputs 1920, 2560 and 3840 wide in four aspect ratios are upscaled from a 1280-wide input of the same ratio. Since 1389 FSR turns on automatically when a supported resolution is selected and off when returning to 1280 or below; there is no separate FSR toggle (old 1366/1600 and unsupported FSR settings are restored automatically). Optional AA and MCP input/PNG/audio-video capture are available. Difficulty and Skirmish are implemented. [Automatic FSR](docs/exe/cpp-resolution-auto-fsr-1389-20261129.md).
- **Output frames, 1390:** the Frame Rate 60/75/120 choice is replaced by **Basic** (the original 10.78 per-target output; the default) and **Enhanced** (interpolating the finished screen to double the frames of every dynamic output). Enhanced keeps logic updates, random numbers, attack resolution and playback speed identical to Basic. 439 related tests and reference state/screen comparisons passed; visual and listening checks on physical displays remain. [1390](docs/exe/cpp-frame-output-1390-20261129.md).
- **Presentation and logs:** includes 11.01 Patch Credits, HJOW/AI attribution and Copyright 2026 HJOW. Unit 1377 added display details and Regular SID/TYPE/frame/event context to user log files; 18/18 tests passed. [Log evidence](docs/exe/cpp-error-context-1377-20261127.md).
- **User requests 1382–1387:** stationary construction cursors re-evaluate energy and space (1382); Tutorial6 exposes the actual windArcher cost (550 in the current data) as `global.crossbowCost`, and Difficulty can no longer be changed during a mission (1383; the main Options menu keeps it); the 1280 resolution policy (1384); a production grid whose parent was deleted no longer deletes an already returned Form number when the panel closes (1386, an intentional difference from the original); and the Skirmish choices for AI count, difficulty, alliance and banned units use the same selection icons as Options (1387). [1382](docs/exe/cpp-stationary-placement-1382-20261128.md), [1383](docs/game-user-followups-20261128.md), [1384](docs/resolution-policy-1280-20261128.md), [1386](docs/exe/cpp-production-grid-parent-loss-1386-20261129.md), [1387](docs/exe/cpp-skirmish-selection-icon-1387-20261129.md).
- **User report 1433 and request 1435:** clearing the first two Priest Training stages the normal way did not leave a completion mark; the success messages now also record the official completion keys (1433; focused tests 41/41, three real GUI runs exiting 0). In 1435, at the user's request, the centered main-menu title (`titleMenu.gif`) is scaled to the screen height in its original aspect ratio and centered horizontally (menu button size and input unchanged; related tests 8/8, real runs in four aspect ratios exiting 0). [1433](docs/exe/cpp-priest-training-progress-1433-20261201.md), [1435](docs/main-menu-full-height-20261201.md).
- **QuickJS modding, 1396–1431:** the same shared mod API v0.1.0 as webpj (10 query roots, 7 commands, 4 events) runs in a QuickJS runtime per mod (16 MiB, 256 KiB JS stack, 1000 ms limits). Only validated static ES modules are loaded; file/network/OS functions and arbitrary evaluation are not exposed, and mod randomness is separate from the game's. The main and in-game Options list, import, enable/disable, replace and delete mods (off by default); user data lives under `%USERPROFILE%\Saved Games\Netstorm\` in `Mods/` and `Saves/mods.json`. Mod-author guides in [Korean](docs/modding/mod-development.ko.md) and [English](docs/modding/mod-development.en.md) ship with examples in the distribution. [Unit evidence](LEFT_JOBS.md#cpp-modding).
- **Latest distribution, 1431:** product 1428, 2,136 entries. Every entry's size/SHA-256 was checked; the package extracted to a Korean-named path ran nine processes covering mods off/on, pinning/deletion and error recovery (1429) and the bundled hello example with a real mod run, tick logs and exit code 0 (1431), and the installed files and protected originals were unchanged afterwards. The per-language menu/help and save/restart checks for the six languages are from 1394. The Priest Training fix in product 1433 and the menu-title scaling in 1435 are not in a distribution ZIP yet. [Latest distribution](docs/exe/cpp-mod-author-guides-1431-20261130.md), [1429](docs/exe/cpp-mod-distribution-1429-20261130.md).

The November 29 user decisions on output frames, six languages and modding are done; the only cpppj implementation left is the first-Edit loading window recorded on December 2 at the user's request (CP-EDLOAD-1–3, awaiting a go-ahead). Only explicit user checks, missing reproduction details and deferred work remain. The [cpppj handover](LEFT_JOBS.md) records all 34 known-bug decisions, CD 10.72 deferred after its menus (CD-R1–R4 if resumed) and Korean sharpness D8. Full gates, focused tests, runtime checks and human review are separate; full original parity is not declared complete.

## Latest C# + MonoGame status (dotnetpj)

The literal host `Netstorm.Game` uses `Netstorm.Client`, which provides the 8-bit logical buffer, Gump UI and world session, while MonoGame handles the window, input, audio and output. R4 session assembly is at 2/8 and R5 world screen at 2/5. Units 1.080–1.274 wired the minimap, GumpForm/production HUD, regular object/effect drawing, object info menus, State UI/Uber, sound/music/options, the title with the English and German intro movies, and the Editor/Fort file installation and loading paths, and applied the user follow-ups (price/difficulty/F3/stationary cursor, 1.215), part of the 1280 resolution policy (1.229) and the CP1386 production-grid alignment (1.230). Units 1.275–1.395 continued R4 H-1's preparation of the real devices, each checked against original inputs: file selection/saving, name/owner sharing, Fort data and checkpoints (H-1a–e); spell bodies, shared Native devices, damage distribution and status/heal (1.286–1.310); the Devastation back end (1.311–1.335) and initial Kernel registration (1.336); CarrierDrop cargo and PriestPrayer (1.337–1.367, 1.390–1.394); and Builder preparation (1.368–1.389, closed in 1.395 by judging the remaining Teleport constructors and non-Native mana arrival unreachable). Units 1.396–1.414 added the post-checkpoint Game preparation API, the fixed 0x3e construction command with cost/refund handling, the reference table of 26 fixed Native gameplay receivers and the body of the 50-row Session registration in original order, receivers for 0x37/0x58, explosions/collapse, ritual choice 0x6b, crab contents 0x60 and alliance requests/breaks, the current-selection lifetime, the carrier avoidance body (1,807 original lines) with regular-mission installation, and the cargo cost display body wired to the shared Gump. After 1.415 scaled the main-menu title to the screen height (a request shared by all four editions), work was paused at the user's request on December 1 and resumed on December 2. Units 1.416–1.439 closed H-1f1 by having Game actually install and call these devices automatically (the alliance device with draw 0x6f, the remaining six fixed receivers, automatic UI preparation and 50-row Session registration, the real selection object, cost/mana/range displays, natural drops/avoidance, replay objects, the PriestPrayer back end, real installation of Placement, Cursor and Builder, the UI tail, shared State confirmation and publishing the single NativeLoaded), and closed H-1f2 with the State 1/2/3/6 entry points, preparation installs, Fort identifiers and 144-byte reads, checkpoint wiring and the Fort Poll gate.

On resumption the order is: H-1f3a (the tail InstallUi body, real installation of Devastation and the joint return of the six preparations) → H-1f3b (Guide consumption, Begin/Init/Start) → H-1f3c (the real loading UI; if it needs `cf570`, ported once together with DN-EDLOAD-1) → H-1f4a–c (Fort namespace/loading parents, standalone calls of the short State TypeNames, the Fort reservation callers with the real menu round trip) → H-1g1–3 (reason-1 cleanup, saving the selection, the overall H-1 verdict) → H-2 State 7 start body → H-3 replacing direct entry → R5-4c3c remaining 1-pixel minimap difference and transition lifetime → R5-4c4 inventory and shared HUD → R5-4d UberRoot panels → R5-3 per-type drawing → R5-5 edge scrolling/34-route L4a → R6 rules/input. The full periodic regression runs every four units; the latest, 1.432, passed 8,929 with 0 failures, and the run due at 1.436 was missed, so it will be run before the next unit is committed. Tutorial instructions DN-TUT-1–4, automatic resolution/FSR switching DN-RES-1–4, output frames DN-FR-1–4, six languages DN-LANG-1–4, modding MOD-2–5, the first-Edit loading window DN-EDLOAD-1–2 (December 2 user request; the mission loading window must be ported first), the CP LAN fixes DN-MP-02–08, the Priest Training completion record (CP1433), first-run behavior, Galmuri11 on screen and the window-icon check also remain, along with the phase 16 DLSS 4.5 evaluation (DN-DLSS-1–3) and Linux/macOS support added to AGENTS.md on December 1. Mission start states remain at 0/34 and it is still not playable; cpppj verification is not counted as dotnetpj completion. The last verified distribution ZIP is 1.251 (with the English and German intros); later units have not been packaged yet. [DN handover](LEFT_JOBS.dotnetpj.md).

## Latest HTML + JavaScript status (webpj)

After “click to start”, the browser runs 31 missions, demos and Skirmish, with menus, chat, English/Korean/Japanese/German/French/Spanish scripts, Galmuri11, Reset All, localStorage progress saving and copying/loading settings and progress as JSON. The logical screen is at most 1280×720/800/960/1024 depending on the aspect ratio, and larger windows only scale the CSS/DPR display (E1488). The Options output-frame setting allows only the original-based Basic mode and keeps Enhanced locked (E1503). WebMCP was verified on supported Chromium with real input, PNG and WebM with sound/downloads, and normal play was confirmed on unsupported browsers. The web version does not provide Edit, User Made Campaigns, multiplayer, the CD intro, resolution/fullscreen settings, FSR or quitting the game; of these, Edit, multiplayer, resolution/fullscreen, FSR and quitting are handled by elecpj, which shares the same source.

After the E1381–E1504 work on HUD/State lifetime, tutorial instructions, display performance and high DPI, Japanese, Outposts, the shared mod API and management, user follow-ups, Skirmish selection icons, the production grid, Basic/Enhanced-locked output frames and German, French and Spanish, E1505 fixed the completion records of Priest Training stages 1 and 2, E1511 finished judging 33 rows of cpppj changes for the web, E1518 made the Korean main-menu buttons 84×20 like cpppj (75×20 in English), and E1541 scaled the title on the main menu and the click-to-start screen to the screen height in its original aspect ratio (button size, input and the intro order unchanged). The elecpj units from E1506 on only added extension points to the shared source, keeping the web's default behavior and screens. E1542–E1602 likewise added what elecpj editing needs to the shared source — world installation, the installation-snapshot range, connection/transmission, the Client's default receivers, menu/music state and editor pointer hooks — without changing the web's default behavior, and completed the old menu-oracle conditions (E1544). The latest periodic full regression is E1600, 7,122/7,122 on both Node 26 and Node 22.

The E1499 test-only tool supports 1,000,000 starting SP and a 0.1× action interval at Hard for the player's side, and Easy with a 10× action interval for enemies, without changing the default funds or rules of the distributed game. The user has completed campaigns 1-1–1-6 (November 29), 1-3–1-6 and 2-1–2-3 (reported December 1) and 2-4, 2-5 and 3-1 (December 2, E1550) and the eight Priest Training stages other than "Secret" in real play, with no campaign progression problems. Still remaining are campaigns 3-2–3-5, Priest Training "Secret", later tutorial objectives and user review of the Korean and three new languages' text (M4); Basic display on physical 60/120 Hz screens, moving between monitors, OS scaling and widescreen combat/listening (M5); mod conformance checks after DN implements its part; registering the 46 cpppj files outside the map at the next rebaseline; and 14 bugs that need reproduction details. [WB handover](LEFT_JOBS.webpj.md), [user play results](docs/webpj-manual-play-results-20261201.md), [WebMCP](docs/webpj-webmcp-20261126.md), [shared mod API](docs/netstorm-common-mod-api-v0-20261128.md), [six languages](docs/webpj-six-languages-20261129.md), [output frames](docs/webpj-frame-output-basic-20261129.md).

## Latest Electron status (elecpj)

Since its creation on December 1, units E1506–E1520 completed the layout and the real-window shell (EL-0–1); platform extension points in the shared source and local Japanese fonts (EL-2); the user data root, `Saves/options.cfg` round trips in cpppj's format, read-only installs and quitting after a confirmed Reset All (EL-3); detailed log files (EL-4); and quitting the game plus instant switching between seven resolutions (EL-5a/b). Units E1521–E1540 added fullscreen switching from both Options screens and Alt+Enter with confirmation/15-second rollback, saved settings restored on restart, edge scrolling at the monitor edge outside the letterbox and the original F12 cursor (EL-5c1/c2); packaging with pinned tools, the original PE icon and external fonts (EL-11a); the original favicon and a Windows window icon with 0 differing pixels at 16/32 (EL-11e); and Windows x64/ARM64 distribution ZIP scripts (EL-11b1/b2; the x64 package was run after extraction). For Edit, the protected-file device, atomic saves, map list/metadata, migration ledger, list IPC and 50-row two-column scrolling (EL-8a) and the selected/new parents, Subscriber, Fort file device, Template/Client-registered Fort saving, existing-install outer layer, Player, WorldFinish and post-checkpoint parents (EL-8b1–b2d4, c1) were checked against original x86 observations or cpppj tests and PE static order. E1542–E1602 joined these parents to a real editing Session and World (EL-8b2): the existing map (TEST01) and newly named maps open from the product Edit list; Edit ▸ Save as with reopening, Game ▸ Main Menu with the recent-save question, all/single bridge quality, plain/Ctrl left-click cycling, SetOwner and destroying Hard bridges are wired to the real window and mouse. In two-way cross-opening, where cpppj opens and saves a Fort saved by Electron and Electron reopens it, all 7,269 assets and 896 bridges match, completing saving (EL-8c). Only `window.netstormHost` from the sandboxed preload is exposed to the renderer, with no Node.js APIs, and the web defaults keep matching the existing oracle screens and dumps. It was paused again at the user's request on December 2 after E1602; on resumption from E1603, the shared loading-window work in webpj and the first-Edit list migration loading window (EL-EDLOAD-0–2, December 2 user request and decision) come first, then Edit — menus for other object TYPEs → moving/placing objects → islands → Test Battle → scenario UI — then LAN with the built-in local server (EL-9), FSR (EL-6), MCP (EL-7), known bugs (EL-10), Linux/macOS packages (EL-11c/d) and security (EL-12). Multiple monitors (EL-5c3) and real ARM64 hardware (EL-11b3) remain as physical-environment checks. All fonts are bundled in the distribution's `fonts/` so it also works offline (the user's December 1 decision, now matched by AGENTS `309ffd034`; only webpj falls back to the Google Fonts CDN), the intro movies are left out for now, and because the local server is built into the game, no executable other than `Netstorm.exe` is produced. [elecpj plan](docs/elecpj-plan-20261201.md), [WB handover section 7](LEFT_JOBS.webpj.md#elecpj).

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
| `elecpj/` | Electron edition (shares webpj's game source; main process, preload, renderer entry, packaging/Windows distribution scripts, tests and porting map) |
| `assets/game-data/` | Clone graphics, maps, missions, music and sound effects |
| `assets/lang/` | Shared translations (Korean, Japanese, German, French and Spanish translation tables and mission/help text). Used by cpppj, webpj and elecpj; dotnetpj will adopt them later. |
| `fonts/` | Galmuri11 for Korean and Noto Sans fonts for other languages. dotnetpj packages external Galmuri11 files; screen wiring is pending. |
| `docs/` | Analysis evidence, reconstruction, build, gameplay and verification notes |
| `tools/`, `analyzeManager/` | Static analysis, original-game observation and verification tools |
| `originals/`, `originalCD/` | Original version 10.78 and CD version 10.72 analysis material |
| `original1037/`, `originalPatches/` | Original version 10.37 comparison material and the 10.37 → 10.62 patch (NSP1062) |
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

Run the commands below from the project root (`NetstormReborn`). The game is written in C# with MonoGame DesktopGL, and the target framework is `net10.0`. The executable project is `Netstorm.Game` (output `Netstorm.exe`); it currently runs up to the menus and development mission loading, and world gameplay is not available yet.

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

# Running the Electron edition (elecpj, in development)

It needs the same Node.js as webpj (22.13 or later on 22.x, or 24 or later). Because it borrows webpj's webpack and ESLint, install webpj's dependencies first. Opening an Electron window follows the separate-window execution-confirmation rules in AGENTS.md.

```powershell
npm --prefix webpj ci
npm --prefix elecpj install
npm --prefix elecpj run build
npm --prefix elecpj start
```

The window-free checks are `npm --prefix elecpj test`, `run lint`, `run port-map` and `run boundaries`; `run test:shell`, `test:quit` and `test:display` open real windows and follow the same confirmation rules. Settings, progress and logs are saved under `%USERPROFILE%\Saved Games\Netstorm\` on Windows and `$HOME/.netstorm/` on Linux and macOS, and Electron's own profile also lives there in `ElectronProfile`. Electron is version 45.5.0. Windows distribution ZIPs are built with `elecpj\package-windows-x64.bat` or `elecpj\package-windows-arm64.bat`, passing the save path including the file name as an argument or typing it when asked (an empty value cancels; an existing file with the same name is kept and the script fails); after extraction the game runs directly from `Netstorm.exe` without installing Node.js. The x64 package was run after extraction, the ARM64 package has only been checked statically, and the Linux and macOS scripts are not written yet (EL-11). [elecpj usage](elecpj/README.md)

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
