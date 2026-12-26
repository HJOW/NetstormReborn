# NetStorm 11.01 MOD 제작 안내

새 3개 언어 튜토리얼·API의 [문서 색인](../../moddev/index.html)이 있습니다.

[English](mod-development.en.md) · API **0.1.0**, 패키지 형식 **1**, 2026-12-25 기준. 게임 버전11.01과 API 버전은 별개입니다.

<a id="support"></a>
## 지원 범위

MOD는 JavaScript ES 모듈로 사건을 받아 공개 상태를 읽고 일반 플레이 입력을 예약합니다. 게임 규칙·생산·전투·난수·입력 처리는 원래 호스트가 담당합니다. 전체 유닛 검색, 내부 객체/SID/주소, 직접 SP·피해·기술 변경, 전용 UI, 파일·네트워크·OS 기능은 공개하지 않습니다.

| 플랫폼 | 현재 상태 |
| --- | --- |
| cpppj/Windows | QuickJS-ng0.18.0, 모드별 VM. 단일 플레이·일치하는 로컬 TCP/IP 전투·기존 ID 복구·관리/배포 검증 완료. 편집기와 새 ID 중도 참가는 지원하지 않음 |
| webpj | 공통 패키지/API·기준 구현·관리 지원. 불투명 iframe 안 전용 Worker 사용. 브라우저 모드는 멀티플레이 대상이 아니며 QuickJS의 강제 메모리/스택 바이트 상한을 보장하지 않음 |
| elecpj | webpj와 같은 API·실행 방식. 로컬 TCP/IP 전투와 기존 ID 복구에서도 동작하며 cpppj·dotnetpj와 같은 전투에 들어갈 수 있음 |
| dotnetpj/Windows | cpppj와 같은 QuickJS-ng0.18.0과 한도. 단일 플레이·로컬 TCP/IP 전투·기존 ID 복구·관리 화면 지원. 편집기와 새 ID 중도 참가는 지원하지 않음 |

CPP의 실제 검증은 진입/대기·입력·생산/건설·TCP 복구 등의 기록 범위입니다. 모든 시나리오 자연 완주·실물 LAN·다른 OS/ARM의 검증을 뜻하지 않습니다. [CPP 관문](../exe/cpp-mod-distribution-1429-20261130.md)·[DN 계획](../dotnet-modding-port-plan-20261130.md).

<a id="quick-start"></a>
## 먼저 실행하기

1. 배포 ZIP을 모두 풀고 최상위 `Netstorm.exe`를 실행합니다. 저장소에서는 [hello-observer.nsmod.json](../../shared/modding/v0/examples/hello-observer.nsmod.json)을 받습니다. 최신 안내 동봉 ZIP은 `examples/modding/`에도 이 파일을 넣습니다.
2. **Options → Manage Mods → Import File**에서 UTF-8 `.nsmod.json`을 선택합니다. 한국어 UI는 **옵션 → 모드 관리 → 파일 가져오기**입니다. 같은 ID는 교체 확인이 필요하며 취소하면 기존 자료를 보존합니다.
3. 가져오기/교체 직후에는 **꺼짐**입니다. 상세 화면에서 **Enable/켜기**를 선택하고 다음 미션 또는 새 전투에 진입합니다. 현재 미션에 즉시 주입되지 않습니다.
4. 튜토리얼의 실제 브리핑은 직접 닫고 3게임초 이상 기다립니다. 예제는 전투 명령을 보내지 않으며 시작 상태/참가자·시각·선택·별도 난수를 기록합니다.
5. `%USERPROFILE%\Saved Games\Netstorm\logs\yyyyMMddHHmmss.log`에서 `mod example.hello-observer`를 찾습니다. 시작 시 `warn` 한 번으로 파일을 열고 뒤 `info`가 이어집니다. 배포 원천/`game` 디렉터리에 로그를 쓰지 않습니다.

기존 [session-observer](../../shared/modding/v0/examples/session-observer.nsmod.json)는 INFO만 사용합니다. INFO는 경고/오류가 처음 생기기 전에는 메모리에만 보관되므로 정상 실행해도 로그 파일이 없을 수 있습니다. `log`는 게임 채팅을 보내는 기능이 아닙니다.

<a id="package"></a>
## 패키지 작성

