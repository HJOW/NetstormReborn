# NetStorm 11.01 모드 만들기

[English](tutorial.en.md) · [日本語](tutorial.ja.md) · [API 문서](api.ko.md)

이 튜토리얼은 상태를 읽는 모드에서 시작해 파일을 나누고, 마지막으로 사제를 선택하는 일반 입력을 예약합니다. 세 예제는 같은 API 0.1.0을 쓰며 전투·자원·승리 조건을 바꾸지 않습니다. JavaScript의 함수, 객체, import를 알고 있으면 따라 할 수 있습니다.

## 1. 준비와 플랫폼 선택

배포판을 모두 압축 해제합니다. cpppj·dotnetpj·elecpj는 `Netstorm.exe`를 실행하고, webpj는 배포 서버로 제공한 게임을 브라우저에서 엽니다. 웹은 먼저 시작 화면을 클릭합니다. 문서는 `index.html`을 직접 열어도 됩니다. 모드 실행에 Node.js나 별도 QuickJS 설치는 필요하지 않습니다.

| 판본 | 실행기와 저장 | 로그 확인 | 차이 |
| --- | --- | --- | --- |
| cpppj | QuickJS-ng, Windows 사용자 `Mods/`와 `Saves/mods.json` | 사용자 `logs/`의 `.log` | 단일 플레이·LAN, 편집 모드 제외 |
| dotnetpj | 모드별 QuickJS, 같은 Windows 저장 형식 | 같은 `logs/` | Linux/Mac 지원 상태는 해당 배포판 안내 확인 |
| webpj | 격리 iframe의 Worker, 같은 origin의 localStorage | 브라우저 개발자 도구 Console | 멀티플레이·편집기 없음. 저장소 삭제 시 설치도 없어짐 |
| elecpj | 웹과 같은 격리 Worker, 파일 저장 | 개발자 도구 Console과 사용자 로그 | LAN·편집기를 제공하지만 편집 중 모드는 실행하지 않음. 모드에는 Node.js API 없음 |

Windows 사용자 루트는 `%USERPROFILE%\Saved Games\Netstorm`입니다. elecpj의 Linux/Mac 루트는 `$HOME/.netstorm`입니다. 게임 설치 폴더를 수정하지 않습니다. 웹은 같은 주소·프로필로 다시 열어야 같은 저장소를 읽습니다. 네이티브의 `NETSTORM_USER_DATA`는 개발 시험용 격리 루트이며 일반 설치에서는 설정할 필요가 없습니다.

## 2. 첫 예제: 시작과 게임 시각 관찰

1. [01-observer.nsmod.json](examples/01-observer.nsmod.json)을 로컬 파일로 저장합니다. [원문 main.js](source/01-observer/main.js)도 읽어 봅니다.
2. 메인 메뉴 **Options → Manage Mods → Import File**(옵션 → 모드 관리 → 파일 가져오기)에서 JSON을 선택합니다.
3. 가져온 `tutorial.observer`의 상세 화면에서 **Enable/켜기**를 선택합니다. 가져오기만 하면 꺼진 상태입니다.
4. 새 미션으로 `Early Missions`의 두 번째 훈련을 시작하고 표시된 브리핑을 사람이 닫습니다. 약 4게임초 기다립니다. 관리 화면을 닫아야 게임 시간이 흐릅니다.
5. 로그에서 `tutorial-01`을 찾습니다. `start`에는 미션과 참가자 목록, `tick`에는 게임 시각이 있습니다. 일시 정지한 동안 tick은 늘지 않습니다.

```javascript
// 미션 시작과 게임 시간만 관찰하는 등록 함수다.
export default function registerMod(ns) {
    // 최초 경고로 네이티브 로그 파일을 열고 현재 미션 사본을 기록한다.
    ns.on('sessionStart', () => ns.log('warn', 'tutorial-01 ' + JSON.stringify({event: 'start', state: ns.getState(), players: ns.getPlayers()})));
    // 게임 시계 사건은 벽시계 타이머를 대신한다.
    ns.on('tick', event => ns.log('info', 'tutorial-01 ' + JSON.stringify({event: 'tick', gameSeconds: event.gameSeconds})));
}
```

`sessionStart` 이후에 실제 상태를 읽습니다. 조회 결과를 수정해도 게임은 바뀌지 않습니다. `warn`은 오류로 모드를 끄는 명령이 아닙니다. 네이티브 INFO는 첫 경고/오류 전까지 메모리에만 있을 수 있어 처음에 warn을 한 번 씁니다. 예제를 끄려면 메인 메뉴의 관리 화면에서 Disable을 선택한 뒤 새 미션으로 들어갑니다.

## 3. 두 번째 예제: 모듈로 나누기

