# CP1575 cpppj 회귀 테스트

HJOW-X3D에서 CP1573에 보류된 시험을 다시 확인했다. **전체 `netstorm_tests`는 새로 컴파일되지 않아 CTest 전체를 실행하지 않았다.** 독립 캠페인 시험 타깃은 컴파일되고 선택한4사례가 통과했다. 실패 원인 코드는 사용자 지시에 따라 수정하지 않았다.

## 환경과 빌드

- 호스트: `HJOW-X3D`, Visual Studio 17 2022, MSBuild 17.14.60, MSVC 14.44.35207, Release x64
- 시작 커밋: `32dee3dc148d9b4235c6652c2b33f7ac1036e6e8` (CP1574)
- `cmake -S cpppj -B cpppj/build`: 종료0. 기존 캐시의 `NETSTORM_BUILD_TESTS=ON`을 유지해 CMake 프로젝트를 재생성했다.
- `cmake --build cpppj/build --config Release --target NetstormCpp NetstormRoot netstorm_tests --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true`: 종료1. 제품 `NetstormCpp`·`NetstormRoot`는 빌드됐고, 전체 회귀 실행 파일 컴파일이 아래 네 오류로 실패했다.

| 파일·위치 | 컴파일 오류 |
| --- | --- |
| `cpppj/tests/ScriptJsonTests.cpp:18` | C3850, `D800`·`DFFF` universal-character-name |
| `cpppj/tests/ScriptJsonTests.cpp:25` | C3850, `D800`·`DC00` universal-character-name |

오류는 MSVC가 이 소스의 raw string 안에 있는 짝 없는 UTF-16 대리 코드 단위를 universal-character-name으로 거부한 것이다. 이 때문에 현재 소스의 `netstorm_tests.exe`를 만들지 못했다. **CTest 전체는 실행하지 않았다.** CP1572의 이전 실행 파일로 현재 소스 회귀 결과를 대신하지 않았다.

## 독립 집중 시험

- 빌드: `cmake --build cpppj/build --config Release --target netstorm_campaign_test_play_tests --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true` — 종료0.
- 실행: `cpppj/build/bin/Release/netstorm_campaign_test_play_tests.exe --filter CampaignTestPlay_Actual` — 종료0, **4 test(s), 0 failed check(s)**.
- 통과 사례: `CampaignTestPlay_ActualStartAttachesLocalAi`, `CampaignTestPlay_ActualAlliedMissionAi`, `CampaignTestPlay_ActualAiPolicyDistribution`, `CampaignTestPlay_ActualBreakingThroughKeepsNoSacrificeUnderImproved`.
- `NETSTORM_USER_DATA`는 `extracted/cpp-regression-1575/user-data`로 격리했다.

## 판정

CP1573에서 새로 추가한 3-1 희생 금지 시험은 이 호스트에서 단독 컴파일·실행되어 통과했다. 전체 CTest의 현행 통과 여부는 확인하지 못했다. 전체 `netstorm_tests` 빌드의 C3850 네 건은 미해결 상태로 남기며 이번 작업에서 코드나 시험 소스는 변경하지 않았다. 비교 가능한 마지막 전체 성공은 CP1572의 **5,553/5,553·실패 체크0·CTest 종료0**이다.

빌드·실행 원시 로그는 Git 제외 `extracted/cpp-regression-1575/`에 보존한다. 결과와 실행 파일 SHA-256은 [JSON 결과](cpp-regression-1575-20261224-results.json)에 있다.
