# E1818 실제 장기 PostPop 실행기

2026-12-07. 같은 장기 Graph·Pool·장부·표시·공간과 현재 섬/다리/비용·자원 장치를 빌리는 공개 PostPop 실행기와 표면·연결·Frame·Owner·Pop·자원 후처리 분배를 연결했다. `SquidFrame.bindCurrentTypes`·`RawBuildingSpace.bindCurrentIslandType`와 Storage의 `postPop`·`bindSavedGame`·`surface`·`connections`·`building`·`pop`·`frame`·`owner`·`bindResourceDevices`·`bindBuriedResource`·`processes` 기본 공장/깊이 결선·`DefaultResourcePostPop`을 실제 C++ 라이브러리 관측 29행과 대조했다. E1819의 Damageable/Balloon/Fence 자산 pre·post·여섯 통지와 ProcessFormDispatch·Regular·현재 World·Client 3장치·Native 제품 최초 활성화는 후속이다.

## 구현과 범위

`SquidFrame.bindCurrentTypes`는 복사 사본 대신 현재 188칸 `types` 배열을 빌려 `storeLevel`에서 현재 `flags2`를 읽고, `RawBuildingSpace.bindCurrentIslandType`은 `usesNativePostPopDevices()`가 참일 때 `gameAux.terrainType`을 `hasIsland`에서 매번 다시 읽는다(독립 `webpj` 경로는 `buildingSpaceState.islandType` 그대로 보존).

`RawSurfaceStorage.postPop`은 장기 `graphRuntime`·`connections.connect`·`connections.islandPostPopPrefix`·`surface.prefix`와 Source 최초 188 비용의 지연 읽기 전용 view를 연결한다(E1816 `destroyDiagnostics`와 공용 `#loadedCostView`로 부분 `GameAssets` 조기 검증을 앞당기지 않음). `bindPostPopDevices`는 첫 World/`postPop` 이전에만 최초 등록을 허용하고 재결합 시 `bindDefaultPatchDevices`를 통해 `aiNotice`·`localOwner`·`recheckSelection`을 갱신한다. `bindChecking`은 `#refreshChecking()`을 통해 이미 구성된 `graphRuntime`·`building`·`factory`·`postPop`·`unpop`·`pop`에 현재 진단을 재연결한다.

`bindSavedGame`은 `islandPostPopState.sharedSavedGame` `{ value }` 소유자를 빌려 `H` 표면 칸의 3×3 받침 소유자 전파 억제를 결정하고, 일반 `acquire()`만 `islandPostPopState`를 `{1, false}`로 재초기화하며 `acquirePrepared()`는 보존한다. `processes` getter는 Native 전송 결합 시 `bindFormFactoryDefaults(() => this.factory, () => this.postPopState.depth)`를 연결해 장기 Regular 부착(`#allocateResourceRegular` / `#constructResourceRegular`)이 실제 Host와 공장을 사용하게 한다.

`#defaultResourcePostPop`은 현재 VT에 따라 `factoryPostPop`(`0x509148`/`0x509210`, 지연 `setFrame` 람다로 불필요한 `Display` 조기 조회 방지), `resourceCarrierPostPop` (`0x503d80`/`0x503e50`/`0x50e568`/`0x50a820`/`0x50a8e8`), `buriedPostPop` (`0x50a748`), `iceTower` (`0x50e888`), `#getResourceNugget()` (`0x50dc30`), `dudePostPop` (`0x508cc8` 재귀 `Frame.Set→Pop→Activate` 포함), `bombPostPop` (`0x502c38`/`0x502cf0`/`0x502db0`), `postPopBase` (재-Pop `0x50f540`), `resourceAssetPostPop` (`0x50da88`/`0x501ea0`/`0x50b570`/`0x50e668`/`0x50e738`), `forcefieldPostPop` (`0x507770`)을 실행한다. 미연결 Balloon(`0x5040c0`/`0x504198`)과 Fence(`0x509470`)는 E1819의 `CarrierPre`/`Damageable`/`RawSurfaceFence` 이식 전까지 명시 오류로 남긴다.

## CPP 관측

- CPP 제품 1448 `36f16c42a`, `cpppj/build/lib/Release/netstorm.lib` SHA `044c3cbcecfc51ffc2df78d7d94dac28bc6092a7e8cb6338ebc041af9cfa9347`.
- 공개 `RawSurfaceStorage`·`PostPop`·`BindSavedGame`·`Surface`·`Connections`·`Building`·`Frame`·`Owner`·`Pop`·`PopAsset`·`BindResourceDevices`·`BindBuriedResource`·`Processes`를 사용했다.
- 새 `postpop-storage-probe.cpp`·`postpop-storage-oracle.mjs`·`postpop-storage-oracle/CMakeLists.txt`와 `postpop-storage.test.mjs`, TSV/JSON 29행/5,980바이트. TSV SHA `815b25c51b0bc60614fed561f38ed55fd150566cd984ac2d4d82c2d960e6238a`, 실행 파일 SHA `259c4e6239d34da70a57a3e43202ed9e0a51c9102d942b89e08044293b4bc3d5`, 최종 출처 58개다.
- 실제 29행은 `postpop` 6행(정상 최초 비용·`noSource`·사후/대여 중 등록 거부·재결합·fresh/prepared), `surface` 6행(`H` 칸 `savedGame=false/true`·다리/섬 연결·`Frame` 현재 TYPE·`Building` 현재 섬 TYPE·`Pop` 전송), `resource` 17행(Carrier·Damageable·Bomb Gravity/Heal·Forcefield·Nugget·Dude·Buried·GrowingIce·Factory·Geyser·Generator·Decoration·Residence 재-Pop/최초 미연결·글로벌 누락 거부)을 다룬다.

## 검증

최종 반영 뒤:
- 집중 `elecpj/tests/postpop-storage.test.mjs`: Node 26 `2/2` (955.3852ms), Node 22 v22.23.5 `2/2` (1198.8359ms).
- 관련 `elecpj` 14파일 `25/25` (5.1914186초), 관련 `webpj` 14파일 `151/151` (30.9147463초).
- 양쪽 lint(`eslint . --max-warnings 0`): 통과.
- 양쪽 빌드: 웹 `5,981,480`바이트(한도 `9,900,000` 통과), Electron `elecpj/app/dist/netstorm-electron.bundle.js` `6,910,445`바이트(+ `build:host` `root-host.cjs`·`editor-host.cjs`·`options-host.cjs` 통과).
- 대응표/경계: 웹 `1,160`행 오류 0(`port 275, session 732, todo 0, partial 0`), Electron `226`행 원천 일치(`host 37, mp 89, edit 42, legacy 1, root 57 / skip 12, todo 60, port 114, partial 14, adapt 25, - 1`), 공유 경계 표지 `57`파일·직접 throw `29`곳/`15`파일.
- 다음 정기 전체 검사는 Electron E1819·웹 Node26 E1820·웹 Node22 E1824다.

## 다음 작업

다음 E1819는 `EL-9e1c3b3b2b1b3c2c2d1d4b` + `d2`(83개 VT 자산 `pre`/`post`/`notice`와 `Damageable`/`CarrierPre`/`BalloonBody`/`Fence`/`DaisDeletion`/`PriestPre`/`GeyserLifetime`/`RegionLifecycle` 연결)와 정기 Electron 전체 검사다. E1820은 `ProcessFormDispatch`(`d3`)와 정기 웹 Node26 전체 검사다. 원본/CD/다른 채팅 변경 보존·push 금지·공격/포획·희생·승리 제한을 유지한다.
