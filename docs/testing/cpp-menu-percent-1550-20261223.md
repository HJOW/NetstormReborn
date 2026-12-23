# CP1550 — 전투 옵션의 비활성50%

실제 R 메타 링에서 `Game Options` 머리글을 눌렀을 때 `무인자 메뉴 서식에 변환 인자 없음`으로 CPP 호스트가 종료1인 것을 재현했다. 현재값50%는 비활성 항목이라 `MenuGumpControls::NoArguments`를 통과한다. 끝에 홀로 남은%를 기존 래퍼가 예외로 바꿨다. 상대는 종료0이었다.

끝의 단독%만 원본이 사용하는 CRT처럼 버리도록 수정했다. 실제 Windows `msvcrt.dll`의sprintf를50%·75%%·100%·%%%·plain 다섯 입력에 호출해 각각50·75%·100·%·plain과 일치함을 확인했다. 이는1997 PE 자체를 실행한 관측은 아니다. 실제 인자가 필요한 변환의 거부·%% 처리·활성 항목의 표시 바이트와256BYTE 결과 한도는 유지한다. 새 실제 메뉴 검사에서 비활성50/75%/100과 활성Enabled 50%를 모두 확인했다.

| 검증 | 결과 |
| --- | --- |
| 수정 전 | 실제 머리글 클릭→호스트1·상대0, 새 집중1사례 실패·종료1 |
| 수정 후 | 같은 클릭에서Battle Options 실제 메뉴 생성·두CPP 종료0 |
| 현재 팝업 집중 전체 |181/181·실패0·종료0 |
| 빌드 | Release 게임/서버/팝업 집중 재링크 종료0 |
| 보호 | 최초2817 중2816 불변, AGENTS만 앞서 확인한 사용자4d40ffaef 변경 |

작업·마지막 디컴파일 호스트는HJOW-Athlon이며 원문 변경·재디컴파일은 없다. 실제 검사 도구는 `python -X utf8 tools/cpp_meta_master_loss_probe.py --output extracted/<새폴더> --port 19780 --battle-options`이다. 실제 입력으로 머리글을 열고 보고의Battle Options 제목을 요구한다. 별도 사용자 홈·게임 사본·자기 프로세스만 사용하고 포트 충돌은 최대3회 다른 묶음을 검사한다.

원시는 `extracted/cpp-battle-options-1550-before`·`-after`·`cpp-percent-1550-*.log`에, Git에는 [텍스트 결과](cpp-menu-percent-1550-20261223-results.json)만 남겼다. 서버 강제 정리는 서버 정상 종료0으로 계산하지 않는다. 전체CTest/ZIP·실제 두PC·전투 완주는 이번 범위가 아니다.

DN2.392는 이미 같은 교정이 있고 WB/EL의 대응 확인은 [CPP 종료 전달 목록](../../LEFT_JOBS.md#cpp-end-handoff)에 모았다. 사용자 지시로 타 판본 인계 문서는 수정하지 않았다. 다음CPP1551은 전투 결과Continue 명령 결선이다.
