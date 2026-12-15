# 실제 LAN Gump 보고 원문과 관측 — E2418

기준은 E2417 `4ece604b4`다. E2396의 host·peer·remote 각각 Fort·대기·시작·안정화 시점 `netstorm_report` 응답 12개를 [fixture](../elecpj/tests/fixtures/cpp-lan-gump-reports-e2396/manifest.json)에 압축해 보존했다. `pack-gump-reports.mjs`는 실제 MCP JSON의 text를 UTF-8로 옮긴 원문과 따로 저장된 보고 파일을 개행 정규화 뒤 대조하고, 원문 길이·SHA-256·요청 ID를 남긴다. 수집 파일에는 CRLF가 있으나 MCP 수신 text에는 LF가 있어 출력에 수신 원문을 사용했다. 원문 전체는 `extracted/e2396-chunk-lan`에서 재생성해 12개와 manifest가 일치했다. 기존 디렉터리 및 수집 디렉터리 내부 출력은 거부한다.

`gump-report.mjs`는 한 보고의 Renderer frame, 실제 Gump count·serial과 Uber 자식·NSInfo 부모 관계를 엄격히 읽으며 누락·중복·범위 오류를 거부한다. 실제 JS Client Gump 카운터를 변경 없이 읽고 모든 차이를 반환하는 별도 관측도 제공한다. 서로 다른 수집·프레임 단계의 값이 같다고 가정하지 않는다. Node26/22 실제 C++ 원문·재생성 경계·실제 Client·기존 Gameplay 관측 각6/6, Electron lint/build·대응표/경계 통과. `core.autocrlf=true` 체크아웃의 압축 파일 12개와 manifest가 모두 원래 SHA-256과 같다.

host의 C++ Fort 보고는 frame57 count201/serial592, 대기 보고는 frame1647 192/644, 시작 보고는 frame1677 175/947이다. E2412 JS slot2의 같은 번호 프레임에서는 각각 71/166, 62/218, 45/377이었다. C++ 보고와 JS slot2의 정확한 처리 단계가 같은지는 아직 확인하지 않았다. 세 참가자 보고 모두 실제 NSInfo root에서 다음 Chat 토큰까지 간격은142이고 NSInfo 직접 소유 목록은50이다. JS `ClientUberHud`는 현재 NSInfo 공장을 제공하지 않는다. 이것만으로 모든 차이의 원인이나 동일성을 확정하지 않는다. NSInfo의 실제 Gump·글자·버튼 생성/정리 연결과 같은 단계의 전체 재생이 남았다.

검사 중 첫 임시 Client 관측 준비는 현재 작업 디렉터리 착오로 실패했고, 경로를 바로잡아 두 Node 버전에서 다시 통과했다. 제품 게임 동작이나 웹 소스는 변경하지 않았다.
