# CPP1551 결과 Continue 명령 연결

`BattleOver1`~`6`의 `GoMultiplayer,1`이 이름 조회기에 없어 Continue가 닫히기만 했다. 별칭을 옵션 Connect와 같은 `0x020000c4`에 연결했다. 숫자 인자1도 기존 큐와 TCP/IP 선택 경로를 그대로 사용한다.

원본 PE를 읽기 전용으로 확인했다. `GoMultiplayer` 문자열은 파일0x1184d4, 이름/전역 포인터 쌍은0x1431a8, 명령 전역 VA0x542a04(파일0x142a04)의 DWORD는0x020000c4다. 보호된43행 fixture는 변경하지 않았다. 작업/마지막 디컴파일 호스트는HJOW-Athlon이며 원문 변경·재디컴파일은 없다.

| 검증 | 결과 |
| --- | --- |
| 수정 전 집중 | 새1사례·4체크 실패·종료1 |
| 수정 후 이름/큐 집중 | 기존43이름·메뉴 숫자 인자 포함3/3·실패0 |
| 실제 수정 전 | R+두CPP 전투 진입→퇴각→BattleOver3 Continue 무반응, 두CPP 종료0 |
| 실제 수정 후 | 같은 퇴각 결과의 버튼 명령33554628/인자1→Local TCP/IP Battle 선택 화면, 두CPP 종료0 |

재현은 `python -X utf8 tools/cpp_meta_master_loss_probe.py --output extracted/<새폴더> --port 20380 --result-continue`다. 실제 퇴각 입력만 사용하며 승리·사제 포획·상태 주입을 하지 않는다. 격리 사용자/게임 사본과 자기 프로세스를 사용하며 포트 충돌은 다른 포트 묶음으로 최대3회 재시도한다. 서버 강제 정리를 정상 종료0으로 계산하지 않는다.

원시는 `extracted/cpp-result-continue-1551-before`·`-after`와 `cpp-result-1551-*-tests.log`, 요약/제품 해시는 [결과 JSON](cpp-result-continue-1551-20261223-results.json)에 있다. 전체CTest·ZIP·승리 결과 종류별 자연 재현·두PC 검증은 이번 범위가 아니다. 타 판본 전달은 [CPP 종료 전달 목록](../../LEFT_JOBS.md#cpp-end-handoff)에만 등록했다.
