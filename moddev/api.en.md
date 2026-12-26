# NetStorm 11.01 mod API reference

[한국어](api.ko.md) · [English](api.en.md) · [日本語](api.ja.md)

API **0.1.0**, package format **1**. This is distinct from game version 11.01. Follow the [tutorial](tutorial.en.md) for a step-by-step introduction.

<a id="support"></a>
## Supported platforms

A MOD is a JavaScript ES module that receives events, reads public snapshots and schedules ordinary game input. The native host owns game rules, production, combat, RNG and input processing. The API does not expose world-wide unit searches, internal objects/SIDs/addresses, direct SP/health/technology changes, custom UI, files, networking or OS access.

| Platform | Current status |
| --- | --- |
| cpppj/Windows | QuickJS-ng 0.18.0, a separate VM per MOD. Single-player, matching local TCP/IP battles, existing-ID recovery, management and distribution are validated. Editor MODs and new-ID joining during a battle are unsupported |
| webpj | Shared package/API, reference implementation and management are available. A dedicated Worker runs inside an opaque-origin iframe. Browser MODs do not support multiplayer or the same hard heap/stack byte caps as QuickJS |
| elecpj | Same API and execution model as webpj. Also runs in local TCP/IP battles and existing-ID recovery, and can share a battle with cpppj and dotnetpj |
| dotnetpj/Windows | Same QuickJS-ng 0.18.0 engine and limits as cpppj. Supports single-player, local TCP/IP battles, existing-ID recovery and the management screen. Editor MODs and new-ID joining during a battle are unsupported |

CPP validation covers recorded entry/waiting, input, production/construction and TCP recovery cases. It does not establish complete natural campaign playthroughs, physical LAN tests or other OS/ARM support. See the CPP distribution gate and DN plan.

<a id="package"></a>
## Create a package

Save the following as UTF-8 `hello-observer.nsmod.json`. Module values are JavaScript strings: use JSON `\n` for newlines and escape quotes appropriately. Copying and editing the supplied file is a useful starting point. Code comments remain Korean in both guides under the project's source-comment rules.

```json
{
  "format": "netstorm-mod-package",
  "formatVersion": 1,
  "manifest": {
    "id": "example.hello-observer",
    "name": "Hello observer",
    "version": "1.0.0",
    "apiVersion": "0.1.0",
    "entry": "main.js",
    "description": "Reads public state and opens a diagnostic log without changing game input."
  },
  "modules": {
    "main.js": "// 미션마다 새 API와 별도 난수 상태를 받는다.\nexport default function registerMod(netstorm) {\n    // 경고 한 번으로 진단 파일을 열고 현재 미션/참가자 사본을 기록한다.\n    netstorm.on('sessionStart', () => netstorm.log('warn', JSON.stringify({ state: netstorm.getState(), players: netstorm.getPlayers() })));\n    // 1게임초 사건의 조회와 독립 난수를 기록하며 입력은 요청하지 않는다.\n    netstorm.on('tick', () => netstorm.log('info', JSON.stringify({ state: netstorm.getState(), selection: netstorm.getSelection(), sample: netstorm.randomInt(100) })));\n}\n"
  }
}
```

The only top-level keys are `format`, `formatVersion`, `manifest` and `modules`; unknown keys are rejected. `modules` maps relative filenames to source strings. The entry's **default export must be a synchronous function**. Top-level module code is evaluated when an enabled session loads it, never during import or static validation.

| Manifest field | Rule |
| --- | --- |
| `id` | Starts with a lowercase letter; lowercase alphanumeric segments separated by `.` or `-`. At most 64 UTF16 units. Example: `myteam.bridge-helper`. No underscores or empty segments |
| `name` | Display name, 1–80 UTF16 units |
| `version` | Exact nonnegative decimal `X.Y.Z`, no leading zeroes except zero itself, at most 32 units. `1.0.0` is valid; ranges/prereleases are not |
| `apiVersion` | Exactly `0.1.0`, not the game version `11.01` |
| `entry` | An existing package `.js` path such as `main.js`, at most 128 units |
| `description` | Optional, at most 1,024 units |

Path components and filename stems use ASCII letters/digits/`_`/`-`, separated by `/`. `lib/report.js` is valid. Absolute paths, backslashes, `.`/`..` file-key segments, URLs/query/hash/encoded escapes, Windows reserved names such as CON/COM1, case-only duplicate paths and duplicate JSON keys are rejected. Include the `.js` extension. JSON/source must be valid UTF-8; lone surrogate characters are rejected.

Only package-internal **static relative** imports/exports are allowed. `import { report } from './lib/report.js'`, or `../main.js` from inside `lib`, is allowed if the resolved path stays inside the package. Static cycles are allowed, subject to normal ES module initialization rules. Bare/NPM imports, external URLs, dynamic `import()`, `import.meta`, import attributes and async/await are rejected. Bundle permitted library code into the module dictionary; there is no runtime downloading.

