# Build a NetStorm 11.01 mod

[한국어](tutorial.ko.md) · [日本語](tutorial.ja.md) · [API reference](api.en.md)

Start with an observer, split it into modules, then queue the normal priest selection input. These three examples use API 0.1.0 and do not change combat, resources or victory conditions. Basic JavaScript functions, objects and imports are sufficient.

## 1. Choose your platform

Extract the complete distribution. Run `Netstorm.exe` for cpppj, dotnetpj or elecpj. Open the served webpj game in a browser and click its start screen first. This documentation itself opens directly through `index.html`. Running mods needs neither Node.js nor a separate QuickJS installation.

| Edition | Runtime and storage | Logs | Differences |
| --- | --- | --- | --- |
| cpppj | Per-mod QuickJS-ng, user `Mods/` and `Saves/mods.json` | User `logs/` files | Single player and LAN; no editor execution |
| dotnetpj | Per-mod QuickJS, same Windows storage format | User `logs/` files | Check the distribution notes for Linux/Mac availability |
| webpj | Dedicated Worker in an isolated iframe; same-origin localStorage | Browser developer console | No multiplayer or editor. Clearing site storage removes installations |
| elecpj | Same isolated Worker as webpj; file storage | Developer console and user logs | LAN and editor available, but mods do not run during editing. No Node.js API in mods |

The Windows user root is `%USERPROFILE%\Saved Games\Netstorm`. On Linux/Mac, elecpj uses `$HOME/.netstorm`. Do not edit the game installation. Web storage belongs to its address and browser profile. Native `NETSTORM_USER_DATA` is an isolated root for development tests; ordinary players need not set it.

## 2. Example one: observe startup and game time

1. Save [01-observer.nsmod.json](examples/01-observer.nsmod.json) as a local file and read its [main.js](source/01-observer/main.js).
2. From the main menu, choose **Options → Manage Mods → Import File**, then select the JSON file.
3. Open the `tutorial.observer` detail page and choose **Enable**. Importing alone leaves it disabled.
4. Start the second training mission under Early Missions. Close the briefing with normal player input, close the manager and wait about four game seconds.
5. Find `tutorial-01` in the logs. `start` contains the mission and participants; `tick` contains game time. Pausing stops game-time progress.

```javascript
// 미션 시작과 게임 시간만 관찰하는 등록 함수다.
export default function registerMod(ns) {
    // 최초 경고로 네이티브 로그 파일을 열고 현재 미션 사본을 기록한다.
    ns.on('sessionStart', () => ns.log('warn', 'tutorial-01 ' + JSON.stringify({event: 'start', state: ns.getState(), players: ns.getPlayers()})));
    // 게임 시계 사건은 벽시계 타이머를 대신한다.
    ns.on('tick', event => ns.log('info', 'tutorial-01 ' + JSON.stringify({event: 'tick', gameSeconds: event.gameSeconds})));
}
```

Read live state after `sessionStart`. Changing a returned copy does not change the game. Logging `warn` does not disable a mod. Native INFO may remain buffered until a warning or error, so the example opens the log with one warning. To stop it, select Disable in the main-menu manager and start another mission.

## 3. Example two: split the source

1. Disable example one. Import and enable [02-modules.nsmod.json](examples/02-modules.nsmod.json).
2. Compare [main.js](source/02-modules/main.js) with [lib/report.js](source/02-modules/lib/report.js). The entry uses `import { report } from './lib/report.js'` to load a packaged function.
3. Start the same fresh mission, close the briefing and wait four game seconds. Inspect `tutorial-02` tick records for the selection copy and `sample`.
4. Add a public field such as `ns.getState().paused` to the report. Do not fetch external code.

Use `ns.randomInt(100)`. It advances a mod-specific generator rather than combat randomness. `Math.random`, `Date` and timers are unavailable. The same ID, initial seed and call order produce the same sample sequence. Changing the ID changes the independent sequence.

## 4. Example three: input and its result

1. Disable the previous example. Import and enable [03-selection.nsmod.json](examples/03-selection.nsmod.json), then open its [main.js](source/03-selection/main.js).
2. Start the same training mission and close its briefing. At a tick the example requests `ns.commands.selectPriest()` once.
3. Look for `request`, then `result`, then `selection` in `tutorial-03` logs. The priest becomes selected; the mod requests no production or movement.
4. Even if `result.status` is `queued`, confirm the effect separately with `ns.getSelection()`. `selection.typeId` is a TYPE asset number, not an object identifier.

The `pending` flag prevents duplicate requests while waiting. An `inputBlocked` rejection is retried on the next tick; other rejections are logged and stop further attempts. Pause, briefings and chat can block input. Mods cannot dismiss briefings; use normal player input. Do not request new commands in `sessionEnd`.

## 5. Edit and rebuild a package

A package is one UTF-8 JSON file. Its top-level keys are `format`, `formatVersion`, `manifest` and `modules`. Give your mod its own manifest ID and increment `version` from `1.0.0`. Keep `apiVersion` at `0.1.0`. The entry default export must be a synchronous function. Each `modules` value is JavaScript source text, not a disk filename.

After editing the source, rebuild its JSON from the repository root. This developer command updates the existing package.

```python
import json
from pathlib import Path
package = Path('moddev/examples/02-modules.nsmod.json')
value = json.loads(package.read_text(encoding='utf-8'))
value['modules']['lib/report.js'] = Path('moddev/source/02-modules/lib/report.js').read_text(encoding='utf-8')
package.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
```

In a source checkout, run `node tools/validate_mod_package.mjs moddev/examples/02-modules.nsmod.json`. Exit 0 means static validation succeeded; it does not execute the guest. Import and run it in a fresh mission too. Reimporting the same ID asks for replacement, after which you must enable it again. Current missions retain their original code.

## 6. LAN and troubleshooting

cpppj, dotnetpj and elecpj LAN participants need matching active IDs, versions, normalized content and trusted runtime. Import the same packages on each machine, enable them and begin a new battle. webpj has no LAN. Existing-ID recovery retains the starting packages; joining a running battle with a new ID is unsupported.

| Symptom | Check |
| --- | --- |
| Installed but no log | Enable it, enter a new mission, close briefings/manager; look for the file after warn |
| Import rejected | UTF-8 JSON, exact versions, relative `.js` paths, synchronous functions and static relative imports |
| inputBlocked | Close the modal with normal input and resume. Separate queue acceptance from action success |
| Mod disabled itself | Inspect the last error code/message. Fix loops, exceptions or exceeded limits, replace, enable and restart the mission |
| LAN mismatch | Compare active lists and exact source. Equal filenames do not imply equal content; even source comments count |

Continue with the [API reference](api.en.md) and [public contract](reference/contract.json). There is no global unit search, direct SP/damage editing, file/network/OS access or custom UI API.
