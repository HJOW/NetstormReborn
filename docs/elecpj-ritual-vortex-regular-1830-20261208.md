# E1830 장기 기본 Regular — 의식·신전 8VT

2026-12-08, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3d1`을 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular` 중 의식 4VT(룬 `5075d8`·제단 `5076b8`·보호막 `507770`·다이스 `507950`)와 신전 4VT(`5196f0`·`5197a8`·`519860`·`519918`)를 공유 Storage에 연결했다. 전체 87VT 중 E1824~E1829에 이어 78VT가 끝났고 파생9VT·제품 활성화는 남는다. 직전 단위는 [E1829 Dude·Wind](elecpj-dude-wind-regular-1829-20261208.md)이다.

## 구현과 범위

- 의식 장기 정기(`ritualRegular`) — 네 가상 표를 같은 장기 부모로 분배한다(CPP `RitualRegular`와 같은 순서).
  - `0x507770` 보호막 → 장기 `RawForcefieldRegular`(`Handle`). 같은 현재 사제 TYPE(`gameAux.priestType`)·진단과 실제 검색(`DaisDeletion.findTypeAtPoint`)·프레임 장치를 쓴다.
  - `0x5075d8` 룬 → `runRuneRegular`. 같은 소유자 다이스 검색(`#findOwnedDais`, 원문 `FindOwnedDaisIn`과 같은 반경·소유자 순서)·전체 진행(현재 Runtime `progress`)·룬 삭제(flags `0x48`)를 쓴다.
  - `0x507950` 다이스 → `runDaisHandle`. 저장 프레임과 가상 Count 조회 두 번을 원문 순서로 전달한다. `stage`는 `RawTempleRitual.stageFromCount`+`fortSaveVirtual.level`, `frame`은 장기 Frame 지정, `sacrificeAdvance`·`ritual`은 현재 Runtime, 나머지는 장기 Damageable 부모를 쓴다.
  - `0x5076b8` 제단 → `runAltarRegular`+장기 `AltarSacrificeState`. 다이스 조회(`DaisDeletion.findTypeAt`)·포획 사제(`CarrierPre.findContained`, kind 0은 wildcard와 다르다고 거부)·권한·동맹(Player 81DWORD 표)·해방/애니메이션 제거/이탈 프레임(현재 Runtime)·진행(장기 FrameAdvance)·지정·삭제·공유 예약(`ritualReservation`+Host 공유 부착)·난수(장기 게임 난수)·음향(장기 flare 장치)·Damageable을 쓴다.
  - 새 공개 연결 `bindRitualRuntime(runtime)` — 큰 진행·해방·애니메이션 제거·이탈·희생·의식 후단만 현재 Runtime으로 빌린다. 기존 약한 대여(`#bindFormRuntime`)를 재사용한다. 선택된 의식은 실제 전체 owner를 pin한 채 함수 사본으로 호출하며, 미연결·pin 누락·owner 반납·본문 미연결의 첫 오류 문구는 CPP `RitualCall`과 같다.
  - 제단 공유 예약은 `new RegularProcess` 확보 → `initializeDetached` → `host.addSharedRegular` 순서로 원문 new/placement-new/Attach를 잇는다. 중복 확보·누락 확보를 거부한다.
- 신전 장기 정기(`vortexRegular`) — 네 VT를 공통 `runVortexRegular` 한 본문에 분배한다(CPP `VortexRegular`와 같다).
  - 장기 `AssetRegularState`(`sharedFortMode`·`sharedAuthority`·`checkingForms`를 같은 장기 owner 주소로 빌리며 값 사본을 만들지 않음), `frame`·`advance`(장기 FrameAdvance)·`random`(장기 게임 난수) 장치, `ascendTick`·`countForeignOwnedIslands`·`playerLeavingNotice`·WORD 저장(+지정 TYPE 표면 통지)·`suppressLeaveRequest`(`links.mission`)·`islandNumber`·`requestLeave`·`descend` 훅, 나머지는 장기 Damageable 부모를 쓴다.
  - 새 공개 연결 `bindVortexDevices(devices)` — 실제 현재 Construction 장치(상승·섬 순회·지역 조회)만 결합한다. `bindVortexRuntime(runtime)` — 큰 이탈/Descend 후단만 현재 Runtime으로 빌린다. 문구는 CPP와 같다.
  - 제단 자동 해방의 동맹 조회는 `bindPlayerRecords`에 함께 묶은 81DWORD 표에서 읽는다(CPP `ClientPlayerRecords.Alliances`와 같은 위치). 웹 기존 호출(기록만)은 그대로 동작한다.
