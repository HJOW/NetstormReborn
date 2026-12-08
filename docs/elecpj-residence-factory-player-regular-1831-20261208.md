# E1831 장기 기본 Regular — 거주·Factory·Player 4VT

2026-12-08, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3d2`를 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular` 중 거주 1VT(`50f540`)·Factory 2VT(`509148`·`509210`)·Player 1VT(`50ee08`)를 공유 Storage에 연결했다. 전체 87VT 중 E1824~E1830에 이어 82VT가 끝났고 파생5VT·제품 활성화는 남는다. 직전 단위는 [E1830 의식·신전](elecpj-ritual-vortex-regular-1830-20261208.md)이다.

## 구현과 범위

- 거주 장기 정기(`residenceRegular`) — `0x50f540` 한 표를 `runResidenceRegular`+장기 Dude 부모에 잇는다(CPP `ResidenceRegular`와 같은 순서).
  - 난수(장기 게임 난수)·표면 통지(장기 Building)·프레임 지정(장기 Frame)·지면 조회(`rawPathSurfaceAt`, 장기 해시)·소유자 지정(장기 `setAssetOwner`)·원소(현재 TYPE `theme`)·테마 모드(현재 장치)·장식 TYPE(현재 지형 장치 `fringeType`)·조사 기록(장기 `#residenceMaximumScan`, CPP `gameAux_->ResidenceMaximumScan()` 0059a9e4 BSS0과 같은 Client 수명)·Fort Dude 생성(현재 Runtime)을 쓴다.
  - 새 공개 연결 `bindResidenceDevices(terrain, theme)` — 첫 메뉴 전 실제 현재 지형/테마 장치만 결합한다. `bindResidenceRuntime(runtime)` — Fort 전용 Dude 생성 효과(entrance·spawn·task)만 현재 World 수명으로 빌린다. 기존 약한 대여(`#bindFormRuntime`)를 재사용한다. 선택된 Dude 효과는 실제 전체 owner를 pin한 채 함수 사본으로 호출하며, 문구는 CPP `ResidenceCall`과 같다.
- Factory 장기 정기(`factoryRegular`) — 두 VT를 공통 `runFactoryRegular` 한 본문에 분배한다(CPP `FactoryRegular`와 같다).
  - 레벨(장기 가상 저장 `fortSaveVirtual.level`, 상위 3비트)·현재 TYPE 글자 구간(`frames[type].run('A'+level)`, 범위 밖은 CPP와 같은 문구)·난수(장기 게임 난수, 0범위는 원문 선행 `Next(1)` 소비 뒤 같은 문구로 거부)·프레임 지정/진행(장기 Frame/`RawFrameAdvance`)·업그레이드 그림/완료/플레어(현재 Runtime)·피해(장기 Damageable 부모)를 쓴다.
  - 새 공개 연결 `bindFactoryRegularRuntime(runtime)` — 현재 큰 후단 대여만 공개하며 난수/프레임/권한은 재설정하지 않는다. 문구는 CPP `FactoryCall`과 같다.
- Player 장기 정기(`playerRegular`) — `0x50ee08` 한 표를 같은 장기 현재 전역/Host에 잇는다(CPP `PlayerRegular`와 같은 순서).
  - 가상 표 검사·소유자/횟수 관문·진단(`assertDisplay` 0x41d)·로그(장기 `traceGraph` 29)·전투 모드(살아 있는 `ownerMode.battle`)·예약/구성(장기 `#playerRegularReservation`, 원문 new28+placement-new+Attach 순서)·Template owner pin/State OR 4/Notify(현재 Runtime)를 쓴다.
  - 새 공개 연결 `bindPlayerRegularState(state)` — 같은 Client의 현재 두 owner 주소만 결합한다. `bindPlayerRegularRuntime(runtime)` — 선택된 실제 Template 후단만 빌린다. 문구는 CPP와 같다.
- 미이식 파생 5VT는 `World없는현재VT의전용Regular몸체미설치`를 유지한다.

