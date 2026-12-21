# AI 워크샾 업그레이드 중복 청구 교정(E2849)

실제 공유 Session에서 비용800의 Sun Workshop을 예산1200으로 업그레이드하면58h 수신 때400, 정상 Kernel 완료 때-400이 됐다. 수신의 `hp.addSp`가 동일 AI 지갑까지 차감한 뒤 완료의 `RawAiFactoryProduction.upgraded`가 비용을 다시 빼는 결선 중복이었다. 원시 입력/전후 로그는 `extracted/ai-upgrade-2849-{probe.mjs,before.log,after.log}`다. 첫 진단의 level 필드는 실제 레벨 필드가 아니었으므로 이후 검사에서는 상태BYTE+11 상위3비트와 실제 사건 제거로 완료를 확인했다.

`upgraded(token, factory, paid=false)`의 기존 두 인자 원문 호출은 비용/데모/목록 처리 순서를 유지한다. 실제 Session 완료 통지만 paid=true를 보내 생산 목록 재등록 뒤 재청구를 생략한다. 현재 요청 수신에서 지불한 비용이 최종 비용이며 완료 때 바뀐 TYPE 비용을 다시 읽어 청구하지 않는다. CPP에는 이번 교정을 반영하지 않았고 웹 대응표의 기존 base도 유지했다.

실제 Session/58h/Kernel의 새6건은 예산800·801·1200, 대기 중 다른 유닛 생산, 연속2회 업그레이드, 수신 뒤 비용 변화를 검증한다. 완료 레벨/생존/예약 제거·잔액·표시SP·사람 자금 보존을 확인했다. 최종 공유 관련56/56, Node22 집중17/17, Electron Native 설치/건설/World pin 관련7/7, 웹 관문12/12, Electron host/map5/5와 양쪽 lint/build·대응표/공유 경계가 통과했다. 웹 번들6,171,341바이트·공개 자산511개·공유 경계56파일/직접 throw28곳이다.

Chromium 현재 운영 번들의 실제 스커미시에서도 통과했다. 실제 신전/워크샾 건설 뒤 초기 시설 선택 대기열 한 건을 시험 입력으로 준비하고 공개 `manageAiFactories(2)`를 호출했다. 원래 event4와 실제58h 송신을 관측했고 다음 프레임 원래 수신의 event3·1200→400,700개25ms 프레임 뒤 실제 레벨1·사건3/4 제거·생산 목록 복귀·400 유지·오류0을 확인했다. 송신/수신 결과나 완공 상태는 주입하지 않았다. 전체 자연 전략 선택은 고정한 검사다. 화면은 `extracted/webpj-ai-upgrade-2849-runtime/`, 로그는 `extracted/ai-upgrade-2849-web-runtime.log`, [집계](webpj-elecpj-ai-upgrade-2849-20261221.json)에 있다.

워크샾 중복 청구 소단위는 완료했다. WB/EL-AIPROD 전체는 아직 미완료이며 요청 대기 중 다른 생산과 최종 업그레이드 수신 예산 재검사, 자연 자동 전략과 새 Electron ZIP 자체 확인을 계속한다. 포획·공격·승리/편집기 배치는 실행하지 않았다. 비회귀1단위 뒤 Electron1/3·Node26 2/4·Node22 4/8이다.
