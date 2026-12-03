# E1648 — 실제 Transport Pump·양버전 정기 검증

EL-9a2g5의 `TransceiverTransport.cpp`(`9971c3cd9b0a7ef5f52a0cbe5e2511054357004a`) Pump를 `elecpj/src/root/transceiver-pump.js`와 공개 `RootTransceiverTransport.pump()`에 연결했다. E1640 NetworkPump가 같은 실제 Node/Socket/표·Select/ReceiveOne/Flush를 사용한다. 시각은 한 번 캡처하며 timeout은 현재 옵션/주소·현재 sender 수명 부모를 거친다. 상위 Challenge/보조 hook은 값 복사로 보존한다.

await 동안 동일 Pump의 재진입과 최종 소유권 반납을 막고 정상/예외 모두 pumping 관문과 외곽 guard를 반납한다. select 오류 뒤 원문 현재 수신/flush 순회도 유지한다. 시험용 임시 flush 덮어쓰기를 제거해 실제 공개 송수신·버퍼 배출 API로 검사했다.

집중6/6(1.263초)·기존 owner/수신/송신/Pump 통합29/29(공개 관문 추가 전), lint와 Electron 최종 작업본558/558(620.345초)이 통과했다. 실제 UDP의 같은 Select/ReceiveOne·캡처 횟수, 두 실제 owner TCP의 listener/pending·echo/수신·연결 종료, 공개 select await/재진입/도중 반납 거부·예외 회복을 확인했다. 전체558은 후속 서버 API 단위도 포함하는 작업본 수치이며 합산하지 않는다.

정기 웹은 WWW/번들 고정 상태에서 Node26.13.0의7,143/7,143(1678.935초) 뒤 Node22.23.5의7,143/7,143(1448.495초)을 순차 완료했다. 실패·취소·미실행0이다. Node22를 기다리는 동안 독립 단위를 별도 문서/커밋으로 먼저 마감했으며 E1648은 마지막 양버전 검사 뒤 마감했다.

증거는 Git 제외 `elecpj/out/e1648-focused-final.log`, `e1648-integration-focused.log`, `e1648-lint.log`, `e1655-1657-electron-full.log`, `e1648-web-node26-full.log`, `e1648-web-node22-full.log`다. 대응표 Transport는 Receive/Send/Flush/Pump/반납 공개 API가 모두 연결되어 port로 바꾼다. 실제 OS 주소/CCh 전체 runtime·최종 서버 owner/앱 UI는 후속이며 LAN 전투 완료로 세지 않는다. 웹 소스/번들은 변경하지 않았다.
