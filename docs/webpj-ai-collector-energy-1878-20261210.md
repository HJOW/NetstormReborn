# E1878 — AI 수송 유닛 본섬 배치의 현재 에너지 검사

2026-12-10, HJOW-Athlon(AGENTS 실제 실행 확인 예외). **WB-AIPOW-3 완료.** D12 승인 범위를 cpppj CP1461(`bd0661f36`)과 대조했다. 원본 00415920과 의도적으로 달라지는 변경이며 원본/CD·기존 fixture는 수정하지 않았다.

## 변경

`RawAiCollectors.placeInHome`은 공간 판정을 통과한 후보에서 `hasEnergy(TYPE, 좌표, 현재 owner)`를 호출한다. 공급이 부족하면 생산품 교체·비용·통지·음향 없이 다음 후보로 간다. 20회 한도와 매 시도 y→x 난수 2회는 유지한다. 공간에서 거부한 후보에는 에너지 장치를 요구하지 않으며 도달한 장치 누락은 명시 오류다. 공급이 충분한 경로는 기존 난수·순서가 같고 부족한 경로만 이후 AI 행동이 달라진다.

Session의 수집자 장치는 커서·저장 후보와 같은 `energySupply.evaluate`에 결선했다. TYPE별 예외나 별도 공급 장부는 없다. 두 Ensure 분기(일반 보충·취약 사제용 비행 유닛)가 이 공통 몸체를 사용한다. 웹 대응표의 `RawAiCollectors.cpp` 행은 웹②·EL②(공유)로 판정하고 base를 CP1461로 올렸다. Session 행의 다른 미판정 변경은 유지한다.

## 검증

- 집중 18/18. 부족 후 충분 후보·현재 owner 재조회·장치 누락·20회 모두 부족(난수40회·본체 불변)과 기존 일반/비행 분기를 확인했다. 실제 Session 공급 몸체의 동맹 방향·공급 소실/복구·요구 없음·실제 Wind Walker(TYPE137, Ws) 부족·반납 뒤 호출 거부를 포함한다.
- 관련 Session AI·배치·에너지 58/58. 웹/Electron lint·번들 재생성 및 두 대응표·공유 경계 검사 통과.
- Node26 전체: Electron 3,114/3,114(549,442ms), 웹 7,202/7,202(541,383ms), 실패·취소·건너뜀·todo0. 로그: `extracted/elecpj-full-1878.log`·`webpj-full-1878.log`. 순차 실행했으며 회귀 중 번들은 빌드하지 않았다.
- Chromium 실제 스커미시: 게임 시각1.025→207.275(206.25초), Wind Walker 공급 조회445회 중 부족421회, 수송 유닛 실제 배치12건(전부TYPE137) 모두 충분·부족 배치0건·페이지/console 오류0. 자료: `extracted/webpj-ai-energy-1878-i/report.json`·`skirmish.png`.
- Electron 실제 창도 같은 수치이며 웹/Electron의 관측 객체 전체가 같다. 자료: `extracted/elecpj-ai-energy-1878-i/report.json`. EL-AIPOW-2 판정은 별도 E1879 단위에 기록한다.
- Chromium 고정 시각 집중: L2 네 검사 통과(4:3·16:9·16:10 화면/덤프·결정론 포함), 기존 AI L3 ai1000 덤프 실패1, 총4통과/1실패(6.2분). 로그 `extracted/webpj-fixed-ai-1878.log`. 7시점의 Player 외 차이 키 수는 221/2185/2420/2525/2687/2905/3375이며 난수부터 다르다(`extracted/webpj-l3-ai-1878/summary.json`). 첫 실패는 E1876부터 추적하던 것과 같은 지점이다. 기존 9건 전체를 이번 집중 검사로 재검증한 것은 아니며, 현재 CPP 대비 전체 덤프 불일치의 원인은 WB-L3-1에서 분리한다. 승인 D12는 공급 부족 후보 이후의 난수/행동을 바꿀 수 있다. 실패를 숨기기 위한 오라클/fixture 갱신은 하지 않았다.

## 실제 관측 도구

`node elecpj/tools/smoke-ai-energy.mjs --web <보고서 폴더>`는 Chromium의 실제 공유 소스, 같은 명령에서 `--web`을 빼면 제품 Electron 번들을 띄운다. Electron은 독립 `UserData`를 사용한다. 메인 메뉴에서 스커미시를 시작하고 로그인 Cancel을 건드리지 않으며 브리핑 Go를 실제 클릭한다. 고정 시각의 모든 Kernel/Renderer 프레임을 진행하며 AI 유닛 Pop 직전의 현재 공급을 기록한다. 실제 에너지 판정 반환값과 유닛/명령/게임 난수를 바꾸지 않는다. 3 AI·모두 적·어려움·섬 선택 Math.random=0.25이며, 각 AI 지갑에5000을 가산한 시험 조건이다. 게임 RNG와 실제 AI 판단은 원래 것을 사용한다. 실제 창 실행 확인 규칙을 적용한다.

초기 도구 실패는 웹 저장소가 null인 플랫폼의 localStorage 선택, 비동기 프레임 완료 누락, 로그인 Cancel 클릭, 브리핑 이전의 조기 준비 판정이었다. 이를 수정했다. Go 전 정지 상태의 약206초 가상 진행은 실제 게임 시각0.2초였으므로 플레이 결과로 세지 않는다(`extracted/webpj-ai-energy-1878-g/`). 잘못된 준비 판정으로 시작한 Electron g 탐침은 해당 도구의 프로세스 계보만 확인해 종료했으며 정상 종료 검증으로 세지 않는다. 첫 Electron 빌드는 도구 lint의 window 선언 누락/Node26 localStorage 중복 선언으로 중단돼 전용 host 번들이 없었고, 선언 수정 뒤 전체 빌드 성공으로 복구했다. 제품 결함과 구분한다.

기본1 AI·보통·추가 자금 없음(h)의206.25게임초에서는 에너지 검사/배치0건이라 검증 미충족으로 판정했다. 현행 도구는 E1876 제보 조사와 같은3 AI·어려움 조건과 충분한 지갑 입력으로 대상 경로를 관측한다. h의 Electron 시도도 해당 도구 계보만 종료했고 정상 종료로 세지 않는다.

대응표 감사에서 E1876이 CP1460을 이식했으나 `RawAiDropActions` 행 base가 남아 있음을 확인해 CP1460으로 보완했다. `RawCampaignSession`은 CP1460·1461의 에너지 결선만 별도 판정 메모로 남기고 CP1456 미완료를 숨기지 않도록 base를 유지했다.

메타데이터 보완 뒤 웹 대응표 집중7/7을 추가 확인했다(`extracted/webpj-portmap-focused-1878.log`). 이 행 메모/base 변경 외 제품 소스는 전체 회귀와 실행 관측 때의 것 그대로다.
