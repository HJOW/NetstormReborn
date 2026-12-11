# 제품 장기 건설 장치 팩토리 — E1957

CPP `MakeClientConstructionDevices`에 대응하는 제품 장치 팩토리를 분리했다. 설정·벽시계·Renderer·생산 Gump·Tell을 호출할 때 현재 앱에서 선택하고, Deck 할당 바이트와 원문 비용 서식 및 다섯 가지 범위 진단을 같은 Client 장치로 제공한다. 생성 자체는 World·Player·난수 또는 UI를 읽지 않는다.

실제 앱과 게임 설정을 준비한 검사에서 설정 변경의 재조회, 시계, Renderer와 Gump 선택, Tell 표시 문자열, 서식 및 진단을 확인했다. 화면·Gump·Tell의 없는 장치는 명시 오류로 남긴다. 이 단계에서 팩토리는 제품 초기화에 자동 설치되지 않으며 게임이나 창은 실행하지 않았다.

제품 owner 생성·저장소 장치 자동 결선과 실제 Session 대여·선행 guard는 후속이다.

제품 설치 집중 검사 Node26·Node22 각 7/7, 웹 Native 저장소 26/26, 대응표 검사 9/9, 양쪽 lint/build 및 양쪽 대응표·공유 경계가 통과했다. 처음 대응표 검사에서는 새 모듈이 미등록되어 오류 1건이었고, CPP `ClientConstructionDevices.cpp` 행에 등록한 뒤 오류 0을 확인했다. 제품 자동 결선 전이므로 웹·Electron 번들은 이전과 같은 6,116,993·7,575,179바이트다.
