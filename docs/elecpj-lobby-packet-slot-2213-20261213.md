# LAN 대기실의 패킷 slot4 복원 (E2213)

비교 출처는 cpppj 제품1465 `e2b0cf431`의 현행 소스와 E2212 `fc26b2d60`의 실제 LAN 입력 준비 경계다. 원본/CD·기존 fixture·cpppj 제품 코드는 바꾸지 않았다.

`cpppj/src/client/UberGump.cpp::PollMissionPackets`는 `PollLanLobby`를 먼저 호출한 뒤 메타/현재 World 패킷을 처리한다. 이는 State 확정(slot2)·Sound 뒤, Guide와 입력 앞의 slot4다. `UberLan.inc::PollLanLobby`는 실제 ACK/drain 뒤 `TakeBattle`을 확인해 다음 Tick의 State7을 예약한다. 기존 Electron은 대기실 Poll을 `NetstormNetworkClient.pollState`에 넣어 같은 프레임의 State 확정 전에 다음 요청을 만들 수 있었다.

대기실 Poll을 같은 장기 Client의 `pumpState` 앞쪽으로 옮겼다. 비활성 메타 상태에서도 대기실은 폴링하며, 반환 false는 현재 Fort의 로컬 패킷 Pump가 이어진다는 기존 계약을 보존한다. 메타가 활성화된 경우에도 대기실 뒤 실제 메타 Pump의 완료를 기다린다. 입력에서 Host/Join을 시작하는 E2212의 준비 대기와 구분하며, State7·Zone·ACK·Ready를 직접 대입하지 않는다.

실제 MessagePort/OS TCP 검사에서 slot2가 대기실을 폴링하지 않으며 slot4가 정확히 진행하고, Start 뒤 다음7을 예약해도 현재 상태가 바뀌지 않는 것을 관측했다. 기존 대기실/일반 시작/재접속/저장 검사의 수동 프레임 드라이버도 실제 slot2 다음 slot4를 호출하도록 맞췄다. State7 비동기 설치 Promise를 얻으려는 반복은 이전 slot2가 완료된 경우만 slot4로 진행한다.

최초 관련 검사는66/79(98,917.4218ms), 실패13·취소/skip/todo0이었다. 단순 `network.pollState` 외에 Host/Start 뒤 `s.poll`만 반복하던 다섯 검사 드라이버가 남아 실제 대기실을 진행하지 않은 시간 초과가12건 발생했다. 나머지1건은 새 위치 검사가 기존 집중 fixture의 current0을 current6으로 가정한 것이었다. 각 드라이버에 실제 slot4 호출을 추가하고 현재 값이 그대로 보존되며 phase6을 유지하는 것으로 검사를 바로잡았다. 제품에 종전 slot2 우회나 가짜 상태를 추가하지 않았다.

교정 뒤 관련 Node26은79/79(81,605.6692ms), Node22는79/79(108,456.1888ms)가 통과했다. 같은 장기 Client의 메타/Native 분배 연관도 Node26 32/32(12,695.64ms), Node22 32/32(14,316.4918ms)가 통과했다. Electron lint/build·대응표228행·공유 경계57파일/직접 throw28곳도 통과했다. 공유 웹 소스/커밋 번들은 바꾸지 않았고 Electron 번들은7,878,549바이트다.

HJOW-Athlon의 새 격리 `extracted/e2213-lan-battle-start/{Host,Peer}/사용자 자료`에서 두 개발 창을 실제 실행했다. Host/Join 명단·Start 뒤 양쪽 State14/Ready/서로 다른 소유자와 전투 HUD,5초 뒤 연결 유지·Native 저장976바이트·정상 종료를 확인했다. 대기실/두 게임 TCP 포트 모두 종료 후 실제 재바인드에 성공했다. 두 창의 페이지/콘솔 오류·외부 접속은0이다. 별도 공격·포획·희생·승리나 편집기 유닛/다리 배치를 수행하지 않았다.

정기 Electron 전체3,363/3,363(269,787.3087ms)이 통과했다. 실패/취소/skip/todo0이다. 이어 순차 실행한 웹 Node26 첫 전체는7,348/7,349(269,197.1988ms), 실패1·취소/skip/todo0이었다. E2212가 나눈 `_onFrameAfterInput`을 갖고 있지 않은 임시 객체로 연결 감시 순서를 검사한 것이 원인이었다. 해당 검사에 실제 `Netstorm` 인스턴스를 사용해 공통 뒤쪽도 같은 prototype에서 실행하도록 교정했다. 입력→감시→주변음의 기존 순서 기대값은 바꾸지 않았다. Node26/22 관련18/18(2,482.4351ms / 2,376.2513ms)과 웹 lint가 통과했으며 제품 소스/번들은 바꾸지 않았다. 첫 실패 전체를 정기 성공으로 세지 않고 웹 전체를 다시 실행한다.

웹 Node26 최종 전체7,349/7,349(229,300.3005ms)이 통과했다. 실패/취소/skip/todo0이다. 전체·실제 창·빌드는 순차 실행했고 완료 뒤 주기는 Electron0/3·웹 Node26 0/4·Node22 2/8이다. Node22 전체는 아직 차수가 아니므로 E2211 성공7,347/7,347을 유지한다.

**범위:** 같은 E2199 실행의 Connect63/Host·Join70 이후 재생·전체 Session/50바이트 슬롯·장기 전역 일치는 여전히 후속 작업이다. 호출 위치를 복원한 것이 전체 LAN/픽셀 동일성의 완료를 뜻하지 않는다.
