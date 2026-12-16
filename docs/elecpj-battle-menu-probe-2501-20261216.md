# E2501 전투 메뉴 C++ 독립 대조

- MSVC로 실제 `NativeBattleInfoMenus.cpp`와 원본 정렬·옵션 함수를 별도 빌드해 다섯 메뉴의 제목·항목·활성화·하위 메뉴 효과를 관측했다. fixture `cpp-battle-menu-e2501.tsv`와 JavaScript 결과가 다섯 분기에서 일치한다.
- Node 26.13.0·22.23.3 집중 검사 각 5/5, Electron lint·build·대응표·경계 검사 통과.
- 관측 범위 외의 입력과 실제 메뉴/HUD 결선은 남는다. 이 단위 뒤 Electron 정기 전체 회귀 차례다.
