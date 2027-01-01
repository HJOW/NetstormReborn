# 23차 webpj용 커스텀 맵 — 공통 계약(2027-01-01 등록)

AGENTS.md 23차 요구를 2027-01-01 사용자 지시로 다음 작업에 등록했다. 첫 단계(LAN 나누기)는 [E3088](elecpj-solo-editor-3088-20270101.md)에서, 공유 자리로 옮기기는 [E3089](webpj-shared-editor-3089-20270101.md)에서, 웹 메뉴의 맵 생성과 불러오기는 [E3090](webpj-edit-menu-3090-20270101.md)에서, 편집 화면과 Test Battle은 [E3091](webpj-map-editor-play-3091-20270101.md)에서, 교차 확인과 마무리는 [E3092](webpj-custom-map-finish-3092-20270101.md)에서 끝났다. **6절의 완료 기준을 모두 확인했다.** 작업 항목은 [webpj 인계 0.30절](../LEFT_JOBS.webpj.md#web-custom-map)에 있다. 파일 형식과 편집 화면은 [nsmap 계약](nsmap-contract-20261231.md)을 따른다. 기준 구현은 elecpj([E3084](elecpj-nsmap-3084-20261231.md))다.

## 1. 요구(AGENTS.md)

1. 메인 메뉴의 Edit를 누르면 세 가지를 고른다: 맵 생성, 맵 불러오기, 취소. 커스텀 맵 목록 화면은 만들지 않는다.
2. 맵 불러오기는 `input type="file"`로 `nsmap` 파일을 연다. `.fort`는 받지 않는다.
3. 맵을 만들거나 불러오면 cpppj·dotnetpj처럼 편집 화면으로 간다. 저장을 뺀 모든 편집 기능이 된다.
4. 저장하면 새 파일을 내려받게 한다.

## 2. 지금 있는 것(코드에서 확인)

- 웹은 `WEB_CAPABILITIES.hasEditor`가 거짓이고 `editor.openList` 확장이 없어 Edit 버튼을 보이지 않는다(`webpj/www/netstorm.js`의 `_canEdit`). 연결할 자리는 이미 있다.
- (등록 때) 편집기 코드는 모두 `elecpj/src`에 있었다. `webpj/www`는 elecpj를 import할 수 없으므로(`webpj/tests/elecpj-separation.test.mjs`) 함께 쓸 모듈은 `webpj/www`로 옮기고 elecpj가 그것을 import해야 한다.
- 정적 import를 따라간 결과(등록 때의 값이다. E3088 뒤 단독 편집 쪽은 `network`가 0이다):

| 시작 모듈(`elecpj/src`) | 닿는 모듈 | 그중 `network` |
| --- | ---: | ---: |
| `editor/nsmap-document.js` | 2 | 0 |
| `editor/netstorm-editor-maps.js` | 7 | 0 |
| `editor/netstorm-editor-name-ui.js` | 10 | 0 |
| `editor/netstorm-editor-ui.js` | 10 | 0 |
| `editor/netstorm-editor-scenario-ui.js` | 15 | 0 |
| `editor/netstorm-editor-main-menu.js` | 92 | 73 |
| `editor/netstorm-editor-install.js` | 113 | 71 |
| `editor/netstorm-editor-state.js` | 216 | 117 |
| `platform/editor-runtime.js` | 244 | 121 |

- **가장 큰 일은 위 아래쪽 네 모듈에서 단독 편집과 LAN을 나누는 것이다.** 그대로 옮기면 LAN 코드가 웹 배포물에 들어간다. LAN으로 이어지는 길은 `client-packet-sources.js`, `startup-recovery-read.js`, `native-fort-state.js`, 그리고 `netstorm-editor-state.js`가 직접 부르는 일반 요새·LAN 전투·메타 모듈이다.
- 편집기는 파일을 `platform/editor-files.js`의 동기 장치로만 다룬다(읽기·쓰기·존재·삭제·경로 등 17개). 같은 모양의 메모리 장치를 주면 편집 코드는 바꾸지 않아도 된다. 브라우저 저장소의 비동기 API는 쓰지 않는다.
- 파일 선택은 `webpj/www/ui/mod-panel.js`, 내려받기는 `webpj/www/platform/external-opener.js`에 쓰던 방식이 있다.
- 웹 번들은 약 6.3MB이고 한도는 9.9MB다.

## 3. 동작

| 상황 | 동작 |
| --- | --- |
| 맵 생성 | 새 맵 이름을 묻고 편집 화면으로 간다. 이름을 취소하면 세 선택지로 돌아온다 |
| 맵 불러오기 | `.nsmap` 하나를 고른다. 파일 이름이 맵 이름이 된다. 고르기를 취소하면 세 선택지가 그대로 있다 |
| 열 수 없는 파일 | 손상, 더 새로운 형식 버전, 크기 초과, 다른 종류의 파일은 이유를 알리고 세 선택지로 돌아온다 |
| 다른 이름으로 저장 | 이름을 묻고 `이름.nsmap`을 내려받는다 |
| 편집 화면에서 나가기 | 지금처럼 저장 여부를 묻는다. 저장을 고르면 내려받고 나간다 |
| Test Battle | 내려받지 않고 메모리의 맵으로 시작하고, 끝나면 편집 화면으로 돌아온다. 메인 메뉴로 바로 나가면 저장할지 묻는다 |
| 탭 닫기·새로 고침 | 저장하지 않은 변경이 있으면 브라우저의 확인 창을 띄운다 |

편집 중인 맵은 메모리에만 둔다. 섬 배치, 시나리오, 메시지와 번역, 소유자 바꾸기, 다리 강도, Test Battle은 모두 대상이다.

## 4. 정한 것(2027-01-01 사용자 결정: 모두 권장안)

1. **저장 위치를 묻는 창.** 일반 내려받기는 브라우저 설정에 따라 묻지 않고 다운로드 폴더에 저장한다. 항상 묻는 API(`showSaveFilePicker`)는 Firefox와 Safari에 없다. 권장: 모든 브라우저에서 되는 일반 내려받기.
2. **저장이 끝났는지.** 웹 페이지는 사용자가 내려받기를 취소했는지 알 수 없다. 권장: 내려받기를 시작하면 저장한 것으로 본다.
3. **편집 중인 맵의 임시 보관.** 권장: 하지 않고, 떠날 때 확인 창만 띄운다.
4. **사용자 제작 캠페인 목록.** 23차는 편집 화면만 말한다. 권장: 웹 제외를 유지한다.

## 5. 위험

| 위험 | 대비 |
| --- | --- |
| LAN과 편집기를 나누다가 elecpj의 일반 요새·LAN·재접속이 달라진다 | 나누기를 별도 단위로 먼저 하고 elecpj 전체 회귀와 LAN 실제 창 확인을 거친다 |
| 공유 소스가 바뀌어 웹의 기존 동작이 달라진다 | 편집을 시작하기 전까지 새 장치를 만들지 않는다. 웹과 elecpj 전체 회귀를 모두 돌린다 |
| 파일 선택 창은 사용자가 누른 직후에만 열 수 있다 | 캔버스 메뉴의 누름에서 열리는지 가장 먼저 확인한다. 안 되면 그 선택지 위에 실제 `input`을 겹친다 |
| 다른 사람이 만든 `nsmap`을 연다 | 기존 크기 제한과 형식 검사를 그대로 거치고, 안내문의 링크는 지금의 외부 링크 규칙을 따른다 |
| 번들·서비스 워커가 낡는다 | 소스와 함께 `npm run build` 결과를 커밋하고 오프라인 실행을 다시 확인한다 |

## 6. 완료 기준

1. 크롬과 Firefox에서 맵 생성 → 편집 → 저장 → 내려받은 파일 불러오기가 되고 내용이 같다.
2. 웹이 저장한 맵을 cpppj·dotnetpj·elecpj가 열고, 세 판본이 저장한 맵을 웹이 연다. 다시 저장해도 내용이 같다.
3. `shared/nsmap`의 공통 표본 결과가 세 판본과 같다.
4. 시나리오·메시지·번역 편집과 Test Battle이 elecpj와 같다. 여섯 언어에서 확인한다.
5. 손상·새 버전·다른 종류의 파일에서 멈추지 않고 이유를 알린다.
6. 웹 배포물에 LAN 코드와 elecpj 전용 코드가 들어가지 않는다. `.fort`를 여는 길이 화면에 없다.
7. elecpj의 맵 목록 창과 파일 저장은 그대로다.
8. 설치한 웹 앱(PWA)에서 네트워크 없이도 된다.
9. webpj와 elecpj 전체 회귀가 통과한다.
