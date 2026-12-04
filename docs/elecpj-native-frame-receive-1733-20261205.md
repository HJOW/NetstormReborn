# E1733 자연 Client 상태와 비동기 수신 프레임 연결

`NetstormNetworkClient.activateState(ui)`가 같은 Client의 다섯144BYTE·게임 시계·CRT·현재 Player/Core/표면 저장소와 실제 메타 Runtime을 연결한다. `NetstormNetworkState`는 공유 Raw Poll/Run을 소유하며34/35 검색·36/38 접속·37 내부 서버 시작의 실제 Promise를 큰 부모로 사용한다. canonical66h가 쓴 현재36도 이 Run으로 처리한다. 요청은 기존 immediate, 결과 확정은 기존 공통 몸체만 사용한다.

활성 상태의 `state.poll`은 실제 Promise를 앱 slot2에 돌려준다. `network.pump`는 slot4에서 실제 TCP 뒤 UDP를 진행한다. 실제 Electron 플랫폼은 네트워크가 맡지 않은 편집 Poll을 같은 위치에서 호출하며 두 제공자를 spread로 덮어쓰지 않는다. 공유 프레임에는 slot4 이후 재개 위치를 추가해 앞선 Poll·소리 재계수·메타 Pump를 반복하지 않는다. slot2/slot4가 연속해서 기다리더라도 바깥 프레임 Promise와 고정 프레임 개수는 전체 꼬리가 끝나야 완료된다.

## FIFO와 현재 연결 수명

제품 메타 전송은 현재 Client의 지연 FIFO를 사용한다. 집합 프레임도 원래 observer/고정 F/주소/선언 길이 순서로 FIFO에 게시한 뒤 실제 F를 배송한다. 따라서 패킷을 별도 임의 큐에 복제하지 않고 실제 FIFO 배송에서 기다린다.

동기 `pump`와 비동기 `pumpAsync`는 같은 generator의 선두 선택·strict deadline·주소/depth·고정 F·반납 순서를 공유한다. 실제 F 뒤에 시작한 Raw Run이 끝나기 전에는 같은 선두와 Node 깊이를 유지하고 다음 F를 실행하지 않는다. 거절 또는 owner 검사 실패는 주소/depth만 복구하고 선두를 남겨 원본처럼 재시도한다. 같은 큐 Pump 재진입과 callback 중 큐 반납은 거부한다. owner 검사 자체의 Promise도 동기 성공으로 취급하지 않는다.

TCP/UDP `pollAsync`는 지연 FIFO 뒤의 wire/데이터그램 몸체를 기존 동기 Poll과 공유한다. 기다림 동안 처음 선택한 Node를 바꾸지 않고, TCP pending1회·정상22칸 반복 및 UDP 현재12 재조회의 원래 위치를 보존한다. 메타 `pumpAsync`는 TCP가 끝나야 UDP로 진행한다. 상태 어댑터가 설치된 메타에 동기 `pump`를 쓰면 명시 오류로 남긴다.

## 종료와 늦은 완료

수신 callback의 depth와 Poll 대여가 살아 있을 때 직접 최종 반납은 기존처럼 거부한다. 정상 UI 종료 준비는 실제 비동기 Raw 수신 복귀만 기다린 뒤 같은 Client 세대의 네트워크·편집 정리를 시작한다. 이 대기는 앱 프레임 Promise를 기다리지 않으므로 `_hostQuitPending`과 순환 대기하지 않는다. 동기 callback 안에서 종료 대기를 요청하는 경우는 거부한다.

callback 밖의 State34 OS/팔레트 대기 중 반납은 기존 Native 장치 정리가 성공한 뒤 상태 owner를 닫는다. 늦은 작업은 살아 있는 owner 검사를 통과하지 못해 공통 phase를 확정하지 않으며, 최종 반납은 자체 Raw/OS 완료를 기다린다. 반납한 상태 어댑터의 Client/Runtime/UI 강한 참조도 해제한다.

## 검증 근거

