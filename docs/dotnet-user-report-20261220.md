# dotnetpj 배포판 사용자 제보 조사 — 옵션 메뉴 번역·다리 단축키 (2026-12-20)

작업 PC HJOW-Athlon. 제품 소스는 고치지 않았다(조사와 등록만). 작업 항목은 [인계 0.14절](../LEFT_JOBS.dotnetpj.md#user-reports-20261220)에 있다.

## 제보

배포판을 만들어 시험하면 메인 메뉴의 옵션 메뉴에 번역되지 않은 항목이 있고, 게임에 들어가면 다리 건설 단축키가 동작하지 않는다.

## 확인 방법

- dotnetpj 2.353을 `package-dotnetpj.ps1`로 ZIP(1,616항목)으로 만들고 압축을 풀어 실행했다.
- 비교 기준은 cpppj 제품1479다. 두 판에 같은 언어(한국어)·해상도(1024×768)·입력 순서를 주고 화면을 나란히 비교했다.
- `--fixed-frame-ms` 없는 일반 실행이다. 입력은 `--ui-script` 자동화이며 물리 키보드는 쓰지 않았다.
- 사용자 폴더는 `NETSTORM_USER_DATA`로 격리했다. 미션은 1-1(`thewarbegins`) 하나다.
- 화면과 도구(`probe.py`·`grid.py`)는 `extracted/dn-user-report-20261220/`(Git 제외)에 있다.

## 제보 두 건의 원인

| 제보 | 화면 | 원인 |
| --- | --- | --- |
| 옵션 메뉴 번역 | cpppj는 모든 행이 한국어다. dotnetpj는 출력 프레임·길게 누르기 두 행·Reset All만 한국어이고 나머지는 영어다 | `HostPopupMenu.OpenOptions`의 대부분 행이 `Utf8()`·`ParentAscii()`로 영어 글자를 그대로 넣는다. 번역 함수(`TranslateLabel`)를 거치는 것은 `LongPressLabel()`을 쓰는 네 행뿐이다. 번역표(`xlat.*`)에는 다섯 언어의 값이 이미 있다 |
| 다리 단축키 | cpppj는 Q·E를 누르면 다리 조각이 커서에 붙는다. dotnetpj는 아무 변화가 없다 | 키를 명령으로 바꾸는 `ProductionShortcuts.Queue`를 LAN 대기 지도 입력(`ClientMetaPointerInput.DispatchMetaEarlyGuards`)에서만 부른다. 미션과 전투 입력(`HostMenuInput.Dispatch`)에는 호출이 없다. cpppj는 `UserInput::Event`에서 방향키 다음, 선택 키 앞에 부른다 |

다리 단축키는 Q·W·A·S·Z(또는 Y)·X가 덱의 다리 1~6번, E가 여섯 칸 차례, D가 직전에 집은 항목이다. 명령을 받는 쪽(`HostProductionWindows.Handle`의 `0x020000f4`, `InventoryItemGump`의 `0x02000107`)은 이미 있다.

## 같은 비교에서 더 찾은 차이

| 위치 | dotnetpj | cpppj | 원인 |
| --- | --- | --- | --- |
| 메인 메뉴 도움말 팝업 | `General Help`·`Technical Help`·`Version` | 한국어 | `HostPopupMenu.OpenHelp`도 영어 글자를 그대로 넣는다 |
| 월드 객체 메뉴(우클릭) | `Construct`·`Salvage gains 1250`·`Player` | 건설·회수 이득·플레이어 | `ClientHostGame.WorldObjectMenu.cs`의 객체·운반체·사제·공장 메뉴 네 곳이 `Format = PlayerMenuText.Format`으로 번역 없이 서식만 채운다. cpppj는 `Translate(key)` 뒤에 채운다 |
| Edit 맵 목록 | `Next 50 > (51-100 of 432)` | `다음 50 > (51-100 / 432)` | `TellMapMenus`의 번역 장치가 연결되지 않았다(`Word()`가 영어를 그대로 돌려준다) |
| 게임 중 옵션 메뉴 | 안티앨리어싱 행이 없다 | 있다 | `RawGameMenus.Game.cs`에 행이 없다(cpppj `RawGameMenus.cpp` 155행) |
| 사제 우클릭 메뉴 위치 | 화면 오른쪽 끝에 붙는다 | 사제 바로 옆 | 미확정. 제단(신전) 메뉴 위치는 같다 |
| T 키(게임 시간 표시) | 반응 없음 | 오른쪽 위에 표시 | 처리하는 코드가 없다 |
| C(조각 회전 방향)·Tab(건설 위치 이동)·U(잃은 위치 이동)·Pause 키 | 처리하는 코드가 없다 | 있다(`UberGump.cpp` 1870~1912행) | 코드 검색으로만 확인했다. C는 게임 중 옵션 메뉴에 단축키로 적혀 있다 |
| 메인 메뉴의 창(크레딧)에서 ESC | 닫히지 않는다 | 닫힌다 | `HostMenuInput`의 ESC 처리가 미션용뿐이다 |

같은 비교에서 일치한 것: 캠페인·크레딧 창, 멀티플레이어 옵션 창의 글자, 미션 브리핑, F1 도움말 첫 화면, F6 지식 창, 게임 중 상단 메뉴의 게임·보기 항목.

cpppj에도 남은 것이 하나 있다. 사제·신전 우클릭 메뉴의 `View Netstorm Knowledge`는 다섯 언어 번역표에 이 이름 그대로의 값이 없어 cpppj에서도 영어다(상단 메뉴용 `View Netstorm Knowledge - ~iF6~.`만 있다).

## 확인하지 않은 것

- 한국어 외 언어의 화면, 워크샾·유닛·다리의 우클릭 메뉴, 사제 건설 하위 메뉴의 글자.
- 물리 키보드 입력. 한글 입력 상태(한/영 키)에서는 글자 단축키가 `ㅂ`처럼 들어올 수 있어 따로 확인해야 한다.
- 튜토리얼·스커미시·전투에서의 같은 키.
