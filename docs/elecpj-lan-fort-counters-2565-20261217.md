# E2565 E2396 Fort 진행창 선행 관측

E2564 `0f13501b6`에서 E2563 진단에 조회만 추가하여 host frame 57 slot 2의 실제 JS Gump 상태를 읽었다. 현재 count 201·serial 556·NSInfo 토큰 349이며, E2418에서 보존한 C++ host Fort 보고의 renderer frame 57은 count 201·serial 592·NSInfo 토큰 413이다. 번호가 같은 프레임에서 객체 수는 같고 serial 차이 36은 host begin State 비교보다 앞서 나타난다. Renderer 보고와 JS slot 2가 정확히 같은 처리 단계인지 아직 증명하지 않았고, 다른 주소 공간의 토큰은 직접 비교하지 않는다.

진단은 이전과 같이 host begin State의 C++ 868 대 JS 832에서 실패했다. 원인 및 다른 역할과 안정화 비교는 미완료이며 값이나 단정을 임의로 보정하지 않았다. 원본 보고는 `elecpj/tests/fixtures/cpp-lan-gump-reports-e2396/host.fort.report.tsv.gz`, JS 출력은 `extracted/e2565-lan-observation.log`, 진단 복사본은 원래 `elecpj/tests` 경로 기준 `extracted/e2565-lan-observation.test.mjs`다. Node26 창 없는 진단만 실행했으며 제품 소스는 바꾸지 않았다.

정기 차수는 Electron 1/3, 웹 Node26 4/4, Node22 5/8이다. 다음은 웹 Node26 정기 전체 회귀다.