1. 첫 예제를 끕니다. [02-modules.nsmod.json](examples/02-modules.nsmod.json)을 가져와 켭니다.
2. [main.js](source/02-modules/main.js)와 [lib/report.js](source/02-modules/lib/report.js)를 비교합니다. main은 `import { report } from './lib/report.js'`로 패키지 안 함수를 사용합니다.
3. 같은 새 미션에 들어가 브리핑을 닫고 4게임초 기다립니다. `tutorial-02`의 `tick`에서 선택 사본과 `sample`을 확인합니다.
4. report 함수가 만드는 출력 객체에 읽기 전용 상태 필드를 하나 추가해 봅니다. 예를 들어 `ns.getState().paused`를 출력합니다. 외부 모듈을 내려받는 코드는 넣지 않습니다.

난수는 `ns.randomInt(100)`을 사용합니다. 게임의 난수와 별개이므로 표본을 하나 더 읽어도 전투 난수는 바뀌지 않습니다. `Math.random`, `Date`, 타이머는 사용할 수 없습니다. 같은 ID·같은 초기 seed·같은 호출 순서여야 표본 순서가 같습니다. 새 ID로 바꾸면 별도 난수열이 됩니다.

## 4. 세 번째 예제: 입력과 결과 구별

1. 앞 예제를 끄고 [03-selection.nsmod.json](examples/03-selection.nsmod.json)을 가져와 켭니다. [main.js](source/03-selection/main.js)를 엽니다.
2. 같은 훈련 미션에 들어가 브리핑을 닫습니다. 이 예제는 tick에서 `ns.commands.selectPriest()`를 한 번 예약합니다.
3. `tutorial-03` 로그의 `request` → `result` → `selection`을 확인합니다. 사제 선택이 화면에 나타나며 생산이나 이동은 요청하지 않습니다.
4. `result.status`가 `queued`여도 실제 선택은 뒤의 `ns.getSelection()`으로 따로 확인합니다. `selection.typeId`는 객체 번호가 아니라 TYPE 자료 번호입니다.

`pending`은 결과를 기다리는 동안 중복 입력을 막습니다. `inputBlocked`가 오면 다음 tick에 다시 시도하고, 다른 거부는 로그로 남긴 뒤 멈춥니다. pause·브리핑·채팅 중에는 명령이 거절될 수 있습니다. 모드로 브리핑을 자동 클릭해 넘기지 않습니다. 종료 사건에서는 새 명령을 요청하지 마세요.

## 5. 직접 패키지 만들고 수정하기

패키지는 UTF-8 JSON 하나입니다. 최상위 키는 `format`, `formatVersion`, `manifest`, `modules`입니다. manifest의 ID를 자기 이름으로 바꾸고 `version`을 `1.0.0`부터 올립니다. `apiVersion`은 `0.1.0`으로 유지합니다. `entry`의 default export는 동기 함수여야 합니다. `modules`의 값은 파일 경로가 아니라 JavaScript 원문 문자열입니다.

원문을 수정한 뒤 저장소 루트에서 다음과 같이 JSON을 다시 만들 수 있습니다. 아래 명령은 개발자용이며 기존 패키지를 갱신합니다.

```python
import json
from pathlib import Path
package = Path('moddev/examples/02-modules.nsmod.json')
value = json.loads(package.read_text(encoding='utf-8'))
value['modules']['lib/report.js'] = Path('moddev/source/02-modules/lib/report.js').read_text(encoding='utf-8')
package.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
```

소스 체크아웃에서 `node tools/validate_mod_package.mjs moddev/examples/02-modules.nsmod.json`으로 정적 검사를 합니다. 성공은 종료 0입니다. 실제 guest는 실행하지 않으므로 가져오기·새 미션 실행도 확인해야 합니다. 같은 ID를 다시 가져오면 교체를 확인하며 다시 켜야 합니다. 현재 미션에는 바뀐 코드가 즉시 들어가지 않습니다.

## 6. LAN과 문제 해결

cpppj·dotnetpj·elecpj의 LAN 참가자는 같은 활성 모드 ID·버전·정규화 내용과 신뢰 런타임을 사용해야 합니다. 같은 파일을 각자 가져와 켜고 새 전투를 시작합니다. 웹에는 LAN이 없습니다. 기존 ID 복구는 시작 당시 패키지를 유지하며 새 ID 중도 참가는 지원하지 않습니다.

| 증상 | 확인할 것 |
| --- | --- |
| 설치했지만 로그가 없음 | Enable 여부, 새 미션 여부, 브리핑/관리창 닫힘, warn 이후 로그 파일 확인 |
| 가져오기 거절 | UTF-8 JSON, 정확한 버전, 상대 `.js` 경로, 동기 함수, 정적 상대 import |
| inputBlocked | 정상 입력으로 모달을 닫고 게임을 재개. 큐 수용과 행동 성공을 분리해 확인 |
| 모드가 꺼짐 | 마지막 오류의 code/message 확인. 무한 반복·예외·한도 초과 수정 후 교체/켜기·새 미션 |
| LAN 불일치 | 같은 활성 목록과 원문인지 확인. 파일명만 같거나 주석만 달라도 내용이 다를 수 있음 |

다음에는 [API 문서](api.ko.md)의 입력 명령·한도·오류와 [공개 계약](reference/contract.json)을 참고하세요. 모드에는 전체 유닛 검색, 직접 SP·피해 수정, 파일/네트워크/OS 접근, 전용 UI API가 없습니다.
