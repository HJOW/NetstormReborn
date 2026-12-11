# 실제 두 창 LAN 시작과 비동기 상태 프레임 — E1991

독립 사용자 디렉터리의 개발 Electron 두 창을 실제로 띄우고 대기실 참가, 호스트 Start, 두 전투 World의 Ready·HUD, 각 `!state.dat` 976바이트와 정상 종료를 확인했다. 호스트와 피어의 플레이어 번호는 각각 1·2였고, 양쪽 오류·콘솔 오류·외부 HTTP 요청은 없었다. 기존 실제 창 시험은 한 프로세스의 두 Client 단위 검사만으로 대체하지 않는다. 시험 스크립트는 [smoke-lan-battle-start.mjs](../elecpj/tools/smoke-lan-battle-start.mjs)이며 결과·실패 화면은 각각 `extracted/e1991-lan-start-attempt1/`, `extracted/e1991-lan-start-attempt2/`에 있다.

첫 시도에서 피어는 State9 뒤 비동기 State8을 동기 Poll로 실행하려다 오류가 났고, 호스트는 준비 실패 이후 메뉴 복귀 과정에서 전송 교체 오류를 보고했다. 실제 일반 LAN World에 한해 공통 프레임의 로컬 상태 Poll을 비동기로 기다리며 완료 후 같은 캡처의 소리·패킷·입력부터 진행하도록 수정했다. 웹과 Electron의 내부 미션·편집 World는 기존 동기 경로를 유지한다. E1979에서 제품 경로가 안전하다고 여긴 판단은 실제 창 결과에 따라 정정했다. 수정 후 두 창은 모두 State14·Ready에 도달하고 오류 없이 종료했다.

포트 반납을 추가한 세 번째 시도는 양쪽 Ready·저장·정상 종료와 대기실/게임 TCP 세 포트 재바인드에 성공했지만, 피어의 시작 직후 게임 시각 동기화 보정에서 프레임 오류가 한 번 발생했다(`extracted/e1991-lan-start-attempt3/`). C++ `RawSurfaceWorld::PrepareFrame`과 `RawCampaignArcherBindings::PrepareFrame`은 유한한 역행 시각·음수 차분을 보존하는데 웹 이식부의 검사가 이를 거절했다. 두 검사를 C++과 맞추고 독립 World·공유 Client 시각과 Archer의 역행 회귀를 추가했다.

수정 후 네 번째~여섯 번째 실제 두 창 시험은 모두 통과했다(`extracted/e1991-lan-start-attempt4/`~`attempt6/`). 각각 State14·서로 다른 owner·HUD와 실제 저장 파일을 확인한 다음 5초 동안 프레임을 진행했고, 오류·외부 HTTP 요청 없이 양쪽 정상 종료와 대기실/게임 TCP 세 포트의 재바인드를 확인했다. 마지막 시험은 미니맵·생산·채팅 HUD도 명시적으로 단언했다. 관련 집중 검사는 Node26·Node22 각 75/75, 웹·Electron lint 및 빌드, 순차 Electron 전체 3,232/3,232가 통과했다.

첫 전체 회귀 실행은 웹 번들 빌드 및 다른 전체 회귀와 겹쳐 중단했으며 정기 통과에 합산하지 않는다. 이후 실제 창과 전체 회귀를 순차 실행해 Electron 3,232/3,232(209,717ms), 웹 Node26 7,332/7,332(172,716ms)를 통과했다. Electron 경계·대응표도 통과했다.

이 시험은 개발 실행본의 초기 시작만 확인한다. 배포 ZIP, CPP 교차 접속, 전투 패킷의 상대 화면 반영, 끊김 이후 전체 복구와 전투 승리는 별도 작업이다. 실패 관측을 무시하거나 Ready·상태를 직접 주입하지 않았다.
