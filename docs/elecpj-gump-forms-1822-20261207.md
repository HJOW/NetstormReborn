# E1822 장기 GumpForms — UI Form·소유 ID·알림 대여와 Form 분배 등록

2026-12-07. `EL-9e1c3b3b2b1b3c2c2c2c`를 닫았다. C++ `RawSurfaceStorage::GumpForms()`·`DeliverGumpNotice`를 공유 Storage(`webpj/www/core/raw-surface-storage.js`)에 이식하고 E1820의 `processFormDispatch`에 등록했다. 이로써 Process·Depend·Gump 세 클래스가 같은 분배기에 있고 Content(`…c2c2c3`)만 미등록 명시 오류로 남는다. 감시 쪽 상세는 [E1821](elecpj-depend-forms-1821-20261207.md)이다.

## 구현

- `gumpForms` getter — Native PATCH 판본에서 첫 사용에 한 번만 `GumpFormHost(pool, factory, types, baseDestroy, { notice, fallback: defaultProcessAssetHooks })`를 만든다. 현재 Gump TYPE은 `containedGumpType`(장기 전역)을 소비 시점에 읽고, 상대 부모의 가상 삭제는 `destroyAsset`이다. getter는 객체/TYPE/장치를 초기화하지 않는다.
- `#deliverGumpNotice(owner, parent)` — 현재 World 대여(`bindGumpRuntime`)와 실제 UI 등록표 대여(`bindGumpUiRuntime`)를 약하게 읽는다. World 통지가 있으면 그 pin 함수를, UI 등록표가 있으면 항상 그 pin 함수를 호출하고(둘 다 없거나 빈 함수면 건너뛴다), World 통지를 우선하고 없으면 UI 통지를 쓴다. 둘 다 없으면 `현재 Gump 실제 UI 등록표/가상 통지 미연결` 오류다. pin 소유자는 정상/예외 모두 UI→World 순서로 반납한다. 소유 ID 0은 원문 Gump 본체가 먼저 알림을 생략한다.
- `processFormDispatch`는 Native에서 Depend와 Gump를 함께 등록한다.

## C++ 관측

- 창 없는 probe `elecpj/tools/gump-forms-probe.cpp`가 E1819 장면을 재사용해 공개 API(`GumpForms()`·`BindGumpRuntime`·`BindGumpUiRuntime`·`DestroyAsset`)만 호출한다. pin 소유자의 소멸을 `unpin:` 효과로 기록해 반납 순서까지 비교한다.
- 관측 23행: 알림 15(대여 없음·World 정상·World pin 없음·World 통지 없음·UI만·둘 다·UI pin 빈 소유자·World pin 예외·UI pin 예외·통지 예외·소유 ID 0·Form 루트 삭제·직접 Notify·World pin 빈 소유자·현재 TYPE 관측), 등록 계약 8(null·첫 등록·중복·UI 통지/pin 누락·중복·getter). 반환값·예외 유무(예외는 원문 문자열까지)·효과 순서·부모/Form 상태와 VT·깊이를 비교한다.
- 새 TSV 23행은 `elecpj/tests/fixtures/gump-forms-cpp-20261207.tsv`(SHA-256은 옆 JSON). cpppj는 수정하지 않았다(제품1456 `d00b85970`).

```powershell
cmake -S elecpj/tools/gump-forms-oracle -B extracted/elecpj/gump-forms-e1822 -A x64
cmake --build extracted/elecpj/gump-forms-e1822 --config Release
node elecpj/tools/gump-forms-oracle.mjs extracted/elecpj/gump-forms-e1822/Release/gump-forms-oracle.exe 새관측.tsv
node --test elecpj/tests/gump-forms.test.mjs
```

산출물은 Git 제외 `extracted/elecpj/gump-forms-e1822/`에 둔다. `originals`는 읽기 전용이다.

## 검증

- `elecpj/tests/gump-forms.test.mjs` 18개. 변형 확인: 분배기 등록 제거 11, 반납 순서 뒤집기 2, 통지 없는 World의 pin 호출 1, UI 우선 선택 2개가 실패했고 원복 뒤 통과했다.
- E1821 시험의 "Gump/Content 미등록" 기대는 Gump 등록에 맞춰 Content만 남기도록 고쳤고, E1821 시험의 이름 중복 단언은 본체 재사용 시험으로 줄였다. E1820·E1821의 fixture JSON 해시는 고친 시험 파일에 맞춰 같은 TSV로 다시 만들었다(TSV 바이트 동일).
- `raw-surface-storage`를 import하는 웹 267개와 Electron 전체 결과는 `LEFT_JOBS.webpj.md` 0.1절 표가 기준이다. 양쪽 lint·빌드(웹 번들 6,006,747바이트)·대응표 일치·경계 57파일/직접 throw 29곳/15파일 통과.

## 남은 경계

Content 부모/수명(`…c2c2c3`), 기본 Regular, 현재 World 소비, private writer 최초 결선, Client 장기 3장치, Native Session 결선·제품 활성화는 후속이다. 게임 창과 두 앱 LAN 전투는 실행하지 않았다.
