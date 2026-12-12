# 편집 주문 재열기 중 실제 전체 덱 판정 (E2144)

E2142의 회복 주문 배치·저장·재열기를 반복하면서, 사용자 데이터와 별개인 검사 코드로 현재 `fullDeck` 상자의 읽기만 감쌌다. 원래 읽기 값과 쓰기 효과는 그대로 전달하고 검사 뒤 감싸기를 제거했다. Fort `objectStream` 호출 스택에서 주문 TYPE 116이 실제 Pop된 직후, 해당 주문만 등록된 첫 객체 판정의 값은 `fort=true`, `fullDeck=1`, `flags1=7`, `flags2=0x100`이었다. 재열린 주문도 같은 좌표에 남았다(`extracted/e2144-spell-load-final`, 앞선 성공 `e2144-spell-load-trace2`, `e2144-spell-load-trace3`). 페이지·콘솔 오류와 외부 요청은 없었다.

cpppj `RawFortObjectLoad::Object`·`ObjectStream`은 실제 Pop 뒤 `fort`이면서 `fullDeck=0`인 경우에만 Fort 삭제 분기를 평가한다. 이 주문은 내용물 플래그가 없어 Pop과 이 전역 조회 사이에 내용물 로드가 없다. 따라서 이번 실제 Electron 로딩 시점의 1은 C++ 복원 코드에서 삭제 분기를 건너뛰는 조건과 부합한다. 같은 상황을 원본 게임에서 직접 실행한 결과로 해석하지는 않는다.

첫 `e2144-spell-load-trace`는 캠페인 World 설치 함수를 감쌌지만 편집기는 별도의 설치 경로를 쓰므로 관측 목록이 비어 실패했다. 실제 공유 DWORD의 읽기 관찰로 교정한 뒤 위 세 번이 성공했다. 회복 주문 이외의 유닛·다리 배치나 특정 적 공격은 하지 않았고 Electron lint가 통과했다.
