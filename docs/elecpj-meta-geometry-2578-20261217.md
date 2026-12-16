# E2578 메타 배치 통지 본문

원본 26h 송신 길이 관측과 수신의 Renderer 한계·모드·현재 contact 원점 및 반경 쓰기를 이식했다. 송신 진단 뒤 패킷을 다시 읽고, 수신은 한계 장치 복귀 뒤 현재 길이를 읽으며 도달한 필드만 차례로 변경한다. 짧은 접점의 실패 전 부분 쓰기와 선택되지 않은 반경의 기존 값을 유지한다.

실제 cpppj 정적 라이브러리의 수신 다섯 사례(접점 0/3/4개, 짧은 입력, Renderer 호출 중 길이 변경)를 `elecpj/tools/meta-geometry-probe`로 관측했다. `elecpj/tests/fixtures/meta-geometry-cpp-20261217.tsv`는 399바이트, SHA-256 `6a8ec105b7109d228235b51ea5efd78ff5927d5ffb04b31d34baf76463e7e0c5`다. JS 결과의 모드·float 비트·오류·호출 입력이 일치한다. 송신 진단 복귀 뒤 재조회는 JS 계약 시험으로 검사했으며 별도 C++ 송신 관측은 아직 없다. 원본 PE 실행은 아니다.

Node26·22 관련 각 9/9, Electron lint·빌드·대응표·경계 통과. 제품 26h 등록과 실제 Renderer 결선은 EL-9-19에 남고 대응표는 partial이다. 게임 창은 실행하지 않았으며 기준은 E2577 `cb23939c6`다.

정기 차수는 Electron 3/3, 웹 Node26 4/4, Node22 5/8이다. 웹 Node26과 Electron 정기 전체 회귀를 순차 실행한다.
