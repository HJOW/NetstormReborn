# E2312 — Native 경로 송신의 공통 버퍼

E2311 이후 E2303의 host 프레임 1914 소켓 송신을 분석했다. C++ 집합은 건설 패킷·압축 객체 뒤에 24바이트 `30h` 경로 패킷을 보냈으나 JS는 경로 대신 앞의 `7ah` 압축 객체를 한 번 더 보냈다. 같은 실행의 전체 전송은 각각 114·107바이트였다(`extracted/e2311-temple-socket.log`).

Native Session의 경로 writer는 별도 16,384바이트 버퍼를 사용했지만 실제 ProcessForm 방송은 장기 `GameAux.squidTransmission.buffer`를 읽고 있었다. C++ `RawCampaignSession.cpp`와 같이 Native 경로의 헤더와 작성 버퍼를 같은 장기 GameAux에 연결했다. 독립 typed Session은 기존 별도 헤더와 버퍼를 계속 사용한다. Native writer와 실제 방송의 버퍼 정체성·패킷·길이 상한, typed 경로를 검사했다.

E2303의 같은 실제 입력과 소켓 기록을 peer 프레임 1788까지 5,098작업 재생했다. 앞서 실패한 host 송신의 위치와 모든 바이트를 통과했고 세 JS Client 모두 실제 신전 SID 15369·TYPE 123·owner 2·HP 5000을 관측했다. 세 시작 Session·관측 전역은 차이0이며 host 수입 할당 1회는 아직 소비되지 않았다. Node 26.13.0·24.24.0·22.23.5에서 각각 1/1 통과(`extracted/e2312-temple-prefix26.log`, `...24.log`, `...22.log`).

웹 경로 관련 Node26·22 각 75/75, Electron Native Session 관련 Node26·22 각 8/8, 양쪽 lint·빌드, 번들 최신성/배포 분리 3/3, 양쪽 대응표·Electron 경계를 통과했다. 웹 번들은 6,143,523바이트다. 창은 열지 않았다.

골렘 생산·다리/월드 입력 이후 실제 수입과 세 안정화 Session의 대조는 아직 하지 않았다. c2b는 계속 열린다.
