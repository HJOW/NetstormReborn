# E2269 — Native Regular 분배 조사 중단 인수인계

**재개 후 완료(2026-12-14).** 아래는 중단 당시의 기록이다. 실제 pin 반납 누락9곳과 Native21 분배를 수정하고 E2267 입력 재생을 Node26/22에서 통과했다. 현재 결과와 남은 범위는 [E2269 완료 기록](elecpj-native-regular-pin-2269-20261214.md)을 따른다.

사용자의 중단 요청에 따라 조사 중인 변경을 제품 코드에서 되돌리고 이 기록만 남긴다. 마지막으로 검증·커밋한 제품 상태는 E2268(`17109203c`)이며, 그 뒤 Electron 전체 회귀 E2268은 3,486/3,486 통과했다. E2269는 완료되지 않았고 회귀 주기의 완료 단위로 계산하지 않는다.

## 확인된 분배 차이

C++ `cpppj/src/client/RawCampaignSession.cpp`의 `worldHooks.regular`은 Native 전송 장치가 있는 경우 Vortex 4종, WindFlyer, Arc, Acid, Player, Priest, Ritual 4종, Dude, Residence, Factory 2종, Impact, Disc와 장식 2종의 현재 가상 표를 장기 `RawSurfaceStorage` 처리기에 직접 보낸다. E2268에서 JS Native Session의 Residence `0x50f540`은 이미 연결했다. 현재 JS `webpj/www/core/raw-campaign-session-regular.js`는 나머지 해당 분기를 C++과 동일하게 직접 선택하지 않는다. 장기 본체는 `webpj/www/core/raw-surface-storage.js`의 World 없는 Host용 `#handleDefaultRegular`에 각각 존재한다.

조사 중 실제 Native Session 검사에 C++의 21개 가상 표와 인수를 넣고 장기 처리기 호출을 관측했다. 수정 전 첫 Vortex `0x5196f0`에서 기대한 장기 경계 호출 대신 지역 경로가 payload `-2.25`를 반환해 실패했다. 검사용 21개 분배를 임시로 연결하면 경계 검사 자체는 통과했으나, 이는 각 실제 본문의 전체 동작이 옳다는 증거는 아니다.

## 실제 입력 재생 실패와 보유 해제 의심

위 21개를 임시 일괄 연결한 뒤 E2267의 같은 실제 LAN 입력을 재생하면 Remote 프레임 6에서 Fort World는 `loaded=true`, `fort=true`, `battle=false`인데 `connectionCallbackActive()=true`가 남아 표시 준비 검사에 실패했다. 정리 중 `앱 편집 State callback 실행 중 반납` 오류가 처음 오류를 가렸으므로, 임시 검사에서 원래 오류를 별도로 출력해 확인했다. 임시 추적에서 세 역할 모두 실패 전 사제 가상 표 `0x50f210`, SID 15004, 사건 602, count 0, payload 8의 장기 처리가 호출됐다. 이 조작은 수집한 LAN 입력의 초기화 재생이며 실제 사제 포획·희생이나 승리 시험이 아니다.

현재 제품 `raw-surface-storage.js`의 `#priestRegular` 고유 후단은 `current.pin()`의 반환값을 보유한 뒤 `releaseRuntimePin`을 호출하지 않는다. `runtime-pin.js`의 발급 핸들은 명시적으로 반납해야 하므로, 이 호출이 callback 활성 상태를 남기는 원인일 가능성이 높다. **아직 원인 확정이나 수정 후 재생은 하지 않았다.** 같은 파일의 `#dudeCall`, `#attackCall`, `#ritualCall`, `#vortexCall`, `#residenceCall`, `#factoryCall`, Player 정기 사건 2에도 같은 형태가 보여 정상 복귀와 예외 양쪽에서 실제 발급 핸들이 반납되는지 함께 조사해야 한다. 이미 `try/finally`로 반납하는 Content/Depend 경로와 구분한다.

다음 작업은 다음 순서로 진행한다.

1. 실제 `createRuntimePin`을 사용한 집중 검사로 사제 602 호출 전후 활성 수, 정상 반환·선택 함수 누락·예외의 보유 해제를 재현한다. 동일 패턴의 다른 후단도 수명을 확인하고 필요한 곳에만 `try/finally` 반납을 연결한다. 일반 강한 참조의 임의 `release`를 호출하지 않는다.
2. C++이 지정한 Native Session 가상 표를 해당 장기 처리기에 분배한다. 독립 typed 경로와 예외 로그·원래 인수를 보존하고, 미지 가상 표까지 분배 범위를 넓히지 않는다. 우선 E2267 실제 입력을 성공할 때까지 원인별로 분리해 확인하고, 기존 장기 거주·Factory·Player·의식·신전 등 C++ fixture와 Node26/22 집중 검사를 실행한다.
3. 공유 웹 소스를 바꾸면 양쪽 lint·빌드, 웹 대응표·번들 일치·배포 분리, Electron 대응표·공유 경계를 통과시키고 `LEFT_JOBS.webpj.md`를 갱신해 단위별 커밋한다. E2268 뒤 비회귀 완료 수는 Electron 0/3, 웹 Node26 3/4, Node22 1/8이다. 다음 완료 단위 뒤 Node26 전체 회귀를 실행한다.
4. 이후 열린 별도 Session 사건·원격 수입 최초 스택 할당·건설 기록 재생과 나머지 인계 작업을 계속한다. C++에서 관측한 기록 TYPE 49를 JS에 임의 주입해 일치로 계산하지 않는다.

참고용 미완성 변경은 로컬 Git 제외 경로 `extracted/e2269-wip.patch`에 보존했다(SHA-256 `af44d89908ae9faafef92cfb1221cd022f58fa1e4a1a2b49954690967c4d2258`). **임시 `console.error` 추적과 미검증 일괄 분배가 포함되어 있으므로 그대로 적용하지 않는다.** 로컬 실패 로그는 `extracted/e2269-dispatch-before-valid.log`, `extracted/e2269-lan-diagnostic3.log`, `extracted/e2269-lan-diagnostic4.log`다. 이 파일들은 Git에 포함되지 않으므로 이 문서에 실패 조건과 관측을 함께 기록했다.
