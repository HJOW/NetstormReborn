# E2574 메타 수신 NSInfo 현재 HUD 갱신

메타 수신 UI의 별도 갱신 장치가 없을 때 같은 제품 Client의 NSInfo를 사용한다. cpppj `RefreshMetaNsInfo`처럼 현재 슬롯이 0이면 반환하고, 실제 루트를 Push한 뒤 현재 슬롯을 다시 읽어 visible 설정과 같은 좌표 재부착을 수행한다. 외부에서 명시한 갱신 장치는 그대로 우선하며, 실제 메뉴 소유자가 없으면 기존 오류를 유지한다. 대응표 `NativeMetaDisplay.cpp`는 이 갱신만 제품에 연결했으므로 partial이다.

실제 제품 HUD·네트워크 Client와 Meta Runtime에서 기본 장치, 숨김 해제, Push 중 슬롯 교체, 슬롯 0 및 메뉴 부재를 검사했다. 첫 구현은 메뉴 부재를 앞에서 검사하지 않아 CPP Client67h 32사례 중 meta-refresh가 실패했고, 실제 소유자 검사를 추가한 뒤 원본 대조를 포함해 Node26·22 각 72/72 통과했다. 교체 시험은 재진입 측이 새 대상도 실제 트리에서 분리하도록 교정해 중복 부착을 방지했다. Electron lint·빌드·대응표·경계도 통과했다. 실제 메타 장면·참가자 표시·LAN 종단은 EL-9-22·46·51에 남으며 게임 창은 실행하지 않았다. 기준은 E2573 `8fa3a5717`이다.

정기 차수는 Electron 3/3, 웹 Node26 1/4, Node22 2/8이다. 다음은 Electron 정기 전체 회귀다.
