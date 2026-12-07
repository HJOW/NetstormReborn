# E1820 장기 ProcessFormDispatch — 공유 Form 분배의 Host 최초 등록

2026-12-07. `EL-9e1c3b3b2b1b3c2c2d3`을 닫았다. 같은 장기 Pool·공통 삭제기·현재 선택 장치 위에 C++ `RawSurfaceStorage::ProcessFormDispatch()`를 이식해, 현재 World가 없어도 실제 Process Host와 자산 가상 삭제(`VirtualDestroy`)를 한 분배기에서 고르게 했다. Depend/Gump/Content 세 클래스의 장기 부모와 기본 Regular 본문은 후속(`…c2c2c`·`…c2c3`)이며 이번 단위에 섞지 않았다.

## 구현

- `RawSurfaceStorage.processFormDispatch`(웹 `webpj/www/core/raw-surface-storage.js`, 공유 소스) — 첫 사용에 한 번만 `SquidFormDispatch(pool, baseDestroy, defaultProcessAssetHooks, 자산 가상삭제)`를 만들고 같은 장기 `processes.host`를 등록한다. 공통 삭제기는 `baseDestroy`, 자산 효과 경계는 E1819의 `defaultProcessAssetHooks`, 자산 가상 삭제는 `virtualDestroy.destroy`를 소비 위치에서 고른다(C++ 람다와 같은 지연 평가).
- `processes` getter — Native 판본에서 `bindLifecycleDefaults(baseDestroy, 기본 Regular, processFormDispatch.hooks)`를 최초 Host 앞에서 결합한다. 이로써 World 없는 Host의 Kill/종속 삭제/전체 선택 DWORD가 같은 분배기를 거친다. 기본 Regular 본문은 EL-9e1c3b3b2b1b3c2c3의 몫이므로 호출되면 `장기 기본 Regular 분배 미연결` 명시 오류다(임의 payload 성공으로 대체하지 않는다).
- `destroyAsset` — 현재 삭제 대여가 없는 Native PATCH 진단 모드에서 E1819의 "자산 VT만" 경로를 `processFormDispatch.destroy`로 바꿨다. 현재 VT가 자산이면 기존과 같은 가상 삭제, Process Form이면 Host 훅, 그 밖의 미지 VT는 호스트에서 실행하지 않는 오류다. 삭제 대여가 살아 있으면 원래 `resourceDevices.destroy`를 유지한다.
- 미연결 경계: Depend/Gump/Content VT는 C++에서는 Native 분배기에 등록되어 성공하지만 웹/Electron에는 장기 부모가 아직 없어 `미등록` 명시 오류다. 이 차이는 C++ 오라클 행에 넣지 않고 단위 시험이 명시 오류로 고정한다.

## C++ 관측

- 새 창 없는 probe `elecpj/tools/process-form-dispatch-probe.cpp`는 E1819의 `DeletionProbeScene`을 같은 번역 단위에 포함해(`main` 이름만 바꿈) 공개 API만 호출한다. `ProcessFormDispatch()`는 private이므로 공개 `DestroyAsset`·`Processes().Host()` 경로로 관측한다.
- 관측 24행: 윈드/선 아비어리 각 9가지(홈 삭제 연쇄·홈 flags0·Form 루트·Form flags0·Form 선택 중·홈 선택 중·선택 해제 예외·`Kill`·비서버 `Kill`)=18, Host `selectedRaw` 3(0·0x1234·0xfedcba98), 잘못된 VT 2(0xdeadbeef·0)와 평범한 자산 1. 반환값·예외 유무(선택 해제 예외는 원문 문자열까지)·효과 순서·홈/Form 상태·Kernel 등록·선택·공통 삭제 깊이·Form VT를 비교한다.
- 새 TSV SHA-256 `a7fde202b4298a9295b767c4f2bba5c3cde597433bb039ba5b1066f29b1fc44b`, 24행. 라이브러리(`cpppj/build/lib/Release/netstorm.lib`)·소스·도구·시험 해시는 옆 JSON에 기록했다. 이 단위는 cpppj를 수정하지 않았다(제품1456 `d00b85970`).

```powershell
cmake -S elecpj/tools/process-form-dispatch-oracle -B extracted/elecpj/process-form-dispatch-e1820 -A x64
cmake --build extracted/elecpj/process-form-dispatch-e1820 --config Release
node elecpj/tools/process-form-dispatch-oracle.mjs extracted/elecpj/process-form-dispatch-e1820/Release/process-form-dispatch-oracle.exe 새관측.tsv
node --test elecpj/tests/process-form-dispatch.test.mjs
```

산출물과 중간 파일은 Git 제외 `extracted/elecpj/process-form-dispatch-e1820/`에 있다. 오라클은 `originals`를 읽기 전용으로만 사용하며 게임 창·소켓을 열지 않는다.

## 검증

- `elecpj/tests/process-form-dispatch.test.mjs` 26개(관측 24행 + fixture 바이트/행 수 + 같은 Host 단일 등록·미등록 Form 클래스·기본 Regular 명시 오류). 변형 확인: Host 등록을 빼면 18개 실패, Host의 기본 자산 훅을 분배기 대신 직접 훅으로 바꾸면 4개 실패했고 원복 뒤 26/26.
- 관련 6파일(`process-form-dispatch`·`asset-deletion`·`host-owner-defaults`·`postpop-storage`·`common-deletion`·`native-form-dispatch`) 134/134. 양쪽 lint와 웹/Electron 빌드(웹 번들 6,003,955바이트) 통과, Electron 대응표 226행 원천 일치·경계 57파일/직접 throw 29곳/15파일 유지.
- 정기 웹 Node26 전체 결과는 `LEFT_JOBS.webpj.md` 0.1절 표가 기준이다.

## 남은 경계

실제 두 앱 LAN 전투·Native Session 결선·제품 활성화는 이 단위에서 실행하지 않았다. 다음은 장기 Form 부모(`c2c2c2b/c`·`c2c2c3`)→기본 Regular(`c2c3`)→현재 World 소비(`c2c4`)→private writer 최초 결선(`c2d`)→Client 장기 3장치(`b1c`) 순이다.
