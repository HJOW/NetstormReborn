# 같은 실행의 Multiplayer 입력과 첫 Fort 설치 (E2208)

메뉴 전용 보조 장면을 Electron의 실제 `ClientLanConnectionGlobals`·`ClientLanNsInfoGlobals`·Challenge·`NetstormNetworkClient`와 연결했다. Runtime 생성 전에 제품의 LAN 전역 공급자를 등록하고 실제 자산 준비 뒤 같은 Client owner를 만든다. 원래 Native 상태 부모보다 먼저 네트워크 owner 반납을 등록해 역순 정리에서 Native World→네트워크→보호 파일→자산 순서를 유지한다.

E2199 수집기는 프레임4 입력 위치에서 Multiplayer를 눌렀다. 같은 위치에 제품의 `MULTIPLAYER_CONNECT` 명령을 실제 입력 큐로 넣고 원래 부모의 `multiplayerFrame`에서 소비한다. `lastMultiplayerFort`의 세 고유 이름이 pending에 들어가며 next6가 예약되고 큐가 비워진다. 그 프레임에서 World를 미리 설치하지 않는다. 다음 프레임5의 실제 Poll이 일반 Fort와 옵션 창을 설치하고 공통 확정·loaded를 수행한다.

SoundPlayer 집계 뒤 실제 `network.pump`를 실행하고 비메타 Fort의 현재 Session 로컬 전송을 폴링한 뒤 Guide를 실행한다. 이 순서는 CPP `ClientMain` slot3/4/8과 `UberGump::PollMissionPackets`의 현재 Session 처리에 대응한다. 첫 호스트 조사에서 로컬 폴링을 아직 호출하지 않아4회의 시각 조회가 부족했으며 게임 난수는 이미 일치했다. 실제 폴링 본체를 연결하자 호출/난수를 보충하지 않고 입력 직전2 경계가 일치했다.

| 프레임5 입력 직전2 | host | peer | remote |
| --- | --- | --- | --- |
| 시각 소비 위치 | 795634038 | 792193426 | 793373807 |
| game/wall double 비트 | 4688462252790140371 | 4688462441768701395 | 4688462630747262419 |
| game 난수 | 1680824063 | 138096667 | 2549417067 |
| CRT 난수 | 1068629948 | 14460415 | 3255258178 |
| current / phase | 0 / 6 | 0 / 6 | 0 / 6 |

세 실제 앱을 함께 살려 remote/host/peer 순서로 처리한 결과가 위 C++ 값과 일치한다. delta 비트도 같은 행과 일치한다. 로컬 전송을 포함한 Fort 설치가 실제 loaded 상태이고 비편집 Fort이며, 옵션 부모가 조회하는 네트워크 owner도 같은 앱의 원래 owner임을 검사했다.

보조 문서는 제품의 웹 Menu DOM 단추 표시와 EventTarget 수명만 제공한다. 게임 입력/시계/성공 상태는 대신 실행하지 않는다. 실제 네트워크 Client의 아직 선택하지 않은 소켓·root 목록·패킷 기록 장치는 호출 시 거부한다. Fort의 실제 옵션 공장/장기 물리·로컬 전송은 제품 코드다. 이 단위에서는 OS 소켓이나 게임 창을 열지 않았다.

처음 메뉴 전용 장면은 Fort의 현재 Client 옵션 공장이 없어서 거부됐다. 실제 LAN 전역/Client를 붙인 다음에는 웹 단추용 `createElement`가 없어 표시 장치에서 멈췄다. 필요한 단추 표시/리스너 수명만 연결했다. 세 역할 합동 검사의 첫 실행에서는 Fort 모드의 기대값을 숫자1로 적어 실제 불리언true와의 비교가 실패했다. 기대값을 실제 인터페이스의 불리언으로 고쳤다. 앞선 실패들은 통과로 합산하지 않는다.

**계속 남는 범위:** 첫 State6 입력 직전까지의 시각/난수/Native 경계 대조다. 프레임5 후반·이후 Fort 프레임·이름 입력/Host/Join·실제 LAN 전송, 세 전체 Session 덤프/슬롯과 장기 전역 비교는 이어야 한다. 실제 전체 Electron 플랫폼의 DOM/출력/첫 제목 경로와 이 보조 장면 차이도 유지한다. 제품 코드·배포 번들·이식 대응표 상태는 이번 단위에서 바꾸지 않았다.

최종 Node26/22 Runtime·제목·Fort 집중은 각각6/6(71,200.8ms / 70,538.5491ms), 일반 Fort/State/메뉴 활동 연관은 각각16/16(5,990.0355ms / 10,025.371ms) 통과했다. Electron lint·대응표228행·공유 경계57파일/직접 throw28곳도 통과했다. 초기 불리언 기대값 오류의 실행은75,388.446ms였으며 통과로 기록하지 않는다. 정기 전체 검사 차수는 아니므로 E2207 Electron 전체3,357/3,357을 유지한다. 완료 뒤 주기는 Electron1/3·웹 Node26 3/4·Node22 5/8이다.