The CPP host also understands directory-form sources under user `Mods/<id>/manifest.json` plus static modules, but validates them together with installation state and stored package source. Copying a directory alone does not install or enable a MOD. Use management-screen `.nsmod.json` import for distribution and updates; you do not need to hand-edit `Saves/mods.json`.

<a id="validation"></a>
## Validate before running

With a source checkout and Node.js, run these commands from the repository root. Players running the game distribution do not need Node.js.

```powershell
node tools/validate_mod_package.mjs shared/modding/v0/examples/hello-observer.nsmod.json
node tools/validate_mod_package.mjs MyMod.nsmod.json MyMod.normalized.nsmod.json
```

The actual WB validator and pinned Acorn 8.19.0 check every module AST, declaration and reference. **Guest code is never evaluated.** The optional second argument creates a normalized copy and never overwrites an existing file. Success returns 0 and reports ID/version/module count and normalized UTF8 SHA256; failure returns 1 with an error. Static acceptance does not establish that registration or gameplay will succeed: also test through management and a real mission.

LAN content hashes use the WB **normalized JSON string**, rather than outer JSON whitespace or its trailing newline. Comments/whitespace inside module source are string bytes and change the content hash. Do not reimplement normalization or assume arbitrary input-key order passed to `JSON.stringify` is canonical.

<a id="api"></a>
## Public API and values

The registration parameter may have any local name; the public contract is called `netstorm`. The API object and `commands` are frozen. Queries return fresh value copies whose mutation cannot change the game. During registration they contain the initial no-session state; read mission data from `sessionStart` onward. Call queries/commands only during registration or synchronous event callbacks.

| Name | Arguments and return value |
| --- | --- |
| `apiVersion`, `modId` | Read-only strings |
| `on(name, handler)` | Registers a synchronous callback; returns a positive subscription integer. Callbacks run in registration order |
| `off(subscription)` | true if removed, false if already absent. Subscription changes during an event affect subsequent events |
| `getState()` | `{sessionId,mission,gameSeconds,localOwner,paused,logicalSize:{width,height},mapRect:{left,top,right,bottom}}`. With no session, sessionId/mission/localOwner=null and gameSeconds=0. Values such as `session-1` are not native SIDs |
| `getPlayers()` | Owner-sorted `{owner,stormPower,allies}` array. owner 1–8; sorted allies exclude self. Includes actual logged-in/AI-brain participants only. `[]` without a session |
| `getSelection()` | Representative selection `{typeId,owner,health}` or null. Native TYPE number, owner 0–8, current integer HP; not an object identifier |
| `randomInt(limit)` | Integer limit 1–4,294,967,295; integer result from 0 inclusive to limit exclusive. Consumes only this MOD's RNG |
| `log(level,text)` | info/warn/error and a string; records MOD ID/event number in platform diagnostics |
| `commands` | Seven scheduling methods below; return a positive command number within the current requesting event |

Boundary data consists of finite numbers, strings, booleans, null, arrays and plain objects. NaN/Infinity/BigInt/functions/accessors/cycles cannot cross the boundary. String lengths normally count JS UTF16 code units; file/message sizes count UTF8 bytes.

<a id="commands"></a>
## Input commands

| `netstorm.commands` method | Meaning |
| --- | --- |
| `click(x,y,button='left',modifiers={})` | Integer coordinates inside the current logical screen; left/right and `{shift:boolean,control:boolean}`. Queues a press/release pair atomically |
| `pressKey(key,modifiers={})` | Allowed-key press/release. No arbitrary keys, OS input or repeat feature |
| `selectPriest()` | `pressKey('p')` |
| `nextUnit(add=false)` | `pressKey('n',{shift:add})` |
| `produceBridge(slot)` | Integer 0–5 maps to q/w/a/s/z/x. Acquires the current deck item; does not complete production/placement |
| `repeatProduction()` | `pressKey('d')` |
| `rotatePiece()` | `pressKey('c')`; native rotation-direction options apply |

Allowed keys are `p r n h q w a s z x e d c ArrowLeft ArrowRight ArrowUp ArrowDown`, case-sensitive. Coordinates use `logicalSize`, not monitor/FSR output pixels. Use `mapRect` to identify the map portion of the screen.

Commands enter the existing queue **just before the next native input step**. `queued` means queue acceptance, not successful production/construction/movement. Native SP, technology, selection and terrain checks still apply. Pause, briefing/modal dialogs, chat entry and incomplete login produce `inputBlocked`. MOD input cannot dismiss briefings; dismiss them with normal user input. Queue capacity and changed session/screen conditions are rechecked. The complete TCP input example waits for a p-command result and verifies actual selection separately.

<a id="events"></a>
## Events and lifetime

| Event | Fields in addition to `name,sequence` |
| --- | --- |
| `sessionStart` | `sessionId,mission,gameSeconds`: once after the actual session is ready |
| `tick` | `sessionId,gameSeconds`: starts one game second later. At most once per boundary even after a longer delay; next deadline=current+1 |
| `commandResult` | `sessionId,results:[{eventSequence,commandId,status,code}]`: requesting-event/command order; queued/rejected, queued code=null |
| `sessionEnd` | `sessionId,mission,gameSeconds,reason`: leave/restart/replace/destroy. Once with the final snapshot; new commands are rejected |

