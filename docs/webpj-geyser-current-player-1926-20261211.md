# 간헐천 범위의 현재 Player와 선택 레코드 — E1926

`RawPlayerGeyserBounds`에 Player를 아직 할당하지 않은 장기 수명의 지연 구성과 `bindCurrentPlayers`를 추가했다. `bounds`는 호출할 때 현재 9개 기록을 한 번 선택하고, `boundsRecord`는 호출자가 앞서 고른 0xb4바이트 레코드를 그대로 사용한다. 진단 콜백이 현재 base를 교체해도 이번 호출은 처음 선택한 레코드를 유지하며, 그 레코드의 지역 필드가 바뀌면 진단 후 바뀐 내용을 읽는다.

기존 고정 Player 입력은 생성 시와 같이 검증한다. 지연 구성은 생성·조회기 결합 때 Player를 읽지 않고 실제 선택할 때 물리 크기를 검증한다. 다음 단계에서 `RawLocalGeyser`의 `playerBoundsRecord`와 장기 Native 본체를 이 API에 연결해야 하므로 이 단위만으로 Native 재접속 복원이 끝난 것은 아니다.

## 검증

- 원본 10.78의 Bounds·지역 검색·배치 439행을 독립 입력, 현재 base 교체, Player 없는 지연 구성의 세 방식으로 재생했다. 진단 중 base와 선택 레코드 내용이 달라지는 C++ 사례도 별도 대조했다.
- C++ 관련 6/6, Node 26 간헐천·Bounds 관련 33/33, Node 22 Bounds 7/7, 기존 건설·바인딩·Native 저장소 20/20 통과.
- 양쪽 lint·운영 빌드·대응표/공유 경계 검사와 웹 Node 26 전체 7,294/7,294, 실패·취소·건너뜀·todo 0, 443,815ms 통과(`webpj/extracted/webpj-e1926-node26-full.log`, Git 제외). 전체 검사에 운영 번들 바이트 일치가 포함된다.
