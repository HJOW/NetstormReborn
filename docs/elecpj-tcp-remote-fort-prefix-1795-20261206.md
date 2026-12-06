# E1795 실제 TCP27h의 원격 Fort 작업 경로

2026-12-06, `EL-9e1c3b3b1` 완료. 실제 두 메뉴/대기실/OS TCP와 원래 지연 큐로 로그인 수신을 진행해 원격 Fort 경로의 두 연결 오류를 확인했다. 전체 두 Ready와 상위 b3b는 완료로 합산하지 않는다.

## 확인한 오류와 수정

첫 실제 서버27h는 보호 파일 IPC의 확장자 관문에서 실패했다. 원본 `BattleFortSpec`은 `C:\NS\D\{LOCAL.1}.player{LOCAL.2}`이고, 기존 관문은 fort/시나리오 확장자만 허용했다. 원문 Template9에 해당하는 `.player0`~`.player8` 데이터 확장자만 추가했다. 범위/표기를 벗어난 `.player9`·`.player01`·`.player-1`과 실행 확장자는 계속 거부한다.

그다음은 옛 `C:\NS` 절대 위치가 현재 source/work 밖이라 거부됐다. 원본 기본 서식과 경로 접두가 정확히 일치하는 경우만 게임 상대 `\D\…`로 바꿔 기존 사용자 workspace resolver에 전달한다. 다른 설정 경로는 기존 보호 검사를 그대로 거친다. Native `selectRemoteFortPath`의 원문 조회/파일명 형식은 바꾸지 않았으며, 원본/CD·설치 디렉터리에 쓰지 않는다.

실제 사용자 데이터의 원격 Fort 왕복/삭제·편집 목록 제외, 허용 확장자 범위와 작업 루트 밖 거부를 검사했다. 실제 TCP27h는 현재 Runtime pin과 실제 TCP 노드의 지연 큐를 거쳐 원래 로그인 본문을 실행하고 원격2번 Template manager를 준비했다. 테스트는 이 접두가 끝나는 실제 프레임에서 멈추며 Ready/known/Begin 값을 직접 만들지 않는다.

## 다음 실제 경계

전체 두 Ready 초안을 계속 진행하면 상대의 gameplay7Ah에서 `지연 receiver의 장기 고정본문 전환 미완료`가 난다. 실제 배송 관측은 host의 Native27h 진입값004a7800이며, 그 후 상대의7Ah 표에 장기 F가 없다. C++ `NativeGameplayPacketReceivers.cpp`의26F/현재 Session 본문과 해당 등록 대여를 다음 단위의 선행으로 추적한다. 지연/F 검사를 약화하지 않는다. 두 Ready·이전 World 뒤 TCP 수명은 그 후 확인한다.

## 검증

- 관련 Electron46/46,42.6102848초와 Node22 v22.23.5의 실제 TCP/파일 집중2/2,11.27816초가 통과했다.
- 새 테스트의 초기 finally 내 throw lint 오류를 첫 오류/정리 오류를 보관한 뒤 finally 밖에서 전파하도록 고쳤다. 최종 집중2/2,7.3295703초와 양쪽 lint·대응표/경계 검사가 통과했다.
- 최종 Electron 빌드가 통과했고 번들은6,861,515BYTE다. 정기 Electron 전체1,572/1,572(527.1826118초), 실패·취소·미실행·todo0이 통과했다. 다음 Electron 정기는 E1798이다. 웹 제품 소스/번들은 바꾸지 않아 E1794의5,931,454BYTE를 유지한다. 다음 웹 Node26 E1796/Node22 E1800이다.

창·게임 루프는 열지 않았다. 공격/사제 포획·희생·승리 검사는 포함하지 않았다. 확인되지 않은 두 Ready/실제 두 창 Start·메타/복구를 완료로 합산하지 않는다.

다음 이식의 현재 JS 공통 본문은 `webpj/www/core/raw-campaign-session.js`의 `registerCarrierCommandPrefix`와 `#receivePosition/Camera/DropIsland/Dais/Gun/Flyer/Verification/Content` 등에 있다. CPP의 `ReceiveFixedGameplayPacket`과 대조해 같은 본문을 공유하되, 패킷 type이나 현재 등록표로 수신 G를 재선택하지 않는 고정 진입 API가 필요하다. Source F는 현재 Runtime 전체를 배송 때만 pin해야 한다.
