# 섬 배치 가능 여부 검사(E1614)

실제 섬 창의 미리보기와 드롭이 호출할 `RawIslandPlacement.cpp/.h`의10.78 읽기 전용 판정을 Electron에 이식했다(기준 `2a8f937e141ff4c68d760259bb4cb6fb9ff226cc`). 실제 창·Session의 CanPlace/Drop 접합과 World 변경은 후속이다.

## 구현

`raw-island-placement.js`는 원문6BYTE record를 먼저 값으로 복사한다. 잘못된 bounds 진단 뒤 현재 puzzlePiece TYPE과 원점을 읽고, CanonDecoder의 첫 유효 칸부터 현재 오른쪽/아래 배타 경계와 실제 청크를 확인한다. 진단이 외부 record를 바꾸어도 처음 인자를 유지하며, 뒤의 bounds/TYPE/청크 변경은 원문 읽기 시점에 반영한다.

좌표는 DWORD 덧셈 감김→float32 저장→decoder→signed64 절삭의 하위 DWORD 순서다. 원문에 없는 왼쪽/위쪽 하한 거부를 추가하지 않는다. 10.78의 범위 진단 뒤 같은 ChunkMap의 clamp getter를 사용한다. 이 검사는 지도·record·builder state·게임 난수를 쓰지 않는다.

CD10.72 입력은 대조 자료에 보존하되 이10.78 전용 모듈의 구현/통과 수에 넣지 않았다. 기존 원본 fixture는 변경하지 않았다.

## 검증

`island-placement-x86.tsv` 총4,896행 중10.78의2,448행을 전부 재생했다. LF 정규화 SHA-256은 `ce55460c6af7cfe37c790e55e63b43b1e9c28a58fec032eed14f0b9e8d772445`이다. 실제64모양·네방향·경계·점유·빈/누락 프레임의 반환과 중복 진단 순서가 모두 일치했고, 전체 청크의 record/ordinal sentinel과 상태가 불변이었다.

집중3/3 통과(`elecpj/out/e1614-island-placement.log`, 4.845초). 현재 지도/경계 변경, 진단 뒤 TYPE 재조회, record 값 사본, 하한 진단 뒤 clamp와 우측 조기 거부도 확인했다. E1613 드래그 부모와 합친 최종 집중9/9 통과(11.060초, `elecpj/out/e1614-parents-focused.log`)다.

최종 빌드의 렌더러146.170초·호스트28.727초 뒤 순차로 Node26.13.0 Electron 전체370/370을 통과했다(363.460초, `elecpj/out/e1614-tests-full.log`). 실패·취소·미실행0이며 lint·대응표210행·경계57파일/직접throw29곳·15파일도 통과했다. 웹 운영 소스·번들은 변경하지 않았다. 최신 정기 웹은 E1612 Node26의7,135/7,135(2,142.338초)이며 다음 정기는 E1616 Node26→Node22다.

## 인계

사용자가2026-12-03 현재 작업까지 마감 후 목표 일시 중지를 요청했다. E1612~E1614의 검사·문서·각 로컬 커밋을 마치고 중지한다. 다음 E1615는 제품 섬 창/일곱 자식·21개 후보 목록과 수명·Add Island factory다. 이후 같은 Session의 실제 CanPlace/Drop·지형/Population·Graph·Territory 저장을 접합한다. 실제 GUI에서 섬을 추가/이동/삭제했다는 판정은 하지 않는다.
