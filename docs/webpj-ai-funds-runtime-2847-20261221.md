# 실제 웹 적 AI 생산 자금 경계(E2847)

Chromium의 현재 운영 번들에서 독립 스커미시 6회를 실행해 TYPE71 비용200의199/200/201SP와 TYPE78 비용300의299/300/301SP가 모두 통과했다. 적 AI2·데모0을 확인했고 실제 신전과 Sun Workshop을 정상 배치·완공한 뒤 공개 `session.deployAi`를 호출했다. 초기 시작 섬·예산·생산 등록/준비 재고·다른 전략 주기만 시험 입력으로 고정했다. 배치 허용 여부, 객체/HP/완공 상태나 비용 차감 결과를 주입하지 않았다.

부족한 두 경우는 요청 false·새 객체0·지갑/표시 SP 불변·준비 재고 보존과 전체 Pool/AI 본체 바이트·Kernel 수 불변을 확인했다. 일치/충분한 네 경우는 실제 객체1·기존 재고 반납·정확 차감과 원래25ms 프레임을 통한 완공·잔액0/1·객체 생존을 확인했다. 모든 pageerror/console error는0이다. 화면을 해당 AI 시설/유닛으로 이동해 결과 PNG도 보존하고 확인했다. 화면의 왼쪽5000SP는 사람 플레이어 자금이며 적 AI 지갑은 보고서에서 별도로 읽었다.

공유 도구 `tools/testing/ai-production-ui.mjs`와 웹 E2E `webpj/e2e/ai-production-funds.spec.js`로 재실행할 수 있다. 재실행은 기존 증거를 덮어쓰지 않도록 새 `NETSTORM_AI_FUNDS_OUTPUT` 폴더를 지정한다. 최종6/6은 약1.7분이며 원시 로그 `extracted/webpj-ai-funds-2847-full.log`, 보고/화면은 `extracted/webpj-ai-funds-2847-runtime-full/`와 [집계](webpj-ai-funds-runtime-2847-20261221.json)에 있다. 두 파일 문법 검사와 웹 E2E lint도 통과했다. 처음 문법/lint 명령의 작업 디렉터리 상대 경로를 교정한 뒤 성공했다.

이번 단위는 실제 브라우저/Client/Session/AI 배치·건설 경로 검사다. 미션 선택에는 기존 `_beginSkirmish`를 직접 사용했고 자연 전략의 생산 선택은 고정했으므로 자연 자동 전략 완료로 합산하지 않는다. 업그레이드 자금 정합과 Electron 새 ZIP의 자체 경계는 남는다. 포획·희생·공격·승리나 편집기 배치는 실행하지 않았다. 제품 소스/번들은 이번에 바꾸지 않았다.

비회귀1단위를 더해 Electron3/3·Node26 1/4·Node22 3/8이다. 다음은 지금 Electron 정기 전체다.
