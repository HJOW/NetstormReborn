# E1695 — renderer MessagePort의 실제 완료 기반 partial IO (완료)

src/network/lan-socket-port.js는 브라우저 DOM MessagePort만 사용하고 Node/Electron을 import하지 않는다. 실제 host bind/connect 응답을 기다린 장치만 생성한다. 전송 장치에는 opaque 소켓 ID/MessagePort/Node 객체를 공개하지 않는다.

한 실제 write를 요청한 첫 호출은 would-block0이며 후속 host 완료 뒤 같은 미전달 접두에서만 양수 count를 소비한다. 완료 전 다른 BYTE로 바꾸면 명시 오류다. 아직 보내지 않은 실제 source wire를 버리거나 성공을 합성하지 않는다. read는 유한65535 선행 큐에서 요청 폭만 읽고 실제 host EOF/오류만-1로 반환한다. accept/status도 실제 완료 후 현재 관측을 갱신한다. 생성/수신/송신/상태 요청과 OS 완료는 MessagePort 프레임 사이에 진행하므로 C++ 동기 IO와 준비가 공개되는 시점은 플랫폼 적응이다.

집중5/5(1.3521064초)·lint 통과다. 실제 Node MessageChannel+고정 host+실제 TCP의 두 문서 끝에서 TcpWireBuffer→renderer IO→host OS→반대편 frame 전체를 검사했다. 송신 완료 전 잔량15 유지·ff 집합 전체BYTE/기록2회·중간 입력 변조 거부·listener 반납 뒤 accepted peer 유지·Node/handle 비노출·문서 반납 중 pending 거부·host 외부 IP/잘못된 포트/64요청 상한을 검사했다.

앱 main/preload의 포트 인계와 게임 Client 전송 owner/observer·모드 입장/지연·미션 전환은 후속이다. 사용자 지시(Electron 전체3단위당1회)에 따라 집중5/관련46·lint·개발/배포 두 앱 검증으로 단위를 마감했다. 현행 E1694~1696 묶음 전체는 E1696에서 진행 중이다. 웹 소스/번들을 변경하지 않았다. Git 제외 근거: elecpj/out/e1695-focused.log, e1695-lint.log.

이전 문서의 원격 port close에서 요청이 멈추는 실제 재현을 E1696 controller 검사로 확인했다. 고정 closed 메시지를 받으면 같은 문서의 미완료 Promise/소켓만 실제 종료 오류로 무효화한다. 관련14/14·확장41/41 통과이며 실제 Chromium/개발 두 앱과 x64 배포 두 앱의 같은 원문 renderer 모듈로 왕복·문서 교체/다시 읽기·종료도 통과했다. Source 게임 Client owner 결합 완료로 세지 않는다.

마지막 관련46/46(6.8409359초)·lint도 통과했다. 게임 클라이언트 Registry/실제 TCP owner 결합은 별도 EL-9b5이므로 이 단위를 그 전체 완료로 세지 않는다.

후속 묶음 확인(E1696): 고정본 Electron751/751(569.8258346초)·웹 Node26/22 각7,143을 순차 통과했다. 같은 실행을 이 단위의 추가 전체 횟수로 합산하지 않는다.
