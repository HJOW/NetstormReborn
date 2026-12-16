# E2553 LAN State7의 NSInfo HUD 재생성 시점

일반 LAN 시작은 `NetstormEditorState`의 State7 앞단에서 `cleanupNetstormStateWorld(reason=1)`을 호출한다. 공통 `cleanupStateWorld`는 Gump Kill·Cleanup 뒤 `ReplaceUber`를 호출하고, 그 뒤 Core/Pool 정리에서 이전 Runtime을 반납한다. `replaceUber`는 새 생산 HUD와 같은 제품 `hud.createNsInfo` 공장을 호출한다.

실제 TCP를 사용하는 두 독립 제품 Client의 Start/ACK 검사에서 양쪽 모두 현재 State7·직전 단계6일 때 이전 Fort World가 아직 존재하는 상태로 새 숨김 NSInfo 토큰이 만들어졌다. 그 시점 생산 HUD는 새 Session에 도킹되지 않았고 `worldBound=false`, `session=null`이었다. 이후 각각의 새 World가 설치되고 로그인·Ready까지 진행됐다. Node 26.13.0·22.23.3 각 1/1 및 Electron lint·빌드·대응표·경계 통과.

이 관측은 한 프로세스의 두 실제 제품 Client이며 별도 GUI 창·실제 메타 장면이나 C++ 전체 화면 일치로 세지 않는다. EL-9-50의 재생성 시점 판정을 완료하고, C++↔JS 진행창 대조는 EL-9-51과 실제 메타 검증은 EL-9-46에 남긴다. 기준 소스는 E2552 `99976bca7`이다.

정기 차수는 Electron 3/3·웹 Node26 1/4·Node22 6/8이다. 다음은 Electron 정기 전체 회귀다.
