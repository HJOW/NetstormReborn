# E1715 — Client 패킷 기록 소유자 (완료)

EL-9b5d3b의 선행 b1이다. E1714의 연결 소유자에 이어 자연 게임 Client가 빌릴 실제 `ClientPacketRecord`와 사용자 FILE/보호 main·preload를 구현한다. 기준 `cpppj/src/client/ClientPacketRecord.cpp`는 `af1fbf6c134c1d525b30898d4f8917d5787e1f30`이다. 생성/disabled에서 파일·폴더·IPC·게임 난수를 실행하지 않는다. 요청 DWORD는 enabled/FILE과 독립이고 close/open으로 지우지 않는다. 자연 앱 Client의 초기화/재초기화·같은 시계/CRT·Runtime 생성·quit/destroy 연결은 b2(E1716 이후)에 남는다.

## 기록과 파일 수명

renderer 기록 소유자는 같은 FrameTime을 빌리고 실제 주소+4 DWORD와 sender를 disabled에서도 먼저 읽는다. enabled에서만 현재 프레임 wall과 low32 프레임 번호·현재 packet을 보호 동기 IPC로 보낸다. length 인수는 본문 길이로 쓰지 않는다. main은 방향1BYTE·double wall8BYTE·번호4BYTE·IPv4 주소4BYTE·sender4BYTE의21BYTE 접두를 다섯 번 쓰고, 그 뒤 현재 packet+2 WORD 길이를 읽어 한 번 본문을 쓴다. 선언 길이/물리 오류는 앞선21BYTE 효과를 남긴다. 각 짧은 쓰기/실패도 다음 fwrite를 계속하고 앞선 FILE을 롤백하거나 재시도하지 않는다.

동기 IPC 동안 renderer 프레임이 진행하지 않으므로 한 호출의 wall/number를 같은 사건에 담는다. Node writeSync에는 C FILE 버퍼가 없어 마지막 fsync로 실제 파일 완료 경계를 제공하는 적응이다. fwrite/fsync/close 실패의 반환값은 진단용이며 원문 void caller의 상태를 성공/실패로 바꾸지 않는다. 실제 FILE이 없는데 enabled1이면 원문 NULL FILE 오류를 보존한다.

open은 close→enabled1→첫NUL 앞 filename→실제 w+b 순서다. 실제 열기 실패는 enabled1/FILE없음을 보존한다. 파일은 사용자 `Diagnostics`에만 쓴다. 설치/원본을 쓰지 않는다. 양 OS 경로 구분자의 leaf를 선택하고, 빈 값/점·장치명/ADS·제어문자·종류/링크·읽기 전용을 거부한다. main이 사용자 루트와 Diagnostics 종류를 확인한다. 보호 통로는 UUID Client 세대와 open/write/close만 받으며 경로/descriptor/Node/임의 IPC를 공개하지 않는다. packet scratch100,000BYTE·파일명4096자·한 문서32 owner 상한을 두는 플랫폼 적응이므로 대응표는 adapt다.

이전 Client의 늦은 close는 자기 UUID의 FILE만 닫는다. 문서 교체·창 반납·앱 종료는 main이 잔류 descriptor도 정리한다. 전체 초기화 후 및 앱 종료 중에는 기존 사용자 쓰기 가드와 같은 관문에서 새 기록 요청을 막는다. 로그/캡처/Diagnostics는 Reset All의 설정/진행 삭제 대상이 아니다.

## 검증

실제 MSVC19.52 x64 Release console을 임시 사용자 루트에서 실행해6행을 수집했다. disabled·두 방향/현재 프레임 변경·low32 번호/실제 IPv4·상위BYTE/NUL/현재 WORD·선언/짧은 물리 오류 뒤 부분21BYTE·열기 실패/무효 파일명 뒤 NULL FILE·요청 DWORD 보존을 실제 FILE BYTE로 비교했다. fixture SHA-256은 `e2d65824629f8b4c7238eef0f63569a3a8774a53134cdf6c52d3837da7178af2`다. 도구/제품 소스/Release 라이브러리 해시는 JSON에 있다. signed sender 비트를 명시 DWORD 변환으로 교정한 새 실행도 동일6행임을 확인했다. CPP 제품/원본/CD는 바꾸지 않았다.

집중8을 포함한 관련42/42(8.473783초), 실패·취소·미실행0을 통과했다. 실제 sandbox preload→main handler→Unicode 사용자 FILE, 비활성 주소 조회 순서/미선택 프레임, schema/출처/폭의 장치 선택 전 거부, 부분 쓰기/반납, 이전/다음 Client FILE 분리, 실제 읽기 전용/junction 보존과 Reset All 뒤 쓰기 거부를 검사했다. lint·제품/host 빌드도 통과했다. 로그는 Git 제외 `elecpj/out/e1715-record-focus.log`·`e1715-related-final.log`·`e1715-lint-complete.log`·`e1715-product-build.log`다.

실제 개발 두 앱(`e1715-record-development-diagnostic/report.json`, TCP64697/UDP61351)과 새 x64 두 앱(`e1715-record-packaged/report.json`, TCP65055/UDP61577) 모두 ok:true다. 각 앱의 실제 FrameTime wall/프레임 번호·IPv4·sender·방향·선언 길이와 TCP10/11 Root 송신18BYTE 두 건/수신23BYTE 두 건을21BYTE 접두와 합친 실제166BYTE 파일로 대조했다. 두 앱 각각 종료 코드0·서버 TCP 반납·pageerror0·renderer process/require undefined를 확인했다. 개발판은 실제 before-quit→will-quit→quit을 관찰했고 배포판에는 이 관찰용 wrapper를 넣지 않았다. 새 배포판 경로는 `elecpj/out/e1715-record-package/build-87wHjx/Netstorm-win32-x64/Netstorm.exe`다. 패키징/아이콘/자산 검사도 통과했다. 해당 앱 main/preload/FILE과 현재 프레임은 실제 제품이며, World 없는 검사 Client의 Root 요청/응답을 쓰므로 자연 Client 결합 완료로 세지 않는다. 대응표210행은 port88·adapt23·partial6·todo80·skip12·−1이며 원천 일치·웹 경계57파일/직접 throw29곳·15파일도 확인했다.

첫 개발판 실행(`e1715-record-development`)은 실제166BYTE 기록과 Root 정지/종료 승인은 확인했지만 최종 앱 종료30초 기한을 넘었다. 해당 TCP에는 TIME_WAIT만 있고 리스너가 없었으며 포트 충돌 근거는 없었다. 원인은 미확정이다. 동작/종료 기한을 바꾸지 않고 main 종료 사건/잔류 자원 종류만 관찰하는 재시험을 추가했고, 개발 재시험과 관찰 코드 없는 배포판은 모두 통과했다. 최초 실패를 성공 횟수로 합산하지 않는다. 종료 지연을 재현하면 이 로그와 후속 E1716의 자연 Client 종료 경로를 함께 조사한다. 다른 채팅의 DN 변경/프로세스는 보존했다. 최신 Electron 전체는 E1712~E1714 849/849이며 다음은 E1717, 최신 웹 E1712 Node26→Node22 각7,143 이후 다음은 E1716 Node26이다.
