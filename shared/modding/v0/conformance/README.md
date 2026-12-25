# 공통 적합성 입력 v0.1.0

2026-12-25 dotnetpj 2.454·2.455도 이 자료를 그대로 실행한다. 등록과 다섯 사건 출력, 수학 285벡터의 비트, 난수 표본이 웹 기준과 모두 같다(`dotnetpj/tests/Netstorm.Client.Tests/ModRuntimeTests.cs`). 아래에서 DN을 미검증으로 적은 문장은 그 전의 기록이다.

2026-11-29 CP1396에서 CPP도 같은 패키지/선언/입력을 채택했다. `../cpp-bindings.json`이 실제 값/원문 입력 대응표이며 `contract.json`의 `cpp` 프로필은 모드별 QuickJS runtime·강제 메모리/스택 한도다. `netstorm_mod_contract_tests`는 이름·한도·프로필·원문 FIFO 대응을 검사한다. 이는 계약 채택 검사이며 CPP의 실행/수학/5경계 적합성 완료는 아니다. DN 실행은 여전히 별도 재개 범위다.

CP1397은 실제 WB `mod-api.js`와 같은 `core-probe.nsmod.json`·`core-trace.json`을 QuickJS에 공급해 등록/5경계 출력·문자열 로그 정확 일치를 확인했다(실행 수명/격리/한도 집중13/13). CPP는 패키지/AST1398·사용자 파일/로더1399·최소 전역/로그1400·고정 JS 수학/RNG1401까지 완료했다. 1401은 실제 QuickJS에서 수학285/285 비트·FNV 초기 상태/공개 xorshift 샘플 정확 일치와 게임 난수 보존을 확인했다([근거](../../../../docs/exe/cpp-modding-1401-20261129.md)). 실제 Session/입력 바인딩은 CP-MOD-4에서 별도 확인한다. 이를 CPP-WB 전체 적합성이나 DN 실행 통과로 세지 않는다. [구현/최초 실패/최종 결과](../../../../docs/exe/cpp-modding-1397-20261129.md).

`core-probe.nsmod.json`을 **그대로** 두 플랫폼에서 실행한다. `core-trace.json`의 sessionSeed로 인스턴스를 만들고 엔트리 등록 뒤 cases의 event와 snapshot을 순서대로 공급한다. 등록/경계 출력의 JSON 값이 registration/expected와 같아야 한다. object key 순서 자체는 비교 대상이 아니지만 `JSON.stringify` 로그 문자열과 배열 순서는 계약 순서이므로 보존한다. 순수 API의 5경계이며 실제 게임·격리·입력 큐 관문은 별도로 실행해야 한다.

`rng-vectors.json`은 Python 정수 연산으로 독립 계산한 FNV-1a32/xorshift32 벡터다. 수학 프로필은`stdlib-fdlibm-js-v0`이며`@stdlib/math-base-special-sin/cos/atan2/pow` 각0.3.1의 고정 JS 구현/lock 전이를 양쪽에서 사용한다. `math-vectors.json`은29개 경계 입력,`math-grid.json`은 고정32비트 정수열로 만든256개 부호/지수/서브노멀/큰 인수 입력이다. args는 십진 문자열이며`Number`로 해석한다. expected는 **big endian으로 적은 IEEE754 binary64 비트** 또는`NaN` 분류다. 부호0/Infinity는 정확 비트를 비교하고 NaN payload는 비교하지 않는다. 이는 고정 JS 구현의 기준 출력이며 전체 영역의 올바른 반올림 정확도를 독립 증명한 자료는 아니다.

E1480에서 실제 Chromium/Firefox는`cos(0.1)=3fefd712f9a817c1`, 초기 Node26 native 기준은`...c0`인1ulp 차이를 재현했다. 엔진 native Math를 공통 경로로 간주했던 초기 설계를 교정해 엔진별 libm 대신 같은 JS 구현을 주입한다. 29행 중 이1행만 고정 JS 결과로 바뀌었고 초기29행 원문/SHA는`docs/webpj-e1480-evidence/native-math-original.json`에 보존했다. 엔진을 올려 불일치하면 자동 golden 갱신으로 숨기지 않는다. 구현 프로필/패키지 변경은 명세와 DN 문서를 함께 검토해야 한다.

