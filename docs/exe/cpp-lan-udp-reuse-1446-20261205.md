# CP1446 — LAN 서버 UDP 첫 bind 공유

Windows 10/11에서 R.exe를 먼저 실행한 뒤 같은 PC의 Client 탐색 소켓을 열면 같은 UDP 포트의 bind가 실패하던 문제를 고쳤다. `root/SocketDevice.cpp`의 UDP 열기에서 첫 bind 전에 `SO_REUSEADDR`를 켠다. TCP listener, `SO_BROADCAST`, 첫 bind 실패 뒤 기존 재시도, `Error`·`Close` 처리는 유지한다. 2차 호환 목표에 따른 원본과의 의도적 차이다.

작업·마지막 디컴파일 호스트는 **HJOW-Athlon**이다. 기존 `extracted/refined/root-server/raw.c`의 IPv4 열기에서 첫 bind→실패→setsockopt(0xffff,4)→재bind 순서를 확인했다(9822~9851행). 재디컴파일·원문 변경·원본 실행은 하지 않았다.

## 검증

새 집중 대상 `netstorm_root_socket_tests`는 실제 Winsock에서 임의의 빈 OS 포트를 사용하며 창·게임·외부 접속 없이 실행한다. 기존 저장소에는 `root/SocketDevice.h`를 직접 사용하는 소켓 집중 시험이 없어 새 대상과 전체 검사 등록을 추가했다. 제품의 데이터그램 소켓과 Client와 같은 원시 Winsock 공유 bind를 함께 사용한다.

| 검사 | 수정 전 | 수정 후 |
| --- | --- | --- |
| 서버 선bind 뒤 Client 공유 bind·실제 reuse/broadcast 옵션 | 실패(공유 옵션0·Client bind 실패) | 통과 |
| Client 선bind 뒤 서버 공유 bind | 통과 | 통과 |
| TCP listener 중복 점유 오류·원래 listener 생존 | 통과 | 통과 |
| 배타 UDP 점유 충돌의 오류 플래그·실패 핸들 반납 | 통과 | 통과 |
| 정상 Close 뒤 배타 bind 가능 | 통과 | 통과 |

수정 전 5사례 중1실패(2개 CHECK), 수정 후 **5/5 통과·종료0**다. 최초 실패 원시는 `extracted/cpp-udp-reuse-1446-tests-before.log`, 교정 후는 `extracted/cpp-udp-reuse-1446-tests-after.log`다. `NetstormCpp`·`NetstormRoot`·집중 검사 Release 빌드 종료0이며 로그는 `extracted/cpp-udp-reuse-1446-build-after.log`다. 전체 솔루션 검사·새 배포 ZIP은 반복하지 않았다.

## 산출물·후속

- 다음 배포에 넣을 서버: `cpppj/build/bin/Release/R.exe`, SHA-256 `196c5a7a3c41c66c2e1ee18521b00db5916b4128f66a4206872b0a3727143772`.
- 함께 빌드한 `Netstorm.exe`: SHA-256 `71d87e5c0874801b5af61cc52ebd00c6bb71a4b7d7b8e255689e509e714089fd`.
- **CP-UDPREUSE-2(1447)**에서 실제 R.exe 선실행과 Client 서버 발견·접속, 내부 서버 실행 경로를 확인한다. 이 단위의 단위 실행·빌드를 GUI/두 프로세스 접속 확인으로 세지 않는다.
- DN은 서버를 이식하지 않고 버전11.01 R.exe를 실행하므로 코드 변경이 없으며 DN-MP-05 배포에 위 수정 서버를 포함한다. EL은 E1721에서 첫 bind 공유를 이미 적용했다. CP와의 교차 접속은 EL-9g2의 잔여다. WB는 LAN 범위 밖이다.
