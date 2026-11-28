# 아군 AI 초기 지출 관찰과 테스트 전용 지원 조건 — E1499

2026-11-29, HJOW-Athlon. 사용자가 요청한1-3/1-4의 다른 AI 조건 시도를 이어간다. 최신 사용자 지시로 **아군 어려움·빠른 행동, 적 쉬움·더 느린 행동, 테스트에서만 아군 시작 SP 대폭 부여**를 적용한다. 배포 게임의 자금·가격·기술·HP·승패/목표 규칙은 보존한다.

## 1-3 비용 관찰

`guard-priest`, 메뉴 대기0, 실제3,000프레임을 별도 Chromium에서 관찰했다. `RawAiDeployment.charge`와 `RawAiWallet.credit`를 감싸 원래 인자·반환값·효과·예외를 유지하고 호출 전후 지갑과 스택만 읽었다. 게임 오류0, 마지막 SP -800이다. [선별 증빙](webpj-e1499-evidence/economy-trace.json)에 원본 JSON/관측 스크립트 SHA-256과 보호 값 비교를 보존했다. 전체 스크립트·JSON·TSV·화면은 Git 제외 `webpj/extracted/ally-ai-wallet-trace.cjs`·`ally-wallet-savetheisland-wait0-guard-priest*`다.

| 게임 시각 | 경계 | 실제 지갑 전후 |
| --- | --- | --- |
| 9.2초 | 썬 워커 비용400 | 2000 → 1600 |
| 14.875초 | 업그레이드 수신의 `SquidReward.addSp(-800)` | 1600 → 800 |
| 29.9초 | `RawAiPreparation.update`의 로컬 SP 차이 반영 `addLocalSp(-800)` | 0 → -800 |

두 번째와 세 번째 사이 업그레이드 완료의 `RawAiFactoryProduction.upgraded`는 원래 워크샾 TYPE 비용800을 지갑에서 직접 뺀다. 로컬 SP는800·지갑은0이 되어 준비 단계가 차이 -800을 로컬 SP에 더하고, 이 가산은 AI 지갑에도 반영된다. 해당 함수·Session 장치를 cpppj의 `src/o/RawFactoryUpgradeCommand.cpp`, `RawAiFactoryProduction.cpp`, `RawAiPreparation.cpp`와 `src/client/RawCampaignSession.cpp`의 대응 경계와 비교했으며 웹만의 이식 차이를 찾지 못했다. 이 관찰은 원본 실행/오라클 대조가 아니며 공통 원본 동작의 결함 확정이나 수정으로 세지 않는다.

이후 사용자가 시작 SP 지원을 명시적으로 허용했다. 아래 테스트 전용 시작 자금과 주기 지원으로 이어가며, 이 비용 경로를 우회하거나 제품의 업그레이드/자원 규칙을 고치지 않는다.

## 최신 테스트 조건 — boosted

- 아군 어려움(3)·적 쉬움(1)을 실제 Session 생성 난이도 조회에 적용한다. 난이도 보존 옵션과의 동시 사용은 실행 전에 거부한다.
- 실제 생성/난이도 적용 뒤 다리·생산·이동의 세 양수 유한 주기만 아군0.1배·적10배로 조정한다. 같은 AI 토큰에는 한 번만 적용하고, 실제 동맹 판정으로 아군/적을 가른다. 능력·기술·가격·체력·위치·목표/승패를 바꾸지 않는다.
- 아군 AI를 만들기 직전 원래 `session.moneyInputHooks().addLocal` 경계로 현재 SP가100만이 되도록 한 번 가산한다.1-3/1-4는 원래2000에서998000을 추가한다. 생성 설정의 시작 자금도 이 현재 값과 같게 준비한다. 적 시작 자금은1-3=2000·1-4=1000 그대로다.
- 기존 기본 능력65535·수집자 목표3을 유지한다. 과거 guard/lean 관찰처럼 사제 능력을 추가로 끄지 않는다. 실제 생성 순간의 자금·기술·이름·동맹, 양쪽 SP/지갑·세 주기의 전후를 기록한다.
- 모든 처리는 `e2e/ally-ai-test-control.js`와 별도 관찰 CLI 안에만 있다. `www` 소스·운영 번들·게임 옵션/미션 자산에는 테스트 모드나 보너스가 들어가지 않는다. 일반 프로필의 시작 자금 보너스는0이다.

생성 관측에 `originalMoney`·`startSpBonus`·`cycles`·`moveInterval`을 추가했다. CLI는 아군100만·양쪽 난이도/배율·실제 주기·적 원래 지갑 보존을 단언하며 기존 기술·이름·동맹 보존과 실제 자연 승리→신규 저장→새로고침→다음 미션 해제를 유지한다.

최종 집중 검증은 Node 범위/조건·MakeAi/원래 설정 **7/7**, 실제 Chromium의1-3/1-4 각600프레임 **2/2**(4.0분)·전체 lint 통과다. 아군100만·세 주기 약0.30/0.15/0.15초, 적은1-3=240/120/160초·1-4=240/120/80초다. 조절 전 본체의 주기도 아군3/1.5/1.5초·적24/12/(16또는8)초여서 실제 어려움/쉬움 적용을 확인했다. 아군 기술/이름/동맹 보존·양쪽 SP/지갑 보존(조절 단계)·적 원래 지갑2000/1000·초기화1·정지0·오류0을 확인했다. [검증 요약](webpj-e1499-evidence/boosted-validation.json)에 보존했다. 주기상 Node26 전수는 진행 중이다. 로그는 `webpj/extracted/webpj-e1499-boosted-*`·`webpj-e1499-node26-boosted-final.log`다.

```powershell
node tools/ally-ai-campaign-flow.cjs savetheisland 60000 0 boosted
node tools/ally-ai-campaign-flow.cjs fragilefortune 60000 40 boosted
```

위 두 실제 관찰은 독립 Chromium/저장소에서 진행 중이다. 승리·저장 완료로 세지 않으며 결과는 종료 뒤 갱신한다. 초기 patient(행동 지연)·sweep(반복 배치 해제) 조건 검사는 통과했지만, 최신 사용자 지시로 실제 장기 실행을 중단하고 해당 미공개 프로필을 제거했다.1-3 patient의 마지막 정기 관측은26,000프레임·663.175초·SP-800·오류0,1-4 sweep는40,000프레임·1014.175초·SP4700·오류0이다. 빠른 다리/한 간헐천 probe도6,000프레임·165.175초·SP-400·미승리/오류0이었다. 이들은 최신 지원 조건의 결과나 완료 승리로 세지 않는다. 로컬 로그 `webpj-e1500-*`·`webpj-e1501-rush-probe.log`는 그대로 남긴다.

앞으로1-3/1-4의 목표 수행에는 위 boosted 조건을 사용한다. 지원 조건의 결과는 원래 시작 자금/속도에서의 일반 플레이 완주나 오라클 동일성으로 확대하지 않는다.

처음 전체 회귀는 입력 manifest 경로 오류를 즉시 확인해 중단했고, 수정 후 전수도 최신 사용자 요청의 테스트 코드 변경 때문에 중단했다. 둘 다 전수 통과로 세지 않는다. 최종 지원 조건의 작성 입력2,280개를 `webpj-e1499-boosted-input-before.json`에 먼저 기록하고 Node26 전체를 다시 시작했다. 기존 두 로그 `webpj-e1499-node26.log`·`webpj-e1499-node26-final.log`도 보존한다.
