# 초기 Regular 부착의 동일 입력 C++ 대조 — E2009

E2008에서 관측한 두 세 Client 장면의 사제·거주 구역 Regular 30건을 대상으로 했다. `three-initial-clock-input.mjs`는 실제 부착 시의 게임 시각 double 비트, 서버 부모 TYPE, 이벤트, payload float 비트를 순서대로 추출한다. C++ 관측기는 원본 10.78 자산을 읽고 실제 `SquidProcessHost::AddRegular`에 같은 입력을 전달한다. C++ 결과는 [TSV](../elecpj/tests/fixtures/three-initial-clock-cpp-e2009.tsv)에 보존했다.

30건 모두 실제 C++ 부착 결과의 예약 시각 비트·이벤트·payload 비트·횟수가 웹 관측과 일치했다. 부모마다 새 슬롯을 확보한 부착 단위 실험으로, 부모 SID와 기존 종속 체인, 전체 장면의 생성 순서는 재현하지 않았다. 따라서 이 결과는 클라이언트 간 시계 차이가 무해하다는 뜻이 아니며 전체 장면과 해시·종속 체인, 동기화 원인과 영향은 여전히 남는다.

재생 명령은 저장소 루트에서 `cmake -S elecpj/tools/three-initial-clock-oracle -B extracted/e2009-clock-oracle -A x64`, `cmake --build extracted/e2009-clock-oracle --config Release`로 빌드한 후 `node elecpj/tools/three-initial-clock-input.mjs | extracted/e2009-clock-oracle/Release/three-initial-clock-oracle.exe originals`이다. 테스트는 보존된 C++ 결과를 원래 입력의 비트와 대조하며 게임 창을 열지 않는다.
