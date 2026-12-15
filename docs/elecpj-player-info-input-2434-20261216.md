# PlayerInfo 입력 본문 이식 (E2434, 2026-12-16)

EL-9-48을 완료했다. `native-player-info-input.js`는 현재 PlayerInfo 노드와 호출자가 빌린 CS·옵션·송신 장치에 준비·시작·슬롯 변경·추방 확인 입력을 전달한다. 메뉴 제목은 원문의 표시 BYTE를 담는 이진 문자열 계약이다. 실제 UI·CS·패킷 송신에는 연결하지 않았으므로 대응표는 todo를 유지하고 EL-9-25에서 결선한다.

기준은 E2433 `848e0ac11`의 `NativePlayerInfoInput.cpp/.h`와 `RawBattleOptionSlots.cpp`다. 초안의 파일·상위 경로가 junction이 아님을 확인하고 제품 경로에 옮겼다. 독립 MSVC C++ 관측 23행·7,722바이트 SHA-256 `af06fb1df0a60516165fc624ca1152f57ac08a8b91df551606f8b16f5f897b97`과 원본 메타데이터를 보존했다. 원문 세 파일 해시를 재확인하고, 보존한 probe를 별도 빌드해 관측 바이트가 동일함을 확인했다. 보존 probe는 주석만 보완했으며 새 해시를 메타데이터에 덧붙였다. Git의 원문 개행 보존 규칙을 적용한다. 이 결과는 cpppj 함수 관측이며 원본 PE나 실제 LAN 화면 관측이 아니다.

Node 26.13.0에서 PlayerInfo·NSInfo 루트 입력·실제 생성 장치·슬롯 연관 15/15, Electron lint·build·대응표 228행·경계 56파일 검사를 통과했다. 처음 lint에서 포맷 오류 재발생 시 원인 보존 규칙이 걸려 `cause`를 연결한 뒤 통과했고 집중 2/2를 다시 확인했다. 게임 창은 띄우지 않았다.
