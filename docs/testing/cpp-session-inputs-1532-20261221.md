# 1532 — 운반체 안내·건설 이동 검사의 실제 입력 교정

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-2c의 2사례를 검사 입력 누락으로 판정·교정했다.** 제품1529/11.01과 패킷·저장 형식은 유지한다. [사례별 전후와 남은 목록](cpp-session-inputs-1532-20261221-results.json)

## 두 원인과 교정

`CampaignSession_AiCarrierActionsUseActualWorldContentsAndLifetime`는 기존 입력의 포획 사제 내용물을 실제로 부착하면서 Player 이름 장치가 없어 예외가 났다. 같은 실제 Session의 Player 이름 필드에서 NUL까지 읽고, 실제 Tell 요청을 수집하는 UI 밖 경계를 추가했다. 이전 owner3→현재 owner2의 이름 조회 순서와 WarnPriestTaken 요청1회도 추가 확인한다. 기존 내용물 genus/부모·운반체 목록·SP 보존·실제 이동 Host/정지·AI 반납 단언은 그대로 통과했다. 보류 중인 AI 비용/생산 코드는 수정하지 않았다.

`CampaignSession_ConstructionBuilderUsesActualMovementAndTime`는 Fort의 파싱 보조 객체에만 준비된 windBattery를 추가했다. 현재 로더가 읽는 원시 저장 stream에는 내용물이 없어 실제 기준점/경로 생성에 도달하지 않았다. 같은 파일의 다른 건설 검사들이 사용하는 기존 `AddReadyConstructionInput`으로 검사 소유 원시 Chaff/Terr 사본에 부품을 추가하고 보조 기록도 다시 파싱한다. 원본 파일이나 보호 fixture를 수정하지 않는다. 같은 Graph의 허용점, 실제134/23의 마지막 도착 시각과 비영 요청의 재준비, 실제105/39/Regular0 생성 단언을 유지해 모두 통과했다. 경로나 성공 상태를 주입하지 않았다.

## 결과와 사용법

수정 전 남은15사례를 개별 실행해 모두 실패·144체크를 기록했다. 수정 후2통과·13실패·142체크이며 나머지13사례는 같은 체크에서 실패한다. 두 공식 집중 대상도 현재 등록 수와 실패 이름을 대조했다.

| 기존 콘솔 검사 대상 | 전체 결과 | 종료 코드 |
| --- | --- | --- |
| `netstorm_guide_release_tests` | 318사례: 305통과·13실패·142실패체크 | 1 |
| `netstorm_world_generation_tests` | 332사례: 319통과·13실패·142실패체크 | 1 |

CP-REG-2는 최초27사례 중14마감·13남음이다. 전체 집중은 계속 실패하며 1514의 기본 CTest 전체5,484사례·77실패/237체크는 이번에 재집계하지 않았다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_world_generation_tests netstorm_guide_release_tests --parallel 4
cpppj/build/bin/Release/netstorm_world_generation_tests.exe --filter CampaignSession_AiCarrierActions
cpppj/build/bin/Release/netstorm_world_generation_tests.exe --filter CampaignSession_ConstructionBuilderUsesActualMovement
cpppj/build/bin/Release/netstorm_world_generation_tests.exe
cpppj/build/bin/Release/netstorm_guide_release_tests.exe
```

기존 배포 제외 콘솔 대상의 `--list`는 등록 목록, `--filter <부분 이름>`은 선택 실행이다. 창 없는 부품 검사이며 NETSTORM_USER_DATA를 extracted 아래 격리했다. 포획 내용물은 기존 명시 입력이며 자연 플레이의 공격·사제 포획/희생·승리나 TCP 상대 검증을 추가하지 않았다. 다른 판본 검증도 수행하지 않았다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1531 근거·제품 해시가 불변이다. 원시는 Git 제외 `extracted/evidence/cpppj/cpp-session-inputs-1532-20261221-evidence.zip`(44항목·88,095바이트, SHA-256 `c921b8f6c3d3889b52e8950da2bada23655eae42920e47f4ad8176cf0ee98735`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다.

다음은 나머지13사례의 생산 설정·표시·저장 입력·실제 Chat 경로 판정이다. CP-REG-3/7·공통 번역·최종 ZIP 및 기존 보류·사용자 확인도 남는다.
