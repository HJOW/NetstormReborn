# 건설 장기 backing의 owner 정체성 — E1929

CPP `ClientConstructionGlobals::BindBacking`의 게임·SP·Player·옵션 소유자 확인을 `ClientConstructionBacking`으로 분리했다. 같은 실제 소유자는 재결합할 수 있고 다른 SP·Player 또는 해당 게임 객체에 속하지 않는 옵션은 기존 결합을 바꾸기 전에 거부한다. 결합 전 조회는 거부하며 결합은 Player 할당·SP 초기화·게임/CRT 난수 소비를 수행하지 않는다.

이 단계는 장기 본체 소유자가 사용할 backing의 준비다. 아직 제품 Client 또는 건설 본체에서 이 클래스를 생성하지 않으며, `Body` 단일 생성·재사용과 장기 전역/장치 결선은 후속 단위에 남는다.

## 검증

- C++ `ConstructionOwner_ReplenishBackingBeforeBodyRetainsIdentity` 1/1, Node 26 backing·Player·SP 관련 30/30, Node 22 backing 2/2 통과.
- 웹·Electron lint, 공유 경계·Electron 대응표 통과.
- 웹·Electron 빌드와 양쪽 대응표 통과. 새 모듈은 아직 제품에서 참조하지 않아 기존 번들 크기는 그대로다.
- 최초 웹 대응표 검사는 새 모듈 누락으로 실패했고, 실제 `ClientConstructionGlobals.cpp` 행에 대응을 등록한 뒤 재검사했다.
