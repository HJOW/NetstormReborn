# E1880 — MOD 공개 SP 사본 정규화(WB-MODSP-1)

2026-12-10, HJOW-Athlon(실제 창 확인 예외). **WB-MODSP-1 완료.** 공통 계약은 [7절](user-reports-sendall-ai-energy-20261210.md#mod-sp-copy), CPP 근거는 [CP1462](exe/cpp-mod-sp-snapshot-1462-20261210.md)다.

## 변경과 재현

`ModGameHost.snapshot`은 실제 `session.sp(owner)`가 반환한 유한 값의 **공개 사본만** `trunc(clamp(raw,0,4294967295))`로 만든다. 실제 float 지갑·AI 지갑·비용·송금·게임 난수는 수정하지 않는다. NaN/무한대는 `ModError(invalidArgument)`로 남기고 외부 `validateModSnapshot`의 음수·소수·상한 초과 거부도 유지한다. 새 공개 API나 스키마 변경은 없다.

이전 커밋 `e10c218d3`의 호스트 원문을 읽기 전용 ESM으로 불러 같은 외곽 입력을 대조했다. -600.5와775.75 모두 이전에는 ‘스톰 파워 범위 오류’이고 현재는 각각0·775다(`extracted/webpj-modsp-before-after-1880.json`). 원본 SP 저장소는 float 비트를 저장하며 음수/소수를 허용한다(공통 계약·CP1462). 자연 게임에서 음수가 생기는 경로 전체를 이번에 규명/수정한 것은 아니다.

## 검증

- 집중41/41(`mod-game-host`·`mod-api`·`mod-manager`). 실제 ScrambledSpStore의 유한11입력·부호0·float32 반올림·상한, SP 비트/분산 배열·공용 난수 불변, 비유한3개 명시 오류, 외부 잘못된3개 입력의 엄격 검증을 포함한다.
- 웹/Electron lint·번들 빌드 통과. 웹 번들6,074,914바이트.
- 실제 MOD 미설치: 웹/Electron 모두 실제 TheWarBegins AI(owner2)에6개 입력을 넣어 호스트 조회 직전/직후 SP 분산 배열·AI 본체·게임 난수 불변6/6을 확인했다. AI 지갑과SP를 -600으로 맞춘 뒤 정상 프레임125게임초에서 음수 조회는 각각7,482·7,499회, 페이지/console 오류0이다. Electron 종료0. 자료: `extracted/webpj-modsp-1880-empty/`·`elecpj-modsp-1880-empty/`의 report.json·mission.png.
- MOD1개 활성: 웹/Electron 모두6개 공개 값0·775·0·5000·4294967295·0, 조회 불변6/6. 이후125게임초 동안 실제 AI 음수 조회7,487·7,510회, tick 각123건·종료 사건 지속, 모드 활성 유지·lastError null·페이지/console 오류0, Electron 종료0이다. 자료: `extracted/webpj-modsp-1880-active-b/`·`elecpj-modsp-1880-active-b/`.
- 네 실행 결과를 별도 집계해24/24 즉시 조회 불변과 오류0을 재확인했다(`extracted/modsp-live-1880-summary.json`). 경고는 기존 Electron 개발 CSP(EL-12 후속)와 SES의 미지원 Iterator 메서드 제거 안내뿐이며 MOD runtimeError/hostError는0이다.
- MOD 관련 전체 집중91/91(`extracted/webpj-mod-all-1880.log`), 공유 경계56파일·직접throw28곳/14파일 통과. 고정 시각 오라클 모드는 기존대로 ModManager forcedOff라 게임 코어/화면/난수 경로가 바뀌지 않는다. Electron E1880 정기 전체3,114/3,114(538,701ms), 실패/취소/건너뜀/todo0을 실제 창 종료 뒤 확인했다(`extracted/elecpj-full-1880.log`). 다음 Electron 정기는 E1883, 웹 전체 정기는 E1882로 유지한다. 웹의 마지막 전체는 E1878(수정 전)이며 이번 단위는 MOD 관련91/91과 실제 실행으로 검증했다.

## 관측 도구와 한계

`node elecpj/tools/smoke-mod-sp.mjs [--web] [--empty] <보고서 폴더>`를 쓴다. 각 실행은 격리 프로필이며 고정 시각 모드(모드를 끄는 경로)를 사용하지 않는다. 첫 안내를 실제 클릭하고 단순 진입·대기로 검사한다.6개 입력은 -600.5·775.75·-0·5000·4294967296·0.75, 기대 공개 값은0·775·0·5000·4294967295·0이다. 장시간 조건은 시험 입력으로 AI의 signed 지갑과 실제 SP를 -600에 맞춘 뒤 플레이어/AI 판단을 그대로 진행하며 실제 음수 읽기 횟수를 센다. ‘모두 보내기 후 자연 음수’ 장면을 그대로 재현한 것으로 세지 않는다.

첫 활성 탐침의 실패 원인은 검증 도구가 `ModManager.end`에 공개 계약에 없는 사유 `sp-probe`를 넘겨 `sessionEnd: invalidArgument: 미션 종료 사유 오류`로 모드를 끈 것이다. `replace`로 고쳤고 최초 실패는 성공으로 합산하지 않는다. 미설치 경로는 VM이 없어 이 분기에 도달하지 않았고 정상 통과했다. 오류 상세 수집을 보강했다.

마감 점검: 웹 대응표1,160행·오류0, 번들 신선도/웹-EL 분리 집중3/3(`extracted/webpj-modsp-boundary-1880.log`), 최종 변경 파일 lint와 `git diff --check` 통과. 새 웹 모듈은 없으며 기존 MOD 전용 호스트 안의 변환만 바꿨다.
