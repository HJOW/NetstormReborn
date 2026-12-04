# E1712 — Client 서버 목록과 사용자 파일 저장 (완료)

EL-9b7b2는 `ClientNsInfoGlobals.cpp`와 `RootServerListDisk.cpp` 기준 `d97301dc5ffef7abd58a701a06efa1dc9151fd77`의 현재 서버 행·파일 저장을 연결한다. `ClientLanNsInfoGlobals`는 웹의 표시 물리를 상속하고 같은 행의 ReadServerFields·UpsertServer·SetServerValue·체크섬과 LAN 명령/40DWORD 정렬 표를 추가한다. 기존 행의 첫 대소문자 무시 endpoint 부분 일치, 보존 subscriber 값, 교체 때 지연 체크섬, 새 행/Load 때 재계산, signed DWORD 십진 표기와 원문79BYTE 목적지(최대78BYTE 복사)를 유지한다.

`root-server-list-disk.js`는 같은 Client의 파일명 고리를 먼저 쓰고 고정 host API를 부른다. main/preload의 `netstorm:root-servers`는 `load()`/`save(rows)`만 공개한다. 경로/채널/Node 객체는 받거나 돌려주지 않는다. main이 확정한 사용자 `Saves/!rootservers.dat`→설치 `DataDir/!rootservers.dat`→설치 `DataDir/rootservers.dat` 순서로 읽으며 빈 파일도 존재로 취급한다. 실제 부재만 fallback하고 권한/종류/링크/크기 오류는 숨기지 않는다.

쓰기는 사용자 파일의 w+b에 해당하는 직접 열기/절삭 뒤 행별 첫NUL 앞 BYTE를 기록하고, 그 안에 LF가 하나도 없을 때만 LF 하나를 더한다. 짧은 쓰기/실제 write 실패도 다음 행을 시도하고 앞선 파일을 롤백하지 않는다. 네이티브 void caller에 영향 없는 host 진단 결과로 실제 불완전 쓰기는 false다. 열기 실패/읽기 전용은 false이며 directory 생성 실패는 예외다. 두 사용자 디렉터리와 파일 링크를 거부하고 IPC/파일 읽기16MiB 상한을 둔 플랫폼 적응이다. 행 개수 제한은 추가하지 않는다.

전체 초기화의 같은 `OptionsFileStore.isReset()`과 종료 중 관문을 main에서 확인해 늦은 목록 쓰기를 거부한다. 배포 스테이지에는 원본의 시작 목록을 외장 `data/d/!rootservers.dat`로 복사하고 원본 BYTE 대조를 배포 검사에 추가했다. 개발은 원본 폴더를 읽기만 하며 설치/원본/웹 자료에 쓰지 않는다. 실제 앱 Client가 이 제공자를 생성하고 Root 로그인 응답에 연결하는 단계는 b7b3/b5d3에 남는다.

## 검증

실제 CPP 공개 API16행을 새 console 도구로 수집해 목록/체크섬·이름80BYTE·조회 목적지80BYTE·subscriber/실패·현재 명령 DWORD 전체를 비교했다. 교체/값 보존·새 행·중복·signed 값·빈 endpoint·긴 필드·무효 인덱스·LAN 번역·긴 Load 실패의 앞선 물리와 명시 재계산을 포함한다. 관측 SHA-256은 `3f230aef142815b38cdde76b09cc634fb60ea09aeb7a075ff57596adfbab1bbd`이며 도구/실제 CPP/기존 Release 라이브러리 해시는 fixture 옆 JSON에 있다. `native-client-server-list-oracle`은 MSVC19.52 x64 Release console이다. 수집기는 새 출력 경로만 허용한다.

집중8·관련30 검사에서 실제 Unicode 사용자 경로의 fallback/빈 파일·좁은 상위BYTE·NUL/LF 왕복, sandbox preload→main handler→실제 파일, 출처/필드/크기 거부의 장치 선택 이전 관문, 권한 오류, 부분 쓰기/descriptor 반납, Reset All 뒤 파일 부활 차단, 읽기 전용/junction 보존, 새 배포 스테이지 자산을 확인했다. 로그는 Git 제외 `elecpj/out/e1712-related.log`다. lint·제품/host 빌드를 통과했다. 웹 source/번들을 고정한 채 정기 웹 Node26 v26.13.0 7,143/7,143(717.060569초)→Node22 v22.23.3 7,143/7,143(1062.447366초)을 순차 통과했다. 각각 실패·취소·미실행0이며 로그는 `webpj/extracted/e1712-node26-full.log`·`e1712-node22-full.log`다. 다음 정기 웹은 E1716 Node26이고 다음 Electron 전체는 E1714다. 대응표210행(port88/adapt22/partial5/todo82/skip12/−1)·웹 경계57파일/직접 throw29곳·15파일도 일치했다. 실제 GUI/게임은 실행하지 않았다. 이 단위의 파일 검사는 TCP 포트를 열지 않는다.

## 접속 대상 기록

원본 `originals/d/!rootservers.dat`의 두 행은 `netstorm.game-host.org:6800`(Main Server)과 `play.netstormworld.com:6800`(Backup Server)다. 이 단위는 파일 BYTE만 읽거나 사용자 파일에 저장하며 DNS·TCP·HTTP를 실행하지 않는다. 이 도메인의 현재 운영 상태는 조회하지 않았다. 실제 접속은 기존 LocalTcpTransport의 OS 첫IPv4/LAN 범위 제한을 거쳐야 하고, 기본 목록 복사 자체를 외부 접속 허용으로 해석하지 않는다. DNS/실제 소켓 경계와 기존 기록은 E1703 문서를 따른다.

2026-12-04 사용자 추가 지시: 다른 채팅의 dotnetpj가 TCP 포트를 사용할 수 있다. 접속 시험 실패는 실제 오류/점유 상태를 먼저 확인하며 다른 채팅 프로세스를 종료하지 않는다. 필요한 재시험은 새 임시 포트에서 수행하고 충돌 근거를 남긴다. 이 정책은 후속 Runtime/앱 Root 접속에도 유지한다.