Within a host boundary the order is start → previous command results → tick → end, then ASCII MOD ID → callback registration → call order. Sequence numbers start at 1 **per MOD per mission**. All MODs read the same boundary snapshot. Results caused by a result callback wait until the next boundary. There is at most one result event with 16 items and one tick per boundary. Subscriptions/RNG/VM reset for each new mission; pending requests/late messages are discarded at termination. Public gameSeconds does not go backwards across boundaries; treat it through differences between samples, not as a wall-clock epoch or elapsed real time.

<a id="determinism"></a>
## Determinism and isolation

Use event `gameSeconds` and differences between samples. Date/performance, timers, Math.random/crypto, file/network/OS access, additional eval/Function/Wasm compilation, asynchronous handlers, Promise and thenables are unsupported. Bypassing hidden constructors to compile additional code is also prohibited. An accidentally available global outside the API is not a compatibility feature.

`randomInt` hashes decimal initial session seed+LF+modId with FNV-1a32, advances xorshift32(13/17/5; zero state becomes 0x6d2b79f5), then returns `% limit`. It consumes neither another MOD's stream nor game RNG. `Math.sin/cos/atan2/pow` use the same `stdlib-fdlibm-js-v0` JavaScript bundle. Other transcendental functions have no cross-engine binary64 guarantee; do not use them to decide reproducible input. Float32 conversion/tolerance does not replace bit equality. Resource-timeout outcomes need not match across different CPUs.

<a id="limits-errors"></a>
## Limits and errors

| Item | Limit |
| --- | --- |
| Installed/active MODs | 8 |
| Package/single module/module count | 1,048,576B / 262,144B / 32 |
| Subscriptions | 32 per MOD |
| Commands/results/logs | 8 commands and 8 logs per event; 16 result items per result event |
| Log string/boundary message | 1,024 UTF16 units / 65,536 UTF8 bytes |
| Registration/event time | 1,000ms |
| cpppj and dotnetpj QuickJS heap/stack | 16,777,216B / 262,144B per MOD. The web profile and elecpj lack equivalent hard byte caps |
| Tick | One game second; at most once per boundary |
| LAN configuration | 4,096B; 8 active MODs |

Public codes are `invalidArgument`, `unsupportedVersion`, `invalidPackage`, `moduleNotFound`, `permissionDenied`, `quotaExceeded`, `noSession`, `staleSession`, `inputBlocked`, `queueFull`, `scriptError`, `timeLimit` and `disposed`. A synchronous API `ModError` exposes code/message; input outcomes arrive through `commandResult`. Validation rejection is displayed before installation. Unhandled registration/event exceptions and time/heap/stack exhaustion stop the affected MOD while other MODs and the game continue. Uncommitted requests/logs from the failed event are discarded.

If the currently installed normalized source matches the failing instance, its next-session setting is disabled and the last error recorded. An old fault cannot disable a replacement or resurrect a deleted installation. Enabling the next setting does not revive the currently faulted instance; retry in a new mission. Storage failure is reported separately, and corrupted settings are not silently overwritten.

<a id="installation-lan"></a>
## Storage, updates and LAN

On Windows, cpppj, dotnetpj and elecpj use `%USERPROFILE%\Saved Games\Netstorm\` with `Mods/<id>/`, `Saves/mods.json` and `logs/`. Test tools may select an isolated root with `NETSTORM_USER_DATA`. Use explicit management-screen replacement instead of modifying installed assets. Final Reset All confirmation deletes installed MODs, settings and progress, then exits; CustomMaps/logs are preserved. The web profile uses the `netstorm.mods.v0` localStorage key.

LAN peers must have matching active IDs, exact versions, normalized package SHA256 and trusted API/fixed-math source bytes. The **active** list is ASCII-ID sorted; disabled installed packages are not part of it. Admission rejects in this order: `modListMismatch` → `modVersionMismatch` → `modContentMismatch` → `modRuntimeMismatch`. Matching EXE/DLL version labels or filenames alone do not establish compatibility. Start with the same 11.01 distribution and import the same MOD packages on every peer.

Each battle freezes its source/configuration/seed. Management replacement, disabling and removal change only the next configuration. **Existing participant-ID recovery retains the original source/seed and that participant's local fault-stop state.** Enabling the next setting does not clear a fault in the recovered battle. Recovery files are host-managed; do not edit/copy them to bypass agreement. New-ID joining and automatic conversion between different MOD configurations are unsupported. Each MOD schedules its participant's local input, and native networking transports the game results.

<a id="references"></a>
## Bundled contracts

[Public contract](reference/contract.json) · [Manifest schema](reference/manifest.schema.json) · [LAN contract](reference/lan-contract.json) · [Tutorial](tutorial.en.md)

Copy this whole directory to preserve links between Markdown, HTML and examples. Source validation commands require a repository checkout. Include the applicable licenses and notices when adding external code to a mod.
