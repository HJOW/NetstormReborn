# E1896 — 활성 MOD 마지막 사건 뒤 Quit·Reset All

2026-12-11, HJOW-Athlon. 선행 `c8bcd23fe`(E1895). EL-9e3c1f3b2b의 최종 종료·초기화 수명이다. 실제 Worker 종료·초기화 검증을 마쳤다. f3b2b와 상위 f를 완료하며 일반 재접속 입력 g부터는 남는다.

## 구현

정상 Quit은 실제 Native callback 복귀→MOD 마지막 사건/오류 설정 저장 완료→lease→LAN 전투 context→Client/OS 반납 순서로 진행한다. 기존에는 End 직후 lease를 닫아 비동기 sessionEnd 오류 refresh가 거절될 수 있었다. 같은 앱 안에서도 World·MOD·Client가 교체됐으면 새 세대를 반납하지 않고 실패로 돌려 시계/종료 요청을 복구한다. 루트/재초기화 세대가 달라진 요청은 기존처럼 새 앱의 종료를 요청하지 않는다.

Reset All도 End를 먼저 완료하고 소유자를 재검사한 뒤 lease·전투·복구 Client와 실행기를 반납한다. 실행기를 먼저 Dispose해서 마지막 오류 저장을 막던 순서를 수정했다. 실행기 최종 반납 대기 뒤에도 같은 앱/World인지 확인한 후에만 기존 디스크 잠금의 전체 삭제/OS 종료로 넘어간다. 기존 동기 destroy API의 SDK 취소 계약은 유지하며 정상 사용자 종료는 Quit 준비 경로를 사용한다.

## 검증

- 집중33/33·3,362.6459ms. 마지막 사건/설정 저장의 두 장벽, Native callback 복귀 전 End 미실행, lease/전투/Client/OS 순서, 같은 앱의 World/MOD/Client 교체4갈래, Reset All End 대기 중 새 World 거절, 실제 자기/외부 잠금·늦은 쓰기 차단을 확인했다.
- Node22 v22.23.3 집중33/33·3,743.2145ms, MOD/Native State 정리 연관16/16·754.0257ms.
- 양쪽 lint·대응표 Electron226행·공유 경계56파일/직접 throw28곳·14파일 유지. 최종 양쪽 빌드·번들 신선도·실제 창 두 경로도 통과했다(아래 최종 결과).

기록/반납 검사는 마지막 오류의 원문/seed/구성 고정을 보존하며, 전체 재접속이나 실제 두 창 복구 완료로 합산하지 않는다.

## 실제 초기화 종료 직전 프레임 교정

첫 활성 VM Quit은 정상 종료0·856.694ms, 마지막 오류 캡슐·Native976바이트/mtime 보존과 새2.0 설치본 활성 유지를 통과했다. 첫 Reset All은 빈 options.cfg만 남기고 OS 종료0·693.473ms였지만, 직전 한 프레임이 닫힌 LAN 문서 소켓을 다시 사용해 콘솔 오류1건이 발생했다. 이 실행은 실패로 기록한다(`extracted/elecpj-mod-reset-runtime-1896/report.json`).

호스트 Reset All 대기 플래그를 일반/비동기 프레임과 메뉴·포인터·키 입력의 기존 종료 장벽에 연결했다. 성공 종료 직전 Native pump가 재개되지 않으며 실패 시 같은 앱의 대기 플래그만 풀린다. 생성/동기 destroy에서 플래그를 초기화하고, 이전 앱의 실패가 새 앱의 플래그/알림을 바꾸지 않게 요청 세대를 대조한다. 기존 웹의 직접 삭제/재로딩 경로는 이 호스트 플래그를 사용하지 않는다.

교정 뒤 집중47/47·7,058.2933ms, Node22 최종 집중47/47·7,155.2494ms를 통과했다. 양쪽 lint/build, 웹 번들 신선도1/1·77,626.9397ms 통과. 웹 번들6,077,088바이트·Electron7,512,492바이트다. 정기 전체 차례는 Electron/웹 Node26 E1898·Node22 E1899를 유지한다.

## 최종 실제 창 결과

- Quit: `extracted/elecpj-mod-quit-final-1896/report.json`. 실제 LAN Ready·Worker sessionEnd 오류 뒤 캡슐 오류 ID `test.lan-view`, battleId1830610776·seed3460453620·구성 SHA256 `f8a4a40adfff86adba991a43003fa13cf6f3e25a0d82c118e668e3eb040661d0` 보존. Native976바이트/mtime 불변, 다음 설치본2.0 활성 유지. OS 종료0·831.9794ms.
- Reset All: `extracted/elecpj-mod-reset-final-1896/report.json`. battleId1752442180·seed2794628463 전투의 마지막 sessionEnd 오류 통지 뒤 캡슐/Native 삭제, Saves에는 빈 `options.cfg`만 남았다. OS 종료0·802.9458ms. 실제 앱 `_resetAll` 경로를 호출했으며 물리 확인 단추 재클릭 검사로 합산하지 않는다(영어/한국어 확인 UI는 E1890).
- 두 실행 모두 렌더러 오류·콘솔 오류·외부 접속0, renderer `process`/`require` 미노출. 공격·포획·희생·승리는 수행하지 않았다.

최초 Reset 실패를 보존하고 교정 후 실행만 성공으로 판정한다. 전체 재접속·독립 두 앱 복구는 g~i/EL-9e3c2의 별도 완료 기준이다.
