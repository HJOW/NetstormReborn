# E1655 — Root 서버 목록 문자열 표

EL-9a3c의 `ServerList.cpp`(`3451978bd86a0acff3a17341bb8fb4c456fd3bdd`)를 `elecpj/src/root/server-list.js`로 옮겼다. 같은 options.rootServersChecksum을 빌리고 최초 flags7/논리20칸을 구성한다. Add 중 현재 문자열 BYTE 정체성·중복 검사 전20→30→45 확장·전체/부분 조회의 대소문자 비대칭을 유지한다. 문자열은 UTF-8 입력 또는 raw BYTE이며 첫NUL까지만 소유한다.

unsigned BYTE+1 체크섬과 strlen+구분자의 signed DWORD 합, 교체/기존 Upsert의 stale checksum도 원문대로다. 선택 출력 전체0·버퍼-1 캡처·세미콜론·79BYTE atoi·78BYTE 이름/설명과 preserveValue/SetValue를 이식했다. 범위 밖 Decode는 caller 출력을 보존한다. 파일 Bind는 같은 owner를 다시 호출하고 파일 부모 미연결을 빈 목록 성공으로 만들지 않는다.

실제 MSVC CRT probe의 atoi14·C locale tolower256BYTE 총270관측으로 정수 포화와 raw 소문자를 대조했다. 큰 정수는 웹 ConfigParseLong의 감김과 달리2147483647/-2147483648로 포화한다. fixture JSON에 probe/TSV SHA-256·컴파일러/호스트를 기록했다. 이 CRT 실행은 ServerList.cpp 자체 실행이나 게임/GUI 실행 증거로 세지 않는다.

집중5/5(1.416초), 실제 파일 포함9/9(2.754초), 후속 통합26/26(0.798초)·lint가 통과했다. 증거는 Git 제외 `elecpj/out/e1655-server-list-crt.tsv`, `e1655-focused.log`, `e1655-1656-focused.log`, `e1651-1657-focused-final.log`, `e1651-1657-lint.log`다. 웹 소스/번들은 변경하지 않았다.

최종 Electron 전체558/558(620.345초)이 실패·취소·미실행0으로 통과했다. 같은 E1654~E1657 작업본 전체 수치이며 단위별로 합산하지 않는다. 전체 증거는 Git 제외 `elecpj/out/e1655-1657-electron-full.log`다.
