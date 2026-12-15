# CP1471 / WB E2332 — 사제 이동의 현재 모드와 운반체 TYPE

사제 정지의 전투 모드와 두 운반체 TYPE, 도착의 로딩 깊이·중립 귀환 억제를 실제 Client/World 저장소에 연결한다. 기존 값형 입력과 aggregate 순서를 유지하고 구조체 끝에 선택 포인터와 현재값 조회를 추가했다. 정지는 `core.ownerMode.battle`, 두 TYPE는 GameAux의 RainWalkerType/EmptyCarrierType, 도착은 같은 직렬화 objectState.loadingDepth와 globals.missionPost를 빌린다. 로딩 DWORD는 비영 여부만 판단하고 TYPE DWORD는 BYTE로 좁히지 않는다. 각 원래 분기 위치에서 읽으므로 선행 지역/운반 효과 뒤 현재값도 보존한다.

현재/마지막 디컴파일 PC는 HJOW-Athlon으로 같다. 기존 복원 몸체의 주소 주석과 장기 owner를 대조했으며 디컴파일 원문·원본 파일은 변경하지 않았다. 창·Client::Run·소켓·게임 승패를 실행하지 않았다. Client 구성 프로브는 새 extracted 사용자 루트로 격리했다.

수정 전 C++ 집중5개 중2개에서1,018 CHECK 실패, JS 집중9개 중2개 실패를 관측했다. 기존 원본 정지864행을 값형/현재 owner 두 방식으로 재생하며 전체 raw·반환·사건 기대값은 그대로 뒀다. 사제 도착은 양 판본의 실제 HP/Carrier/섬 모듈에서 권한·로딩·억제를 각각 반대 사본과 대조한다. 실제 Session 생성 후 네 번 현재 owner를 바꾼 프로브는 수정 전 계속 `[1,0,0,156,187]`을 읽어 네 번 모두 실패했다. 시험 초안의 람다 이름과 지역 modes의 충돌은 컴파일 단계에서 이름을 고쳐 분기 실패와 구분했다.

수정 후 C++ 집중5/5·Carrier 권한 관련5/5가 통과했다. 실제 Session 모드 프로브 네 행은 현재 owner와 모두 일치했고 기존 네 권한 배열0/1/0/1·송신6사례도 통과했다. 처음 Carrier 관련 빌드 명령의 없는 대상 이름은 올바른 netstorm_carrier_authority_tests로 고쳐 빌드·실행했다. NetstormCpp·NetstormRoot Release 빌드 성공, Netstorm.exe SHA-256은 `2efff54ed3a16cf6f1522b30ad3a1cab10828bacc1b7655fe94de9eefbded50c`다. CPP 전체 CTest/실제 GUI나 새 LAN 수집으로 확대하지 않는다. 근거는 extracted/e2332-cpp-before-build.log·cpp-before.log·cpp-after-build.log·cpp-after.log·session-before.jsonl·session-after.jsonl(모두 e2332- 접두사)다. 프로브의 `--modes`는 현재 전투·로딩·억제·두 TYPE만 읽는다. 기존 송신6사례와 `--authority`는 유지한다.

DN HostSession.PathParents.cs는 SharedBattle·SharedLoading·SharedSuppressNeutralReturn과 두 TYPE box를 이미 연결하므로 같은 제품 수정은 필요 없다. 새 CPP 기준선 대응 대조만 DN 인계로 넘긴다. WB 공유 반영·대응표·번들은 E2332 후속 커밋으로 마감한다. Gameplay 하위 owner/다른 전역·새 같은 입력 실제 수집은 EL-9-02~05에 남는다.
