# E1826 장기 기본 Regular — 시각 효과 6VT

2026-12-08, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3b2`를 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular` 중 플레어·마나 볼트·충돌·썬 디스크·장식/가장자리 팜(2VT) 6개 현재 VT를 공유 Storage에 연결했다. 전체 87VT 중 E1824(32VT)·E1825(6VT)에 이어 44VT가 끝났고 파생43VT·제품 활성화는 남는다. 직전 단위는 [E1825 자원·버스트](elecpj-resource-regular-1825-20261208.md)다.

## 구현과 범위

| 현재 VT | 클래스 | 연결한 장기 본문과 새 공개 연결 |
| --- | --- | --- |
| `5096a0` | 플레어(45a250) | `flare` getter — 현재 Kernel 개수·`createAsset`·SHP 기준점·`popAsset`·Regular 확보/부착·`frame.set`·표시·삭제, 같은 게임 난수는 자원 장치. `bindFlareDevices({ suppression: {value}, sound })`로 억제 시각과 위치 음향을 첫 효과 전에 한 번 결합 |
| `509810` | 마나 볼트(45a8e0) | `manaRegular`/`manaArrival`/`manaState` getter — 같은 대상 검색·Frame·Unpop/Pop·삭제, 프레임 0 SHP 진단. `bindManaDevices({ camera, sound })`의 camera는 현재 `CameraView` |
| `509758` | 충돌(45a6e0) | `RawGunImpact.handleIn` — 현재 TYPE 글자 구간·현재 가상 삭제 |
| `50b570` | 썬 디스크(469540) | `RawDiscRegular.handleIn`(Native 산술) — 현재 TYPE의 프레임 수/방향 수 |
| `50a820`·`50a8e8` | 장식·가장자리 팜(462420) | `runDecorationRegular` — 실제 Reward 최대 HP, 선택된 가상98은 `bindDamageableRuntime(runtime)`로 빌린 전체 owner를 보유한 채 호출, 서버 권한은 호출 시점의 현재 값 |

- 모두 `#handleDefaultRegular`가 현재 슬롯의 VT 4바이트로 선택하며 일반 웹·typed World의 처리기 선택은 바꾸지 않았다. 미이식 파생은 `World없는현재VT의전용Regular몸체미설치`를 유지한다.
- 마나 볼트의 도착 본문(`manaArrival`)은 주기 본문이 대상 검색(`target`)에 쓰므로 함께 구성한다. `arrive`의 Regular 확보/부착(`reserveRegular`·`addRegular`)과 플레어의 `spawnDirection`용 `sourceHotspot`·Kernel 상한(30000)은 이 VT들의 Regular가 호출하지 않는 후속 소비자(경로 도착·주문)의 몫이라 이번 관측으로는 닿지 않는다(변형 확인에서 미검출, 동등/미도달로 분류).
- `bindDamageableRuntime`은 기존 약한 대여 장치(`#bindFormRuntime`)를 재사용해 중복 대여를 거부하고 반환 release는 자기 대여만 푼다. 미연결/pin 누락/owner 반납은 CPP와 같은 문구의 첫 오류다.

## C++ 공개 관측

`elecpj/tools/visual-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private 분배를 실행한다. 제품에 관측 전용 접근자를 넣지 않았다. 새 관측은 `elecpj/tests/fixtures/visual-regular-cpp-20261208.tsv` 163행과 옆 JSON이다. 행 끝 칸은 실행 사건과 인접 사건(0~3)의 Regular, 직후 확보되는 SID(후속 플레어)의 Regular, 슬롯, 공통 깊이, Kernel 개수, 같은 게임 난수의 다음 값이며, 해제된 부모의 조회 실패도 첫 오류로 기록한다.

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| 플레어 | 42 | 방향 A/B 첫 프레임에서 단계 0/1/절반/마지막 전/끝/초과·음수, 사건 0~3(후속 플레어 생성), 방향 B 절반의 소리, 소리 장치 미연결, NaN payload, 잘못된 프레임 |
| 마나 볼트 | 17 | 첫 단계 소리·사건0/2 간격·사건1의 대상 없음/있음(WORD 0/1/5)/다른 소유자, 카메라·음향 미연결 |
| 충돌 | 36 | 글자 0/1/2/15/16/99 × signed count 안/밖/음수 |
| 썬 디스크 | 10 | 현재 프레임/방향 수 modulo 경계·32비트 감김, NaN payload |
| 장식·가장자리 팜 | 58 | 사건0의 count 한계·HP 0/50/1,000,000·서버/비서버·피격 대여, 피해·건설·일반 사건, 대여 미연결/pin 누락/owner 반납(두 VT) |

예외 유무·문구·효과 순서·raw 슬롯·살아 있는 Regular 비트·Kernel 개수·난수 다음 값이 CPP와 모두 같다(허용한 문구 차이 없음).

```powershell
cmake -S elecpj/tools/visual-regular-oracle -B extracted/elecpj/visual-regular-e1826 -A x64
cmake --build extracted/elecpj/visual-regular-e1826 --config Release
node elecpj/tools/visual-regular-oracle.mjs extracted/elecpj/visual-regular-e1826/Release/visual-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/visual-regular.test.mjs
```

## 검증

- 새 집중 검사 164/164(관측 163행 + fixture SHA/6VT 확인 1). 연관 561/561(visual·resource·default Regular, 자산 삭제, 두 대응표, 웹 Storage·번들 신선도·분리).
- 변형 확인(실패한 검사 수): 충돌 본문을 payload 반환으로 36, 썬 디스크 Native 산술을 끄면 3, 장식 서버 권한을 항상 참으로 2, 피격 amount를 0으로 22, 마나 투영 x/y 교환 3, 역투영 월드 비트 교환 3, 플레어 Regular 확보를 실패로 3개가 실패했고 원복했다. 플레어 Regular 부착 시각(`setNextTime`)은 `attachRegular`가 이미 현재 시각을 쓰므로 동등 변형이다. 기준점·Kernel 상한·마나 도착 Regular 확보는 위 ‘미도달’ 항목이다.
- 첫 수집에서 두 가지를 교정했다: 좌표 0의 부모가 Unpop 발자국 범위 오류로 조기 종료돼(문구도 두 모듈이 다름) 기본 좌표를 실제 범위 안의 (100,100)으로 두었고, 해제된 부모의 `FindEvent` 실패가 관측 프로그램을 중단시켜 첫 오류로 기록하게 했다. 마나 카메라의 대상 행에서 웹 장면이 대상을 만들지 않던 시험 결함도 고쳤다(제품 코드 아님).
- 웹·Electron lint와 빌드(웹 6,019,801·Electron 6,948,766바이트), 대응표(웹 1,160행/Electron 226행 원천 일치)·경계(57파일/직접 throw 29곳/15파일)를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 정기 전체 회귀는 Electron·웹 Node26 E1828, Node22 E1832다. 게임 창 실행은 없다.

## 다음 단위

남은 파생43VT는 Carrier·Balloon·Priest·Bomb·Dude·Wind26, 의식·신전·Residence·Factory·Player12, 다리·Arc·Acid·Ice·Fence5다. 다음은 E1827 `c2c3c1`(Carrier6VT·Balloon·Priest 8VT)이다.
