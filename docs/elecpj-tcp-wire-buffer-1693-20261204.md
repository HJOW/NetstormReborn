# E1693 — TCP 부분 프레임·집합/송신 잔량 (완료)

LocalTcpTransport.cpp base 9580902335535eccdfbb32b25b04b32f8f108d2a의 ReceiveOne 프레임 보관·SendNode·Finalize·Compact·Drain·RetiredFrame을 src/network/tcp-wire-buffer.js로 분리했다. 현재 노드 수명/접속·입장 준비 관문과 실제 IO/실패/기록 callback을 빌린다. 생성은 IO를 실행하지 않는다.

4BYTE 헤더/WORD65535·backlog100000·ff/4 집합 헤더·부분 입력/양수 send 접두·would-block·실제 EOF/오류를 보존한다. 정상/진행 요청을 앞당겨 성공시키지 않는다. buffered 기록은 payload 복사 뒤 한 번이고 최종 집합 헤더를 중복 기록하지 않는다. 폐기7Fh/80h는 직접/집합에서 제외하고 중첩 집합은 명시 오류다. 접속/모드 합의 전에는 복사한 payload만 보관하고 IO는 실제 준비 뒤 수행한다.

집중9/9(0.5888148초)·lint 통과다. 실제 Node 루프백의 헤더3BYTE/후속 body/연속 frame과 집합 송신 전체 BYTE, 미도착 보존·EOF·partial send·최대 집합·backlog·폐기/잘못된 IO 범위를 검사했다. C++ 직접관측12행은 fixture 전체 SHA 467e04a66d894ddfab73084b8d7f04d875b41136506e1eb06405d0aa863d6088로 고정한다. 원래 CPP Node를 생성해 실제 private Compact/Finalize를 명시 인스턴스화 접근 예외로 호출하며 제품/원본 코드는 바꾸지 않았다. 정상 partial/max wire 전체, backlog/잘못된 크기 오류와 RetiredFrame7경계를 대조한다. malformed CPP aggregate65532 사례는 JS 공개 API의 조기 거부와 오류10040만 대조한다. 공개 API에서 만들 수 없는 내부 상태의 전체 보관 바이트가 같다고 세지 않는다.

프로브 첫 링크의 bcrypt 누락은 같은 Windows 시스템 라이브러리 추가로 교정했다. 첫 fixture 검사에서 잘못 이스케이프한 TSV 구분자를 교정했고 기대 SHA/CPP 출력은 바꾸지 않았다. actual C++ 라이브러리 SHA 2e5ec94b57cb342a78ffc0607476e700491705f8ad24b454e3f9d82d8eb42e73, MSVC19.52/VisualStudio18 2026 x64다. 생성 명령은 CMake tools/native-tcp-wire-oracle와 tcp-wire-oracle.mjs EXE 새TSV다. --help 대신 잘못된 인수를 명시 오류로 거부한다.

소켓/현재 Client registry/observer·수명/지연/모드 합의/미션 소유권과 앱 연결은 후속이다. LocalTcpTransport 전체 이식은 partial이며 전체 LAN 전투 완료를 뜻하지 않는다. 고정 작업본 Electron738/738(641.799093초), 실패·취소·미실행0·lint를 통과해 E1693을 마감했다. E1694 이후 문서 교체 종료 알림의 추가 교정은 후속 전체로 따로 검증한다. 이 TCP 보관부는 해당 교정에서 변경하지 않았다. 웹 소스/번들을 변경하지 않았다.

Git 제외 근거: elecpj/out/e1693-{focused-cpp-final,lint-final,native-build-final,oracle}.log, e1693-1694-electron-full.log.
