# E2634 메타 전투 좌석 위치

기준 `ff993c55c`의 cpppj `NativeMetaSeatPosition`을 이식해 같은 Client의 참가자·전투 CS와 Renderer 칸 크기, 실제 전투 TYPE의 C 프레임과 SHP 포구를 사용한다. 좌석별 방향·크기 보정, 포구 환산과 전투 좌표의 단정도 저장 위치를 유지하며, Client 반납이나 표면 저장소 교체 뒤 이전 물리를 사용하지 않는다.

독립 cpppj 제품 라이브러리의 네 구성 × 여덟 좌석 32행에서 결과 float 비트, 프레임·포구 호출 순서와 callback 뒤 참가자 기록을 대조했다. 관측 원문 `elecpj/tests/fixtures/meta-seat-cpp-20261217.tsv`의 SHA-256은 `5eefbe59553f25ac9317a7978de8a27143bbad0f1eab6a27c730d882d5499e3d`이며 재현 소스는 `elecpj/tools/meta-seat-probe/`다. 일반 Fort 제품 Client에서 실제 SHP의 여덟 포구와 Renderer를 사용하는 경로 및 반납 뒤 거부도 확인했다.

Node 26.13.0·22.23.5 관련 각 5/5, Electron lint·빌드·대응표·경계가 통과했다. 이 장치는 실제 메타 장면·20h 수신이나 항해 입력에 아직 결선되지 않았다. 그 종단은 EL-9-17·20·22·24에 남는다. 입력 32행은 모든 가능한 float 조합의 동등성을 증명하지 않는다.
