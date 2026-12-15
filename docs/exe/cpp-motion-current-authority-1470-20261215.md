# CP1470 / WB E2331 — 사제 이동과 경로 정리의 현재 권한

PriestHaltState·PriestArrivalState·PathCleanupState의 기본 true 사본을 실제 Client의 같은 Authority.boss 주소에 연결했다. 기존 CarrierArrival의 CP1468처럼 각 원문 권한 관문에서 현재값을 다시 읽는다. Session을 다시 만들지 않고 Login/인수·선행 효과가 바꾼 권한이 다음 관문에 반영된다. 독립 원본 입력의 bool과 aggregate 필드 순서는 유지하고 구조체 끝에 선택 sharedBoss와 Boss()를 추가했다.

현재/마지막 디컴파일 PC는 HJOW-Athlon으로 같다. 기존 복원 몸체와 독립 원본 x86 fixture를 사용했으며 디컴파일 원문·원본 파일은 변경하지 않았다. 창·Client::Run·실제 소켓을 실행하지 않았다. 모든 Client 프로브는 새 extracted 사용자 루트로 격리했다.

수정 전 JS 집중은 28개 중4개 실패였다. C++는 사제 정지/경로 정리의 같은 원본 행과 실제 사제 도착에서 581 CHECK 실패를 확인했다. 실제 ConnectBuilding/ConnectMotion을 구성한 프로브는 Carrier만 [0,1,0,1]이고 halt/priest/cleanup은 모두 [1,1,1,1]이었다. 상태 사본을 결과에 맞게 덮지 않았다.

별도로 기존 실제 Path 통합 시험의 네 Form 생성자 메타데이터 누락을 확인했다. 첫 시도는 이 예외까지 합해582 CHECK 실패였다. 시험 입력에 원문 네 Form 생성자 주소만 공급한 뒤 기존 통합 시험 단독1/1을 본문 수정 전에 확인했다. 진단을 끄거나 반환값/객체 기대값을 바꾸지 않았다.

수정 후 C++ 집중5/5·기존 Carrier5/5·송신 경계6/6이 통과했다. 사제 정지864행·경로 정리1,732행(각각10.78/10.72)을 값형/현재 owner 두 방식으로 재생한다. 사제 도착은 실제 같은 HP/섬/Carrier 모듈에서 두 판본과 반대 사본을 검사한다. 프로브의 네 배열 모두 [0,1,0,1], passed=1이다. Node26/22 집중각28/28·관련각48/48, E2303 JS 같은 입력 재생1/1도 통과했다. 웹·Electron 빌드와 lint가 성공했고 공유 웹 대응표·번들은 WB E2331 후속 커밋으로 마감한다.

NetstormCpp·NetstormRoot·집중 대상 Release 빌드가 성공했다. 새 Netstorm.exe SHA-256은 `35b21dc433f7765e214c3b7501962d6d75b2bbea8893b236b6abdf1d1211ffa3`다. CPP 전체 CTest/실제 GUI/LAN 새 수집을 다시 통과한 것으로 확대하지 않는다. 기존 sscanf C4996 경고는 별도 Session include 프로브 빌드에 남아 있다.

근거 로그는 extracted/e2331-cpp-before-final.log·cpp-after.log·session-before.jsonl·session-after.jsonl·cpp-carrier.log·senders-after.jsonl·cpp-after-build.log(모두 e2331- 접두사)다. 새 집중 실행법은 `cmake --build cpppj/build --config Release --target netstorm_motion_authority_tests` 뒤 `cpppj/build/bin/Release/netstorm_motion_authority_tests.exe`다. 부분 이름은 `--filter 이름일부`, 목록은 `--list`를 사용한다. Client를 만드는 프로브/다른 게임 실행은 NETSTORM_USER_DATA를 새 extracted 하위에 지정한다.

DN은 세 CurrentBoss와 HostSession의 SharedBoss 연결이 이미 있어 같은 제품 결함은 없다. 다만 새 CPP 기준선 대응 검사/대응표 base 대조는 DN-CP1470-1에 기록했다. WB는 EL-9-02의 권한 부분을 이 수정과 함께 반영한다. Gameplay 하위 owner·다른 모드/TYPE·실제 전역 관측·새 같은 입력 대조는 여전히 남아 있다. loading/suppressNeutralReturn와 halt.battle 등의 현재 모드 판정도 이번 권한 완료에 합치지 않는다.
