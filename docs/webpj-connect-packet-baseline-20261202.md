# 접속 초기 패킷과 고정 수신기 — WB04-E1567

cpppj `o/RawConnectionRegistry.cpp`(681b107196dee09102343810422149e20566495e)·`o/RawPacketDispatch.cpp`(9580902335535eccdfbb32b25b04b32f8f108d2a)·`o/PacketRegistrationTable.cpp`(899c934dcca17ce113218a4fe2a45ae059f22270)의 공용 기반을 옮겼다. Electron 편집 전송이 필요로 하는 선행 단위이며 실제 소켓/제품 Edit 진입은 이 단위에서 연결하지 않았다.

Registry는 노드와 같은 DWORD 발급기로 복제 버퍼 토큰을 발급한다. 기존 버퍼를 반납하고 칸을 비운 뒤 원래 `duplicateRawPacket`의 observer와 순방향 복사를 실행하며 전체 복사가 끝난 뒤에만 칸을 공개한다. 통지는 음수 sender에서 자연 반환하고 양수 현재 끝에 직접 보낸다. Player active 관문을 반복하지 않는다. 송신 콜백이 버퍼 칸을 교체하면 후속 free는 현재 칸을 다시 읽는다. 콜백이 원래 복제를 반납해도 선택한 실제 바이트는 JS 참조로 호출 복귀까지 보유한다. 송신 예외에는 후속 free/store가 실행되지 않는다. discard는 예상 토큰이 같은 세대일 때만 반납한다. 기존 개별/전체 종료 부모도 같은 실제 버퍼 free를 사용한다.

`CanonicalPacketReceiver`는 원본 함수 주소와 고정된 본문 F를 보유한다. `snapshotReceiver`는 일반 Session closure의 승격을 거부하며 현재 표가 G로 바뀌어도 이미 선택한 F는 유지한다. 일반 재등록/NULL/초기화는 canonical 표식을 비운다. 명시적인 `persistCanonicalBaseline`은 현재 장기 항목의 receiver·observer·version·length를 대여 반환 snapshot에도 저장하고 Session 표식을 제거한다. 해당 observer도 실제 장기 경계여야 하며 임의 Session closure를 안전하게 바꾸는 기능은 아니다. 반납 중 콜백에서 승격은 거부한다.

`registerConnectPacketReceiver`는 type1이 비었을 때만 원문004e2f00의 실제 Registry 통지를 등록한다. 기존 bootstrap/사용자 수신기는 보존하며 baseline 승격을 자동 실행하지 않는다. 기존 웹 미션의 전송/등록 기본 동작은 유지한다.

새 집중7건과 기존 등록표·Registry·분배기·복제 검사는 호스트 API 계약 검사이다. 원본 실행 관측이나 게임 플레이 동일성 검증으로 세지 않는다. Buffer 입력의 선언 길이 복제, observer 실패/토큰 소진의 부분 효과, 콜백 교체 뒤 실제 해제, 송신 예외와 세대별 discard, Native 종료, 고정 F/장기 baseline/반납 관문을 검사했다. 실제 게임 창은 실행하지 않았다.

Node26 관련38/38(0.283초, `extracted/webpj-e1567-focused.log`)·Node22 같은38/38(5.203초, `webpj-e1567-node22-focused.log`)·기존 LocalMissionTransport20/20(1.919초, `webpj-e1567-local-transport.log`)을 통과했다. 두 프로젝트 lint도 통과했다. 첫 Electron 전체 검사는 경계 목록 갱신과 동시에 실행해 목록 신선도1건이 실패했다(208/209, 122.167초, `elecpj/out/e1567-electron-tests.log`). 갱신이 끝난 소스/목록에서 전체를 다시 실행한다. 실패 기록은 보존한다.

최종 Electron 전체209/209(101.624초, 실패/취소/미실행0, `elecpj/out/e1567-electron-tests-final.log`)을 통과했다. 두 배포 번들 빌드도 통과했고 웹5,903,940BYTE·Electron5,924,116BYTE다. 경계 목록은 이미 옮긴 고정 수신기 미이식 표지를 제거한 결과57파일·실제throw29곳/15파일이며 새 해시로 갱신했다. 다음 E1568 정기 웹 Node26→Node22 전체 검사는 별도로 진행한다.

완성 번들 재생성 대조1/1(83.937초, `extracted/webpj-e1567-bundle-fresh.log`), 웹 대응표1160행 오류0, Electron 대응표210행·경계 목록 일치와 `git diff --check`도 통과했다. 웹 대응표의 기존 session 표식은 E1282 관측이며 이번 새 API의 실제 Session 실행 증거로 확대하지 않았다.
