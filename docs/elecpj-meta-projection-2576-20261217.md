# E2576 메타 원근 좌표 계산

기존 장기 `MetaProjectionCamera`에 원본 `NativeMetaProjection.cpp`의 높이별 분모, viewport·화면 중심, 원근 좌표와 평면 클리핑을 추가했다. Renderer 현재 픽셀과 float32 칸 크기, signed DWORD 경계 합, 입력과 결과의 float32 저장 지점을 사용한다. 아직 보정·객체 배율 필드나 실제 메타 표시에는 연결하지 않았다.

`elecpj/tools/meta-projection-probe`가 실제 cpppj 제품 정적 라이브러리에서 원근·높이 경계·클리핑·음수·경계 합 여섯 사례를 관측했다. fixture `elecpj/tests/fixtures/meta-projection-cpp-20261217.tsv`는 510바이트, SHA-256 `b4666812b2677850b2c7c862e2723df4871f941c0437ad425305e79b755a9679`다. JS와 두 중심·좌표·배율의 float 비트, 분모와 클리핑이 여섯 사례에서 일치했다. 이는 원본 PE가 아니라 cpppj 제품 관측이며 NaN 등 모든 부동소수 경계를 대표하지 않는다.

Node26·22 관련 각 6/6과 Electron lint·빌드·대응표·경계 통과. `NativeMetaProjection.cpp` 대응표는 partial을 유지한다. EL-9-19의 나머지 계산·메타 장면 결선과 EL-9-46·51은 미완료다. 게임 창은 실행하지 않았고 기준은 E2575 `bedb268d7`다.

정기 차수는 Electron 1/3, 웹 Node26 2/4, Node22 3/8이다.