2026-11-28 E1471에서 WB 순수 API 검사를 연결했다. DN은 사용자 지시로 구현 중지 상태이며 **DN 실행이나 양쪽 일치는 미검증**이다. DN 재개 후 MOD-3 수학/모듈 로더, MOD-4 바인딩이 이 자료를 소비한다. `core-trace.json`은 WB 기준 출력이며 기존 게임 오라클이 아니다.

E1480 WB는 실제 아군AI1-1의 자동 사건/입력/시계 장벽과 Chromium/Firefox의 공통5경계·285수학 입력을 확인했다. DN 구현/양쪽 일치는 여전히 미검증이다. 별도 동시 확대 실행의 Worker timeLimit1/2 실패는 보존하고 한도를 늘리지 않았다. 요청 phase/시간 계측을 추가한 뒤 두브라우저순차2/2이며 이전 부하/시간초과 원인의 해결로 세지 않는다.

E1483의 설치/관리 경계는 WB의 `mod-package-store.test.mjs`·`mod-manager.test.mjs`와 실제 `mod-panel.spec.js`에서 검사한다. 새 설치/명시 교체는 꺼짐, 설치 중 entry 비실행, 다른 탭/저장 오류의 원문 보존, 다음 미션 적용을 유지한다. 옛 실행의 늦은 오류는 직렬 쓰기 안에서 같은 정규화 패키지인지 확인하며 교체본/삭제를 덮지 않는다. DN MOD-5도 [같은 규칙](../../../../docs/webpj-mod-options-20261128.md)을 적용해야 하지만 DN 구현/실행은 중지 상태다.

E1484는 같은 최종 번들/공통 입력의 Linux GUI Chromium에서5경계/285수학 벡터·권한/CSP/시간 한도·관리/실제아군AI1-1/Reset All을8/8로 확인했다([환경/원문](../../../../docs/webpj-mod-linux-gui-20261128.md)). WB의 추가 플랫폼 근거이며 DN 실행이나 양쪽 적합성 완료는 아니다.

CP1405는 실제 Client/Session 단일 플레이 결선으로3세션/21사건·브리핑 거절/원래 P 입력·재시작/교체/파괴·조회17회 무변경을 확인했다. 같은 고정 입력의 메뉴/Tutorial1 논리 화면과 상태도 이전 제품에 대조했다([범위/정규화](../../../../docs/exe/cpp-modding-1405-20261129.md)). surrogate/추가 모달·채팅·AI 조회 검증과 관리/LAN/배포는 남아 있으며 DN 실행으로 세지 않는다.

CP1406은 JS 출력의 짝 없는 UTF-16 코드 단위를 JSON 왕복 보존하고 로그에는 유효 UTF-8 이스케이프로 남긴다. 새 독립 WB Unicode4경로·문자열7/실행21/패키지13/사건9와 모드 꺼짐 상태/논리 화면2회 대조를 통과했다([근거](../../../../docs/exe/cpp-modding-1406-20261129.md)). 패키지 원문의 UTF-8 제한과 기본 MCP 파서 정책은 유지한다. 실제 모달·채팅·AI 조회와 관리/LAN/배포는 남아 있다.

CP1407에서 CPP 단일 플레이 CP-MOD-4를 마쳤다. 실제 도움말/채팅/ESC 메뉴 각3건 거절·재수용, 실제 AI3/방향별 동맹/SP 대조·조회9회 불변과 모드 꺼짐 상태/논리 화면2회를 확인했다([범위/최초 실패](../../../../docs/exe/cpp-modding-1407-20261129.md)). 입력 시작점에 수용한 뒤 같은 묶음의 사람 입력이 UI를 바꾸는 경우도 WB와 같은 FIFO다. 새 WB2경계와 C++ 입력11/메뉴29 검사가 통과했으며 CPP 관리/LAN/배포와 DN 실행은 남아 있다.
