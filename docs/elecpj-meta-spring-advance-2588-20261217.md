# E2588 메타 spring 시간 진행

`NativeSpring3d`에 엄격히 1/30초를 초과한 시간만 반복해 속도·가속·완료 비트·높이 고정을 갱신하는 본문을 추가했다. 저장 지점의 float32와 장기 double 시각, 현재 카메라 높이 조회 및 선택되지 않은 필드를 보존한다. 원문처럼 시간 보정이나 임의 반복 상한은 추가하지 않는다.

`elecpj/tools/meta-spring-probe/advance.cpp`가 cpppj 제품 정적 라이브러리에서 시간 0·정확한 1/30초·바로 다음 double·다중 반복·빠른 높이·근접 도착·높이 고정 일곱 사례의 반환값과 92바이트 전체를 관측했다. JS와 모두 일치했다. fixture `elecpj/tests/fixtures/meta-spring-advance-cpp-20261217.tsv`는 1,355바이트, SHA-256 `5d5c7174b727c7cd70101cd204a1cb4b5db1f04d48259313606f1e0c870a2504`다. 원본 PE 관측은 아니며 모든 float·시간 입력을 망라하지 않는다.

Node26·22 관련 각 5/5, Electron lint·빌드·대응표·경계 통과. 실제 CameraRig·IslandRig와 메타 장면에서의 호출은 EL-9-19·20에 남고 대응표는 partial이다. 게임 창은 실행하지 않았으며 기준은 E2587 `9bb0202be`다. 정기 차수는 Electron 2/3, 웹 Node26 1/4, Node22 2/8이다.
