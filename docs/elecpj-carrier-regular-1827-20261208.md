# E1827 장기 기본 Regular — 운반 효과 8VT

2026-12-08, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3c1`을 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular` 중 Carrier 직접 6VT·클라우드 플로터(`504198`)·사제(`50f210`) 8개 현재 VT를 공유 Storage에 연결했다. 전체 87VT 중 E1824(32VT)·E1825(6VT)·E1826(6VT)에 이어 52VT가 끝났고 파생35VT·제품 활성화는 남는다. 직전 단위는 [E1826 시각 효과](elecpj-visual-regular-1826-20261208.md)다.

## 구현과 범위

| 현재 VT | 클래스 | 연결한 장기 본문과 새 공개 연결 |
| --- | --- | --- |
| `503d80`·`503e50`·`503f20`·`503ff0`·`5040c0`·`50e568` | Carrier 직접 6VT(42a750) | `#getCarrierRegular()` — 현재 TYPE/권한·`carrierPre.findContained`·공장 생성·공간 Pop·표시 갱신·Damageable 부모·위험 칸 판정, 공유 시전 시간 표, 내용물 미리보기 타이머 |
| `504198` | 클라우드 플로터(42af60) | `#balloonRegular` — 사건3은 현재 프레임 한 칸 진행, 다른 사건은 같은 Carrier 부모 |
| `50f210` | 사제(494580) | `#priestRegular` — 601 삭제 요청, 602~605는 고유 후단, 그 밖은 같은 Carrier 부모 |

- 새 공개 연결: `bindCarrierRuntime(runtime)`(큰 이동/회피/낙하/전용 소유자 후단)·`bindPriestRuntime(runtime)`(고유 602~605). 기존 약한 대여(`#bindFormRuntime`)를 재사용해 중복 대여를 거부하고 반환 release는 자기 대여만 푼다. 선택된 후단은 실제 전체 owner를 pin한 채 함수 사본으로 호출하며, 미연결·pin 누락·owner 반납·본문 누락의 첫 오류 문구는 CPP와 같다.
- 시전 시간 표(`#getBombCastTimes`)는 최초 자산 로딩의 `casttime`(TYPE+1b8)을 번호 70부터 한 번만 읽어 Session/World 교체에서도 같은 값을 쓰며, 이후 Bomb 단위(c2c3c2)가 같은 표를 재사용한다.
- 내용물 미리보기 타이머는 미부착 24바이트를 한 개만 확보하고(중복 확보 거부) 같은 Host의 `attach`로 부착한다. 만료 시 현재 가상 삭제와 머리 Form 진단(`Baseprocess.cpp` 0xa4)을 호출한다.
- `RawCarrierFalling.needsEscapeIn`(정적)을 추가해 Player 기록/훅 없이 현재 풀·TYPE·프레임·표면 머리만으로 같은 위험 칸 판정(4225b0)을 한다. 기존 인스턴스 메서드는 이를 호출하도록 줄였다(동작 동일).
- 사제 고유 후단·큰 이동/낙하는 현재 World의 몫이라 이번 단위에는 호출 계약만 두었고, 제품 World 결선은 후속 단위다. 미이식 파생 35VT는 `World없는현재VT의전용Regular몸체미설치`를 유지한다.

## C++ 공개 관측

