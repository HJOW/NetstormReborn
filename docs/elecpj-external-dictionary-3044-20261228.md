# E3044 — 맞춤법 사전의 외부 내려받기 제거, 결과 창 배경, 메타 전투 복구 (2026-12-28)

작업 PC HJOW-Athlon. 두 컴퓨터 실행은 [E3043](elecpj-meta-two-pc-3043-20261228.md)과 같이 Windows와 WSL로 했다.

## 외부 접속 — 맞춤법 사전

elecpj는 새 사용자 폴더로 처음 켤 때 Chromium이 구글 서버에서 한국어 맞춤법 사전 `ko-3-0.bdic`(11MB)을 내려받았다. 게임 창에는 `spellcheck: false`가 있었지만 사전은 세션이 만들어질 때 받으므로 막지 못했다. 이전 확인이 보던 페이지의 요청 목록에는 Chromium 자신의 내려받기가 나타나지 않아 "외부 요청 0"으로 기록됐고, 이번에 운영체제의 소켓 목록을 보고 알았다.

| 방법(최소 앱에서 비교) | 결과 |
| --- | --- |
| 창의 `spellcheck: false`만 | 내려받음 |
| `setSpellCheckerEnabled(false)` | 내려받음 |
| 내려받기 주소 바꾸기, 이름 해석 막기 | 시도한 뒤 실패 |
| `setSpellCheckerLanguages([])` | 시도하지 않음 |

`elecpj/main/main.js`가 창을 만들기 전에 언어 목록을 비우고 검사를 끈다. 새 사용자 폴더의 개발 실행과 새 Windows x64 ZIP에서 원격 접속 0, 사전 파일 없음을 확인했다. WSL의 Linux 개발 실행도 수정 전에는 `en-US-10-2.bdic`을 받았고 수정 뒤에는 원격 접속과 사전 파일이 없었다. 새 Linux ZIP과 macOS는 보지 않았다. 이미 받은 사전 파일은 지우지 않으며 게임은 쓰지 않는다.

확인 도구: `node elecpj/tools/smoke-no-external.mjs <새 폴더> [Netstorm.exe]`(Windows).

## EL-9-91 — 결과 창 뒤의 배경

cpppj의 일반 복귀(State6)는 결과에 따라 `titleMenu`·`victory`·`defeat` 그림을 새 화면 루트에 놓는다. elecpj는 이름만 정하고 그리지 않아 자기 섬이 보였다. `host-display-shadow.js`의 배경 노드가 State6에서는 그림을 실제로 그린다. 제목은 메인 메뉴와 같은 화면 높이·고해상도 색을 쓰고, 화면 크기가 바뀌면 다시 맞춘다. 다음 화면이 루트를 바꿀 때 함께 사라진다. 공유 소스에는 cpppj에도 있는 `GumpPixelTarget.title`만 더했다.

두 컴퓨터 실행에서 두 앱의 `Battle Over`와 이어지는 LAN 선택 창이 cpppj와 같은 제목 배경이고, 메타에 들어가면 사라지는 것을 보았다. 승리·패배 그림은 같은 경로이지만 실제 승패로는 보지 않았다.

## EL-CP1518-1 — 입력 중 시작

두 앱의 채팅 입력줄에 `nativepending`을 쓰다 만 채 전투를 시작했다. 두 앱 모두 전투 14에 들어갔고 입력줄은 닫히고 비었다. 정상 종료했다.

## EL-9-13 — 메타에서 시작한 전투의 복구

전투 중 참가자 앱의 프로세스를 모두 강제 종료하고 다시 켜서 멀티플레이어 → `Yes`를 눌렀다.

- 상태는 6 → 10 → 14로 이어졌고 원래 owner 4로 돌아와 12초 유지했다. 이어서 두 앱이 퇴각하고 같은 메타에 다시 들어갔다. 오류 0.
- 참가자의 소켓은 전투 중과 복구 뒤가 같다: 게임 포트 6799의 TCP 대기 하나와 방장으로의 TCP 연결 하나. 메타 검색에 쓴 UDP는 남지 않았다.
- 강제 종료 뒤 6799 대기가 사라졌고, 정상 종료 뒤에는 끝난 연결의 `TIME_WAIT`만 남았다.
- 방장(Linux) 쪽 소켓 목록은 기록하지 않았다.

도구: `smoke-meta-start.mjs`의 `NETSTORM_META_TYPING=1`, `NETSTORM_META_RECOVER=1`.

## 시험

새 시험은 배경 노드의 그리기·크기 변경·반납과 State6의 제목 그림이다. elecpj 관련 187건, webpj 관련 54건 통과. 정기 전체 회귀는 하지 않았다.
