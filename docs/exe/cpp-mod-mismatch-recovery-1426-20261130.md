# CPP1426 실제 MOD 게임 복구 거부와 조기 커서 결선

2026-11-30 · 제품1426/11.01 · 작업/마지막 디컴파일 PC **HJOW-Athlon**. 원본/디컴파일 소스 변경과 재디컴파일은 없다. CP-MOD-5b3b2b를 완료했다. 최종 EXE SHA-256은 `647fbfcb5451a1e54ecd8a86ae135554a335df62e651869e03e9001ea1427c3d`다.

## 최초 실패와 수정

제품1424에서 실제 A 두 참가자의 정상 시작/저장/종료를 확인한 뒤, 목록이 다른 별도 B 전투에 A의 새 사용자 복사본을 복구했다. B가 실제 `modListMismatch:lan.tcp-other`를 거부했지만 새 A 프로세스가 오류 World 정리 중 `캠페인 커서 실제 경계 미연결: 화면 dirty`로 종료1이었다. Python 실행80532는 종료1이며 최초 원시는 `extracted/cpp-mod-mismatch-recovery-1426/list1/`와 `list-console1.txt`에 보존했다. 이 실패를 관문 통과로 세지 않는다.

당시 A의 실제 Native는976바이트/SHA-256 `bfcfb1260440ff31659a3bb8b35b0fd15d064f73e362d1b6f1874e54ed4dce8c`, 별도 원문 기록은3481바이트/SHA-256 `e64749bd63a4991bc8b79b463b1070c48905fabefc2c0ec4731fb781e6aae401`이었다. 외부 파일 헤더는 `NSLREC01`/v1이며 내부 capsule의 `NSLCAP01`과 구별한다.

`UberGump::MainMenu`는 실제 Native World 정리를 수행한다. 일반 전투의 Cursor effects가 종전 `FinishLanBattleWorld`에서만 연결되어 로그인 완료 전에 거부되면 `CancelForState`→`Activate(1)`→`Prepare`의 실제 invalidate가 비어 있었다. `LoadGeneralBattleWorldBody`의 `PrepareLocalConnectionForState` 정상 반환 직후, 외부 부모의 State8 접속 전에 `MakeCampaignCursorClientEffects`의 실제 외부 커서 장치를 설치했다. 완전한 선택/전송 결선과 입력 폴링 객체·전투 화면/Resize/Palette 공개는 기존 phase14 완료 후를 유지한다.

첫 수정 후보는 선택 결선까지 앞당겨 실제 A 시작에서 `설치 전 실제 운반체 사용자입력 요청`을 일으켰다. 집중90/90과 별개로 실제 실행33268의 host/bot은 모두 종료1이었다. `list2/source/`를 보존하고, Native 설치가 필요한 선택 결선을 원래 Finish로 돌린 뒤 커서 외부 장치만 조기 연결했다. 두 번째 후보는 generic 장치만 남겼지만 지연 World 생성 직후에는 Cursor 자체가 없었다. 실제 실행72084의 host/bot은 `설치 전 실제 커서 요청`으로 둘 다 종료1이었다(`list3/source/`). 실제 Cursor는 일반 Session의 State7 준비 후반 `ConnectCursor`에서 생성된다. 따라서 세 번째 후보는 해당 준비의 정상 반환 직후·State8 전으로 결선을 옮겼다. 두 후보의 실행을 최종 정상 시작 근거로 세지 않는다.

원문 `Netstorm.c`의 State3/6(145714)·State7(145839)은 `004b2df0` 정리를 호출한다. 그 정리는142138에서 `00446e70`을 호출하고, Runtime/Pool 반납은142218/142221이다. `00446e70`의57694는 preview 조건 밖에서 `00445aa0(1)`을 호출하며 `004458e0`의56863~56868은 현재 커서 영역을 투영해 `00497580(...,2)` dirty를 실행한다. 따라서 preview 부재나 로그인 전 상태를 이유로 Cancel/화면 갱신을 생략하지 않는다. 원문과 현행의 정리 순서는 유지했다.

## 검증 설계

[실행 안내](../testing/cpp-mod-mismatch-recovery-guide.md)를 따른다. `tools/cpp_mod_mismatch_recovery.py`는 게임이 만든 A의 두 파일을 읽고 크기/해시를 보존한다. 별도 B 전투가 정상 시작하고 원래 owner2를 정상 종료한 뒤 A 디렉터리의 새 복사본으로 Yes를 누른다. 파일 원문/선언을 수동으로 바꾸지 않는다. 바이너리가 바뀐 뒤에는 같은 EXE 해시의 실제 A를 새로 만든다.

새 거부 TCP 세대의 Native Connect/보관/큐/모든 선택F 진입0, 새 guest 생성/등록/시작0, 기존 host 계수·세션·seed 불변을 검사한다. World 정리와 오류 Back 후에도 거부 기록이 유지되어야 한다. 이어 B의 원래 저장을 새 프로세스로 복구하고 공유 객체/접속부·8칸 SP·owner/ID/이름·고정 구성/seed와 실제 VM을 대조한다. 정상 새 B의 guest 진입은 각각1회여야 한다. 다리 차이를 임의 허용하지 않는 엄격한 비교다.

거부의 부재 판정은 해당 TCP 세대 안의 모든 선택 receiver 범위다. 비TCP 전역의 실행 부재, 물리 LAN이나 새 ID 중도 참가, 자연 플레이를 의미하지 않는다.

## 최초 비교 실패와 후속 접속 분류

