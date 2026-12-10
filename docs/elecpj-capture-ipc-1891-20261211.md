# E1891 — 복구 캡처/refresh IPC와 빌드 신뢰 검증

2026-12-11, HJOW-Athlon. 선행 `9cd1df4bd`(E1890). `EL-9e3c1f`를 f1 메인/renderer 경계·f2 실제 전투 캡처·f3 LAN MOD 실행/오류 통지로 나눴다. 이 단위는 f1 완료이며 Node22 정기 전체를 통과했다. 원본/CD·기존 fixture·실제 사용자 Saved Games는 그대로다.

## 구현

renderer lease에 `setCapture`·`refresh`를 연결했다. 공급자는 Native guard/refresh 직전에 한 번만 읽고 NSLCAP01 값 바이트 또는 오류 문자열을 고정 IPC로 전달한다. main은 현재 빌드의 정적 검증기로 캡슐을 해독해 기존 `LanRecoverySession`의 실제 guard/refresh에 공급한다. guest 함수·Node 객체·경로를 IPC로 보내지 않는다. 공급자 예외·정적 검증 실패는 이전 캡슐로 대체하지 않으며 같은 저장 실패 진단과 정상 guard 취소를 남긴다. 빈 예외 메시지도 실패로 구별한다.

기존 Session의 guard/refresh 관문을 `guardReady`·`refreshReady`로 재사용해 stale/반납/진행 중 lease가 공급자를 다시 읽지 않게 했다. renderer의 캡처 콜백 재진입도 막고, 콜백 안에서 자기 lease를 반납했으면 파일을 열지 않는다. 사용/저장 뒤 `setCapture` 교체 거절과 각 binding/attempt의 자기 잠금 반납은 유지한다. 반납된 main lease 장부는 큰 고정 원문 사본을 해제하지만 자기 미완료 거래의 잠금은 기존 완료 관찰이 반납한다.

`readContext` IPC는 현재 전투 ID·불변 경로·MOD 구성 해시/seed/오류 사본·고정 시각 정책을 값으로 받아 기존 `ClientLanRecovery.readSaved`에 전달한다. renderer는 검증된 이미지 전에 캡슐도 해독한다. 고정 시각의 LanMods 읽기는 `modRecoveryForcedOff`로 거절한다. 실제 재접속 caller가 이 현재 전투 사본을 넘기는 결선은 f2/g 후속이다.

main/renderer 모두 `lan-recovery-validation.js`를 사용한다. webpack은 현재 CPP `assets/modding/v0/mod-api.js`·`mod-math.js`의 같은 문자열과 기존 웹 의존성 Acorn 분석기를 동봉한다. `readModPackage`로 정적 재검증하고 정규화 바이트·런타임/구성 해시를 대조한다. 파일의 MOD 코드를 평가하거나 현재 설치 관리 목록을 다시 읽지 않는다. 새 런타임 다운로드/외부 접속은 없다.

## 검증

| 검사 | 결과 |
| --- | --- |
| 캡처/세션/메인 서비스 집중 | 21/21, 917.4258ms |
| 저장소/reader/preload/초기화/제품 삭제 연관 | 55/55, 17,089.0646ms |
| Electron lint·제품/host build | 통과, renderer7,507,830바이트 |
| 대응표/공유 경계 | 통과,226행·56파일·직접 throw28곳/14파일 |
| 실제 빌드 창 캡슐 왕복 | 아래 실물 결과 |
| 웹 Node22(v22.23.3) 정기 전체 | 7,209/7,209·669,286.8382ms·실패/취소/skip/todo0 |

집중 검사는 LanEmpty/LanMods 캡처의 실제 기록·현재 전투/경로 제한 읽기, Native 바이트·mtime 불변인 오류 refresh, 오류 목록 축소 거절, 공급자/빈 오류/신뢰 구성 충돌 때 파일 미생성, stale lease 공급자 미실행·콜백 중 반납/재진입 차단을 확인한다. 빌드된 CommonJS 신뢰 문자열은 CPP 두 파일과 바이트 일치한다. top-level `throw`가 있는 유효 MOD도 정적 검증·저장·읽기에 성공해 guest 실행이 없음을 확인했다.

실물은 `smoke-recovery-transaction.mjs`의 선택 캡슐 입력 경로로 확인했다. fixture는 이 단위가 `extracted/elecpj-mod-capture-1891.cap`에 배타 생성한538바이트이며 원본/기존 fixture를 덮지 않았다. 실제 제품 Client·복구 대리가 검증해 얻은 타입의 routes/frozen 사본으로 새 lease를 만들고 다시 저장/refresh했다.

- 결과 `extracted/elecpj-capture-runtime-1891/report.json`: Ordinary 저장/읽기/삭제와 LanMods 캡슐 왕복 통과. 전투 ID42·seed19·패키지1개·구성 SHA-256 `4c0eb9e41c331045a478d418649dbd631e51a330f36c9435126b9f841e0be369`·광고 경로 유지, 오류 `test.capture`만 추가, Native 바이트 불변·잠금 부재. 실제 OS 종료 코드0,434.2647ms. 페이지/콘솔 오류0·외부 HTTP(S)0·renderer process/require 미노출.
- GameWorld는 만들지 않은 파일 프로토콜 시험이다. 실제 전투의 routes/MOD/seed 공급자와 MOD 오류 통지를 이은 결과로 세지 않는다. 그 결선은 f2다.

웹 소스/번들은 이번 단위에서 바꾸지 않았다. 실제 창 뒤 Node22 전체 회귀를 순차 완료했으며 그동안 번들/제품 소스를 변경하지 않았다. 다음 Node22 정기는 E1899다. 다음은 f2에서 CPP `UberLan.inc:103~115`의 실제 전투 사본·seed 준비 관문·약한 오류 callback을 연결하는 것이다. 현재 `makeModLanBattleForRequest`의 새 전투/복구 요청 수명과 seed/오류 인계도 그때 대조한다. 확인한 추가 소비자 경계도 f3에 배정한다. 공유 `ModGameHost`는 현재 Guide 이름이 있는 단독 미션만 활성화하고, `ModManager.afterFrame`은 현재 설치 목록을 사용하며 LAN `ModLanBattle.markFault`를 부르는 실행 호스트 결선이 없다. CPP `UberGump::Mods`의 LAN view·고정 실행 패키지/seed·오류 통지를 실제 소비자에 연결해야 한다. 상위 f와 재접속 전체는 미완료다.
