# CPP1425 실제 로비의 네 MOD 불일치

2026-11-30 · 작업/마지막 디컴파일 PC **HJOW-Athlon**. 제품은1424/11.01이며 C++·원본/디컴파일 변경이나 재빌드는 없다. 같은 EXE SHA-256 `483cf75857424405a5572fc0258f9ea641f5e4509d962d2b7c61eaf13ac42d9f`로 실제 로비 네 사례를 완료했다. 실제 게임 기존 ID 복구의 네 불일치와5b3c/5c는 남아 있다.

## 실제 입력과 경계

`tools/mod_mismatch_cases.py`는 기존 TCP probe를 실제 WB/Acorn8.19.0으로 검증한 뒤 ID/버전/모듈 원문만 바꾼 유효 패키지를 만든다. Runtime 사례는 패키지가 같고 새 실행 폴더의 API 주석만 바꾼다. Byte digest·AST·Native 패킷·복구 파일을 조작해서 불일치를 만들지 않는다. 게임은 해당 새 사용자 파일과 자신의 실제 신뢰 자산을 다시 검증한다.

기존 상대 봇의 준비 함수는 검증한 단일 main.js 변형도 받을 수 있게 했으며 ID는 단일 안전 경로 성분만 허용한다. 정규화 사본 일치와 새 사용자 폴더 생성 규칙을 유지한다. 기본 probe의 원문3096BYTE/SHA-256 `b252e585dda8a7ed0864a6a8d8083ce665bfa7c314e751819829259a29472cf1`은 그대로다. 난수 표본 계산은 실제 패키지 ID를 인자로 받을 수 있다.

원본 경계는1424의 TCP 세대/Native1/선택F 게시·진입 관측을 재사용한다. 새 비교기는 제어 합의 실패 후 **새 TCP nodeGeneration 안의 모든 receiver0**과 Client의 guest 생성/등록/시작0을 검사한다. 기존 접속 정체성/계수를 초기화하거나 하나의 거부 노드만 골라 다른 새 정상 진입을 숨길 수 없다. 게임 내 전체 UDP/내부 F 부재로 확대하지 않는다. C++ `CompareModLanConfig`는 목록→버전→내용→신뢰 자료 순서이며 실제 거부 코드/ID까지 대조했다.

## 검증 결과

최초 Python40/40·기본 probe 재생성 없는 바이트 검사를 통과한 뒤, 실제 네 사례를 첫 실행에서 모두 완료했다. 이후 커밋할 실제 보고 원문을 읽는 독립 재판정 검사를 추가한 **최종41/41**이 통과했다. 검사에는 Native1/27h/63h/137 진입, active0 직전 guest 오류, 손실/잘못된 스칼라·역할·타입/합계·중복 JSON·경로 탈출과 보존 반례가 포함된다. 실제 성공 불리언을 근거로 사슬을 보충하지 않는다.

실행 명령은 [사용법](../testing/cpp-mod-mismatch-lobby-guide.md)을 따른다. 원시 자료는 `extracted/cpp-mod-mismatch-lobby-1425/lobby-all1/`의 네 사례 폴더에 있다.

| 실제 사례 | 거부 / 후속 정상 대조 |
| --- | --- |
| list | `modListMismatch:lan.tcp-probe`·양쪽 Native1/F0·guest0, 같은 host의 정상 A 시작/VM1/seed/RNG/p 선택 통과 |
| version | `modVersionMismatch:lan.tcp-probe`·같은 진입0/보존·정상 시작 대조 통과 |
| content | `modContentMismatch:lan.tcp-probe`·같은 진입0/보존·정상 시작 대조 통과 |
| runtime | `modRuntimeMismatch`·같은 진입0/보존·정상 시작 대조 통과 |

각 B에서 실제 Cancel 후 오류 창이 반납되고 거부 세대가 유지됨을 확인했다. 각 A host도 정상 상대와 게임에 들어간 뒤 처음 거부한 세대의 전체 값이 그대로다. 정상 접속은 별도 새 세대이며 guest1을 원래 거부의0과 섞지 않는다. 총12프로세스 모두 종료0이다.

Runtime 복사본23파일을 원래 EXE/DLL·고정 parser/API/수학/검증기·외부 fonts와 독립 대조했다. 차이는 의도한 `modding/v0/mod-api.js` 한 개뿐이고 실행 파일 해시도 동일하다. 원본/CD/보호3,232파일·격리 실행 자료1,393파일은 SHA-256 불변이다.

## 인계

[기계 판독 결과와 실제 필수 보고 행](../../cpppj/mod-mismatch-lobby-1425.json)·[도구 사용법](../testing/cpp-mod-mismatch-lobby-guide.md)을 따른다. 보고 원문은 `packet_execution`·`mod_diag`·화면 단계/HTML 행만 그대로 보존했고 큰 월드 객체 행만 제외했다.

다음은5b3b2b다. A의 실제 정상976B/원문 기록을 별도 B 전투에 복구해 목록/버전/내용/신뢰 자료 차이를 확인한다. B host의 기존 VM은 증가0·같은 세션/seed 유지, 새 A 프로세스는 guest0과 새 TCP 세대 Native0을 입증한다. 이어 B의 원래 기존 ID를 정상 복구해 host 생존과 올바른 복구를 확인한다. 저장된 Native/구성/seed를 수동으로 바꾸지 않는다. 그 뒤5b3c → 배포5c → DN 계획 동기화 → 한국어/영어 MOD 제작 문서 순서다.

변경12파일의 엄격 UTF-8/후행 공백·Python 구문·문서 상대 링크215개·LEFT_JOBS.md의 CRLF와 전체 diff 공백 검사를 통과했다. 실행한 게임은 모두 종료했다.
