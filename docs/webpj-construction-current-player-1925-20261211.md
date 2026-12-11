# 건설 비용 처리의 현재 Player 선택 — E1925

`RawConstructionPlace.bindCurrentPlayers(getter)`는 연결 시 Player를 읽지 않고, 비용 부족 처리 진입마다 현재 9개 Player 기록을 한 번 선택한다. 선택한 바이트는 비용 차감과 안내 처리 중 현재 base가 교체되더라도 해당 호출 끝까지 유지한다. 이름은 실제 안내 직전에 같은 선택 기록에서 읽으므로, 효과가 그 기록 내용을 바꿨다면 바뀐 내용이 반영된다. 기존 고정 Player와 독립 값형 경로는 그대로다.

조회기 누락·중복을 결합 시 거부하고 조회 결과의 실제 9×0xb4 크기는 선택 시 검사한다. C++ `ConstructionPlace_CurrentBaseAndSelectedRecordPreserveOriginalChargeOrder`와 같은 입력으로 SP 처리 중 base와 이름을 교체해 선택 횟수·이름·각 base의 표시 비트를 대조했다. 아직 이 조회기를 장기 Native 본체에 연결한 것은 아니다.

## 검증

- C++ 동일 사례 1/1, 웹 Node 26·22 각각 건설 배치 8/8 통과. 원본 10.78의 1,778행과 기존 typed·wire 경로 검사도 포함한다.
- 양쪽 lint·운영 빌드·대응표/공유 경계 검사와 번들 바이트 일치·기존 건설 바인딩·Native 저장소 집중 13/13이 통과했다.
- Electron Node 26 전체 3,206/3,206, 실패·취소·건너뜀·todo 0, 533,574ms(`webpj/extracted/elecpj-e1925-full.log`, Git 제외).
- 간헐천 범위의 현재 Player·선택 record와 World 없는 Native 본체는 후속 단위에 남는다.