## C++ 공개 관측

`elecpj/tools/residence-factory-player-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private 분배를 실행한다. 제품에 관측 전용 접근자를 넣지 않았다. 새 관측은 `elecpj/tests/fixtures/residence-factory-player-regular-cpp-20261208.tsv` 44행과 옆 JSON이다. 입력 문법은 `b/w/d`(슬롯 BYTE/WORD/DWORD)·`a`(권한)에 `f`(포함 Form)·`m`(fort)·`n`(mission)·`o`(battle)·`p`(공급원 목록 개수)·`t`(신전 자산 0없음/1같은 owner/2다른 owner)를 더했다. bind 칸은 거주 행 `runtime+devices`, Factory 행 `runtime`, Player 행 `state+runtime`이다. 행 끝 칸은 E1830 형식(실행 사건과 인접 사건의 Regular, 현재 슬롯, 공통 깊이, 남은 SID, Kernel 개수, 같은 게임 난수의 다음 값)에 Template 첫 BYTE를 더했다. 거주·Factory 부모는 실제 게임처럼 관측 전 `PopAsset(100,100,0)`으로 등록한다(프레임 지정의 단계 재등록 경로를 실제와 같게 하기 위함, Player는 Pop 없이 실행한다).

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| 거주 | 12+3 | 사건 0(주민 토글·상위 nibble)·1(장식 조사·장치 미연결)·2(fort·공급원·Runtime·pin 변형)·3(지면 테마·같은/다른 owner 신전)·99 |
| Factory | 12+4 | 두 VT 진입, 사건 1·2(레벨 0/3)·3(count 0/1·Runtime 미연결)·4(count 0/1)·5(레벨 0/3)·99·pin 변형 |
| Player | 8+6 | 사건 0/1(count 0·owner 불일치·전투 on/off)·2(전투 on/off)·9·전역 미연결·Runtime 6종 변형 |

예외 유무·문구·효과 순서·raw 슬롯·살아 있는 Regular 비트·남은 SID·Kernel 개수·난수 다음 값·Template 첫 BYTE가 CPP와 모두 같다. 허용한 차이는 공유 모듈의 표기뿐이다: 공통 후처리 미복원 오류의 공백(`squid-postpop.js`, E1827과 같은 허용).

```powershell
cmake -S elecpj/tools/residence-factory-player-regular-oracle -B extracted/elecpj/residence-factory-player-e1831 -A x64
cmake --build extracted/elecpj/residence-factory-player-e1831 --config Release
node elecpj/tools/residence-factory-player-regular-oracle.mjs extracted/elecpj/residence-factory-player-e1831/Release/residence-factory-player-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/residence-factory-player-regular.test.mjs
```

## 검증

- 새 집중 검사 45/45(관측 44행 + fixture SHA/4개 VT 확인 1).
- 이번 단위에서는 관측 대조로 세 가지를 교정했다: 거주 부모의 프레임 지정이 단계 재등록(`flags|1`)으로 자원 후처리 throw에 걸려 관측 전 `PopAsset` 등록을 양쪽에 추가, Player 빈 Template span 행의 웹 추적 누락(`tplRead`), Player 빈 span 오류 문구의 공백 1칸.
- 웹·Electron lint와 빌드(웹 번들 재생성·Electron 번들), 대응표(Electron 226행 원천 일치)·경계(57파일/직접 throw 29곳/15파일)를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 정기 전체 회귀는 Electron E1831·웹 Node26 E1832·Node22 E1832다. 게임 창 실행은 없다.
- 연관 1058+45건(기존 7종 Regular + 신규)을 통과했다.

## 다음 단위

남은 파생5VT는 다리·Arc·Acid·Ice·Fence(c2c3e)다. 다음은 E1832 `c2c3e`(Bridge·Arc·Acid·Ice·Fence)이며, 정기 전체 회귀(Electron E1831·웹 Node26 E1832)도 같은 단위에서 수행한다.