- 미이식 파생 9VT는 `World없는현재VT의전용Regular몸체미설치`를 유지한다.

## C++ 공개 관측

`elecpj/tools/ritual-vortex-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private 분배를 실행한다. 제품에 관측 전용 접근자를 넣지 않았다. 새 관측은 `elecpj/tests/fixtures/ritual-vortex-regular-cpp-20261208.tsv` 94행과 옆 JSON이다. 입력 문법은 `b/w/d`(슬롯 BYTE/WORD/DWORD)·`a`(권한)에 `f`(포함 Form TYPE=origOwner)·`e`(다이스 자산 프레임/owner)·`g`(사제 자산)·`l`(동맹[idx])·`m`(ownerMode.fort)·`n`(links.mission)을 더했다. bind 칸은 의식 행 `ritual+flare`, 신전 행 `vdev+vortex`다. 행 끝 칸은 실행 사건과 인접 사건의 Regular, 현재 슬롯, 공통 깊이, 남은 SID, Kernel 개수, 같은 게임 난수의 다음 값이다.

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| 보호막 | 6 | 사건 1·2(사제 유무)·0·99 |
| 룬 | 10 | 0x304(다이스 없음/있음/다른 owner)·그 밖 사건·대여 5종 |
| 다이스 | 18 | 0x305 프레임 6종·0x306·0x307·그 밖 사건·대여 변형 |
| 제단 | 21 | 방향 프레임 20/22·21(권한·포획·동맹·해방)·23·24(다이스 유무·해방)·대여·음향 변형 |
| 신전 | 35+9 | 4VT × 사건 0/1/2/3/4·WORD·억제·대여·장치 변형, 나머지 3VT 진입·핵심 |

예외 유무·문구·효과 순서·raw 슬롯·살아 있는 Regular 비트·남은 SID·Kernel 개수·난수 다음 값이 CPP와 모두 같다. 허용한 차이는 공유 모듈의 표기뿐이다: 공통 후처리 미복원 오류의 공백(`squid-postpop.js`, E1827과 같은 허용).

```powershell
cmake -S elecpj/tools/ritual-vortex-regular-oracle -B extracted/elecpj/ritual-vortex-regular-e1830 -A x64
cmake --build extracted/elecpj/ritual-vortex-regular-e1830 --config Release
node elecpj/tools/ritual-vortex-regular-oracle.mjs extracted/elecpj/ritual-vortex-regular-e1830/Release/ritual-vortex-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/ritual-vortex-regular.test.mjs
```

## 검증

- 새 집중 검사 95/95(관측 94행 + fixture SHA/8개 VT 확인 1).
- 변형 확인은 후속 단위에서 합산한다(E1829와 같은 운용). 이번 단위에서는 RitualCall pin/owner 문구의 "Runtime" 누락 2건과 테스트 island/descend 구분자(`:`) 4건을 관측 대조로 교정했다.
- 웹·Electron lint와 빌드(웹 번들 재생성·Electron 번들), 대응표(Electron 226행 원천 일치)·경계(57파일/직접 throw 29곳/15파일)를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 정기 전체 회귀는 Electron E1831·웹 Node26 E1832·Node22 E1832다. 게임 창 실행은 없다.
- 연관 963+95건(기존 7종 Regular + 신규)을 통과했다.

## 다음 단위

남은 파생9VT는 Residence·Factory2VT·Player(c2c3d2, 합계4VT), 다리·Arc·Acid·Ice·Fence 5VT(c2c3e)다. 다음은 E1831 `c2c3d2`(Residence·Factory·Player)이다.
