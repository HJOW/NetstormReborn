# CP1477 / CP-END-2 최종 승리 엔딩 연결

작업/마지막 디컴파일 PC HJOW-Athlon, 원문 변경·재디컴파일 없음. [CP1476 공통 계약](../final-campaign-ending-1101-contract.md)을 구현했다.

`UberGump`의 실제 MissionOutcome 안내 생성 callback에서 공식 최종 미션의 `BadTeamDead`만 무장한다. `FinalCampaignEnding`은 성공 확인 명령을 기존 MissionAbort 앞에서 한 번 소비하고 `victory.gif`를 소유한다. 전용 입력은 확인 때 누른 키의 뗌/반복을 소비하며 새 클릭/Esc/Enter/Space에서 종료한다. 엔딩 중 Tick의 상태 전환과 포인터/Guide 입력, Native 월드 출력은 보류하고 게임 정지 상태의 전체 화면 그림만 그린다. 종료 뒤 기존 LeaveBattle(2)·State3가 월드/안내/Guide를 정리한다. 완료 Config는 기존 성공 대본이 기록하며 엔딩은 초기화하지 않는다. 일반/실패/중단/재시작/편집/데모/스커미시/LAN은 제외한다.

Release 제품·R·집중 검사 빌드 종료0. `netstorm_final_ending_tests.exe` **17/17**, 실패0(엔딩6·기존 Guide3·이탈3·승패5). 새 엔딩 검사는 제외 문맥, 확인 전 대기, 한 번 호출, 재시작 초기화, held 입력, 파일 실패, 4:3/16:9/16:10 모서리와 그림 수명을 확인한다. 기존 Guide/이탈/승패는 원본 fixture 회귀다. 실제 화면·저장 재실행은 CP-END-3에서 이어 검증한다.

집중 실행 파일 사용법(게임 창 없음):

```powershell
$env:NETSTORM_USER_DATA="H:/Workspace/git/NetstormReborn/extracted/cp1476/tests-user"
cpppj/build/bin/Release/netstorm_final_ending_tests.exe
# 새 엔딩 검사만: 같은 EXE 뒤에 --filter FinalEnding_ 추가
```

실행 위치는 저장소 루트이며 빌드 target은 `netstorm_final_ending_tests`다. 빌드·검사 원문은 Git 제외 `extracted/cp1476/build-1477.log`, `tests-1477.log`다. 새 ZIP 없음. 다른 판본은 기존 DN-END·WB-END·EL-END 미완료 항목을 따라 독립 이식/검증한다.
