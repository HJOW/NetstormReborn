# E2279 — Native 단독 캠페인 Runtime owner 연결

E2279 기록 재생을 실제 창에서 확인하던 중 캠페인 1-1의 첫 사제 정기 사건 602가 `사제 고유 정기의 실제 pin 미연결`로 반복 실패했다. 재생 프로세스가 같은 Kernel에서 실행되기 전 발생했으므로 재생 통과로 세지 않았다. 실패 기록은 Git 제외 `extracted/e2279-build-replay-window/report.json`이다. 원인은 E2269의 Native 정기 분배가 World의 현재 Runtime pin을 요구하지만, 단독 캠페인 `CampaignGameWorld`는 복합 LAN 전송의 별도 owner 공개 경로를 거치지 않아 이를 설치하지 않았기 때문이다.

비지연 Native World 생성 직후 현재 Session을 같은 `CampaignGameWorld` owner로 공개하고 pin을 전파한다. 지연 준비형 설치는 기존 명시 부모의 공개 순서를 그대로 유지하며, 웹의 비Native World는 이 분기를 실행하지 않는다. 별도 실제 Native Client/World 검사에서 수정 전 `선택한 현재 Runtime의 실제 owner 미공개` 실패를 재현했고 수정 후 pin 발급·반납이 정상이다.

HJOW-Athlon(`192.168.0.94`)의 격리 사용자 루트로 Electron 1-1을 실행해 브리핑과 Play Mission 뒤 30프레임을 추가 진행했다. 오류·외부 HTTP 요청 0이고 `TheWarBegins` 프레임37에서 정상 종료했다. 성공 기록은 `extracted/e2279-native-pin-confirm/report.json`, 재현 도구는 [smoke-native-campaign-pin.mjs](../elecpj/tools/smoke-native-campaign-pin.mjs)다. 직접 공격·사제 포획/희생·승리 재현은 하지 않았다.

Node26·Node22 관련 검사 각각 20/20과 같은 C++ LAN E2267 입력 재생 각각 1/1(세 Client 시작·안정화 관측), 양쪽 lint·빌드, 웹 번들 최신성/분리 3/3 및 양쪽 대응표·Electron 경계가 통과했다. 경계 목록은 변경된 모듈 해시와 행 번호만 갱신했다. 기록 재생의 실제 입력 연결과 결과는 별도 후속 단위에서 다시 확인한다.
