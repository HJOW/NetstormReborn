# E1825 장기 기본 Regular — 자원·버스트 6VT

2026-12-08, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3b1`을 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular` 중 힐/미티어·그라비테이션·간헐천·너겟·오벨리스크 6개 현재 VT를 공유 Storage에 연결했다. 전체 87VT 중 공통·Damageable·Sprite·Content 32VT(E1824)와 이번 6VT를 합쳐 38VT가 끝났고 파생49VT·제품 활성화는 남는다. 직전 단위는 [E1824 기본 Regular](elecpj-default-regular-1824-20261207.md)다.

## 구현과 범위

| 현재 VT | 클래스 | 연결한 장기 본문 |
| --- | --- | --- |
| `502cf0`·`502db0` | 힐/미티어 | `handleHealBurstRegular` — 같은 Pool·Frame·Host, 표시 갱신은 현재 `display.update`, 소멸은 현재 `destroyAsset` |
| `502c38` | 그라비테이션 | `handleGravityBurstRegular` — 같은 장기 본문 |
| `50da88` | 간헐천 | `runNativeGeyserRegular` — 표시 갱신 뒤 비용 구간, 후행은 E1824의 현재 Damageable 부모 |
| `50dc30` | 너겟 | 장기 `RawNuggetRegular` — PostPop과 같은 확보 메모리, 현재 게임 난수·Frame·Pop/Unpop·권한 |
| `50a748` | 오벨리스크 | 장기 `RawBuriedRegular` — 최초 결합한 같은 게임 난수와 현재 TYPE/프레임 |

- 모두 `RawSurfaceStorage.#handleDefaultRegular`가 현재 슬롯의 VT 4바이트를 읽어 선택한다. 일반 웹·typed World의 Regular 처리기 선택은 바꾸지 않았다. 미이식 파생·미지 VT는 `World없는현재VT의전용Regular몸체미설치` 오류를 유지한다.
- 너겟 본문은 첫 사건에서 한 번만 구성한다(`#getResourceNuggetRegular`). 현재 A 구간 프레임 수 표는 저장소의 프레임 표가 바뀌지 않으므로 구성 때 한 번 모은다. 난수는 최초 결합한 자원 장치의 `random()`을 사건 때마다 읽으며 장치가 없으면 `장기너겟왕복의실제난수미연결`이다. 피해/건설 사건은 E1824의 `#resourceDamageableRegular`를 그대로 쓴다.
- 오벨리스크는 `bindBuriedResource`로 결합한 난수가 없으면 사건 번호와 무관하게 `오벨리스크의실제장기난수owner미결합`을 던진다(CPP `BuriedRegular()`의 첫 선택 관문과 같다). 이 상태에서 임의 payload 성공으로 대체하지 않는다.
- 같은 변경으로 이전 단위에서 남겨 둔 두 정리를 닫았다. ① `processFormDispatch` 머리 주석의 ‘Depend/Gump/Content 미등록 오류’ 문장을 현행화했다. ② Electron 대응표의 `RawSurfaceDepend`·`RawSurfaceGump`·`RawSurfaceContent` 3행은 각 C++ 파일의 모든 함수(Depend 4·Gump 4·Content 7)가 E1808·E1821~E1823에서 대조돼 있어 `partial`→`port`로 판정했다. 미선택 파생 수신자의 `현재 Depend 수신자의 실제 가상34 미연결` 오류는 CPP와 같고 Content 가상50 파생 수신자의 기본 Regular 몫은 `RawSurfaceStorage` 행(E1824·E1825)이 소유한다. 이로써 Electron 대응표는 port117·partial11이다(RawSurfaceStorage 포함 partial 11행은 후속 단위가 소유).

## C++ 공개 관측

