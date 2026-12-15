# E2333 — Gameplay 하위 owner 관측 준비

같은 ClientGameplayGlobals의 Player·커서 Drop/Lifecycle/Placement·선택·finder·world·에너지·카메라·SID/AI 진단을 읽는 C++/JS 관측기를 준비했다. 별도 `netstorm_gameplay_owners\t1` 형식으로 고정28행233DWORD, 다중 선택의 실제 길이와 전체 원소, 문자열3행을 출력한다. 유효 MultipleCount 밖 물리 꼬리도 남긴다. 값형 커서 Gump/이미지/기록기 토큰은 존재 여부로 읽고 카메라 snapshot 참조와 finder 권한 owner는 관계를 함께 기록한다. 호스트 주소 숫자를 언어 간 같다고 비교하지 않는다. 구체 Gump/입력·표시 상태는 EL-9-05에서 별도로 다룬다.

숫자는 원래 DWORD 비트를 십진 문자열로 보관하고 BOOL 행만0/1로 제한한다. snapshot/Renderer64BYTE와 저장 카메라80BYTE는 원시 비트를 읽는다. JS Number에 있는 binary32 NaN은 double 비트를 먼저 읽어 payload/신호 비트가 quiet 변환되지 않게 한다. binary32로 표현할 수 없는 하위 NaN payload는 자르지 않고 거부한다. 문자열은 존재/바이트 길이/소문자 hex를 따로 기록해 null·빈 문자열·UTF-8·탭·NUL·개행을 구분한다. C++는 임의 바이트도 보존하고 JS는 깨진 UTF-16을 대체 문자로 바꾸지 않고 거부한다. 물리 목록4096개·문자열1MiB 상한을 넘으면 잘라 출력하지 않고 오류로 드러낸다.

창 없는 실제 C++ owner의 초기값과 구별 가능한 명시 입력 두 관측을 새 fixture로 보존했다. 4,795바이트·SHA-256 `e19e6030e9509dadd8af87da943894e019425ea3777e44b46cd5602a68569fb9`이며 EXE/실제 netstorm.lib와 원천 헤더·프로브·관측기 해시를 JSON에 기록했다. 선택 count2 뒤30원소 전체, signed 상위 비트, 서로 다른 snapshot/Renderer, 같은 카메라/권한 관계와 독립 checking fallback, NUL 포함 한국어 문구가 JS와 모든 행에서 일치한다. 메타데이터 kind는 합성 입력의 관측기 검증임을 명시한다. 게임/Client::Run/소켓을 실행하지 않았고 원본·디컴파일·cpppj 제품 소스는 바꾸지 않았다.

Node26/22 관련각21/21(신규5개 포함), 최종 신규각5/5·대응표/경계6/6·Electron lint와 독립 C++ Release 빌드가 통과했다. 관측 반복의 동일 출력과 배열/객체 주소 정체성·미생성 캐시를 검사했고, 손상 판번호/행/폭/길이/hex/문자열도 거부했다. 초안의 프로브 열거형 namespace 누락과 JS AI 로그의 읽기 전용 호출에 대한 입력 대입은 프로브/입력 준비 단계에서 고쳐 실제 C++ Word/JS word().value에 썼다. 기대 결과·제품 몸체를 보정하지 않았다.

빌드는 `cmake -S elecpj/tools/gameplay-owners-oracle -B extracted/e2333-gameplay-owners-build -A x64` 뒤 `cmake --build extracted/e2333-gameplay-owners-build --config Release`다. `node elecpj/tools/gameplay-owners-oracle.mjs extracted/e2333-gameplay-owners-build/Release/gameplay-owners-oracle.exe 새TSV경로`는 기존 출력/JSON을 덮어쓰지 않는다. 관련 검사는 elecpj/tests/cpp-gameplay-owners.test.mjs와 cpp-gameplay-globals/cpp-gameplay-input/cpp-client-globals.test.mjs다. 로그는 extracted/e2333-configure.log·build.log·all26.log·all22.log·focus26.log·focus22.log·lint.log·gates.log(모두 e2333- 접두사)다.

EL-9-02 전체는 미완료다. 이번 별도 관측은 실제 LAN 수집기/패커와 연결하기 전이며 E2326/2328의 Gameplay v1 sidecar를 바꾸지 않았다. 하위 owner 형식을 기존22필드와 함께 같은 응답에서 보존/판독하도록 연결하고, EL-9-03~05 관측을 준비한 뒤 새 C++ 세 창 수집 한 번과 같은 입력 JS 재생으로 대조한다. 공유 웹/제품 소스를 바꾸지 않아 번들과 대응표 base는 E2332를 유지했다. 이번 도구 준비를 비회귀1단위로 세며 다음은 Electron 정기 전체다.
