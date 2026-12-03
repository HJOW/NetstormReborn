# E1633 — 서버 설정과 전용 Config 수명

EL-9a1b의 서버 설정 부모와 전용 Config/파일 읽기 경계를 옮겼다. 근거는 `cpppj/src/root/Configuration.cpp/.h`의 `5d41eca51df6798994f20cb2c4ad08b2819538d9`와 현재 `ConfigInterface`·`ConnectionState`의 공개 계약이다. 별도 Client/GameData를 만들거나 실제 서버 연결을 성공 처리하지 않는다.

서버 전용 Registry의 language→configuration→global→fort 등록, 실제 공유 Config/RawFileName·해독/치환·파일 섹션과 사용자 우선 읽기를 연결했다. setup 여섯 후보→IDENTITY/USER→원문 경로 고리 작성(사용하지 않는 demo도 한 칸 소비)→아홉 Load 인자→dataPrefix 확정 순서다. 각 FileSpec은 파일 읽기가 끝난 뒤 같은 close 장치로 반납한다. FileSpec 정규화/실제 OS reader는 최종 main 서버 장치가 제공하며 집중 검사에서는 이를 명시 외곽 입력으로 구별한다.

최초 옵션의 BSS0/PE 초기값/NULL과 동일 전역을 유지한다. 재해석은 관리 표 재로드 뒤 원문 필드만 갱신하고 최초 포트/모드를 다시 읽지 않는다. 빈 선택 문자열과 대소문자만 다른 문자열은 이전 값을 유지하며 maxPlayers는0..39다.512/80바이트 UTF-8 경계 실패와 원문 NULL clientadmin 오류도 앞선 쓰기를 되돌리지 않는다. 변경 callback 예외를 숨기지 않는다. 폐기 클라이언트 검증 옵션은 기록만 하며 외부 검증 장치를 연결하지 않는다.

Config 내부 버전 인자는 CPP R 원문의10.71 비교 계약을 보존한다. 앱의 사용자 표시/제품 버전11.01과 구별하며, 메인 반복의 서버 banner도11.01이다. InstallDir/CDDir의 Client 시작 부작용은 R에 추가하지 않는다.

이 설정의 선행인 ConnectionState 초기256/32/51표·pendingCount1, NetworkState 초기값·정확한 lan 인자·세 임시0/OR 모드·LAN 개수1 뒤 signed 증가도 옮겼다. 일반/대기 연결 등록·종료의 나머지 함수와 실제 소켓은 EL-9a2에 남아 있으므로 ConnectionState 전체를 완료로 판정하지 않는다.

집중6/6(1.471초), 새 파일 lint가 통과했다. 실제 원본 암호 setup을 공유 Config에서 해독하고 포트/관리자 값을 확인했다. 나머지는 명시 파일 입력으로 검색/환경/본문 우선순위/반납/실패 접두·한글 바이트 폭·현재 모드·재해석/할당 보존을 검사했다. 새 PE 관측이나 CPP 실행 대조/실제 서버 기동으로 세지 않는다.

E1633~E1636 코드를 고정한 묶음의 통합 집중32/32(0.910초)·Electron 전체441/441(530.294초), 최종 전체 lint가 통과했다.441건은 네 단위의 준비 코드를 모두 포함한 동일 검증 실행이며 이 커밋 단독의 검사 개수로 세지 않는다. 설정 단위의 파일/의존 소스는 그 뒤 바꾸지 않았다. 대응표/경계도 단위별 마감에서 확인한다. 정기 웹 최신은E1632 Node26/22 각7,143/7,143이며 다음Node26은E1636이다. 증거는 `elecpj/out/e1633-config-focused.log`, `e1633-1636-root-focused-final.log`, `e1633-1636-electron-full.log`, `e1633-1636-lint-final.log`다.
