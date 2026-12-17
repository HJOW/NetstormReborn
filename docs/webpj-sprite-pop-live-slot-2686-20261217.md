# E2686 Pop Sprite 표시 슬롯 오류 수정

메타 존 Sprite를 실제 Client의 Pool에서 생성해 Pop할 때 표시 갱신에 복사본이 전달돼 실제 슬롯 정체성 검사에서 중단됐다. `SquidPop`이 표시 가상 호출에 같은 Pool 물리를 전달하도록 바꾸어 Sprite가 작성하는 표시 BYTE도 현재 객체에 반영한다. 기존 코드 실패와 변경 후 실제 Electron Client 및 독립 Pop 수명 검사를 확인했다.

Node 26.13.0·22.23.5에서 웹 원본 Pop 관측 포함 각 19/19, Electron Sprite 관련 각 3/3, 웹 분리 각 2/2 및 번들 일치 각 1/1 통과. 양쪽 lint·빌드·대응표와 Electron 경계도 통과했고 웹 번들은 6,157,111바이트다. 다른 표시 호출에서 Sprite로 도달하는 경로와 자연 메타 장면은 EL-9-20에 남는다.
