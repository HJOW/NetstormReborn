# E1885 — 원격 재접속 요청 게시와 다음 Tick 소비

2026-12-10, HJOW-Athlon. 작업 단위 `EL-9e3c1b`. 선행 HEAD `804bd6397`(E1884), 제품 배선 선행 E1874. 원본/CD와 기존 fixture는 수정하지 않았다.

## 구현과 근거

CPP `client/UberReconnect.inc:25`의 `QueueReconnectBattleWorld`를 같은 제품 `NetstormNetworkClient.postReconnectBattleWorld`에 연결했다. Prepared/routes와 next 36DWORD·ZonePending을 먼저 캡처하고 실제 대기실을 반납한다. 경로를 한 번 해석한 뒤 Native 블록을 복원하고, 공통 호스트 State에 다른 전환이 있으면 거부한다. 이후 Prepared를 반납하고 실제 현재 이름을 읽어 미소비 요청을 만든 다음 `LoadLanBattleWorld`를 게시한다. 입력·게시 중 World를 만들지 않는다.

독립 전환 큐를 추가하지 않았다. 실제 `ClientCampaignGuide.pending()`의 `ClientState`를 공유한다. 읽기 전용 `pendingCommand()`로 자기 명령만 선택하고 `takeAfterPoll`은 Poll 진입 전에 존재하던 같은 일련번호만 소비한다. Electron의 실제 비동기 Poll도 완료를 기다리며, Poll 도중 게시·취소/교체하거나 Poll이 실패한 항목은 다음 Tick에 남는다. 기존 동기 호출의 반환 계약은 유지한다. CPP `UberGump.cpp:2049`의 다음 Tick 소비 순서를 따른다.

플랫폼 소비자는 기존 `battle.startLan`의 실제 State7/8 부모로 같은 요청을 전달한다. 일반 Fort 및 기존 자기 LAN World를 기존 Native 저장·방 반납 경로로 정리한 뒤 새 World/Session을 설치한다. 다른 owner의 World·미션·편집/메타 요청은 기존 관문에서 거부한다. World 없는 경우도 owner 접근에서 예외가 나지 않도록 했으나 시작 질문 Yes의 cold 진입·파일 준비는 후속 g/i 검증 범위다.

첫 실제 소비 검사에서 State8 문자열 주소 분기가 미연결 오류로 끝났다. CPP `RawCampaignSessionLogin.inc:383`에 따라 typed20BYTE 인자와 별개인 `current+0x54`의 실제40BYTE를 선택하고, 저장 복구만 NUL을 먼저 검사한다. 일반 문자열 주소는 기존9 재사용 검사까지 실제 장치에 맡긴다. Electron 일반 Login은 같은 복합 전송의 `connectPeerText`로 실제 OS TCP 연결을 반환한다. 웹 기본 구현은 기존 미지원 오류를 유지한다.

순수 요청 생성/경로 캡처를 분리해 제품 부모의 반납·보존·검사 순서에서 포트를 두 번 해석하지 않는다. 기존 순수 `queueReconnectBattleWorld`의 실패 전 상태 보존 계약도 유지한다.

## 검증

게임 창 없이 제품 앱·World·Session, 보호 MessagePort와 실제 OS LAN 소켓을 사용했다. 임의 성공 로더나 World 대체를 쓰지 않았다.

| 검사 | 결과 |
| --- | --- |
| 원격 게시 집중 | 3/3, 16,698.02ms |
| Electron 연관 6파일 | 48/48, 61,122.1694ms |
| 공통 큐·순수 요청 집중 | 12/12, 158.4818ms |
| 웹 연관 6파일 | 200/200, 161,403.8463ms |
| 웹 대응표/커버리지 판정 | 9/9, 23,964.0323ms |
| Electron 대응표/공유 경계 | 6/6, 3,014.4768ms |
| 양쪽 전체 lint | 통과 |
| 웹 제품 build | 통과, 6,075,324바이트·한도9.9MB 통과 |
| Electron 제품/host build | 통과, 제품7,021,643바이트 |
| 웹 추적 번들 재생성 동일성 | 1/1, 72,641.879ms |

웹 공유 경계는56파일·직접 throw28곳/14파일이며 새 정규화 해시를 반영했다. 웹/전자 대응표의 기존 판정 수는 유지한다. 웹 추적 번들도 같은 소스로 재생성했다.

원격 게시 집중은 실제 미소비 대기실 요청을 반납한 뒤 next/Zone과 다른 `Tell`을 보존하고 충돌을 거부하는 경우, 일반 Fort 및 Ready 전투에서 실제 Native Poll 도중 요청을 게시하는 경우를 검사한다. 후자의 게시 프레임에는 이전 World와 요청이 남고 다음 Poll에만 새 World·savedGame·실제 State7/8 문자열 TCP 연결이 생긴다. 세 번째 Poll에서는 같은 요청이 재실행되지 않는다. 기존 일반 두 World Ready 연관 검사도 통과했다.

최초 실행의 문자열 주소 미연결 실패는 `extracted/elecpj-reconnect-post-1885-first.log`에 보존했다. 교정 뒤 재생, 새 게시의 지연 소비, 기존 Ready World 정리까지 추가 검증했다. 최종 로그는 `extracted/elecpj-reconnect-post-1885-worlds.log`, `elecpj-reconnect-related-1885.log`, `webpj-reconnect-related-1885.log`와 각 lint/map 로그다. 조사 자료는 Git 제외다.

## 남은 범위

이번 단위는 요청 게시와 실제 시작 소비까지다. 복구한 두 Client의 전체 상태/Ready 동등성, 출하 복구 저장 장치, 캡슐 캡처, 거절 Tell, 세션 반납, 입력 및 연결 감시 caller, 시작 질문 Yes, 실제 두 창 검사는 `EL-9e3c1c~i`·`EL-9e3c2`에 남는다. `UberReconnect.inc` 대응표는 partial을 유지한다. 전체 정기 회귀 차수는 E1886(Electron·Node26), E1891(Node22) 그대로다.
