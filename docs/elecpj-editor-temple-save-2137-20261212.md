# 편집기 신전 건설과 저장 재열기 (E2137)

기존 사제와 섬이 있는 격리 맵을 실제 Electron 편집기로 열고 사제의 Construct → Temple → Wind Temple을 선택했다. 원래 포인터 판정이 허용한 위치 `(37,47)`에 신전을 짓고 사제가 실제 건설을 마쳐 임시 건설 표시가 사라질 때까지 기다렸다. 실제 `Save as...`로 새 맵을 저장하고 Main Menu로 돌아간 뒤 편집 목록에서 재열어 같은 소유자 1·같은 좌표·TYPE 123 신전을 확인했다. 유닛이나 다리를 배치하거나 옮기지 않았다.

두 차례 성공 기록은 `extracted/e2137-temple-complete`, `extracted/e2137-temple-fixture`이며 페이지·콘솔 오류와 외부 요청은 없었다. 두 번째는 E2076에서 직접 생성한 맵을 바이트 보존해 둔 `elecpj/tests/fixtures/editor-building-2137/source.fort`·`.english`를 입력으로 썼다. Git 속성은 두 파일의 줄바꿈 변환을 막는다. 재현: `node elecpj/tools/smoke-editor-building.mjs elecpj/tests/fixtures/editor-building-2137/source.fort <새 결과 폴더>`. Electron lint도 통과했다.

처음 미리보기의 SID를 잘못 해석한 두 실패(`e2137-temple-preview`, `e2137-temple-preview2`)는 실제 커서 TYPE의 `windVortex`가 신전임을 확인해 바로잡았다. 초기 저장 두 시도(`e2137-temple-save`, `e2137-temple-drop`, 이어진 `e2137-temple-observe`)에서는 건설 중인 임시 객체를 완공으로 오인해 재열기에서 찾지 못했다. 실제 사제 건설 완료를 기다린 후 성공했으며 이 실패들은 성공 횟수에 넣지 않는다.

EL-8b3b2 중 건물 건설·저장 부분만 완료했다. 간헐천·주문 등 다른 허용 요소는 남으며, 유닛·다리 배치는 사용자 직접 확인으로 남긴다.
