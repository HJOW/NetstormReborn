# E1847 제품 Native 기본값 켜기 — 직렬화 전역 결선과 전체 회귀

2026-12-09, HJOW-Athlon. 제품 Native를 기본값으로 켰다(`nativeClientDevices` 기본 `false`→`true`; LAN 미제공이면 typed 그대로라 웹 단독 경로는 그대로다). 기본값 전환에서 드러난 실제 제품 버그 1건(직렬화 전역 미결선)을 고치고, typed 기대 검사 3건을 명시 플래그로 고정했으며, 대응표·번들을 갱신한 뒤 Electron·웹 Node26·Node22 전체 회귀를 모두 통과했다. 직전 단위는 [E1846 최종 위임](docs/elecpj-final-delegation-1846-20261209.md)이다.

## 구현과 범위

- `webpj/www/netstorm.js` — `nativeClientDevices` 기본값을 켰다. `_initializeClientWorldStorage`에서 Native 설치 직후 같은 Template 저장소의 실제 직렬화 전역을 묶는다(`bindSerializationGlobals(app._clientTemplates.serializationGlobals)`). 일반 World 첫 대여(`acquire`)의 공통 삭제 진단이 같은 로딩 깊이 owner를 읽기 때문이다. typed 저장소는 지역 값을 그대로 쓴다.
- typed 기대 검사 3건을 명시 `false`로 고정했다(`client-campaign-transport` typed 미합성, Login·gameplay typed 거부).
- 대응표: `client/ClientMain.cpp` 행 web 칸에 설치 3모듈(`raw-client-transmission`·`native-client-device-install`·`product-native-client-devices`)을 잇고 E1847 근거를 적었다(행 추가 없음, 기준선 단위 수 유지).
- 번들: `npm run build`로 웹 운영 번들을 다시 만들고 함께 커밋했다(6,071,304바이트).

## 검증

- 전환 직후 전체 Electron에서 실패 5건 → 실버그 1건(위 직렬화 결선)＋검사 4건(기본값 변경 반영)만 남고 나머지는 그대로 통과함을 확인했다.
- Electron 전체 2996/0, 웹 Node26 전체 7188/0, 웹 Node22(v22.23.3) 전체 7188/0.
- elecpj·웹 lint(변경 파일)·`port-map` 226행·`boundaries`(57파일·29곳) 통과. 경계는 throw 추가 없이 줄 번호 이동만 있어 `--write`로 갱신했다. 게임 창 실행은 없다.
- 정기 전체 회귀 차수를 갱신한다: Electron E1847·웹 Node26 E1847·Node22 E1847.

## 다음 단위

E1848 EL-9e1d MOD 전투(`ModLanBattle` 고정 구성/seed·입장 정책) → EL-9e1e 개발/배포 두 앱 시작. 실제 두 창 실물은 e에서 마감한다.
