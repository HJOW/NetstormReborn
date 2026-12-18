# Final Confrontation 엔딩 점검·11.01 변경 결정 — CP1473·1474

2026-12-18, 작업/마지막 디컴파일 PC HJOW-Athlon. 기준 소스 `71bbb161e`·cpppj 제품1472/11.01이다. AGENTS.md와 세 프로젝트 인계 문서를 확인했다. 기존 `extracted/refined/` 양판본 결과를 재사용했으며 원문 변경·재디컴파일은 없다.

## 11.01 사용자 결정 — CP1474(2026-12-18)

사용자는 원본10.78과 달라도 **Final Confrontation 승리 → 승리/미션 종료 메시지 확인 → 엔딩 연출 호출 → 엔딩 종료 → 메인 메뉴 이동**을 적용하기로 확정했다. cpppj·dotnetpj·webpj·elecpj 모두 대상인 **원본과의 승인된 의도적 차이**다. 메시지 확인 시점에 엔딩을 한 번 호출하고 엔딩이 끝난 뒤 메뉴로 이동하며 완료 진행을 보존한다. 앞서 요청한 게임 화면 전체 표시도 유지한다(웹은 게임 표시 영역).

아래 CP1473의 원본 정적 분석 결과는 참고 근거로 보존한다. **실제 원본10.78/10.72 엔딩의 확인·완전 일치는 구현의 선행 조건이나 완료 조건이 아니다.** 엔딩에 사용할 자산·음악·종료 조건의 세부는 CP-END-1에서11.01 계약으로 정하고 후속 구현에 연결한다. CP1474는 이 결정을 문서에 반영한 작업이며 게임 코드·에셋·빌드 변경은 없다.

## CP1473 판정과 확인 범위

사용자가 기억하는 **Final Confrontation 승리 → 미션 종료 메시지 확인 → 게임 화면 전체의 엔딩 이미지 → 메인 메뉴 복귀**를 네 판본 공통 후속 요구로 등록한다. 현재 cpppj에는 메시지와 메뉴 복귀, 일반 승패 배경을 그리는 부품은 있으나, 최종 미션에서 별도 엔딩 이미지 단계를 거치는 연결과 화면 전체 표시가 확인되지 않았다. 해당 흐름의 복원·검증은 미완료다.

추가 요청에 따라 **10.72 CD판도 이 연출에 한해 정적 비교했다.** 두 원본의 최종 미션 영어 대본과 `victory.gif`는 각각 바이트가 같다. CD판의 관련 입력·메뉴·GIF 부모도 아래와 같은 구조다. 다만 **원본 10.72/10.78의 실제 최종 승리 장면을 재생하거나 완주한 결과는 아니다.** 사용자가 기억하는 이미지가 `victory.gif`인지, 정확한 표시 순서·대기 시간·닫기 입력·음악이 무엇인지는 아직 확정하지 않는다.

이번 작업은 점검·문서 등록만 했으며 제품 코드·에셋·배포판은 변경하지 않았다. CD판 일반 실행 복원 보류(D1)를 해제한 것으로 취급하지 않는다.

## cpppj 호출 경로

1. 원본 TAFF의 `d/finalconfrontation.english`는 `[Succeeded][BadTeamDead]`에서 성공 메시지를 표시하고 `<$Config,Done{mission.fileName}=1>`로 완료를 기록한다. 버튼은 `$Button=OK,MissionAbort,1`이며 엔딩 이미지 명령은 없다.
2. [MissionGuideInput.cpp](../cpppj/src/client/MissionGuideInput.cpp:28)의 `DispatchMissionAbort`는 인자1을 `LeaveBattle(2,2)`로 예약한다. [RawBattleLeave.cpp](../cpppj/src/client/RawBattleLeave.cpp:48)의 이유2는 다음 Native State3(메인 메뉴)만 예약하며 엔딩 표시나 승리 결과1을 추가하지 않는다. [UberGump.cpp](../cpppj/src/client/UberGump.cpp:1923)가 이 부모를 실제로 호출한다.
3. 성공 조건은 [RawMissionOutcome.cpp](../cpppj/src/o/RawMissionOutcome.cpp)의 `BadTeamDead` 사건에서 같은 성공 섹션을 연다. [UberGump.cpp](../cpppj/src/client/UberGump.cpp:1210)의 실제 후속은 팝업 정리·미션 일시정지이며 엔딩 단계를 예약하지 않는다.
4. [NativeMainMenuState.cpp](../cpppj/src/client/NativeMainMenuState.cpp:30)는 결과1일 때 `victory`·`fanfare.mus`, 그 외 기본 경로에서는 `titleMenu`를 선택한다. 이는 최종 미션 이름/완료 키를 판정하는 엔딩 전용 연결이 아니다. 결과1을 만드는 [RawBattleCompletion.cpp](../cpppj/src/o/RawBattleCompletion.cpp:70)의 일반 전투 프레임은 `missionPost`에서 반환하므로, 이 부품의 존재를 캠페인 최종 승리 엔딩의 근거로 삼을 수 없다.
5. [UberRootGump.cpp](../cpppj/src/client/UberRootGump.cpp:97)는 배경 GIF를 중앙에 붙이고 `victory`에는 특수 배경의 입력/overlay 설정을 하지 않는다. [RawBackgroundGifControls.cpp](../cpppj/src/client/RawBackgroundGifControls.cpp:24)는 `titleMenu`만 화면 높이에 맞춰 확대한다. [BackgroundGifGump.cpp](../cpppj/src/client/BackgroundGifGump.cpp:35)의 다른 GIF는 기본 치수로 복사하므로, 640×480 승리 GIF의 존재만으로 고해상도 화면 전체 엔딩 구현을 주장할 수 없다.

