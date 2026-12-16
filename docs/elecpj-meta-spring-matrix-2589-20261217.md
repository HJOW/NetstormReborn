# E2589 메타 spring 연속 진행 대조

`elecpj/tools/meta-spring-probe/matrix.cpp`는 게임 난수와 독립된 고정 입력 생성기로 120개 목표·속도·시간 조합을 만들고 각각 같은 spring을 두 번 진행해 실제 cpppj 정적 라이브러리 결과 240행을 관측한다. JS의 반환값과 매 단계 92바이트 전체가 모두 일치했다. 입력은 유한한 범위의 결정적 표본이며 원본 PE나 모든 float/시간 조합의 관측은 아니다.

`elecpj/tests/fixtures/meta-spring-matrix-cpp-20261217.tsv`는 46,340바이트, SHA-256 `0c9f64e938ac520f1bdfbc55fcdbb169be0178ec8c4bf114ecdf1f781e4c2523`다. Node26·22 관련 각 6/6, Electron lint·빌드·대응표·경계 통과. 실제 CameraRig·IslandRig와 메타 장면 결선은 EL-9-19·20에 남는다. 제품 소스 변경이나 게임 창 실행은 없으며 기준은 E2588 `5ab9c0748`이다. 정기 차수는 Electron 3/3, 웹 Node26 2/4, Node22 3/8이므로 다음은 Electron 정기 전체 회귀다.
