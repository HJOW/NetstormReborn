# 메타→전투 초기 Login 경합 — CP1563

2026-12-24 HJOW-Athlon. 마지막 정밀 디컴파일 PC도 HJOW-Athlon이며 기존 정밀 원문을 재사용했다. 원본/fixture를 변경하거나 원문을 재생성하지 않았다. CP-MPSTART-1의 초기 로그인 예외와 전환 순서 경합을 수정했다. **3차 목표 전체는 계속 진행 중이다.** CM-DAIS-MP-1과 최종 전체 회귀/배포가 남는다.

## 원인과 구별한 수정

진단 빌드의 실제 UDP27580 재현은 `entry=4880384 type=39 sender=8 battle=0 meta=1`로 종료1이었다. 4880384는 원문 `004a7800`, 39는 27h 로그인 요청이다. 메타33에는 일반 Login 객체가 없는데 장기 F가 이 객체부터 요구했다.

보호 정밀 원문 `Netstorm.c`의 FUN_004a7800 첫 분기는 server0이면 원래 sender의 연결을 닫고 반환한다. 현재 Session/패킷 본문을 먼저 읽지 않는다. 이 접두를 장기 F로 복원했다. 서버 분기는 현재 실제 Session/Login을 계속 요구한다. 빈 성공/합성 ACK는 추가하지 않았다. 누락 예외에는 entry/type/sender/현재 battle/meta를 남긴다.

접두 복원 뒤 직접 R28980에서는 예외는 없어졌지만 상대가 메인으로 돌아갔다. 호스트는 `Becoming Server`, 상대는 Connecting으로 남아 실제 전투 시작은 실패했다. 서로 다른 TCP 소켓의 1Ah/1Bh 전환 통지보다 상대27h가 먼저 도착할 수 있다. 이 경합은 재시도 통과로 마감하지 않았다.

별도의 **11.01 전송 수정**으로 메타7Ch를 마쳐 좌석에 배정된 상대의 완성27h 프레임만 실제 State7 설치까지 같은 TCP 입력 버퍼에 보관한다. 현재 자기 active/ready/master·master 통지, 같은 전투·상대 ready·좌석 번호를 읽기 전용으로 확인한다. 직접/평탄 집합의 길이 경계도 확인한다. 미배정 pending·다른 패킷·다른 모드에는 적용하지 않는다.

보관 중 observer/기록/수신/consumed를 실행하지 않고 다른 소켓은 계속 처리한다. 기한은 프레임 최초 대기부터 실제 단조 시계 최대5초이며 Poll마다 연장하지 않는다. 서버 권한이 설치되면 원래 바이트를 원래 분배기로 한 번 전달한다. 기한이 끝나면 기존 수신 판단을 그대로 실행하므로 영구 대기나 가짜 로그인 성공이 생기지 않는다. 기본 LAN/Edit 전송은 장벽 미설치다. 원문 수신 본체·번호·wire/fort 형식·준비/시작 값은 변경하지 않았다.

## 판정 보강

`cpp_direct_server_probe.py`의 기존 battleReady는 로그인14와 PlayerKnown만 판정했다. 이는 전체 시작 완료 판정이 아니며, 1561·1562의 해당 관측도 그 범위로 읽어야 한다. 이번에는 4300프레임 유한 실행으로 늘리고, **시작 타이머0·복구 저장 허용1·종료 전 battle 유지·활동100(64h) 수신**을 양끝에서 함께 검사한다. Begin은 소비 후0이므로 Begin1의 한 프레임만 요구하지 않는다(1528과 같은 기준).

주최자의 실제 Start 클릭 직전 준비/권한 보고도 남긴다. 월드·ACK·승패를 주입하지 않고 실제 입력/메타/TCP로 시작한다. 사용자 실제 저장 경로 대신 각 출력 아래 `NETSTORM_USER_DATA`를 쓰고 소유 프로세스만 정리한다.

## 검증

Release NetstormCpp/새 집중 대상과 인접 대상 빌드 종료0. 새 접두3·CS/실제 TCP 장벽5·일반 전송34·master 상실3·로그인 시작19·직접 주소4·R 원격/실제 socket8, 합계 **76사례·실패 체크0**이다. 전체 CTest를 새로 실행한 기록은 아니다.

실제 UDP30380·직접 R30580·직접 Node30780·원격 허용 R30980·반복 UDP31180의 **다섯 시작 모두 양끝 완료, Client10개 종료0**이다. 각 최종4070 보고의 loginEnd0/복구 저장 허용1과 호스트4회·상대14회 활동64h 수신을 확인했다. Node도 소유 표준 stop으로 종료0이며 모든 실행에서 보호 파일 해시가 불변이다.

최종 실제 실행 결과는 [결과 JSON](cpp-meta-login-race-1563-20261224-results.json)에 기록한다. 원시는 Git 제외 `extracted/evidence/cpppj/start-race-1563-*`에 보존한다. 중간 진단/실패 및 접두만 복원한 실행도 삭제하지 않는다.

현재 제품 Netstorm.exe SHA-256 `b67b25f138d7603f3f702b5ff762c0d6e0bf84ea6d4ac9f807cb80ff4cc6d614`, R.exe `438e692f6fddb484ca80be9886ff71414bd1a5415945b3db263d48fcc4b0a1cb`다. 최신 배포 ZIP은1557이며 이번 제품을 담은 최종 ZIP은 후속 CP-MPIP-3에서 생성한다. 실물 LAN/WAN·라우터/P2P 도달성이나 자연 승리/포획/희생을 검증한 결과는 아니다.

집중 검사 `netstorm_native_login_prelude_tests.exe`는 배포 게임이 아닌 콘솔 검사다. 인수 없음은8사례 전체, `--list`는 목록, `--filter <이름 부분>`은 해당 사례다.

```powershell
cpppj/build/bin/Release/netstorm_native_login_prelude_tests.exe
python -X utf8 tools/cpp_direct_server_probe.py --output extracted/my-new-direct-test --mode root --port 30580
```
