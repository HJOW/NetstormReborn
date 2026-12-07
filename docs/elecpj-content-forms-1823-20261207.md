# E1823 장기 ContentForms — 내용물 정렬·너겟 수명·부모 통지와 분배기 등록

2026-12-07. `EL-9e1c3b3b2b1b3c2c2c3`을 닫았다. C++ `RawSurfaceStorage::ContentForms()`·`ContentLifetime()`·`NoticeContent()`를 공유 Storage(`webpj/www/core/raw-surface-storage.js`)에 이식하고 E1820의 `processFormDispatch`에 등록했다. 이로써 Process·Depend·Gump·Content 네 내장 Form 클래스가 모두 같은 분배기에 있어 장기 Form 부모(`…c2c2c`)가 끝났다. 앞선 단위는 [E1821](elecpj-depend-forms-1821-20261207.md)(감시)·[E1822](elecpj-gump-forms-1822-20261207.md)(UI)다.

## 구현

- `contentForms` getter — Native PATCH 판본에서 첫 사용에 한 번만 `ContentFormHost`를 만든다. 전역 상태는 전투(`ownerMode.battle`)·점검(`checking`)·현재 내용물 번호(`contentType`)·진단(`assertDisplay`)을 호출 시점에 읽는다. 공통 Pop(`factory.popForm`)·Unpop(`factory.unpopForm`)·현재 TYPE 표를 빌리고, 현재 가상50 재부착은 VT가 Content이면 이 본체의 정렬 부착, 감시/Process/UI 표이면 공장의 Form 부착, 그 밖은 `Content Regular의 현재 가상50 미연결` 오류로 고른다. 전투 사제 포획 안내는 약한 World 대여(`bindContentRuntime`)의 `captured`를 pin 아래서 호출한다(대여·pin·소유자·장치 누락은 각각 명시 오류).
- `contentLifetime` getter — 같은 `contentForms`·공통 삭제기·`contentState`·장기 Reward와 현재 Client 장치(`bindContentDevices`의 커서 취소·로컬/원격 수입·위치 소리)를 소비 위치에서 고르는 `ContentFormLifetime`이다. 장치가 비어 있으면 그 효과 위치에서만 오류다.
- `noticeContent(parent, form, reason)` — 부모 현재 VT가 빈 통지(0x41c100)이면 아무것도 읽지 않고, 파생 통지 진입점이면 약한 World 대여의 `notice`를 실제 전체 Runtime pin 아래서 호출하고 정상/예외 모두 반납한다. 장기 공통 종속(`containedUnpop`)의 부모 통지도 Native에서는 이 함수를 쓴다(독립 판본은 기존 몸체).
- `processFormDispatch`가 Native에서 `contentLifetime`까지 함께 등록한다. E1820~E1822 시험의 "Content 미등록" 기대는 등록 상태에 맞게 정리했다.

## C++ 관측

- 창 없는 probe `elecpj/tools/content-forms-probe.cpp`가 E1819 장면을 재사용해 공개 API(`ContentForms()`·`BindContentDevices`·`BindContentRuntime`·`DestroyAsset`)만 호출한다. pin 소유자의 소멸을 `unpin:`으로 기록한다.
- 관측 28행: 정렬 부착 13(빈 부모·파생 부모의 대여 없음/정상/pin 없음/pin 빈 소유자/통지 없음/통지 예외·두 번째 부착·Unpop 2종·피해 0/양수 재부착·서버 번호 부모의 Pop 전송), 너겟 수명 10(로컬·원격·원격 비boss·이미 지급·부모 dead·커서 취소/실패·비너겟·부모 루트 삭제·장치 미연결), 등록 계약 5. 반환값·예외 유무(예외는 원문 문자열까지)·효과 순서(지갑 두 번·SP 갱신·위치 소리 포함)·부모/Form 상태와 VT·깊이를 비교한다.
- 새 TSV는 `elecpj/tests/fixtures/content-forms-cpp-20261207.tsv`(SHA-256은 옆 JSON). cpppj는 수정하지 않았다(제품1456 `d00b85970`).

```powershell
cmake -S elecpj/tools/content-forms-oracle -B extracted/elecpj/content-forms-e1823 -A x64
cmake --build extracted/elecpj/content-forms-e1823 --config Release
node elecpj/tools/content-forms-oracle.mjs extracted/elecpj/content-forms-e1823/Release/content-forms-oracle.exe 새관측.tsv
node --test elecpj/tests/content-forms.test.mjs
```

산출물은 Git 제외 `extracted/elecpj/content-forms-e1823/`에 둔다. `originals`는 읽기 전용이다.

## 검증

- `elecpj/tests/content-forms.test.mjs` 25개. 변형 확인: 분배기 등록 제거 9, pin 보유 제거 5, Native 부모 통지 우회 1, 재부착 변경 1, 공통 Pop 결선 제거 1개가 실패했고 원복 뒤 통과했다. 공통 Pop 결선은 서버 번호 부착 사례를 추가한 뒤에야 잡혔다.
- `raw-surface-storage`를 import하는 Electron 221개·웹 267개와 양쪽 lint·빌드(웹 번들 6,009,425바이트)·대응표 일치·경계 57파일/직접 throw 29곳/15파일·번들 신선도 통과. 이 단위 중 우연히 돌린 Electron 전체는 1,789/1,791이었고 실패 2개는 위 "Content 미등록" 옛 기대뿐이라 고쳤으며 정기 합산에는 넣지 않았다.
- E1820·E1822 fixture JSON은 고친 시험 파일 해시에 맞춰 같은 TSV로 다시 만들었다(TSV 바이트 동일).

## 남은 경계

기본 Regular(`…c2c3`)·현재 World 소비(`…c2c4`)·private writer 최초 결선(`…c2d`)·Client 장기 3장치(`…b1c`), Native Session 결선·제품 활성화는 후속이다. 게임 창과 두 앱 LAN 전투는 실행하지 않았다.
