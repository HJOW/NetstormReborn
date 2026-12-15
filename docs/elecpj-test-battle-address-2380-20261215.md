# Client 테스트 전투 주소 설정 연결 — WB E2380

E2374에서 C++ Client의 `testBattleAddress`는 기본 설정의 `127.0.0.1`을 담았지만 Electron Client의 같은 64BYTE 장기 배열은 비어 있었다. E2379의 C++ 대조 `ReadStringBytes`를 실제 `NetstormNetworkClient.interpretOptions()`에 연결해 포트·동시 접속 뒤 같은 배열을 갱신한다. 누락 키는 기존 BYTE를 유지하며 NUL 뒤 꼬리와 크기 오류의 부분 효과도 기존 읽기 계약을 따른다. 주소 해석만으로 소켓이나 난수를 사용하지 않는다.

Node26·22에서 실제 Client의 주소 변경·빈 값·누락, 포트·동시 접속 관련 세 검사와 별도 Native Join/실제 수집 판독 네 검사가 각각 통과했다. Electron lint/build·대응표·경계도 통과했다.

E2374의 별도 임시 재생에 기존 기록기·LAN 창 정렬 진단 가정을 유지한 상태에서 주소 BYTE 차이는 사라졌다. 이는 전체 재생 성공이 아니다. 창 식별자, 시간 알림 초기화·자동 재시작 차이와 기록기·창 배치의 실제 원인 해결은 남았다(`extracted/e2380-runtime-diagnostic.log`).
