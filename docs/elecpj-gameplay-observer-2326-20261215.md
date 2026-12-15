# E2326 — Gameplay 전역 관측기 준비

EL-9-02의 현재 Gameplay22필드·권한2개·마나4float·전투 옵션87BYTE·사제 기한9double을 읽는 C++ 관측기와 JS 덤프/엄격 파서를 추가했다. 실제 LAN 값의 수집·같은 입력 재생은 아직이며 EL-9-02를 완료 처리하지 않는다.

`lan-scene-oracle`의 기본 꺼짐 `LAN_SCENE_RECORD_GAMEPLAY`를 켜면 같은 Session/Client 전역 요청 뒤 `netstorm_gameplay_globals\t1` 별도 TSV가 붙는다. 기존 `client_globals` 판번호1~6은 바꾸지 않는다. `LAN_SCENE_RECORD_SESSION_EVENT`와 함께 켠 구성도 빌드했다. 실제 요청의 getter는 현재 장기 소유자를 읽으며 시각·난수·초기화·게임 효과를 실행하지 않는다. 포인터 주소는 출력하지 않는다.

32비트 필드와 float는 원래 unsigned 비트, double은64비트 unsigned 십진 문자열로 보존한다. JS의 double을 안전 정수로 좁히지 않는다. 배열은 현재 물리에 DataView를 사용하며 신호 NaN/음수0 비트를 정규화하지 않는다. 파서는 판번호·행 순서·열 수·부호/범위·개행을 모두 검사한다.

창 없는 `gameplay-globals-oracle`은 실제 `ClientGameplayGlobals` 초기값과 구별 가능한 명시 입력 두 개를 출력했다. 독립 C++ 출력은 `elecpj/tests/fixtures/gameplay-globals-cpp-20261215.tsv`와 JSON에 보존했다. 호스트 HJOW-Athlon, Visual Studio18/MSVC19.52, 현재 cpppj Release 라이브러리를 링크했으며 게임 창은 실행하지 않았다. Git 속성으로 fixture 개행 변환을 막아 다른 체크아웃에서도 원시 해시를 유지한다. TSV SHA-256은 `4302eeae14cf95e52c92bcd43ffe0c613c268a1922957e59531c85ee28434bf4`다.

검증은 Node26 집중/기존 전역14/14, Node22 신규4/4와 기존 전역10/10 통과, Electron lint 통과다. C++ 창 없는 프로브와 Gameplay+GameAux+별도 소유자+Session 사건을 켠 LAN 검사 실행본 빌드도 통과했다. 합성 프로브 일치를 실제 LAN 장면 일치로 세지 않는다.

다음은 Gameplay 하위 Player/커서/선택/finder/world/에너지/카메라·진단과 EL-9-03~05의 필요한 관측을 추가하고, 수집기/패커/입력 판독기에 새 sidecar를 연결하는 일이다. 아직 수집기/패커는 새 sidecar를 모른다. 따라서 이 실행본으로 실제 수집을 먼저 하지 말고, 나머지 관측과 연결 검사를 준비한 뒤 한 번의 새 세 창 수집으로 묶는다. halt·priest·cleanup의 현재 권한 판정도 남아 있다.

후속 E2328에서 수집기·패커·판독기 sidecar 연결과 사건 뒤 출력 순서를 마쳤다. [후속 근거](elecpj-gameplay-input-2328-20261215.md). 하위 owner와 실제 LAN 값 비교는 여전히 남았다.