`elecpj/tools/resource-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private 분배를 실행한다. 제품에 관측 전용 성공값이나 접근자를 넣지 않았다. 원본 자산은 읽기 전용이며 게임 창은 열지 않는다. 행마다 새 장면을 만들고 슬롯/spot/권한 입력(`b11=2;d36=5` 문법)을 Regular 부착 뒤에 쓴다(부착 관문이 죽은 부모를 거부한다).

새 관측은 `elecpj/tests/fixtures/resource-regular-cpp-20261208.tsv` 178행과 옆 JSON이다. 행의 마지막 칸은 실행 사건과 인접 사건(0~3)의 살아 있는 Regular(payload·count·time 비트), 현재 슬롯, 공통 깊이, **같은 게임 난수의 다음 값**이다.

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| 힐·미티어 | 26 | 현재 A 길이−1 경계(−1/0/+1)·signed 음수·프레임0/5·NaN payload·다른 사건 |
| 그라비테이션 | 25 | 같은 경계에 프레임 0/1/5/`ffffffff`(SHP 프레임 오류), 한계 이상의 0프레임 종료와 역방향 프레임 |
| 간헐천 | 83 | 비용 대비 100/80/75/60/50/30/0%·최대 WORD × 프레임 경계 10종, 일반·피해·건설 사건의 Damageable 분배 |
| 너겟 | 38 | count0 초기 지연, 끝점/중간 왕복·프레임 오류, 소멸, 낙하(count 1/9/10/11/100/101/음수·권한 없음·죽음·바닥/254 한계·NaN·지도 밖·지면 있음), 일반·피해·건설 사건 |
| 오벨리스크 | 12 | B 구간 나머지 8종(0/1/B/B+1…·음수)·사건1/5 payload·난수 owner 없음 2종 |

예외 유무·효과 순서·raw 슬롯·살아 있는 Regular 비트·난수 다음 값을 비교한다. 선택된 효과의 예외 문자열도 같으며, 지도 밖 낙하(`너겟 지면 조회…`)와 NaN 좌표 Unpop(`Unpop 지도 좌표 범위 오류`)만 두 모듈의 기존 진단 문구 차이를 허용하고 예외 발생 여부와 앞선 효과·상태는 같다.

```powershell
cmake -S elecpj/tools/resource-regular-oracle -B extracted/elecpj/resource-regular-e1825 -A x64
cmake --build extracted/elecpj/resource-regular-e1825 --config Release
node elecpj/tools/resource-regular-oracle.mjs extracted/elecpj/resource-regular-e1825/Release/resource-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/resource-regular.test.mjs
```

## 검증

- 새 집중 검사 179/179(fixture SHA/6VT 확인 포함), 5.7초. 같은 장면에서 default-regular 95/95도 통과했다.
- 변형 확인: 힐/미티어 분배를 한 표로 줄이면 14개, 너겟 A 구간 표를 B로 바꾸면 2개, 너겟 난수 범위를 +1하면 2개, 오벨리스크 난수 미결합 관문을 제거하면 2개, 그라비테이션을 힐 본문으로 바꾸면 6개, 너겟/간헐천의 Damageable 분배를 payload 반환으로 바꾸면 각 2개가 실패했고 원복 뒤 통과했다. 간헐천 표시 갱신 flags를 0으로 고정하는 변형은 실제 호출이 항상 0이라 관측상 같은 동등 변형이다(검출 근거에 합산하지 않음).
- 관측 장면 문제 두 건을 교정했다. 첫 수집에서 부모가 죽음 상태이면 Host 부착이 거부돼 입력 적용 순서를 부착 뒤로 옮겼고, 웹 장면의 SP 저장소가 C++의 `ClientSpGlobals`(첫 초기화 때 시각으로 같은 게임 난수를 재시드)와 달라 난수 다음 값이 어긋났던 것을 같은 `ClientSpGlobals`로 맞췄다(제품 코드 아님). 최초 관측 초안의 CRLF 소스는 LF로 정규화하고 TSV/JSON을 재수집했다(TSV 바이트 동일).
- 웹·Electron lint와 빌드(웹 번들·Electron 번들), 대응표(웹 1,160행/Electron 226행 원천 일치)·경계(57파일/직접 throw 29곳/15파일) 검사를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다.
- 정기 Electron 전체(E1825): 첫 실행은 2,060/2,089였고 실패 29건은 모두 전체 회귀 도중 같은 작업자가 Electron 번들을 다시 빌드해 `app/dist/editor-host.cjs`가 잠시 없던 `MODULE_NOT_FOUND`였다(제품 결함 아님, 정기 합산 제외). 번들을 건드리지 않고 재실행한 결과 **2,089/2,089**(TAP 보고 기준), 577.4084초, 실패·취소·미실행·todo 0이다. 다음 정기 차수는 Electron E1828·웹 Node26 E1828·Node22 E1832다. 게임 창·두 앱 LAN 전투는 이번 단위의 실행 범위가 아니다.

## 다음 단위

남은 파생49VT는 시각 효과6(Flare·Mana·Impact·Disc·Decoration/EdgeFarm), Carrier·Balloon·Priest·Bomb·Dude·Wind26, 의식·신전·Residence·Factory·Player12, 다리·Arc·Acid·Ice·Fence5다. 다음은 E1826 `c2c3b2`(시각6VT)이며 그 뒤 현재 World 장기 부모(`…c2c4`), private writer 최초 결선(`…c2d`), Client 장기3장치(`…b1c`), Native Session/제품 활성화와 두 Ready로 이어진다. 두 앱 LAN 전투 완료로 세지 않는다.
