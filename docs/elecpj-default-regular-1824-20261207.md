# E1824 장기 기본 Regular — 공통·Damageable·Sprite·Content 32VT

2026-12-07, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3`을 실제 현재 가상 표별로 나누고 첫 단위 `…c2c3a`를 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular`·`ResourceDamageableRegular`를 공유 Storage에 연결했다. 전체 87VT 중 이번 범위는 32VT이며 나머지 55VT와 제품 활성화는 남는다. 직전 단위는 [E1823 ContentForms](elecpj-content-forms-1823-20261207.md)다.

## 구현과 범위

- Native 장기 `processes`의 `bindLifecycleDefaults`는 이제 현재 부모 슬롯의 VT를 읽는 `#handleDefaultRegular`를 호출한다. 일반 웹·typed World의 기존 Runtime 처리기 선택은 바꾸지 않았다.
- 실제 `+5c=496e70`인 공통 16VT만 원문 payload를 반환한다. `+5c=44b900`인 Damageable 14VT는 현재 피해 사건 번호·건설 재시도 번호를 읽는 장기 부모를 실행한다. 사건 일치 순서도 피해→건설이다. 미이식 파생·미지 VT는 `World없는현재VT의전용Regular몸체미설치` 오류를 유지한다.
- 피해 사건은 이미 설치된 현재 Client 장치(`bindResourceDevices.damageableRegular`)를 호출한다. 건설 사건은 abstract 비트가 있을 때 실제 `RawContainedLookup.find`로 현재 전체 DWORD `constructionProcessType`을 조회하고, 살아 있는 같은 TYPE가 없으면 실제 `startConstruction`을 호출한다. 다른 사건의 원문 기본 반환이나 선택되지 않은 효과에 장치를 미리 요구하지 않는다.
- `GameAuxState`에 현재 `constructionRegularEvent`(PE `005326c4`, 초기6700)를 더했다. 기존 PE 검사의 각 필드 바이트 대조는 유지하고 필드 개수 기대를99→100으로 고쳤다.
- Sprite VT `50cc08`은 같은 Pool·현재 TYPE·장기 Frame의 `runSpriteRegular`를 실행한다. Content VT `512208`은 E1823의 같은 장기 `contentForms.damage`를 실행해 signed count와 실제 Unpop/재부착·Host 종료를 보존한다.
- E1820의 "기본 Regular 미연결" 단일 기대는 현재 VT `509aa0`에서 실제 사건1/payload0이 같은 Host의 Regular를 종료하는 검사로 바꿨다. 기존 fixture 바이트와 기존 fixture 메타데이터는 수정하지 않았다.

## C++ 공개 관측