아래를 UTF-8 `hello-observer.nsmod.json`으로 저장하면 됩니다. `modules`의 값은 JavaScript 문자열이므로 줄바꿈은 JSON의 `\n`, 따옴표는 JSON 이스케이프를 사용합니다. 처음에는 동봉 파일을 복사해 수정하는 편이 쉽습니다. 예제 코드의 주석은 프로젝트 규칙에 따라 한국어입니다.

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

필수 최상위 키는 `format`, `formatVersion`, `manifest`, `modules`뿐이며 다른 키는 거절합니다. `modules`는 상대 파일 이름→원문 사전이며 엔트리의 **default export는 동기 함수**여야 합니다. 모듈 최상위 코드는 활성 세션의 로드 때 평가되며 설치/정적 검증 때 실행되지 않습니다.

| manifest 필드 | 규칙 |
| --- | --- |
| `id` | 소문자 영문자로 시작, 영문 소문자/숫자의 구간을 `.` 또는 `-`로 연결. 최대64 UTF16단위. 예: `myteam.bridge-helper`. 밑줄·빈 구간 불가 |
| `name` | 표시 이름, 1~80 UTF16단위 |
| `version` | 정확한 `X.Y.Z` 비음수 십진수, 선행0 불가(0 자체는 허용), 최대32단위. `1.0.0` 가능, `^1.0.0`/사전 릴리스 불가 |
| `apiVersion` | 정확히 `0.1.0`. 게임 버전 `11.01`을 넣지 않음 |
| `entry` | `main.js` 등 패키지 내 실제 `.js` 경로, 최대128단위 |
| `description` | 선택, 최대1,024단위 |

파일 키의 각 디렉터리/확장자 앞 이름은 ASCII 영숫자·`_`·`-`이며 `/`로 구분합니다. `lib/report.js`는 가능하고 절대 경로·역슬래시·`.`/`..` 구간·URL/쿼리/해시·인코딩 우회·Windows 예약 이름(CON/COM1 등)·대소문자만 다른 파일·중복 JSON 키는 불가합니다. `.js` 확장자를 포함하세요. JSON/원문은 올바른 UTF-8이어야 하며 단독 surrogate 문자는 거절합니다.

모듈 참조는 패키지 내부의 **정적 상대** import/export만 허용합니다. `import { report } from './lib/report.js'`와 `lib` 안에서 `../main.js`는 정규화 결과가 루트 안이면 가능합니다. 순환 모듈도 허용하지만 ES 모듈의 초기화 규칙을 지켜야 합니다. bare/NPM import·외부 URL·동적 `import()`·`import.meta`·import 속성·async/await는 거절합니다. 외부 라이브러리는 허용 구문으로 묶어 모듈 사전에 포함해야 하며 런타임 다운로드는 없습니다.

CPP 호스트는 사용자 `Mods/<id>/manifest.json`과 정적 모듈을 읽는 디렉터리 표현도 갖지만 UI 설치 상태와 원문을 함께 검증합니다. 폴더만 복사하면 설치/활성되는 것으로 간주하지 마세요. 사용자 배포와 업데이트는 `.nsmod.json`을 관리 화면으로 가져오는 경로를 권장합니다. `Saves/mods.json`을 수동 편집할 필요가 없습니다.

<a id="validation"></a>
## 실행 전 검증

소스 체크아웃과 Node.js가 있으면 저장소 루트에서 실행합니다. 게임 배포를 실행하는 사용자에게 Node.js는 필요하지 않습니다.

```powershell
node tools/validate_mod_package.mjs shared/modding/v0/examples/hello-observer.nsmod.json
node tools/validate_mod_package.mjs MyMod.nsmod.json MyMod.normalized.nsmod.json
```

실제 WB 검증기와 고정 Acorn8.19.0이 모든 모듈의 AST·선언·참조를 검사합니다. **guest를 실행하지 않습니다.** 두 번째 인자는 선택적인 새 정규화 파일이며 기존 파일은 덮지 않습니다. 성공은 종료0과 ID/버전/모듈 수·정규화 UTF8 SHA256, 실패는 종료1과 오류입니다. 구문 통과가 등록 함수/게임 동작 성공을 보장하지 않으므로 실제 관리 화면과 미션에서도 확인하세요.

