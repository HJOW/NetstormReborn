# E1708 — 실제 앱의 UDP owner·내장 Root 공지 (완료)

`smoke-lan-port.mjs`에 `NETSTORM_LAN_UDP=1` 모드를 추가했다. 실제 개발 앱과 새 최종 x64 배포판 각각 두 실행본에서 보호 preload/MessagePort·같은 `LocalUdpTransport` source·같은 앱 내부 Root worker를 조합했다. 실제 게임 메뉴에 클릭으로 진입하고 renderer의 `process`/`require` 비노출, frozen `lan.open`만 공개됨을 확인한다.

E1706의 모듈 분리 뒤 기존 검사 도구는 단일 `lan-socket-port.js`를 data URL로 import하므로 상대 모듈 경로를 해결할 수 없었다. 제품 소스를 변형하지 않고 고정된 로컬 webpack으로 `renderer-network-probe.mjs`를 브라우저 ES 모듈 하나로 묶는 `build-network-probe.mjs`를 추가했다. 생성물은 새 결과 폴더 안에만 두고 renderer에 Node API를 공개하지 않는다. 기존 TCP 두 앱 검사도 이 방식으로 다시 통과했다.

## 실제 창 결과

- 개발 TCP:7BYTE/4BYTE 왕복·같은 문서 포트 교체·page reload·게임 Quit/실제 BrowserWindow.close·종료0·포트 반납·설정 보존을 통과했다. `elecpj/out/e1708-tcp-development/report.json`.
- 개발 UDP 두 앱: 같은 broadcast 포트에 실제 현재12를 열고, 앱A의 내장 Root를 기동했다. 두 앱 모두66h 명령1/실제 서버 basePort·실제 송신자 IPv4를 받았다. 실제 명령0 질의 뒤 다시 공지를 받았고7BYTE UDP wire도 같았다. 포트 교체/reload 뒤 재bind·재검색, Root가 실행 중인 게임 Quit과 다른 앱의 실제 창 닫기, 두 종료0·TCP 반납·마지막 UDP 포트의 독점 재bind·기존 설정값을 확인했다. `elecpj/out/e1708-udp-development/report.json`.
- 최종 x64 두 앱: 새 `elecpj/out/e1708-package/build-2ozyZr/Netstorm-win32-x64/Netstorm.exe`에서 같은 UDP 검사를 통과했다. 실제 공지/질의/7BYTE·문서 교체/reload·두 게임 Quit 종료0·Root 작업 파일 정리·TCP/UDP 반납·설정 보존을 확인했다. `elecpj/out/e1708-udp-packaged/report.json`.
- source IPv4는 현재 호스트의 실제 LAN 주소이며 loopback 성공 값으로 치환하지 않는다. 매 실행의 임의 포트는 보고서에 그대로 남긴다. 개발/배포의 실제 메뉴 screenshot도 검사했고 표시 오류는 없었다. 별도 창 실행은 현재 HJOW-ATHLON의 AGENTS 예외에 해당한다.

검사는 같은 제품 main/preload와 실제 OS를 사용하지만, 아직 메뉴의 LAN 로비나 게임 Client 부모가 owner를 생성하는 단계는 아니다. source 모듈을 별도 검사 번들로 같은 Chromium 문서에 import하고 실제 공지의 주소/포트를 수신기에서 읽는다. 전체 Native 검색 State·서버 목록/입장 UI는 EL-9c, 실제 Client 생성/수명은 EL-9b5d3에 남긴다. LAN 전투 완료로 세지 않으며 `LocalUdpTransport.cpp`는 partial을 유지한다.

## 전체 회귀

lint를 통과했다. 실제 창을 모두 반납한 뒤 E1706~E1708 고정 작업본 Electron816/816(463.3672699초) → 정기 웹 Node26 v26.13.0 7,143/7,143(767.7223178초)을 순차 통과했다. 실패·취소·미실행0이다. Git 제외 `elecpj/out/e1708-electron-full.log`, `webpj/extracted/e1708-node26-full.log`에 기록했다. E1709는 웹 검사가 읽는 source/fixture를 고정한 동안 독립 Electron 참조 묶음으로 선행 완료했으며 이번 Electron816 전체에 포함되지 않는다. 다음 Electron 전체 E1711·웹 E1712 Node26→Node22다. 웹 source/번들·원본/CD·다른 채팅 DN 변경은 수정하지 않았다.