- CPP 지연 관측 **8행을 동기/비동기 양쪽에서 재생**했다. signed bucket·난수/시각 호출 수·FIFO/주소·고정 F/실행 세대·예외 재시도·감긴 callback Grow가 같다. 실제 Run 대기 중 두 번째 F가 실행되지 않음, 선두/depth/주소 보존, 거절/owner 교체/잘못된 비동기 검사 뒤 복구도 검사했다.
- 실제 자연 앱의 slot2/4·동일 Raw 상태·실제 진행 Gump·내장 Root worker/UDP/TCP를 연결했다. next34 입력에서 phase35/old34, 실제66h 배송 뒤 phase36/old35·next26·TCP11/UDP 반납을 확인했다. Player/Core/known을 성공값으로 쓰지 않았다. 이어 실제 TCP11의 Root 로그인/0Fh를 비동기 수송에 배송해 사용자 `!rootservers.dat` 저장도 확인했다.26 부모나 메타 장면을 실행한 결과로 해석하지 않는다.
- 실제 접속 결과의 완료 시점만 지연해 수신 Run 중 Node depth와 이전 phase를 관찰했다. 직접 반납은 거부되고, 실제 플랫폼 `client.prepareQuit`은 Raw 복귀 뒤 모든 binding을 반납했다. 앱 프레임은 종료 대기로 보류된 채여서 서로 기다리지 않음을 확인했다. fixture의 마지막 프레임 취소는 제품 destroy의 같은 취소 메서드를 사용했다.
- 실제 OS/팔레트 작업 중 State34 반납도 검사했다. 작업 완료를 기다리고 partial current34는 보존하되 이전 phase·immediate0을 유지했으며 늦은35 확정이나 장치 잔류는 없었다.
- 웹 관련 **58/58**(`webpj/extracted/e1733-related.log`), Electron 관련 **115/115**(`elecpj/out/e1733-final-related.log`, 226.936306초)와 추가 실제 상태 반납 **1/1**(`e1733-state-disposal.log`) 통과.115에는 실제 편집 설치/복귀·제목과 TCP/UDP/입장/복합 인계/종료 회귀가 포함된다. 별도로 실제 Electron 합성의 편집 fallback도 통과했다.
- 최종 TCP/UDP의 owner 선검사를 보완한 뒤 자연 Client/FIFO 관련 **14/14**도 재검사했다(`elecpj/out/e1733-final-native.log`). 잘못된 비동기 검사 함수가 실제 연결/난수를 바꾸기 전에 거부됨을 양쪽 수송에서 확인했다.
- 양쪽 lint·운영 빌드와 번들 신선도/분리 **3/3** 통과. 웹 번들은 **5,921,968BYTE**, Electron 대응표211행은 원천과 일치한다. 호스트 경계식/위치는 동일하고 공유 Netstorm 파일 해시만 검토 후 갱신했다. 경계57파일·직접 throw29곳/15파일과 기존 대응표 상태는 유지한다.
- Chromium 고정 시각 **4/4** 통과(`webpj/extracted/e1733-fixed-time.log`, 약2.3분). 4:3·16:9·16:10의90프레임 화면0픽셀·90/130프레임 덤프 허용 밖 차이0, 시작 그림360프레임/9초·반복 실행 결정론을 유지했다. 원본/CD·기존 fixture는 변경하지 않았다. 이번 집중/화면 검사는 정기 전체 회차로 세지 않는다.

새 실제 플랫폼 fixture에서 처음에는 선택하지 않은 Reset/Display/Cache 호스트 계약이 없어 실패했다. 해당 미선택 경계는 명시 거부 장치와 기존 fixture의 실제 메모리 표시 캐시로 구성했다. 편집 합성 fixture의 불필요한 screenMode IPC도 제외한 뒤 실제 편집 파일/상태·네트워크 경로를 검사했다. 이 실패를 제품 접속 성공이나 검증 통과로 바꾸지 않았다.

## 남은 연결과 판정 범위

제품 메뉴가 `activateState`를 호출하는 진입점과 실제 메뉴 선행/현재 전역(EL-9c3b/c),26 이후 큰 부모와 메타 장면(EL-9d)은 아직 없다. 미연결 부모는 선택한 지점에서 오류이며 접속 성공/phase를 합성하지 않는다. 제품 메뉴의 LAN 기능은 미완료다.

다음에는 CPP `MetaConnectionRuntime::Run`의20~27과 `SendChallengeLogin`을 현재 전역/Fort 선행과 대조한다.26은 `SendRootLogin`이 아니라 별도 Challenge 로그인을 보낸다. 실패20→다음3→다음4와 Guide/World의7·버전 실패12 등의 상태 소유권 인계도 검증해야 한다. 현재 `active()`는 메타19~38/메타 장면 범위를 선택하므로, 아직 없는 메뉴 부모만 추가하고3 이후 소유권을 놓치는 방식으로 닫으면 안 된다.

검색34/35 재송신·만료와 실제 개발/새 배포 두 창은 c3a2/c3a3 마지막 검증으로 남긴다. 이후 World가 같은 메타 수송을 인계받을 때 비동기 수신 Run이 동기 복합 Poll로 돌아가지 않는지도 EL-9d/e/g에서 대조해야 한다. Unix 실물·물리 모니터/언어 검수·EL-5a1b와 사용자 직접 플레이 항목은 그대로 남긴다. 다음 정기 Electron 전체는 E1735, 웹 Node26→Node22는 E1736이다.