`elecpj/tools/carrier-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private 분배를 실행한다. 제품에 관측 전용 접근자를 넣지 않았다. 새 관측은 `elecpj/tests/fixtures/carrier-regular-cpp-20261208.tsv` 195행과 옆 JSON이다. 입력 문법은 `b/w/d`(슬롯 BYTE/WORD/DWORD)·`a`(권한)에 `f`(내용물 Form 추가, 값 상위16=+12 WORD)·`e`(표면 위험 칸 객체)·`l`(사제 목록 등록)·`g`(사제 보호막)를 더했다. bind 칸은 Carrier/사제 대여 상태(0 미결합·1 정상·2 pin 없음·3 pin 빈 값·4 본문 없음), 경로 유무, 타이머 만료 관측(시각 +100 뒤 Kernel 한 프레임) 여부다. 행 끝 칸은 실행 사건과 인접 사건의 Regular, 직후 여섯 슬롯(내용물·표시 객체), 표면 머리, 공통 깊이, 남은 SID, Kernel 개수, 같은 게임 난수의 다음 값이다.

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| 시전 기한(0x493) | 26 | 내용물 없음/0/범위 밖/조건 불일치, 가장 짧은·긴 casttime 경계 횟수, 나머지 5VT |
| 교대 표시(0x491) | 57 | 조건 mask 0x20/1/둘, 허용·거부·범위 밖 종류, 횟수 홀짝·기한·payload(0/−0/−1/NaN)·좌표 clamp, 사제 소유자 지정, +12 WORD 상속, 대여 미결합/pin/본문, 타이머 만료(기한 3종·NaN) |
| 회피(0x492) | 22 | 권한·위험 프레임/안전 프레임/빈 표면·경로 유무·칸 범위·NaN 좌표·프레임 오류, 대여 상태 |
| 낙하(0x5105)·그 밖 | 27 | 개수 경계, 대여 상태, 사건 0/99/1168/1172/6699/6700/음수 |
| 클라우드 플로터 | 21 | 프레임 경계·감김 오류·NaN, 사건 0~4·0x491·0x493·6699, 회피/낙하 |
| 사제 | 42 | 601 개수 0/1/음수(목록 미등록/등록+보호막), 602~605 정상·대여 4종 상태·NaN, 그 밖 사건 10종, 낙하 |

예외 유무·문구·효과 순서·raw 슬롯·살아 있는 Regular 비트·남은 SID·Kernel 개수·난수 다음 값이 CPP와 모두 같다. 허용한 차이는 두 가지이며 모두 이 단위 밖 공유 모듈의 표기다: ① `squid-postpop.js`의 미복원 오류가 CPP와 공백만 다르다(`현재 가상 후처리 몸체 미복원`), ② 너겟 NaN 좌표 로그의 printf 표기(`-nan(ind)`)가 JS와 다르다(좌표 괄호만 같은 표식으로 맞춤).

```powershell
cmake -S elecpj/tools/carrier-regular-oracle -B extracted/elecpj/carrier-regular-e1827 -A x64
cmake --build extracted/elecpj/carrier-regular-e1827 --config Release
node elecpj/tools/carrier-regular-oracle.mjs extracted/elecpj/carrier-regular-e1827/Release/carrier-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/carrier-regular.test.mjs
```

## 검증

- 새 집중 검사 196/196(관측 195행 + fixture SHA/8VT 확인 1). 연관 794/794(carrier·visual·resource·default Regular, 자산 삭제, 두 대응표, 경계, 웹 Storage·Carrier·사제·벌룬·번들 신선도·분리).
- 변형 확인 40건 중 35건을 실패로 검출했다: 분배 제거/VT 집합 누락 4종, 대여 pin·소유자·본문 검사 제거 3종, 위험 칸 판정 반전/플래그/TYPE 비교, 기본 프레임 0, casttime ±1 어긋남·블록 번호, 생성/Pop/부착 flags 누락, setWord 상·하위 바이트, 이동/경로/회피/낙하 인자, Damageable 미위임, 타이머 기한/시각/TYPE, 사제 601 flags·고유 인자·pin 검사·오류 문구, 클라우드 프레임 delta/base 인자, Carrier 권한. 처음에는 casttime 이웃 어긋남과 setWord 상위 바이트가 살아남아 가장 짧은/긴 casttime 행과 +12 WORD 상속 행을 추가해 잡았다.
- 미검출 5건(표시 갱신·신전 소유자·만료 flags·머리 진단 줄·타이머 중복 확보)은 이 VT들의 Regular로 닿지 않거나 관측 장면에서 동등하다: 표시 갱신 제거(표시 억제 장면이라 효과 없음), 신전 `5196f0`의 전용 소유자(내용물 허용 종류가 아니라 닿지 않음), 만료 삭제 flags(관측되는 효과 동일), 머리 진단 줄 번호(만료 부모의 머리 Form이 타이머 자신이라 진단 미도달), 타이머 중복 확보 거부(앞 확보가 항상 소비되어 미도달).
- 웹·Electron lint와 빌드(웹 6,024,352·Electron 번들), 대응표(Electron 226행 원천 일치)·경계(57파일/직접 throw 29곳/15파일)를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 정기 전체 회귀는 Electron·웹 Node26 E1828, Node22 E1832다. 게임 창 실행은 없다.

## 다음 단위

남은 파생35VT는 Bomb 16(c2c3c2)·Dude/Wind 2(c2c3c3), 의식·신전·Residence·Factory·Player 12(c2c3d), 다리·Arc·Acid·Ice·Fence 5(c2c3e)다. 다음은 E1828 `c2c3c2`(Bomb 16VT)이며 정기 Electron·웹 Node26 전체 회귀가 같은 번호에 도래한다.
