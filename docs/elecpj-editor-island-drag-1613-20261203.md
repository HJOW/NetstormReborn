# 섬 드래그 입력 부모(E1613)

실제 섬 창의 `HandleIsland`가 호출하는 `EditorIslandDrag.cpp/.h`를 먼저 이식했다(기준 `1e8ff82539281da0f3373872159c69b2690d22a7`). 창 생성/실제 일곱 자식과 Session의 CanPlace/Drop 접합은 후속이며, 실제 섬 추가 완료를 뜻하지 않는다.

## 구현

`editor-island-drag.js`는 닫기/반복 버튼, 목록 선택·드래그 생성, 목록으로 돌아가 취소, 지도 안 클릭·배치 거부/성공의 원문 호출 순서를 유지한다. 실제 이미지·카메라·목록·World 효과는 도달한 훅만 요구한다.

실제 부모의 flags는 같은 `{ value }` 참조를 빌린다. Kill/Push 등이 쓴 현재 비트를 보존하고, 이미지 반납 뒤의 현재 목록 선택을 다시 조회한다. 드래그 시작의21행 후보와6BYTE record는 독립 저장소다. 잘못된 행 ID는 앞선 생성 효과를 남긴 채 거부한다.

배치 클릭의 좌표는 event−float크기×0.5의 signed64 절삭 → 하위 DWORD → 원점 SUB 감김 → signed /16 순서다. E1610 Motion의 원점 차감 후 절삭과 합치지 않는다. 경계/지도 크기의 C++ 반환 array 값 사본도 보존하며 뒤의 size/drop 콜백이 원래 배열을 바꾸어도 이미 읽은 값은 유지한다.

배치 거부는 false다. record 좌표와 이미 실행한 실제 효과를 되돌리지 않는다. camera나 이미지/목록 장치가 늦게 실패해도 그 앞의 상태 변경을 성공/롤백으로 숨기지 않는다.

## 검증

원본 `editor-island-drag-x86.tsv`의40행을 직접 재생했다. LF 정규화 SHA-256은 `883f1a6c1af9e79af2b6485beee69859a96be10d76c4cb7f0fc81825195038d1`이다. 두 x87 제어값의 반환·flags/dirty/drag·행 ID·record6BYTE·revision과 float 좌표 비트·전체 trace가 모두 일치한다.

집중6/6 통과(`elecpj/out/e1613-island-drag.log`, 1.979초). 공유 flags/선택 재조회, drop 충돌과 camera 실패의 접두 보존, 미선택 장치, 잘못된 ID, 반환 array 사본의 늦은 변경을 추가로 검사했다. 실제 World/GUI를 가상 훅의 성공으로 대신한 판정은 하지 않았다.

E1614 배치 판정과 합친 집중9/9 통과(11.060초, `elecpj/out/e1614-parents-focused.log`), Node26.13.0 Electron 전체370/370 통과·실패/취소/미실행0(363.460초, `elecpj/out/e1614-tests-full.log`)이다. 최종 빌드의 렌더러146.170초·호스트28.727초와 lint도 통과했다. 대응표210행·경계57파일/직접throw29곳·15파일 일치다.

웹 운영 소스·번들은 변경하지 않았다. 최신 정기 웹은 E1612 Node26의7,135/7,135이며 다음 정기는 E1616 Node26→Node22다. 사용자의 현재 작업 마감 후 중지 요청에 따라 E1612~E1614의 문서·각 커밋을 마치면 중지한다. 다음은 실제 섬 창/목록 factory와 이 입력 부모의 제품 Session 접합이다.