LAN 내용 해시는 파일의 보기 좋은 공백/바깥 줄바꿈이 아니라 WB의 **정규화 JSON 문자열**입니다. 모듈 원문 안 주석/공백도 문자열 바이트이므로 바뀌면 내용 해시가 바뀝니다. 정규화를 직접 재구현하거나 단순 `JSON.stringify` 입력 순서에 의존하지 마세요.

<a id="api"></a>
## 공개 API와 값

등록 함수 인수 이름은 자유이며 공개 계약은 `netstorm`입니다. 객체/`commands`는 동결됩니다. 조회는 변경해도 게임에 반영되지 않는 새 값 사본입니다. 등록 시 조회는 세션 없는 초기값이며, 실제 미션 데이터는 `sessionStart` 이후 조회하세요. 조회/명령은 등록 또는 동기 콜백 안에서 호출합니다.

| 이름 | 인수와 결과 |
| --- | --- |
| `apiVersion`, `modId` | 읽기 전용 문자열 |
| `on(name, handler)` | 사건에 동기 함수를 등록하고 양의 정수 구독 번호 반환. 등록 순서로 호출 |
| `off(subscription)` | 자기 구독 제거 시 true, 이미 없으면 false. 사건 중 바꾼 구독 목록은 이후 사건에 적용 |
| `getState()` | `{sessionId,mission,gameSeconds,localOwner,paused,logicalSize:{width,height},mapRect:{left,top,right,bottom}}`. 세션 없으면 sessionId/mission/localOwner=null·gameSeconds=0. `session-1` 등은 내부 SID가 아님 |
| `getPlayers()` | owner순 `{owner,stormPower,allies}` 배열. owner1~8·자기 제외 동맹 번호순. 실제 로그인/AI brain 참가자만 포함. 세션 없으면 `[]` |
| `getSelection()` | 대표 선택의 `{typeId,owner,health}` 또는 null. 원본 TYPE 번호·owner0~8·정수 현재 HP이며 객체 식별자가 아님 |
| `randomInt(limit)` | limit 정수1~4,294,967,295, 결과0 이상 limit 미만. 모드 전용 난수만 소비 |
| `log(level,text)` | info/warn/error와 문자열. 모드 ID/사건 번호를 플랫폼 로그에 기록 |
| `commands` | 아래7개 예약 메서드. 현재 요청 사건 안의 양의 정수 명령 번호 반환 |

경계를 넘는 데이터는 유한 숫자·문자열·불리언·null·배열·평범한 객체입니다. NaN/Infinity/BigInt/함수/접근자/순환 객체는 전달할 수 없습니다. 보통 문자열 길이는 JS UTF16 code unit, 파일/메시지 크기는 UTF8 바이트입니다.

<a id="commands"></a>
## 입력 명령

| `netstorm.commands` 메서드 | 의미 |
| --- | --- |
| `click(x,y,button='left',modifiers={})` | 현재 논리 화면 안 정수 좌표, left/right·`{shift:boolean,control:boolean}`. 두 입력을 원자적으로 예약 |
| `pressKey(key,modifiers={})` | 허용 키의 누름/뗌. 임의 키/OS 입력·반복 기능 없음 |
| `selectPriest()` | `pressKey('p')` |
| `nextUnit(add=false)` | `pressKey('n',{shift:add})` |
| `produceBridge(slot)` | 정수0~5 → q/w/a/s/z/x. 현재 덱 항목 취득이며 생성/배치 완료가 아님 |
| `repeatProduction()` | `pressKey('d')` |
| `rotatePiece()` | `pressKey('c')`, 원래 회전 방향 옵션 적용 |

허용 키는 `p r n h q w a s z x e d c ArrowLeft ArrowRight ArrowUp ArrowDown`입니다. API 문자열은 대소문자를 구분합니다. 좌표는 FSR 출력/모니터 픽셀이 아닌 `logicalSize` 기준이며 `mapRect`로 실제 지도 영역을 구분합니다.

명령은 **다음 원래 입력 단계 직전**에 같은 큐로 들어갑니다. `queued`는 큐 수용이며 생산·건설·이동 성공이 아닙니다. SP·기술·현재 선택·지형 판정은 원래 처리기를 따릅니다. pause·브리핑/모달·채팅·미완료 로그인에서는 `inputBlocked`가 됩니다. 모드 입력으로 브리핑을 넘길 수 없으며 사람이 정상 입력으로 닫아야 합니다. 큐 포화·바뀐 세션/화면도 다시 판정합니다. [TCP 입력 예제](../../shared/modding/lan-v1/examples/tcp-probe.nsmod.json)는 p의 결과를 기다리고 실제 선택을 별도로 조회하는 완성 예입니다.

