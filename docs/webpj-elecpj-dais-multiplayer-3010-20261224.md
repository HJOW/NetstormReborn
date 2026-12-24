# E3010 — LAN 희생 Dais 훅 결선(CPP1564~1565, EL-CP1564-1·EL-CM-DAIS-MP-1) (2026-12-24)

작업 PC HJOW-Athlon. 공유 웹 코드 변경이며 webpj 단독 경로는 바뀌지 않는다(미션·스커미시는 `missionPost`라 Dais가 이 훅을 부르지 않고, 고정 두 Tell 섹션은 같은 값이다).

- 새 `webpj/www/core/raw-dais-multiplayer.js`: `daisSacrificeTell(notice, players)` — Stormpower/Upgrade 고정 섹션, `MultiplayerPriestDead(현재 색, 현재 이름, TeamFinished)`, `MultiplayerOtherPriestDead(원래 색, 원래 이름, 현재 색, 현재 이름)`(색 `~q ~l ~r ~w ~u ~s ~y ~d ~a`, 이름은 9 Player 표 +12의 32BYTE NUL, 256BYTE 한도). `advanceLocalRank(argument, hooks)` — 원문 `0044fa00` 순서(rank +1·최대값 제한 → 접두 갱신 → [인수 0만] flags 4/10 기술 내용물 삭제 → 기본 기술 3개 → 테마 기술(subscriber%3) → `NewRank(rank+1)` → snapshot → 복구 저장).
- `raw-campaign-session.js`: `battleTeamFinished()`(RawBattleCompletion.teamFinished), `advanceLocalRank(argument)`(Core 조회·noIsland TYPE B/C 프레임 곱-1·`services.fortTechnologyUi`·`RawContainedFinder`·Fort 사제 준비와 같은 기본/테마 기술 규칙·snapshot·Login 복구 저장).
- `raw-campaign-session-ritual.js`: `chat`이 사망 안내도 보내고, `localSpecial`·`multiplayerStatus`가 위 두 진입을 쓴다(전에는 던지는 기본값).
- 시험: `raw-dais-multiplayer.test.mjs` 2건, 웹 Dais·의식·희생·제단·전투 종료·Session 82파일 865건(옛 "LAN 사망 안내 미연결" 기대 1건을 새 계약으로 갱신), elecpj LAN·전투 시작·Dais 371건, 웹 번들 재생성·`bundle-fresh`, elecpj `npm run build` 통과.
- 남음: 실제 LAN 두 참가자에서 준비한 희생(주최 rank·NewRank·상대 사망 Warning·Fort/복구 Core 일치) 확인 — CPP는 시험 전용 `test-prepare-lan-sacrifice`로 했다. elecpj에는 같은 준비 장치가 없어 단위 시험까지만 확인했다. DN 쪽은 DN-CP1564-1.
