# E1832 장기 기본 Regular — 다리·방어 5VT

2026-12-08, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2c3e`를 완료했다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::HandleDefaultRegular` 중 다리 1VT(`5034c8`)·아크 1VT(`50e668`)·애시드 1VT(`50e738`)·아이스 1VT(`50e888`)·펜스 1VT(`509470`)를 공유 Storage에 연결했다. E1824~E1831에 이어 기본 Regular 87/87VT를 모두 닫았고 제품 활성화·현재 World 소비·writer·Client3장치는 남는다. 직전 단위는 [E1831 거주·Factory·Player](elecpj-residence-factory-player-regular-1831-20261208.md)이다.

## 구현과 범위

- 다리 장기 정기(`getBridgeEvents`) — `0x5034c8` 한 표를 장기 `RawBridgeEvents`에 잇는다(CPP `BridgeRegular`와 같은 순서).
  - 끝 칸 변환의 기존 본문과 현재 공통 장치(장기 이웃·공장·소유자/Pop·가상삭제)를 쓰며 실제 World 대여를 만들지 않는다. 권한(현재 boss)·디버그 유지·다리 TYPE은 살아 있는 상태에서 읽는다.
- 아크 장기 정기(`getArcSpire`) — `0x50e668` 한 표를 장기 `RawArcSpire`에 잇는다(CPP `ArcSpire`와 같은 순서).
  - 사거리/피해율(현재 TYPE)·검색(장기 `RawDaisDeletion.findTypeAt`)·공간 순회(장기 finder)·빔/피해(현재 큰 후단 `AttackCall`)·프레임 지정(장기 Frame)·피해(장기 Damageable 부모)를 쓴다. 동맹은 E1830에서 묶은 81DWORD 표를 빌리고 편집 모드는 장기 보상 장치를 읽는다. 새 바인딩 없이 E1829의 `bindAttackRuntime`과 E1830의 `bindPlayerRecords`(동맹)를 재사용한다.
- 애시드 장기 정기(`getAcidFence`) — `0x50e738` 한 표를 장기 `RawAcidFence`+`RawAcidZap`에 잇는다(CPP `AcidFence`와 같은 순서).
  - 같은 현재 친군사격(`missionSettings()[3]`)·권한·여섯 역할(장기 gameAux TYPE)·실제 검색·예약·송신·수신을 공유한다. Template owner는 E1831의 `bindPlayerRegularState`에서 읽는다. 예약/구성은 장기 `#reserveAttackReservation`(원문 new28+placement-new+Attach 순서)을 쓴다. 진단은 `Periodicharmer.cpp` 0x2fa~0x2fd와 같은 문구로 표시한다.
- 아이스 장기 정기(`iceTower.handle`) — `0x50e888` 한 표를 E1818에서 연결한 장기 `RawIceTower`에 분배한다. 미연결이던 분배만 추가했고 본문·훅은 그대로다.
- 펜스 장기 정기(`getFenceRegular`) — `0x509470` 한 표를 장기 `RawFenceRegular`에 잇는다(CPP `FenceRegular`와 같은 순서).
  - 이웃/표식 삭제/연결선/연결 수(E1818 장기 펜스 몸체)·예약(장기 자원 예약)·수명 갱신(장기 `FenceLifetime`)·재생성(장기 `FenceRebuild`)·피해(장기 Damageable 부모)를 쓴다. Host 재진입도 같은 전처리로 처리한다.
- 미이식 파생 VT는 없다. `World없는현재VT의전용Regular몸체미설치`는 미지 VT 전용으로 남는다.

## C++ 공개 관측

`elecpj/tools/bridge-defense-regular-probe.cpp`는 E1819 `DeletionProbeScene`을 재사용하고 공개 `RegularProcess::RunFrame()`으로 장기 Host의 private 분배를 실행한다. 제품에 관측 전용 접근자를 넣지 않았다. 새 관측은 `elecpj/tests/fixtures/bridge-defense-regular-cpp-20261208.tsv` 26행과 옆 JSON이다. 입력 문법은 `b/w/d`(슬롯 BYTE/WORD/DWORD)·`a`(현재 권한 boss)이며, bind 칸은 `-`(고정 묶음: 공격 Runtime+Player 전역 결합)이다. 행 끝 칸은 E1830 형식(실행 사건과 인접 사건의 Regular, 현재 슬롯, 공통 깊이, 남은 SID, Kernel 개수, 같은 게임 난수의 다음 값)이다. 다리·방어 5VT 부모는 실제 게임처럼 관측 전 `PopAsset(100,100,0)`으로 등록한다(E1831과 같은 이유).

| 관측 | 행 | 비교 내용 |
| --- | ---: | --- |
| 다리 | 4 | 파괴(권한 on/off)·낙하·그 밖 사건 |
| 아크 | 6 | 사건 0(횟수 0/1·중지 비트)·1(프레임/초과)·그 밖 사건 |
| 애시드 | 5 | 사건 0(횟수 무관·중지 비트)·1(프레임/초과)·그 밖 사건 |
| 아이스 | 5 | 성장 외 사건·성장(미성숙/성숙·권한/중지 비트) |
| 펜스 | 6 | 사건 0(방향 프레임·연결)·1(수명)·2(재생성)·3(NaN)·그 밖 사건·중지 비트 |

예외 유무·문구·효과 순서·raw 슬롯·살아 있는 Regular 비트·남은 SID·Kernel 개수·난수 다음 값이 CPP와 모두 같다. 허용한 차이는 공유 모듈의 표기뿐이다: 공통 후처리 미복원 오류의 공백(`squid-postpop.js`, E1827과 같은 허용).

```powershell
cmake -S elecpj/tools/bridge-defense-regular-oracle -B extracted/elecpj/bridge-defense-e1832 -A x64
cmake --build extracted/elecpj/bridge-defense-e1832 --config Release
node elecpj/tools/bridge-defense-regular-oracle.mjs extracted/elecpj/bridge-defense-e1832/Release/bridge-defense-regular-oracle.exe 새관측.tsv
node --test elecpj/tests/bridge-defense-regular.test.mjs
```

## 검증

- 새 집중 검사 27/27(관측 26행 + fixture SHA/5개 VT 확인 1).
- 이번 단위에서는 관측 대조로 두 가지를 교정했다. 애시드 5행 전부의 CPP 오류(프로브가 `BindPlayerRegularState`를 묶지 않아 편집/로컬 owner 미연결) — 프로브에 battleOwner·templateOwner 1인 전역 결합을 추가했다. 반환 0의 Regular kill(`runRegular`가 0을 끝으로 보고 Host가 프로세스·폼을 거두며 `destroying regularProcessType`을 남김) — 웹·CPP가 같은 공유 Host 코드로 일치함을 확인했다.
- 웹·Electron lint와 빌드(웹 번들 재생성·Electron 번들), 대응표(Electron 226행 원천 일치)·경계(57파일/직접 throw 29곳/15파일)를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 게임 창 실행은 없다.
- 연관 1103+27건(기존 8종 Regular + 신규)을 통과했다.
- 정기 전체 회귀는 E1832 단위와 함께 수행한다: Electron E1831(기본 Regular 완성 뒤 첫 정기)·웹 Node26 E1832·Node22 E1832. 결과는 LEFT_JOBS.webpj.md 0.1절 표에 기록한다.

## 다음 단위

기본 Regular 87/87VT 완성. 다음은 `c2c4a`·`c2c4b` 현재 World 소비(CPP `RawSurfaceWorld.cpp` `BindRuntime` Native 대여15종 결선)이며, 전자 E1831·웹 Node26 E1832 전체 회귀를 먼저 닫는다.
