# 건설 Runtime의 현재 Player 지연 경로 — E1927

`RawCampaignConstructionBindings`가 `runtime.players` 조회기를 받으면 Player를 본체 생성 때 할당하거나 읽지 않는다. 건설 비용 처리와 Player Bounds, 로컬 간헐천의 각 실제 선택 지점이 같은 현재 조회기를 사용한다. 간헐천 반복에서 이미 선택한 레코드는 `playerBoundsRecord`로 전달하므로 지역 존재 검사 중 다른 Player base가 공개되어도 이번 Bounds는 이전에 고른 레코드를 유지한다. 조회기가 없는 독립 typed 경로는 종전 9기록 검증과 바인딩을 유지한다.

실제 건설 바인딩 통합 시험에서 선택 뒤 base 교체, 비용 처리 사이의 현재 이름·표시 비트 교체, 지연 구성과 잘못된 현재 물리 거부를 확인했다. 처음 비용 통합 검사에서 실제 장면이 권한 쪽이어서 누락된 안내 장치 오류가 났다. 원래 권한 분기에 맞춰 안내 수신자를 실제 관찰하고 좌표 0으로 원본의 취소 통지 생략 경로를 선택해 재검사했다.

이번 단위는 Runtime의 지연 Player 전달 결선이다. 검사에 사용한 통합 장면에는 기존 World가 있으며, 별도 World 없이 실제 Native 장기 본체를 만들고 반환 뒤 확정·통지하는 i3a2b2b의 나머지 완료 기준은 후속 단위에 남는다. 제품 Session/Client 장기 owner에도 아직 연결하지 않았다.

## 검증

- Node 26 건설·Bounds·간헐천 관련 45/45 통과 후 비용 통합 사례 추가 집중 3/3, Node 22 건설 바인딩 13/13 통과. 기존 typed 받침 확정·간헐천·wire 경로도 포함한다.
- 양쪽 lint·운영 빌드·대응표·공유 경계와 웹 번들 바이트 일치 1/1 통과.
- Electron 재접속 집중 20/20, 실패·취소·건너뜀·todo 0, 75,279ms(`webpj/extracted/elecpj-e1927-reconnect.log`, Git 제외).
