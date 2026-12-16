# E2567 E2396 HUD 생성 serial 선행 관측

E2566 `566685400`에서 E2565의 창 없는 진단에 같은 실제 등록표의 노드 serial을 조회만 추가했다. host frame 57 slot 2에서 JS의 Uber 루트는 serial 336, 세 `HudDividerNode`는 337·338·339, NSInfo 루트는 id 14·serial 349다. E2396 C++ Fort 보고의 대응 분할선 세 개는 373·374·375, NSInfo 루트는 id 14·serial 385다. 이 노드들에서 모두 36 차이가 있어 현재 NSInfo 루트와 그 자식이 만들어지기 이전에도 차이가 있었다. 두 관측 단계가 완전히 같은지와 최초 차이의 원인은 아직 미확정이다.

JS 진단은 종전처럼 host begin State의 868 대 832에서 실패했으며 다른 참가자·안정화는 비교하지 못했다. 중간 관측에서 typed array의 `map`이 객체를 숫자로 변환하는 실수를 발견해 배열로 복사한 뒤 다시 관측했다. 로그 `extracted/e2567-lan-observation.log`, 원래 `elecpj/tests` 기준 진단 복사본 `extracted/e2567-lan-observation.test.mjs`, C++ 원본은 `elecpj/tests/fixtures/cpp-lan-gump-reports-e2396/host.fort.report.tsv.gz`다. Node26 창 없는 진단만 실행했고 제품 소스는 변경하지 않았다. EL-9-46·51은 미완료다.

정기 차수는 Electron 2/3, 웹 Node26 1/4, Node22 6/8이다.
