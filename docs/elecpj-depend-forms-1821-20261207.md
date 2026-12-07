# E1821 장기 DependForms — 감시 쌍·통지와 Form 분배 등록

2026-12-07. `EL-9e1c3b3b2b1b3c2c2c2b`를 닫았다. C++ `RawSurfaceStorage::DependForms()`·`NotifyDependency`·`NotifyAssetDependency`·`DeliverDependNotice`를 같은 공유 Storage(`webpj/www/core/raw-surface-storage.js`)에 이식해, World 없이도 감시 쌍 생성과 부모 삭제 통지가 E1820의 `processFormDispatch`를 거치게 했다. Gump(UI)·Content 장기 부모는 후속(`…c2c2c2c`·`…c3`)이며 이번 단위에 섞지 않았다.

## 구현

- `dependForms` getter — Native PATCH 판본에서 첫 사용에 한 번만 `DependFormHost(pool, baseDestroy, { notice, fallback: defaultProcessAssetHooks })`를 만든다. 공장은 `bindCreation(factory, () => gameAux.dependFormType, assertDisplay)`, 해제는 `factory.unpopForm`, 상대 부모의 실제 가상 삭제는 `destroyAsset`, 조회 시작 진단은 Squidfinder.cpp 0x158(점검 중·비메타맵·부모 dead·비boss)로 결합한다. Form 전송은 따로 주지 않고 공장의 현재 Runtime/장기 기본 경계가 선택한다.
- `notifyDependency(watcher, watched, form)` — 현재 83자산 VT이면 E1819의 부모 통지(`releaseDependent`)로, Depend/Gump/Content 세 표이면 빈 통지로, Process 표이면 Host의 서버 관문·현재 PID 통지로 보낸다. 그 밖의 VT는 `현재 Depend 수신자의 실제 가상34 미연결` 오류다. `notifyAssetDependency`는 자산이 아니면 `false`만 돌려준다.
- `#deliverDependNotice` — 약한 World 알림 대여(`bindDependRuntime`)에 통지 함수가 있으면 실제 전체 Runtime pin을 잡은 채 호출하고 정상/예외 모두 반납한다. pin 함수·pin 소유자가 없으면 명시 오류이고, 대여가 없거나 통지가 비어 있으면 위 장기 VT 분배로 간다.
- `processFormDispatch`가 Native에서 `dependForms`도 같은 분배기에 등록한다(C++ `forms->Bind(DependForms())`). 이제 Depend VT는 미등록 오류가 아니라 감시 본체로 간다. Gump/Content VT는 계속 `미등록` 명시 오류다.
- 공장 getter — Native에서 `bindFormAttach(현재 contained unpop의 contentFormType, transmitPop)`을 결선했다(C++ `Factory()`의 `BindFormAttach`). 서버 번호 부모의 Form 부착이 같은 현재 깊이/내용물 번호와 장기 Pop 전송을 쓴다. 이 결선이 빠진 것을 오라클의 서버 번호 사례가 드러냈다.

## C++ 관측

- 창 없는 probe `elecpj/tools/depend-forms-probe.cpp`는 E1819 장면(`DeletionProbeScene`)과 E1820의 윈드 아비어리 장면을 재사용해 공개 API만 호출한다(`DependForms()`·`NotifyDependency`·`BindDependRuntime`·`DestroyAsset`).
- 관측 25행: 쌍 10(create·has·watched 자산 삭제·ret8 수신자·Form 루트 삭제·watcher 삭제·remove·remove 역방향·서버 번호 create/destroy), 알림 대여 7(정상·pin 없음·pin이 빈 소유자·빈 알림·만료·중복 등록·알림 예외), `NotifyDependency` 8(자산 두 종·세 Form 표·미지 VT·Process 서버/비서버). 반환값·예외 유무(알림 예외는 원문 문자열까지)·효과 순서(`pin;notice:…` 포함)·부모/Form 상태·깊이·Form VT를 비교한다.
- 새 TSV 25행은 `elecpj/tests/fixtures/depend-forms-cpp-20261207.tsv`(SHA-256은 옆 JSON)이며 라이브러리·소스·도구·시험 해시를 함께 기록했다. cpppj는 수정하지 않았다(제품1456 `d00b85970`).

```powershell
cmake -S elecpj/tools/depend-forms-oracle -B extracted/elecpj/depend-forms-e1821 -A x64
cmake --build extracted/elecpj/depend-forms-e1821 --config Release
node elecpj/tools/depend-forms-oracle.mjs extracted/elecpj/depend-forms-e1821/Release/depend-forms-oracle.exe 새관측.tsv
node --test elecpj/tests/depend-forms.test.mjs
```

산출물은 Git 제외 `extracted/elecpj/depend-forms-e1821/`에 둔다. `originals`는 읽기 전용이다.

## 검증

- `elecpj/tests/depend-forms.test.mjs` 27개(관측 25행 + fixture 바이트/행 수 + 같은 본체 재사용·Gump/Content 미등록 오류). 변형 확인: 분배기 등록 제거 12, 공장 Form 부착 결선 제거 2, 통지 pin 제거 4, Process 표 비교 변경 2개가 실패하고 원복 뒤 전부 통과했다.
- 같은 공유 Storage를 쓰는 Electron 검사 179개와 웹 검사 266개(`raw-surface-storage`를 import하는 파일 전부)가 통과했다. E1820 시험은 Depend가 등록된 현재 계약(Gump/Content만 미등록)으로 고쳤다.
- 양쪽 lint·웹/Electron 빌드(웹 번들 6,005,915바이트)·번들 신선도·경계 57파일/직접 throw 29곳/15파일 통과.

## 남은 경계

Gump 장기 부모(UI 등록표/World 통지 우선순위·pin)와 Content 부모/수명, 기본 Regular, 현재 World 소비, private writer 최초 결선, Client 장기 3장치, Native Session 결선·제품 활성화는 후속이다. 게임 창과 두 앱 LAN 전투는 실행하지 않았다.
