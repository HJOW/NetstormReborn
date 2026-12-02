# 섬 창 배치·입력 부모(E1610)

EL-8b4c1을 부모 배치/입력(a), 실제 지형 그림과 Session(b), 제품 창(c)으로 나눴다. 이번 단위는 a를 완료했다. 실제 창의 섬 목록 표시와 섬 추가/이동/삭제는 다음 작업이다.

## 구현 범위

`EditorIslandLayout.cpp/.h`(기준 `4a835942aef744d13120c7e0b79959cb90f02d22`)의 Attach/Motion을 Electron 전용 `editor-island-layout.js`에 옮겼다. 같은 Gump/MetaImage 저장소를 빌리며 실제 효과 뒤 현재 필드를 다시 읽는다. 지도 Image 측정 → 기본 부착 → 일곱 자식 Push → 크기와 부착 순서를 유지한다. 기본 float 저장 전의 값을 배율 곱셈까지 보존한다.

미리보기는 현재 drag 크기·지도 bounds를 읽고 원점 차감 → signed64 절삭의 하위 DWORD → signed16 나눗셈 순서로 격자를 계산한다. 현재 record·충돌 색상·지도 위치·루트 깊이를 같은 노드에 반영한다. 클릭 배치의 별도 절삭/실제 World 변경과 합치지 않았다.

`EditorIslandDialog.cpp/.h`(기준 `afe4ce5b45b8c786adba014946185cfec5799ae7`)의 Add Island 명령 부모도 옮겼다. 누름만 명시 전용 창 생성 장치를 호출하고 뗌은 소비하며 다른 명령은 넘긴다. 선택되지 않은 장치는 요구하지 않는다. 아직 제품 factory에는 접합하지 않았다.

## 검증

원본 `editor-island-layout-x86.tsv`의184행을 모두 재생했다. LF 정규화 SHA-256은 `3721ca05513b30965dbb24f9d2269890b35570ae34eb8718ea277aa35c4ec5cd`다. 두 x87 제어값의 창/일곱 자식/drag 전체252BYTE, record6BYTE, 색상·깊이, 호출 trace가 모두 일치한다. Image 크기 측정은 공유 실제 MetaImageGump/RawImage를 사용했다.

추가로 기본 부착/충돌 장치의 늦은 실패에서 앞선 Image·크기·record·색상 변경을 보존하고 뒤의 효과를 실행하지 않는지 검사했다. 범위 밖에서는 충돌 장치를 요구하지 않으며, 원문 assertion 복귀 뒤의 잘못된 drag도 성공으로 숨기지 않는다. Add Island의 수정키·뗌·다른 명령·생성 실패도 검사했다.

집중4/4 통과(`elecpj/out/e1610-island-layout.log`). Node26.13.0 Electron 전체357/357, 실패·취소·미실행0(406.172초)이다(`elecpj/out/e1610-tests-full.log`). build/lint 통과, 대응표210행·경계57파일/throw29곳·15파일 일치다. 웹 운영 코드는 이번 단위에서 변경하지 않았으며 최신 웹 전체는 E1608 Node26→Node22 각7,132/7,132, 고정 시각은 E1609 4/4다.

## 재개 위치

다음 E1611 EL-8b4c1b에서는 공유 `RawTerrainContext`/`RawTerrainGrowth`/`RawTerrainBitmap`, 실제 SHP texture, 같은 Client의 최초 분류 캐시와 독립14×14 지도를 사용해 EditorIslandBitmap·RawCampaignEditorIsland의 그림 생성을 연결한다. 이후 c에서 RawMenuEditorIsland의 실제 창과21개 후보 목록을 접합하고 실제 창을 검사한다. 끌어 놓기(b4c2)·이동/삭제/저장(b4c3)은 그다음이다.

2026-12-02 사용자의 일시 중지 요청에 따라 이 단위의 검사·문서·로컬 커밋까지 마친 뒤 목표를 일시 중지한다. 이후 작업은 시작하지 않는다.
