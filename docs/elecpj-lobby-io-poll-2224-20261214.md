# E2224 — 실제 IO 대기실의 ACK/drain·취소·최종 반납

`LanBattleLobby.pollIoAsync`는 같은 TCP 순회의 실제 IO/Raw Run·상태 조회·최종 flush를 기다린 뒤 명단/대기 제한·Join·Start ACK/drain을 처리한다. Player/게임 World·Native Ready를 만들지 않는다. 실제 ACK와 송신 잔량이 끝난 요청만 기존 takeBattle로 한 번 인계한다. 명시한 pending getter는 실제 Raw Run Promise/null이며 소유자 검사는 동기다. 기존 동기 Poll 경로는 유지한다.

`LocalTcpTransport.statusIoAsync`는 현재 슬롯에서 선택한 실제 장치 상태를 한 번 기다리고 활성 대여를 보존한다. 같은 대기실의 진행 순회는 동일 Promise를 반환해 중복 IO를 만들지 않는다. 시작 명령은 실제 Poll이 끝나기 전에 실행할 수 없다. 현재 순회 조회는 새 IO/프레임을 시작하지 않는다.

취소/반납/다른 World의 늦은 응답은 명단·전투에 적용하지 않는다. 최종 dispose는 실제 IO 순회를 취소하고 그 대여와 OS 닫기가 끝난 뒤 TCP/장기 참조를 반납한다. 기존 동기 callback 중 dispose 거부는 유지한다. 소유자 변경 오류를 합의 성공으로 바꾸지 않으며 실제 입장 제한·거부·EOF를 보존한다.

실제 보호 TCP에서 native/명시 빈 MOD/활성 MOD의 두 끝 명단·광고 포트·ACK/drain·단일 요청과 Player 불변성을 확인했다. 같은 Promise 대기·진행 중 동기 Poll/Start 거부·최종 종료/포트 재사용, 외부 owner 교체·늦은 accept 미게시, 중복 ID 거부·host 이탈·단독 시작·20/30초 제한도 확인했다. 세 참가자에서는228BYTE Zone·세 실제 경로와 모든 ACK 뒤 한 번씩 인계됨을 확인했다.

기존 대기실/TCP35/35(3,932.353ms), 초기 대기실23/23(3,168.1687ms), 확장44/44(3,321.78ms)가 통과했다. 최종 TCP/합의/wire/장치/대기실 관련 Node26·Node22 각83/83(6,803.923ms / 9,270.923ms), 실패/취소/skip/todo0이다. lint·대응표228행·공유 경계57파일/직접 throw28곳도 통과했다.

이번 단위는 별도 제어 대기실의 실제 IO 순회와 취소/반납 API 완료다. 앱의 대기실 UI/네트워크 slot4는 아직 기존 동기 caller다. 다음 단위에서 같은 캡처의 await와 실제 Client/World·종료 가드를 연결하고 원래 프레임 재생을 이어 간다. Host854/전체 장면·Session/슬롯/장기 전역/픽셀 대조를 완료한 것으로 합산하지 않는다.

최종 빌드·실제 두 창 결과와 다음 주기는 아래에 기록한다.

최종 배포용 빌드의 Git 제외 번들은7,891,114바이트다. 공유 웹 소스/커밋 번들은 바꾸지 않았다. HJOW-Athlon의 새 격리 `extracted/e2224-multiplayer-lobby`에서 실제 두 개발 창의17개 관측(주소 확정/취소·Native 명단·이탈/재가입·호스트 종료 실패·재호스트), 별도 `extracted/e2224-lan-battle-start`에서 양쪽 State14/Ready·다른 owner·HUD·5초 유지·각976바이트 저장·정상 종료와 세 TCP 포트 재바인드가 통과했다. 오류/콘솔 오류/외부 접속0, 종료 코드0이며 공격·포획·희생·승리/편집 배치는 하지 않았다.

E2224 뒤 주기는 Electron2/3·웹 Node26 3/4·웹 Node22 5/8이다. 다음 비회귀1단위 뒤 Electron/웹 Node26,3단위 뒤 웹 Node22 전체를 순차 실행한다. 최신 정기 전체는 E2222 Electron3,385/3,385, E2221 웹 Node26 7,349/7,349, E2219 웹 Node22 7,349/7,349다.
