# E1651 — CCh 공통 바이트 경계

EL-9a4a의 `ChallengeDetail.h`(`5d41eca51df6798994f20cb2c4ad08b2819538d9`)를 `elecpj/src/root/challenge-detail.js`로 옮겼다. 지정 BYTE/WORD/DWORD 읽기·쓰기, 첫NUL raw 문자열 소유 복사, 겹침 복사, UTF-8/raw 문자열 쓰기, CCh 전체 BYTE0=1 헤더와 ff allocator/논리 WORD 길이를 제공한다. Transport의 BYTE0 보존 헤더와 구별한다.

CRT의 미작성 할당 입력은 실제 동기 host allocator를 주입받는다. 미연결/다른 폭을 임의0이나 난수로 성공 처리하지 않는다. 실제 OS allocator/최종 CCh owner 연결은 후속이며 대응표는 이 경계를 adapt로 기록한다. CPP 범위 밖 물리는 명시 오류로 거부하고 문자열 종단 실패에서는 앞선 복사만 남긴다.

집중3/3(1.014초), 라우팅/안내 포함11/11(1.007초), lint와 Electron 작업본544/544(727.505초)가 통과했다. 동일 저장소의 양방향 겹침·주변 view 보존·상위BYTE/첫NUL·종단만 넘는 부분 실패·WORD 절삭·실제 주입 입력 소유 복사를 검사했다. 실패·취소·미실행0이다. 전체544는 E1651~E1654와 비동기 메인/예약8건을 포함하며 단위별 수치를 합산하지 않는다.

Git 제외 근거는 `elecpj/out/e1651-focused.log`, `e1651-1653-focused.log`, `e1651-1654-lint.log`, `e1651-1654-electron-full.log`다. 웹 소스/번들은 변경하지 않았다. 실제 Root 서버 앱 실행 증거로 세지 않는다.