세 번째 후보의 실제 `list4`에서 A 정상 시작/저장/두 종료0과 B의 목록 거부 후 World 정리/세 종료0을 확인했다. 비교기는 원문의 자동 서버 재선택으로 뒤따른 연결에도 모두 같은 불일치 코드/ID를 요구해 실패했다. 실제 host는 generation3의 `modListMismatch:lan.tcp-other` 뒤 generation4의 `modAdmissionClosed`, 외래 프로세스는 generation1의 같은 불일치 뒤 generation2의 미합의 정리 반납이었다. 네 노드 모두 Native Connect/보관/큐/선택F 진입0이었다. 이 실행은 최종 관문 통과로 세지 않는다.

`LocalTcpTransport::CompleteModAdmission`은 recv EOF를 별도 `modAdmissionClosed`로 기록한다. `ModLanBattle::Reject`는 외래 송신 실패를 보존하고, 그 뒤 `Offer`는 새 선언을 제공하지 않는다. 다음 World 정리가 미합의 노드를 반납하면 Closed만 남는다. 최초 거부를 지우거나 후속 연결을 검사에서 빼지 않는다.

복구 전용 비교는 정확한 최초 코드/ID가 먼저 있어야 하며, 그 뒤의 EOF/빈 사유 미합의 반납만 허용한다. 모든 새 노드의 합의 미완료/닫힘·보관/Native/큐/F0을 계속 요구하고 전체 노드를 결과와 보존 검사에 포함한다. 로비 기본 비교는 계속 각 노드의 정확한 명시 거부를 요구한다. 실제 최초 비교 실패 보고 원문과 후속 양수/열림/다른 사유·최초 거부 없음·범위 오용 반례를 검사한다.

## 최종 검증 결과

Release 빌드96946은 종료0이며 관련 집중90/90(진입19·입장23·로비10·실행17·MCP10·복구11)을 통과했다. 최종 Python46/46은 진입/유효 패키지/실제 네 사례 재판정18·다리 증거22·복구 비교6이다. 실제 보고 재판정은 결과의 passed 표식 대신 보고 행의 모든 새 세대·정리/Back 보존·정상 B의 VM/owner/고정 구성/seed와8칸 SP를 읽는다.

최종 실제 A는 `list4/source/`에서 새 EXE로 생성했다. Native976바이트/SHA-256 `a0e251cec74ea1247ded654a87309166e07ebde9e304f9ac6fee2c4be33a7936`, 원문 기록3481바이트/SHA-256 `422ed8caee0288fdc377eb01a72134928b1f1552106402f321d79d33c1c17499`다. 같은 EXE/구성/포트/파일 지문을 확인한 뒤 목록은 `list5/`, 나머지는 `remaining1/`에서 재사용했다. 검사 뒤에도 원본 A 두 파일은 같다. 모든 경로의 접두어는 `extracted/cpp-mod-mismatch-recovery-1426/`이다.

| 실제 사례 | 정확한 최초 거부 | 원래 B 복구의 공유 객체 / 로컬 파생 객체 |
| --- | --- | --- |
| list | `modListMismatch:lan.tcp-other` | 6,047 / 48 |
| version | `modVersionMismatch:lan.tcp-probe` | 5,713 / 52 |
| content | `modContentMismatch:lan.tcp-probe` | 7,070 / 50 |
| runtime | `modRuntimeMismatch` | 7,285 / 48 |

네 사례 모두 host의 새 generation3(최초 거부)/4(후속 EOF), 외래 A의 generation1(최초 거부)/2(미합의 정리 반납)를 전부 검사했다. Native Connect/접속 원문 보관/큐/모든 선택F 진입은 각 노드0이다. host guest 생성/등록/시작은1/1/1 그대로이고 외래 A는0/0/0이다. 실제 오류 World가 없어지고 Back으로 창이 반납된 후에도 같은 거부 노드 전체가 남았다.

이어 B 원래 owner2를 새 프로세스로 복구했다. 양쪽 ID `0x610001`/`0x610002`, 이름 LocalHost/OpponentBot, flags `0x43`, owner1/2와8칸 SP 각6500이 일치했다. 공유 객체/접속부 전체를 엄격 비교했고 최초 B의 구성/전투 ID/seed·host 기존 VM과 새 B VM을 확인했다. 새 B의 guest 생성/등록/시작은 각각1회다. 최종 A 생성2개와 네 사례 각4개, **총18프로세스 모두 종료0**이다. 위 최초 제품/후보/비교 실패를 이 정상 집계에 섞지 않는다.

Runtime 복사본23파일 중 의도한 `modding/v0/mod-api.js`만 달랐고 EXE는 같은 해시다. 보호3,232파일과 격리 실행 자료1,393파일을 실행 전후 SHA-256으로 대조해 불변을 확인했다.

[기계 판독 결과/실제 필수 보고 행](../../cpppj/mod-mismatch-recovery-1426.json)과 [사용법](../testing/cpp-mod-mismatch-recovery-guide.md)을 따른다. 큰 객체/접속부 행은 JSON에서 제외했고 엄격 비교에 사용한 전체 TSV/PNG와 프로세스 로그는 위 원시 경로에 보존했다. 다음은5b3c 고정 원문/설정/오류/결정론 대조, 이어5c 배포다. 그 뒤 사용자 요청의 DN 계획 동기화와 한국어/영어 MOD 제작 문서를 순서대로 진행한다.

변경10파일의 UTF-8/후행 공백·Python 구문·JSON, 문서 상대 링크204개·LEFT_JOBS.md CRLF와 diff 공백 검사를 통과했다. 실행한 게임은 모두 종료했다.
