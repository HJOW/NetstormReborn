# 편집기 간헐천 자원 저장 재열기 (E2138)

E2137의 사제·섬이 있는 격리 맵을 실제 Electron 편집기로 열었다. 생산 패널에서 TYPE 122 `geyser` 자원 항목을 확인한 뒤 그 항목만 선택하고, 실제 포인터 판정이 허용한 섬 위 `(37,44)`에 놓았다. `Save as...`로 저장하고 Main Menu에서 같은 제품 ReadFort 경로로 다시 열었을 때 TYPE과 위치가 유지됐다. 유닛이나 다리는 선택·배치하지 않았다.

두 독립 실행에서 배치 직후 소유자 1·프레임 1, 재열기 뒤 소유자 0·프레임 2가 관측됐다. 후속 E2141에서 실제 저장 소유자 0과 C++ 복원 로더의 타입 플래그 중립화 조건이 부합함을 확인했다([근거](elecpj-editor-geyser-owner-2141-20261212.md)). `originals/d/Lg.english`의 하늘 간헐천 중립화 설명을 이번 섬 위 사례의 원본 실측으로 확대하지 않는다.

성공 결과·화면은 `extracted/e2138-geyser-save`, `e2138-geyser-save2`다. 페이지·콘솔 오류와 외부 요청은 없었으며 Electron lint가 통과했다. 재현: `node elecpj/tools/smoke-editor-geyser.mjs elecpj/tests/fixtures/editor-building-2137/source.fort <새 결과 폴더>`. EL-8b3b2의 주문 등 다른 허용 요소와 원본 소유자 대조는 남는다.
