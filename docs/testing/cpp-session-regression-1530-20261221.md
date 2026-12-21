# 1530 — 공유 Session 검사의 소유자·반납 계약 교정

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-2의 기존27실패 중7사례를 검사 장치/옛 수명 기대값으로 판정해 교정했다.** 제품 코드·패킷·저장 형식·기존 fixture는 바꾸지 않았다. 현재 제품은1529/11.01을 유지한다. [결과 JSON](cpp-session-regression-1530-20261221-results.json)

## 확인한 원인과 교정

| 원인 | 변경과 유지한 검증 | 기존 실패 사례 |
| --- | --- | --- |
| 장기 표면을 재대여하면서 매번 새 Template/직렬화 깊이 owner 생성 | SharedKernel 검사 장치가 같은 Template owner를 연속 Session에 전달한다. 대여 세대·실제 Pool/해시/TYPE 주소·외부 프로세스·예외 시 부분 효과 검증은 유지한다. | SharedStorage 두 Session/부분 생성, SharedGameplay 두 Session, StateRuntimeCoordinator 잘못된 소유자/세대 |
| Session 일반 소멸이 외부 Kernel 전체를 지운다는 옛 기대 | Session은 자기 Host의 객체만 반납한다. 생성 전부터 있던 외부 PID의 생존을 검사하고, 관측 대상 수명 안에서 검사가 소유한 PID를 명시 Remove한 뒤 실제 삭제/빈 Kernel을 확인한다. | SharedStorage 부분 생성, SharedGameplay 잘못된/부분 생성 |
| 소멸 순서 관측자를 현재 Host 밖에 등록 | 기존 관측자는 Session 뒤까지 남아 Client 최종 소멸에서 이미 해제된 AI memory를 읽었다. 개별 실행에서 종료`0xc0000005`를 확인했다. 실제 Host 자식으로 부착해 AI/Player/Deck의 원래 순서 단언을 유지하고 Session 안에서 정확히 한 번 소멸하는지 확인한다. | StateRuntimeRetirement 실제 자식/소멸 순서 |
| 가상 삭제 배송의 실제 Runtime owner 미공개 | Session 자체를 실제 shared owner로 소유하고 `BindRuntimeOwner`로 공개한다. 새 상태/더미 삭제를 주입하지 않고 기존 실제 사제 삭제·메타 기록 전체0·정리 깊이0을 검증한다. | MetaZoneCleanup 현재 월드 삭제 |

첫 원인은 [1316의 미션 교체 검사](../exe/cpp-mission-parent-tests-1316-20261117.md)와 같다. 외부 Kernel의 소유 필터는 [978의 legacy 수명 계약](../exe/cpp-legacy-world-lifetime-20261106.md), 실제 Runtime pin은 [1254의 소유 경계 감사](../exe/cpp-direct-runtime-owner-audit-20261110.md)와 현재 제품 구현을 대조했다. 제품의 동일 owner 검사나 현재 Host 소유 필터를 느슨하게 만들지 않았다. 정확한7사례 이름과 각 수정 전/후 체크는 결과 JSON에 있다.

## 재현과 전체 집중 결과

최신 수정 전27사례를 각각 독립 실행하니27개 모두 실패했고, 기록된 체크156개와 위 비정상 종료1건이 있었다. 수정 후 같은27개는7통과·20실패·149체크이며 비정상 종료는 없다. 관련 Shared/State 집중20개도 통과했다.

두 공식 집중 대상의 현재 등록 목록(`--list`)과 전체 실행을 대조했다.

| 대상 | 현재 전체 결과 | 종료 코드 |
| --- | --- | --- |
| `netstorm_world_generation_tests` | 332사례 중312통과·20실패·149실패체크 | 1 |
| `netstorm_guide_release_tests` | 318사례 중298통과·20실패·149실패체크 | 1 |

두 대상의 같은20실패 이름이 원시 로그와 일치한다. 전체 집중 검사를 통과로 표시하지 않는다. 1481 당시의331/317개·27실패/157체크는 과거 기준이며 현재 등록 수와 구별한다. 1514의 기본 CTest 전체5,484개·77실패/237체크는 이번에 재집계하지 않았다.

최초 수집은1481 JSON의 병합 stdout/stderr로 손상된 사례명 때문에 실패했다. 1514의 정리된27이름을 현재 등록 목록과 대조한 뒤 개별 검사를 수행했다. 전체 월드 검사는332/149로 끝났지만 수집기가 옛331개를 기대해 후처리에서 실패했다. 완료 로그를 보존하고 검사 자체를 다시 실행하지 않은 채 현재 등록 수로 판정했으며, Guide는 뒤에 별도로 실행했다. 두 도구 실패도 원시에 남겼다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_world_generation_tests netstorm_guide_release_tests --parallel 4
cpppj/build/bin/Release/netstorm_world_generation_tests.exe --filter CampaignShared
cpppj/build/bin/Release/netstorm_world_generation_tests.exe --filter CampaignSession_StateRuntimeRetirement
cpppj/build/bin/Release/netstorm_world_generation_tests.exe --filter CampaignSession_MetaZoneCleanup
cpppj/build/bin/Release/netstorm_world_generation_tests.exe
cpppj/build/bin/Release/netstorm_guide_release_tests.exe
```

두 실행 파일은 배포하지 않는 기존 콘솔 검사 대상이다. `--list`는 목록, `--filter <부분 이름>`은 선택 실행이다. 검사는 창을 열지 않았고 NETSTORM_USER_DATA는 extracted 아래 개별 경로였다. 실제 게임 플레이·MP·다른 판본 검증을 완료한 결과가 아니다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1529 근거와 제품 해시는 불변이다. 최초 실패/비정상 종료·교정 중간/최종 로그95항목은 Git 제외 `extracted/evidence/cpppj/cpp-session-regression-1530-20261221-evidence.zip`(123,475바이트, SHA-256 `03a0b8401507b85c7ebbd6c89b20a08dc325660519591bd4e68539a4c638729a`)에 보존했다. Git에는 검사 소스와 텍스트 문서만 반영한다.

다음은 남은20사례 중 Guide의 현재 실제 Source 장치5사례를 먼저 조사하고 표시/생산/AI/건설15사례를 잇는다. CP-REG-3/7·공통 번역·최종 ZIP, 기존 보류와 사용자 확인은 계속 남아 있다.
