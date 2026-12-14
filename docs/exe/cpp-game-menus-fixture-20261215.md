# 인게임 Options C++ 비교 자료

`cpppj/tests/fixtures/game-menus-x86.tsv`는 원본 10.78 x86 독립 관측 918행에 현재 C++ 호환 메뉴 관측 384행을 추가한다. 기존 원본 행은 바이트 그대로다. `cpp-` 이름과 입력 첫 값 4는 C++ 관측을 뜻하며, 마지막 21번째 값은 현재 언어 번호다. 앞 20개 입력에서 첫 값만 3으로 바꾸면 기존 Options 입력 형식이다. 출력은 반환 토큰과 GUI·번역·설정 경계의 순서다.

384행은 원본 Options 192개 입력(각 x87 정밀도 쌍의 첫 입력)마다 두 장면이다. 게임 중 사용되는 호환 해상도 네 개와 여섯 언어를 공급하고, 언어 번호 0·1·2·3·4·5·7을 순환한다. 첫 8행은 추가된 네 화면 크기를 두 번씩 사용해 체크 상태를 관측한다. 프레임 품질, FSR, 난이도와 실제 세션·물리 GUI는 이 추가 관측 범위가 아니다. C++ 제품 출력을 기록했으므로 독립 원본 x86 근거가 아니며, C# 결과로 생성하지 않았다.

재생성은 게임 창을 띄우지 않는다. 다음 명령은 기존 파일과 다른 경로에 결과를 쓰므로 검토 후 교체한다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_generate_game_menus_fixture netstorm_campaign_game_menu_tests
cpppj/build/bin/Release/netstorm_generate_game_menus_fixture.exe cpppj/tests/fixtures/game-menus-x86.tsv extracted/game-menus-regenerated.tsv
cpppj/build/bin/Release/netstorm_campaign_game_menu_tests.exe --filter GameMenus_
```

2026-12-15 검증: 기존 원본 918행 바이트 일치, 재생성 SHA-256 일치, C++ 관련 8개 검사 통과, C# 기존 Game/Edit/View/Options 비교 5개 통과. C# 호환 행 이식과 비교는 R6-G5a1d 후속 작업이며 아직 완료하지 않았다. fixture SHA-256은 `21cffe2dd16587409cc914156e05d07bf24a951b38c6f1f92cfaaf795d38363e`다.