<a id="events"></a>
## 사건과 수명

| 사건 | 공통 `name,sequence` 외 필드 |
| --- | --- |
| `sessionStart` | `sessionId,mission,gameSeconds`: 실제 준비 완료 뒤 한 번 |
| `tick` | `sessionId,gameSeconds`: 시작 후1게임초부터. 지연으로 여러 초가 지나도 경계당 한 번, 다음 기한은 현재+1 |
| `commandResult` | `sessionId,results:[{eventSequence,commandId,status,code}]`: 요청 번호순. queued/rejected, queued의 code는 null |
| `sessionEnd` | `sessionId,mission,gameSeconds,reason`: leave/restart/replace/destroy. 마지막 사본으로 한 번, 새 명령 거절 |

순서는 같은 경계의 시작 → 직전 명령 결과 → tick → 종료, 그 안에서 ASCII 모드ID → 콜백 등록 → 호출 순서입니다. sequence는 **모드/미션별로1부터** 증가합니다. 모든 모드는 같은 경계의 상태를 읽으며 결과 사건에서 만든 새 결과는 다음 경계로 미룹니다. 결과는 경계당 한 번/최대16개, tick도 한 번입니다. 구독/RNG/VM은 새 미션마다 초기화되고 종료 후 남은 요청/늦은 메시지는 버립니다. gameSeconds는 공개 경계 사이에서 역행하지 않으며 OS 시각의 절대값이나 벽시계 경과로 해석하지 마세요.

<a id="determinism"></a>
## 결정론과 격리

시간은 사건의 `gameSeconds`와 두 표본의 차이를 사용합니다. Date/performance·타이머·Math.random/crypto·파일/네트워크/OS·eval/Function/Wasm 추가 컴파일·비동기 handler/Promise/thenable은 지원하지 않습니다. JS에서 숨긴 생성자를 우회해 추가 코드를 컴파일하는 것도 허용되지 않습니다. API에 없는 전역의 우연한 존재를 호환 기능으로 사용하지 마세요.

`randomInt`는 최초 세션 seed의 십진 문자열+LF+modId를 FNV-1a32로 해시하고 xorshift32(13/17/5, 상태0은0x6d2b79f5)로 전진해 `% limit`을 반환합니다. 다른 모드나 게임 RNG를 소비하지 않습니다. `Math.sin/cos/atan2/pow`는 동일 `stdlib-fdlibm-js-v0` JS 번들을 사용합니다. 다른 초월함수의 엔진 간 binary64 일치는 보장하지 않으므로 재현 입력 판단에 의존하지 마세요. float32/오차 허용으로 비트 일치를 대신하지 않습니다. 자원 초과 여부까지 서로 다른 CPU에서 같다는 보장은 없습니다.

<a id="limits-errors"></a>
## 한도와 오류

| 항목 | 한도 |
| --- | --- |
| 설치/활성 MOD | 최대8 |
| 패키지/단일 모듈/모듈 수 | 1,048,576B / 262,144B / 32 |
| 구독 | 모드당32 |
| 명령/결과/로그 | 사건당8명령·8로그, 결과 사건당16항목 |
| 로그 문자열/경계 메시지 | 1,024 UTF16단위 / 65,536 UTF8바이트 |
| 등록/사건 시간 | 1,000ms |
| cpppj·dotnetpj QuickJS 메모리/스택 | 모드당16,777,216B / 262,144B. 웹과 elecpj는 같은 hard byte limit 없음 |
| tick | 1게임초, 경계당 최대1회 |
| LAN 구성 | 4,096B·최대8활성 |

공개 오류 코드는 `invalidArgument`, `unsupportedVersion`, `invalidPackage`, `moduleNotFound`, `permissionDenied`, `quotaExceeded`, `noSession`, `staleSession`, `inputBlocked`, `queueFull`, `scriptError`, `timeLimit`, `disposed`입니다. 동기 API의 `ModError`는 code/message를 읽어 처리할 수 있고 입력 처리 결과는 `commandResult`로 확인합니다. 검증 거절은 설치 전에 표시됩니다. 등록/사건의 처리되지 않은 예외·시간/메모리/스택 초과는 해당 MOD를 중지하며 다른 MOD와 게임은 계속합니다. 실패 사건의 미반영 요청/로그는 폐기합니다.

