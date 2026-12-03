# E1642 — R 패킷 바이너리 기록

EL-9a2의 `PacketRecord.cpp/.h`(`51ba77f03781f131e658398e14e5a3c769962e74`)를 메인 전용 `elecpj/main/root-packet-record.js`로 연결했다. 생성은 IO 없이 같은 장기 ClockState와 메인이 정한 사용자 루트만 보관한다. 실제 전송/설정 owner의 결합은 후속이다.

Open은 먼저 이전 파일을 닫고 NUL 앞 이름의 leaf를 사용자 `Diagnostics` 아래 w+b로 연다. 폴더 생성 실패는 enabled0이며 fopen 실패는 enabled1/NULL로 유지해 다음 선택 Write에서 거부한다. 빈 이름·점/상위 경로·경로 끝 separator를 파일 이름으로 받아들이지 않는다. Close는 enabled부터 내리고 이미 닫은 파일을 다시 닫지 않는다. fd0도 유효한 실제 파일 번호로 취급한다.

Write는 방향1BYTE→현재 wall double8BYTE→현재 frame4BYTE→미리 캡처한 주소4BYTE→현재 sender4BYTE→현재 선언 WORD만큼의 본문과 flush다. 인자로 받은 length는 사용하지 않는다. 개별 쓰기 반환으로 앞선 효과를 되돌리지 않으며 헤더/선언 오류는 이미 쓴21BYTE 접두 뒤에서 거부한다. Node 동기 쓰기는 사용자 공간 버퍼 없이 OS에 전달되어 원문의 fflush 뒤와 같은 버퍼 경계가 된다. 디스크 동기화까지 강제하는 fsync는 패킷마다 추가하지 않는다. Node 파일 예외는 원문 fopen/fwrite/fclose의 실패 반환에 맞게 각 위치에서 처리한다. 렌더러/모드에 파일 번호나 fs를 공개하지 않는다.

집중4/4(최종2.051초)에서 실제 한글 파일/사용자 경로·두 방향/두 시계·음수0 double·프레임/주소/sender·선언 본문/tail·재열기 truncate·fopen/폴더/이름 실패·21/42BYTE 부분 파일·주소 오류 전 무기록과 명시 IO의 여섯 쓰기/현재 getter·무시한 짧은 쓰기/예외·같은 Bind owner를 확인했다. 각 실제 임시 루트는 생성한 절대 경로 범위를 확인하고 정리했다. E1643과 같은 고정 작업본의 Electron484/484(524.488초)·lint 통과이며 실패·취소·미실행0이다. 대응표는 Node 파일 장치 경계 adapt로 판정한다(210행/todo134·partial3·port45·skip12·adapt15·제외1). E1640 정기 Node22는 계속 진행 중인 별도 검사다.

원본/설치 경로·웹 소스/번들은 변경하지 않았다. 실제 서버 기록이나 LAN 전투 완료로 세지 않는다. 증거는 Git 제외 `elecpj/out/e1642-focused.log`, `e1642-lint.log`, `e1642-1643-electron-full.log`다.
