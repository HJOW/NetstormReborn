# E1829 장기 기본 Regular — Dude·Wind 2VT

2026-12-08, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3c3`을 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular` 중 Dude(450fa0, `508cc8`)·Wind(45e8b0, `50a050`) 2개 현재 VT를 공유 Storage에 연결했다. 전체 87VT 중 E1824~E1828에 이어 70VT가 끝났고 파생17VT·제품 활성화는 남는다. 직전 단위는 [E1828 주문](elecpj-bomb-regular-1828-20261208.md)이다.

## 구현과 범위

- Dude 장기 정기(`DudeRegular().Handle`) — 같은 장기 Dude 상태(공급원 목록·순환·진단·공유 poll/path)·현재 이동 Runtime(`BindDudeRuntime`)·음향이 아닌 지면/task·거주 구역·난수 장부와 연결했다.
  - 새 공개 연결 `bindDudeRuntime(runtime)` — 진입점·이동·이동 종류만 현재 Runtime으로 빌린다. 기존 약한 대여(`#bindFormRuntime`)를 재사용해 중복 대여를 거부하고 반환 release는 자기 대여만 푼다. 선택된 이동은 실제 전체 owner를 pin한 채 함수 사본으로 호출하며, 미연결·pin 누락·owner 반납·본문 미연결의 첫 오류 문구는 CPP `DudeCall`과 같다.
  - `RawDudeRegular`에 장기 Native 분기를 추가했다. Native는 원문 위치에서만 현재 필드를 읽어 SID/타입 범위 검사를 생략하고, 물리 live 뷰에 WORD/task를 쓴다. 난수 0범위는 한 번 소비 뒤 진단하고, 공급원은 실제 Storage/IDIV·SID 물리 범위를 쓴다. 공유 poll/path(`DamageRegularEvent`·`DudePathType`)는 매 호출 현재 값을 읽는다. typed 경로(단독 미션·기존 시험)는 그대로 유지한다.
  - 장기 부모/작업기(`DudeBehavior`·`DudeTask`)는 같은 지도/Host/시각/WORD를 공유한다. `DudeAssert`는 원문 식·파일·행으로 장기 공통 진단에 보고한다. `SetDudeWord`는 실제 4ac220처럼 현재 슬롯에 직접 쓰고 다리면 표면 통지를 한다.
- Wind 장기 정기(`WindFlyer().Handle`) — 같은 장기 풀·시각·권한·음향 장부(`BindAttackSound`·`BindAttackRuntime`)와 현재 큰 후단을 연결했다.
  - 새 공개 연결 `bindAttackRuntime(runtime)`·`bindAttackSound(names, sound)` — 큰 표적/피해/빔/분해와 위치 소리만 현재 Runtime으로 빌린다. 이름표 정체성만 허용하고 재결합으로 현재 TYPE 토큰을 초기화하지 않는다. 미연결·pin·owner·본문 문구는 원문 `AttackCall`과 같다.
  - 장기 소리 장부는 같은 TYPE+1f0/현재 프레임 주소를 World 대여와 관계없이 유지한다. `AttackDamageRate`는 현재 source TYPE를 선택된 반환 지점에서 다시 읽는다(`useAirDamage`·`flags2 0x120000`·`airDamagePerSecond`·`damagePerSecond`).
  - `runCount`는 현재 프레임 코드 글자의 run 개수를 계산하고, 진단은 두 원문 줄(0xa4·0x19e)만 표시 후 계속한다. `damageable`은 장기 Damageable 부모, `destroy`는 가상 삭제, `sound`는 실제 위치 소리, `mayTarget`·`damage`는 현재 Runtime pin, `weaken`은 장기 DamageablePost를 쓴다.
- 미이식 파생 17VT는 `World없는현재VT의전용Regular몸체미설치`를 유지한다.

## C++ 공개 관측

`elecpj/tools/dude-wind-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private 분배를 실행한다. 제품에 관측 전용 접근자를 넣지 않았다. 새 관측은 `elecpj/tests/fixtures/dude-wind-regular-cpp-20261208.tsv` 111행과 옆 JSON이다. 입력 문법은 `b/w/d`(슬롯 BYTE/WORD/DWORD)·`a`(권한)에 `s`(표면 spot)·`f`(경로 contained Form)·`p`(공급자 index/count)·`r`(거주 구역)·`e`(Wind 피해자 수)를 더했다. bind 칸은 Dude·Attack·Sound 대여 상태(0 미결합·1 정상·2 pin 없음·3 pin 빈 값·4 본문 없음)다. 행 끝 칸은 실행 사건과 인접 사건의 Regular, 현재 슬롯, 공통 깊이, 남은 SID, Kernel 개수, 같은 게임 난수의 다음 값, 현재 공급자 index·개수·거주 구역 개수다.

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| Dude poll·free·마스크 | 4 | poll 6699·TYPE 71 변경·free·마스크 99 |
| Dude 사건 0x5101~0x5107 | 63 | 개수 0/1/4/5/10/11/100/101/0xffffffff, payload 1.0 |
| Dude 지면·경로·목록 | 8 | spot 0/6, 경로 유무, free, 거주 없음, 공급자 없음, provider 감김, Run 0, 미지 사건 |
| Dude 대여 | 4 | Dude 0/2/3/4 (정상·pin 없음·pin 빈 값·이동 본문 없음) |
| Wind 공격 | 16 | 개수 0/1/39/40/79/80/81/120, 피해자 0/2, boss true/false, period 오진단 |
| Wind Damageable·대여·소리 | 12 | 사건 1/99/6699/6700, Attack 0/2/3/4, 소리 미결합, TYPE 범위, free |
| 그 밖 | 4 | Wind free·TYPE 범위·free 비트 |

예외 유무·문구·효과 순서·raw 슬롯·살아 있는 Regular 비트·남은 SID·Kernel 개수·난수 다음 값·공급자/거주 개수가 CPP와 모두 같다.

```powershell
cmake -S elecpj/tools/dude-wind-regular-oracle -B extracted/elecpj/dude-wind-regular-e1829 -A x64
cmake --build extracted/elecpj/dude-wind-regular-e1829 --config Release
node elecpj/tools/dude-wind-regular-oracle.mjs extracted/elecpj/dude-wind-regular-e1829/Release/dude-wind-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/dude-wind-regular.test.mjs
```

## 검증

- 새 집중 검사 112/112(관측 111행 + fixture SHA/2개 VT 확인 1).
- 변형 확인은 후속 단위에서 합산한다. 이번 단위에서는 Dude WORD 물리 live 뷰 수정(`slot` 사본→`physical`)과 Wind 부모 뒤 미사용 SID 확보 순서(CPP probe와 같은 Regular 부착 뒤 확보)로 31건 Wind free/head 불일치를 교정했다.
- 웹·Electron lint와 빌드(웹 6,035,306·Electron 번들), 대응표(Electron 226행 원천 일치)·경계(57파일/직접 throw 29곳/15파일)를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 정기 전체 회귀는 Electron E1831·웹 Node26 E1832·Node22 E1832다. 게임 창 실행은 없다.

## 다음 단위

남은 파생17VT는 의식/신전·Residence·Factory·Player 12(c2c3d), 다리·Arc·Acid·Ice·Fence 5(c2c3e)다. 다음은 E1830 `c2c3d1`(의식 4VT·Vortex 4VT)이다.