현재 설치 원문이 오류를 낸 원문과 같으면 다음 설정도 꺼지고 마지막 오류를 기록합니다. 이미 다른 원문으로 교체/삭제한 설치는 옛 오류로 끄거나 되살리지 않습니다. 다음 설정을 다시 Enable해도 현재 오류 난 실행을 되살리지는 않습니다. 새 미션에서 재시도하세요. 저장 실패는 별도 오류이며 손상 설정을 자동으로 덮지 않습니다.

<a id="installation-lan"></a>
## 저장·업데이트·LAN

cpppj·dotnetpj·elecpj의 Windows 기본 사용자 경로는 `%USERPROFILE%\Saved Games\Netstorm\` 아래 `Mods/<id>/`, `Saves/mods.json`, `logs/`입니다. `NETSTORM_USER_DATA`는 검사 도구용 별도 루트를 지정할 수 있습니다. 설치 자산을 직접 바꾸는 대신 관리 화면에서 명시 교체하세요. Reset All 최종 확인은 설치 MOD·설정·진행도 지우고 종료하며 CustomMaps/logs는 보존합니다. 웹은 `localStorage`의 `netstorm.mods.v0`를 사용합니다.

LAN 전투는 각 참가자가 같은 활성 목록/버전/정규화 패키지 SHA256·신뢰 API/고정 수학 바이트를 가져야 합니다. 관리 설치 목록 전체가 아니라 **활성** 목록을 ASCII ID순으로 비교합니다. `modListMismatch` → `modVersionMismatch` → `modContentMismatch` → `modRuntimeMismatch` 순으로 진입 전에 거부합니다. DLL/EXE 버전 표기나 파일 이름이 같다는 사실만으로 일치를 판정하지 마세요. 가장 쉬운 준비는 같은 11.01 배포와 같은 MOD 패키지를 각 참가자가 가져오는 것입니다.

전투 시작 때 원문/설정/seed를 고정합니다. 관리 교체·끄기·삭제는 다음 설정만 바꾸고 현재 전투는 원문을 유지합니다. **기존 참가자 ID의 복구도 최초 원문/seed와 해당 참가자의 로컬 오류 중지를 유지**합니다. 다음 설정 Enable이 현재 복구 오류를 해제하지 않습니다. 복구 파일은 호스트가 관리하므로 직접 편집/복사해 합의를 우회하지 마세요. 새 ID 중도 참가와 서로 다른 모드 구성을 자동 변환하는 기능은 없습니다. 모드의 입력은 각 참가자 로컬 입력이며 원래 게임 네트워크가 결과를 전달합니다.

<a id="references"></a>
## 확인할 자료

- [공통 API 설명](../netstorm-common-mod-api-v0-20261128.md)·[정확한 이름/한도 JSON](../../shared/modding/v0/contract.json)·[manifest 스키마](../../shared/modding/v0/manifest.schema.json)·[LAN 계약](../netstorm-common-mod-lan-v1-20261130.md)
- [공통 적합성 입력/수학 벡터](../../shared/modding/v0/conformance/README.md)·[CPP 바인딩 상태](../../shared/modding/v0/cpp-bindings.json)·[DN 단계 계획](../dotnet-modding-port-plan-20261130.md)
- [QuickJS 출처/라이선스](../../cpppj/third_party/quickjs-ng/provenance.json)·[Acorn 출처](../../cpppj/third_party/acorn/provenance.json)·[고정 수학/전체 고지 색인](../../cpppj/assets/modding/v0/math-sources.json)

저장소 링크는 소스 체크아웃 기준입니다. 배포본의 같은 위치는 `modding/v0/`(API/수학/Acorn/계약/고지)·`modding/lan-v1/`·`examples/modding/`·`third-party/`입니다. 두 제작 안내는 배포의 `docs/modding/`에도 동봉합니다. MOD에 외부 코드를 넣으면 해당 코드의 라이선스와 고지를 함께 전달하세요. 게임 배포의 고지가 추가 라이브러리의 배포 의무를 대신하지 않습니다.
