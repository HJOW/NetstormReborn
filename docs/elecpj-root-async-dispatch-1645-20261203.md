# E1645 — Root 비동기 패킷 분배 입구

EL-9a2g3a의 `elecpj/src/root/packet-dispatch-async.js`를 추가했다. Node UDP 송신은 실제 callback을 await하므로 Root receiver가 Promise를 반환하면 완료까지 같은 등록 핀/연결 깊이를 유지해야 한다. 웹의 동기 RawPacketDispatch/RawPacketFrame은 바꾸지 않고 같은 실제 등록표·검증·정책·PacketConnection을 사용한다.

근거는 현재 CPP `RawPacketDispatch.cpp`(`9580902335535eccdfbb32b25b04b32f8f108d2a`)와 `RawPacketFrame.cpp`(`ec0b6e9733664abc2e214445840ce35947da90a2`), 이를 이식한 공유 `webpj/www/core/raw-packet-dispatch.js`·`raw-packet-frame.js`다. 단일은 버전 정책→시각/10번 이상 기록→현재 receiver→최종 소멸 순서다. 집합은 각 내부 패킷의 버전 정책 앞에서 시각을 쓰고, 시스템 타입도 기록한 뒤 현재 observer/receiver를 조회한다. 첫 callback이 killed를 써도 같은 집합의 다음 packet은 원문 순회대로 실행하고 마지막에 cleanup한다.

직접 호출은 검증/기록/시각/깊이를 앞당기지 않고 NULL 허용 등록과 선택한 함수 사본/핀을 유지한다. await/예외 동안 깊이를 복구하고 같은 실제 전체 Runtime의 반납 핀이 풀리기 전 새 대여를 거부한다. 원문 Root의 기본 callList/delayQueue는 NULL이며 delayed 표시는 기존 공유 API처럼 명시 거부한다. 소켓 지연 FIFO 전체를 이식한 근거로 세지 않는다.

집중5/5(1.651초)·lint·Electron 전체495/495(604.887초)가 통과했다. 실제 등록 대여를 await 중 반납하고 새 대여 거부/최종 반납, callback 뒤 close/release 지연, 기록 뒤 receiver 교체, 예외 깊이/핀, 단일/집합의 버전/시각 차이·시스템 기록·observer 순서, async terminate와 손상/폐기/중첩, NULL 직접 호출을 확인했다. 전체 실패·취소·미실행0이다. 실제 Root Receive/Send 접합과 서버/앱은 후속이다.

첫 버전 정책 시험은 10번 이상 패킷의 receiver를 등록하지 않아 검증 단계에서 먼저 걸러졌다. 유효 receiver를 등록한 뒤 버전 무시 정책을 대조하도록 fixture를 고쳤다. 기존 공유 코드와 웹 소스/번들은 변경하지 않았다. 이 입구는 고정 대응표 밖의 Node host 확장이며 Root Receive/Send 행의 실제 연결 때 함께 기록한다. 증거는 Git 제외 `elecpj/out/e1645-focused*.log`, `e1645-lint.log`, `e1645-electron-full.log`다.