## CD판 10.72와 10.78 비교

아래 값은 cpppj의 창 없는 `--read-game <원본 경로> d/finalconfrontation.english`, `--config-dump <원본 경로> [--cd]`와 원본 파일 읽기로 확인했다. 후속 CLI는 `NETSTORM_USER_DATA=extracted/cp1473-ending-inspect`로 격리했다.

| 확인 대상 | 10.72 CD판 | 10.78 패치판 |
| --- | --- | --- |
| TAFF 최종 미션 영어 대본 | 2,424바이트, SHA-256 `aea69984f4d5e932c2c62185388fde9bb0ba15ba694cf7ad917d8415bbd1eb26` | 동일 |
| 성공/완료 기록/버튼 | `Succeeded`=`BadTeamDead`, `Done{mission.fileName}=1`, `OK,MissionAbort,1` | 동일 |
| `D/victory.gif` | 640×480·149,821바이트, SHA-256 `711f18a08ca853383fe2cc900e85a9f63a0b9ffc25a3bfb5567e3aa388f33851` | 동일 |
| `backgroundGifSpec` | `{DataDir}\{local.1}.gif` | 동일 |

CD판 기존 디컴파일의 해당 경계(`extracted/refined/originalCD/NETSTORM.c`, Git 제외):

- `FUN_00417450`(10.78 `00463e40` 대응): MissionAbort 인자가0이면 ABORT 창, 비제로이면 `FUN_004a6aa0(DAT_00512b90,2,2)`로 이탈 사건 예약.
- 같은 입력을 소비하는 부모의 이유2 분기는 `FUN_0042fd70`을 호출하며, 이 함수는 다음 상태 `DAT_00564c90=3`만 쓴다.
- `FUN_0042d630`: State3/6 진입에서 보관한 결과 `DAT_00518910==1`일 때 `victory` 배경·팡파르를 선택한다. 최종 미션 전용 분기를 이번 경로에서는 확인하지 못했다.
- `FUN_004cd1a0`의 Uber 루트 생성은 `defeat`·`titleMenu`·`victory`를 다른 특수 배경과 구별한다.

이 정적 비교로 **CD판만 다른 최종 미션 버튼/별도 승리 이미지 자산을 사용한다는 차이는 발견되지 않았다.** 실제 최종 승리 시 결과 DWORD·출처 배경의 값과 표시 수명은 원본 장면 관측으로 확인해야 한다. 단순히 결과1을 주입해 `victory.gif`를 띄운 검사는 자연 캠페인 엔딩의 검증이 아니다.

## 후속 완료 기준 — CP1474 결정 적용

- **CP-END-1 11.01 엔딩 세부 계약:** 확정된 순서를 기준으로 이미지/음악·게임 화면 전체 표시·종료 조건(대기/입력)·상태/수명을 정해 네 판본 공통 계약으로 기록한다. 원본10.78/10.72 실제 엔딩 확인을 기다리지 않고 진행한다. 기존 CD판 일반 실행 복원 보류(D1)는 유지한다.
- **CP-END-2 제품 연결:** 최종 승리 메시지의 확인 입력에서 엔딩을 한 번 호출하고, 엔딩이 끝난 뒤 메인 메뉴로 이동한다. 완료 진행을 보존하며 일반 미션·실패·중단·재시작·스커미시·LAN에서는 최종 엔딩을 호출하지 않는다.
- **CP-END-3 검증:** 승인된11.01 순서·확인/종료 입력·중복 호출 방지·이미지/장면 수명·영어/한국어·4:3/16:9/16:10 게임 화면 전체 표시·저장 재실행을 확인한다. 엔딩이 끝나기 전에 메인 메뉴가 표시되지 않아야 한다. 원본과의 완전 일치는 요구하지 않으며 코드 경로 검사와 자연 완주를 구별한다. 최종 자연 승리의 기존 사용자 확인 제한은 유지한다.
- **DN-END-01~03, WB-END-01~02, EL-END-01~02:** 승인된11.01 공통 계약과 CPP 구현을 기준으로 각 제품의 실제 최종 승리 경로에 연결하고 독립 검증한다. 원본 연출 미확정이나 기존 CPP 누락이 구현을 보류하는 이유가 되어서는 안 된다.

등록 위치: [cpppj 인계](../LEFT_JOBS.md#final-campaign-ending) · [dotnetpj 인계](../LEFT_JOBS.dotnetpj.md#final-campaign-ending) · [webpj·elecpj 인계](../LEFT_JOBS.webpj.md#final-campaign-ending).

## 작업 검증과 한계

보호 대상 원본/AGENTS.md·제품 코드의 변경은 없다. 게임 GUI·원본 실행·자연 승리 시험·빌드/전체 회귀는 수행하지 않았다. 문서의 링크·작업 ID·변경 차이와 줄바꿈을 확인했다.

초기 정적 CLI에서 존재하지 않는 `d/campaign.english`를 조회해 사용자 `logs/20261218091612.log`가 생성됐다. 이 작업이 만든 해당 로그 한 파일만 `extracted/cp1473-ending-inspect`로 옮겼고, 이후 CLI는 사용자 루트를 격리했다. 사용자 설정·진행 파일은 변경하지 않았다.
