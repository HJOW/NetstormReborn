# 전투 전 메타 객체 기본 이름 — E2011

메타 화면에서 객체 기본 이름을 요청하면 전투 AI 이동 설치 때만 생기는 `objectNames`에 접근해 종료되는 문제가 있었다. `RawCampaignSessionAiActions.objectBaseName`은 이제 요청마다 같은 Session의 실제 풀과 현재 TYPE 표, 현재 언어·번역·설정 치환 장치로 `RawSquidName.baseName`을 호출한다. Factory 레벨이 필요한 가상 전체 이름 `objectName`은 기존 전투 설치 관문과 경로를 유지한다. C++ CP1456의 `RawCampaignSession::ObjectBaseName`과 같은 선택이다.

실제 Session의 전투 설치 전 풀을 사용해 언어·TYPE 변경, 치환 함수 교체, 79바이트 허용과 80바이트 거절, 장치 예외 전파를 확인했다. 기본 이름은 Factory 레벨을 조회하지 않는다. 전투 전체 이름 경로와 기존 이름 검사도 함께 Node26·Node22 각각 17/17 통과했다. 웹·Electron lint, 경계 및 양쪽 대응표 검사도 통과했다.

웹 전체 회귀는 첫 Node26 실행에서 기존 번들이 변경된 소스와 달라 7,333/7,334로 실패했다. 별도 `npm run build`로 운영 번들을 갱신한 뒤 Node26·Node22 전체가 각각 7,334/7,334 통과했다. Electron 실제 제품 장면 집중 검사는 양쪽 Node에서 각각 13/13 통과했고 Electron 운영 빌드도 통과했다. 모든 최종 전체 검사에서 실패·취소·skip·todo는 0이다.

웹과 Electron의 공유 코드에 CP1456을 반영해 `RawCampaignSession.cpp` 행을 웹②·EL②로 판정하고 기준을 CP1461 `bd0661f36702d785b4f35845b01dded6f750f37a`로 올렸다. 실제 Electron 메타 챌린지 링 우클릭은 메타 입력 구현 EL-9d 선행 작업이 필요하므로 완료로 세지 않는다.
