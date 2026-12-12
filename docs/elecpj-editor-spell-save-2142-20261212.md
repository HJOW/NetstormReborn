# 편집기 회복 주문 저장 재열기 (E2142)

E2137의 격리 맵을 실제 Electron 편집기로 열고, 생산 패널에서 TYPE 116 `bombHeal` 회복 주문만 확인·선택했다. 실제 포인터 판정이 허용한 빈 섬 위치 `(29,46)`에 놓고 5초 자연 진행한 뒤 `Save as...`로 저장했다. Main Menu에서 같은 제품 ReadFort 경로로 다시 열었을 때 같은 TYPE·소유자 1·좌표의 주문이 있었다. 최초 프레임 1은 재열기 후 0이었다. 유닛·다리는 선택하거나 배치하지 않았고 특정 적을 공격하지 않았다.

독립 실행 `extracted/e2142-spell-save`, `e2142-spell-save2`에서 같은 결과를 관측했고 후자는 배치·재열기 객체를 단언했다. 페이지·콘솔 오류와 외부 요청은 없었으며 Electron lint가 통과했다. 재현: `node elecpj/tools/smoke-editor-spell.mjs elecpj/tests/fixtures/editor-building-2137/source.fort <새 결과 폴더>`.

옛 `originals/d/Lg.english`는 일부 주문이 편집기 재진입 시 사라진다는 관찰을 서술하지만, 이 회복 주문과 같은 맵·조건의 원본 실측은 아니다. E2144에서 실제 주문 로딩 시 `fort=true`, `fullDeck=1`, TYPE 116의 `flags2=0x100`을 관측해 cpppj 복원 로더의 삭제 분기 조건과 대조했다([근거](elecpj-editor-spell-load-2144-20261212.md)). 원본 같은 장면을 직접 대조하지 않았으므로 완전한 원본 일치로 세지 않는다.
