# 메타·Edit 대응표 여섯 행 정합(E2865)

EL-9-69·EL-8-07의 정적 판정을 완료했다. 이미 연결된 제품 함수와 현재 CPP 함수·기존 독립 관측/실제 취소 복귀 근거를 대조하고 대응표만 교정했다. 제품 소스·번들·기존 fixture·CPP 파일은 수정하지 않았고 새 게임 창도 실행하지 않았다.

| CPP 행 | 판정 |
| --- | --- |
| ClientMetaBattleObjects | E2656/E2658의 실제 Client/CS·같은 Pool/Factory·QA WORD·다리 NotifySurface·가상 Pop이 `client-meta-battle-add.js`에 있어 빈 todo를 port로 기록. base는 실제 마지막 CPP 커밋 `ae0e58b3a` |
| ClientMetaObjectInput | base가 현재 소스 blob `d305a6aa5`였음. 현재 helpWord 캐시/TYPE 이름·설명 토큰·화면/메뉴·조회/큐 결선을 대조하고 소스 커밋 `c551d159d`로 교정 |
| ClientMetaPointerInput | base가 현재 소스 blob `e8ed177c8`였음. 현재 포인터/사건 좌표·pick·모드/선택/항해·길게 누르기의 분할 구현과 대조, 커밋 `8b3b49574` |
| ClientMetaSpriteDraw | base `8577aa277`은 저장소에 없는 값. 현재 실제 SHP/CS Image/Rig·글꼴/팔레트 결선과 E2718/E2719/E2730 근거를 대조하고 소스 커밋 `be336598d` |
| NativeMetaSpriteDraw | base가 현재 소스 blob `d2c3afb5b`였음. 숨김/QA·동적 Image·배율/FST32·버전/설명·팔레트 재진입·좌석 순서와 기존 CPP25+2관측을 대조, 커밋 `be336598d` |
| UberEditor.inc | E2796의 개발/배포 영·한 실제 Cancel 복귀와 CP1479의 토큰0·LeaveBattle(2,2)를 대조해 base를 `452b8a9d`→`699a0c26d`로 갱신 |

첫 네 메타 입력/표시 행의 partial 상태와 남은 실제 장면 확인은 유지했다. ClientMetaBattleObjects의 함수 port가 별도 Rig/자연 메타 시작·두 PC 관측을 닫지 않는다. UberEditor도 partial이다. 특히 CP1479 이후의 현행 소스에는 CP1527 `ReadSaved`→`InspectSaved` 변경이 있어 이를 소비한 최신 base로 올리지 않았다. 그 기능은 EL-CP1527-1에 계속 미완료다.

각 base가 실제 commit 객체인지 확인했다. blob인 세 값은 현재 CPP 파일 blob과 정확히 같지만 커밋 출처로 쓸 수 없어 교정했다. 나머지 미등록 값은 현재 함수/기존 근거를 다시 대조했다. 이전 여섯 행과 교정 행·객체 종류/현재 CPP blob은 [집계](elecpj-port-map-corrections-2865-20261221.json)에 보존한다.

대응표228행은 port124/adapt42/partial47/todo0/skip14/제외1이며 mp91행은 port41/adapt5/partial45다. 원천 일치/분리 경계·관련23/23·Node22 host/map5/5·Electron lint가 통과했다. 로컬 원시는 `extracted/elecpj-port-map-2865/`·`port-map-2865-*`다. 처음 원천 검사 CLI를 저장소 루트의 잘못된 상대 경로로 호출한 뒤 올바른 elecpj 경로로 통과시켰다.

이 단위는 제품 변경 없는 판정1단위다. Electron1/3·Node26 2/4·Node22 5/8이며 다음 정기 전체는 비회귀2단위 뒤 Electron/Node26·3단위 뒤 Node22다. 다음은 CPP1522의 원격 내용물 삭제 지급 억제와 복구/방송 후속 반영이다.