`elecpj/tools/default-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 실제 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private Regular 분배를 실행한다. private 함수를 노출하거나 테스트 전용 성공값을 제품에 넣지 않았다. 원본 자산은 읽기 전용이며 게임 창은 열지 않는다.

새 관측은 `elecpj/tests/fixtures/default-regular-cpp-20261207.tsv` 94행과 옆 JSON이다. JSON은 실행 파일·DLL·실제 소스·원본 자산·TSV의 SHA-256을 기록한다.

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| 현재32VT, 일반 사건 | 32 | VT별 실제 본문·payload·효과·원시 슬롯·다음 시각/횟수 |
| 같은32VT, 피해 사건 | 32 | Damageable14개만 피해 장치 선택, 공통16개 비선택, Sprite/Content 전용 본문 |
| payload 비트 | 5 | 양·음의0 종료, 음수 유지, 무한대·NaN 재예약과 payload/시각 비트 |
| 사건·전역·조회·Host 관문 | 20 | 현재/이전 사건, 피해 우선, 장치 누락·효과 예외, abstract/일반 건설, 기존/죽은/전체 DWORD TYPE/순환 종속, 미래·void·dead·부착 후 VT 변경 |
| Content signed count | 3 | 0·`80000000`·`ffffffff`의 재부착 비선택 |
| 미지 VT | 2 | 첫 오류 뒤 기존 예약·raw 상태 보존 |

예외 유무·효과 문자열·raw 슬롯·실제 생존 Regular의 payload/count/time 비트를 비교하며, 장기 효과 누락·미지 VT는 예외 문자열도 같다. 종속 순환만 C++/웹의 기존 진단 문자열 차이를 허용한다. Kill 뒤 해제된 C++ 포인터를 읽지 않고 `FindEvent`로 살아 있는 프로세스만 조회한다.

```powershell
cmake -S elecpj/tools/default-regular-oracle -B extracted/elecpj/default-regular-e1824 -A x64
cmake --build extracted/elecpj/default-regular-e1824 --config Release
node elecpj/tools/default-regular-oracle.mjs extracted/elecpj/default-regular-e1824/Release/default-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/default-regular.test.mjs
```

## 검증

- 새 집중 검사95/95, 4.3219718초. 피해 분배를 payload 반환으로 바꾸면28개, construction TYPE를 BYTE로 자르면1개, Content 본문을 건너뛰면2개가 실패했고 원복 후 Electron 연관316/316, 16.5023046초가 통과했다. Content count의 signed 변환 제거는 하위 본문이 다시 signed로 읽어 관측상 같은 변형이므로 검출 근거에 합산하지 않았다.
- 첫 C++ 수집 과정에서 관측용 종속 Form의 VT가 없던 구성과, 누락 장치 장면의 별도 저장소에 표시 장치가 없던 구성을 고쳤다. 제품 본문은 이 관측 구성을 우회하지 않는다. 컴파일 단계에서 private `RunRegular`를 직접 호출하던 관측 초안은 실제 공개 `RegularProcess::RunFrame()` 호출로 고쳤다. 최초57행은 새 관측을94행으로 확장하기 전 중간 산출물이며 기존 fixture 변경은 없다.
- 웹 연관 첫539/540의 실패1은 위 PE 필드 개수 기대뿐이었다. 수정 후 해당13/13이 통과했다. Electron 연관 첫278/279의 실패1은 확장 중 읽은 새 fixture의57→94행 기대였으며 최종316개는 갱신된 자료로 통과했다.
- 정기 웹 전체 Node26 v26.13.0 **7,185/7,185**, 486.7436427초·Node22 v22.23.3 **7,185/7,185**, 541.5595082초가 순차 통과했다(각 실패/취소/미실행/todo0). Node22는 인계의 `C:\Program Files\nodejs22\node.exe`가 실제 v22.23.3이라 그 버전을 기록했다. Node22 새 집중 검사도95/95, 2.8954832초다.
- 양쪽 lint·빌드(웹6,010,744·Electron6,939,709바이트), 웹 대응표1,160행/오류0·Electron226행 원천 일치, 경계57파일/직접 throw29곳/15파일이 통과했다. 별도 번들 신선도1/1, 97.8316619초도 통과했고 전체 회귀에도 같은 검사가 포함된다. Electron 전체는 정기 E1825까지 반복하지 않았다.
- 새 수집·검사 소스와 TSV/JSON의 LF 속성을 `.gitattributes`에 고정했다. 수집/검사 소스의 실제 줄바꿈도 LF로 정규화하고 새 메타데이터를 재수집했으며 TSV94행 바이트는 이전 수집과 같았다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다.
- 다음 정기 차수는 Electron E1825·웹 Node26 E1828/Node22 E1832다. 게임 창·두 앱 LAN 전투는 이번 단위의 실행 범위가 아니다.

## 다음 단위

기본 Regular의 남은55VT는 자원·버스트/시각 효과12, Carrier·Balloon·Priest·Bomb·Dude·Wind26, 의식·신전·Residence·Factory·Player12, 다리·Arc·Acid·Ice·Fence5로 나눴다. 다음 E1825는 자원·버스트의 첫6VT(Geyser·Nugget·Buried·Heal/Meteor/Gravity) 장기 부모다. 그 뒤 현재 World 장기 부모(`…c2c4`), private writer 최초 결선(`…c2d`), Client 장기3장치(`…b1c`), Native Session/제품 활성화와 두 Ready로 이어진다. 두 앱 LAN 전투 완료로 세지 않는다.
