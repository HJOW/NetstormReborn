# E1837 Native Session 결선 — 경로 헤더·spawns·정기·Meltdown 방송

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b2a~d`를 닫았다. C++ 제품1456(`d00b85970`)의 Native Session 분기 4곳을 웹에 이었다: 경로 송신 헤더(`RawCampaignSession.cpp` 3970~3973), 소환 spawns 공유(`RawCampaignDevastation.inc` 62), 주문 정기 본문 공유(`RawCampaignDevastation.inc` 143), Meltdown 방송(`RawCampaignMeltdown.inc` 8~12). 직전 단위는 [E1836 Client 장기3장치](docs/elecpj-client-transmission-1836-20261209.md)이다.

## 구현과 범위

- 저장소 추가 3종 (`raw-surface-storage.js`).
  - `bombSpawns()` — 최초 자산 로드의 signed spawns를 같은 Int32Array에 한 번 채워 Session별 사본을 만들지 않는다(CPP `RawSurfaceStorage::BombSpawns` 53~64행과 같은 범위·문구·지연 로드).
  - `broadcastAssetPacket(packet)` — 같은 호출별 mutable 버퍼를 현재 Native 방송 장치에 직접 넘긴다(CPP `BroadcastAssetPacket` 136~137행과 같은 문구).
  - `get bombRegular()` — Native Session이 같은 장기 주문 본문을 빌린다(CPP session 143행 `devastationRegular=&world.Storage()->BombRegular()` 대응).
- 세션 Native 분기 4곳 (typed 경로는 그대로).
  - `bindPathTransmission` — Native면 길이 검사 뒤 `broadcastProcessForm(length)`으로 같은 writer 예약을 대상별 observer에 한 번 보낸다(CPP 3971~3972행; 기존 `services.pathPacket` 분기는 typed 전용으로 유지).
  - `bindSummons` — Native면 `windSpellCounts`에 장기 `bombSpawns()`를 빌린다(CPP 62행; typed 자산 표 채우기는 그대로).
  - `bindRegular` — Native면 세션 지역 정기 대신 `storage.bombRegular`를 두고 끝낸다(CPP 143행; typed 지역 본문·검색·방송 효과는 그대로).
  - Meltdown `broadcast` — Native면 `storage.broadcastAssetPacket(packet)`으로 넘기고 끝낸다(CPP 8~9행; typed `FinalizePacket`·길이 확정·`tables.broadcast`는 그대로).
  - `prepareDevastation` — Native면 `devastationRegularState.boss/localOwner` 쓰기를 건너뛴다(장기 본문이 같은 현재 주소를 직접 읽기 때문, CPP 36~37행). `devastationBlastState.alliances`는 양쪽 모두 둔다.

## 검증

- 새 집중 검사 8건(신규 2파일) 통과.
  - `native-session-storage.test.mjs` 4건: 공유 spawns 동일성·값 일치·typed 거부, 방송 장치 직접 전달·미연결 거부, `bombRegular` 동일 객체·typed 거부.
  - `native-session-binds.test.mjs` 4건: 실제 Native 세션 장면(기본 37연결+WorldInstall+AI/건물+전체 Motion)에서 경로 헤더 설치, spawns 공유(`windSpellCounts === bombSpawns()`), `devastationRegular === storage.bombRegular`, Meltdown 방송의 장기 방송 장치 직접 전달.
- 기존 typed 경로는 그대로임을 연관 77건으로 확인했다(파괴 주문·모션·모션 바인딩·세션 runtime·표면 저장소·세션 전송·Native 전송·주문 상태).
- 웹 lint와 양쪽 빌드(웹 번들 재생성·Electron 번들), 대응표(Electron 226행 원천 일치)·경계를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다.

## 다음 단위

`EL-9e1c3b3b2b3a1·a2·b` 제품 최초 설치·guard/실제7Ah → 전체 지연 TCP Login/이전 World·두 Ready(`EL-9e1c3b3b`·`EL-9e1c3c`).
