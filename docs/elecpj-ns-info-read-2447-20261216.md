# NSInfo 현재 Client 전역 조회 (E2447, 2026-12-16)

cpppj `RawMenuControls::NsRead`, `RawButtonControls::ConstructNsInfo`, `UberHud.inc`의 조회 중 실제 Client에 이미 존재하는 NSInfo 종류·서버·명령·현재 모드·생산 배경·화면 색상·fortGump TYPE을 현재 소유자에서 읽는 장치를 추가했다. 버튼·다중 줄 태그 명령도 호출자가 빌린 같은 상태를 매번 조회한다. 알 수 없는 주소나 Electron LAN NSInfo 소유자가 없으면 거부한다.

실제 Client 자산·화면·전역과 시험 입력 상태로 현재값 변경 재조회, 팔레트 배열 경계, 잘못된 주소 및 소유자 누락을 확인했다. Node 26.13.0·22.23.3의 관련 각 11/11, Electron lint·renderer/host build·대응표·경계가 통과했다. 게임 창은 실행하지 않았다.

메타 메뉴 전용 TYPE 별칭과 viewInfo 명령은 실제 메뉴 장치 연결 때 판정한다. 태그/버튼 상태 제공자, 번역·입력·출력과 제품 HUD 호출자는 아직 연결하지 않아 EL-9-46과 대응표는 todo다. 이번 단위 뒤 정기 차수는 Electron 2/3·웹 Node26 2/4·Node22 3/8이다.
