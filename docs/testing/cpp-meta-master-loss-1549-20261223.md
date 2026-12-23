# CP1549 — 메타 master 상실의 참가자 주소 읽기

CP-METARING-1을 마감했다. State33이 `FindMetaBattleMaster`에서-1을 받은 뒤 캐시 변경 분기의 `ConnectMaster`를 호출해 `ClientChallengeGlobals::Participant(UINT32_MAX)`를 읽었다. master 삭제와 다음 참가자/좌석 갱신 사이를 실제21328BYTE CS로 구성한 검사에서 기존 로그와 같은 `CS 참가자40기록 물리 범위` 예외를 재현했다. 수정 전3사례 중2실패·종료1을 원시에 남겼다.

원본10.78 `004b6dd0`의State33도 master가-1이면 참가자 배열 앞의 주소를 읽을 수 있다.11.01에서는 그 읽기와 접속만 생략하고 이미 수행한 네 캐시/통지 갱신·pending/게임 연결1~9 정리와 다음33 예약을 유지한다. 다음 갱신에서 유효 master를 찾으면 기존 원격 로그인 또는 자기master 통지를 수행한다. 원문의 미정 메모리 읽기를 안전한 대기로 바꾼 의도적 차이다. 작업·마지막 디컴파일 호스트는HJOW-Athlon이며 원문 변경·재디컴파일은 없다.

| 검증 | 결과 |
| --- | --- |
| 실제 제품 상태 집중 | master 없음/반복 대기·새 master 복구/자기master 전환·서버 상실의 선행 반환3/3·종료0 |
| 실제 R+두CPP, master 이탈 | 두 참가자 착석·기존 master 정상 종료 뒤 MetaBot이 Battlemaster 인계(마지막 화면 확인)·두CPP 종료0 |
| 실제 R+두CPP, 서버 종료 | 상대1590 보고에서 자기 R만 종료·상대1600/호스트1800프레임 종료를 겹침·두CPP 종료0 |
| 빌드 | Release 게임/서버/새 집중 대상 모두 종료0 |
| 보호 | 최초2817 중2816 불변. AGENTS.md만 앞서 재열람한 사용자4d40ffaef 변경. 기존fixture/원본 수정없음 |

`NativeMetaMasterLossTests.cpp`는 새 master에 정상 접속하는지와 다음33·캐시·정리 호출까지 확인하므로 단순 예외 삼키기 검사가 아니다. 기본CTest에도3사례를 등록했다. 개발 집중 실행 파일 사용법은 `cpppj/build/bin/Release/netstorm_meta_master_loss_tests.exe`이며 `--list`와 `--filter <이름 일부>`도 지원한다. 게임 배포물에는 포함하지 않는다. 기본 전체5497사례의 새 전수 실행은 아직 하지 않았다.

실제 재현 도구는 `python -X utf8 tools/cpp_meta_master_loss_probe.py --output extracted/<새폴더> --port 19180`이다. `--server-close`를 더하면 상대1590프레임에서 서버를 종료한다. 사본·별도NETSTORM_USER_DATA·자기 자식만 사용하며 포트 묶음이 이미 쓰이면 최대3번 다른 묶음을 검사한다. 서버 강제 종료는 서버 정상 종료0으로 세지 않는다. 실제 두 PC·교전/승리·EL 내장 서버의 최초 희귀 종료 시점 자체를 동일 입력으로 재현한 것은 아니다.

원시는 `extracted/cpp-meta-master-1549-before.log`·`-after.log`·`cpp-meta-master-1549-live`·`-close`에, Git에는 [텍스트 결과](cpp-meta-master-loss-1549-20261223-results.json)만 보관한다. DN·EL도 같은-1 주소 접근이 남아 있으므로 [CPP 종료 전달 목록](../../LEFT_JOBS.md#cpp-end-handoff)에 등록했다. 사용자 지시로 타 판본 문서는 수정하지 않았다. 다음CPP1550은 전투 옵션50% 문자열이다.
