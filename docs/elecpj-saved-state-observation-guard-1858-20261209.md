# E1858 EL-9e2c2 선택 관찰/guard — guard 취소와 관찰 보고서·976B 규칙 연결

2026-12-09, HJOW-Athlon. EL-9e2c2(선택 관찰/guard)를 닫았다. 직전 단위는 [E1857 전투 주기 저장](docs/elecpj-battle-reconnect-save-cycle-1857-20261209.md)다.

## 구현과 범위

- 웹 공용 `raw-saved-state-write.js` — guard 취소 전용 오류 `SavedStateGuardCancelled`를 두었다. `observeSavedStateWrite`는 이 취소만 `observationEnd(false)` 뒤 조용히 소비하고(이전 Native 파일과 복구 전역 보존), 다른 예외는 끝 보고 뒤 다시 던진다. 기존 E1780 동작(끝 보고·재던지기)은 그대로다.
- `elecpj/src/network/saved-state-file-writer.js` — `makeSavedStateFileWriteHooks(fileNames, device, currentFort, selection)`에 선택 `{observer, guard}`를 두었다. 선택이 없으면 기존 열기와 완전히 같다.
  - guard는 실제 FILE 생성/절삭 전에만 허용을 묻는다. 거짓이면 전용 취소를 던진다. guard 예외는 그대로 전파한다.
  - observer가 있으면 Begin/End 관찰·요청 이미지·성공 판정을 묶는다. 보고 규칙은 CPP `SavedStateWriterFile`과 같다(시도 번호·열림/닫힘·전체 쓰기 완전·스트림 오류·닫기 결과·요청 976바이트·이미지 976바이트·건전성, 중첩 재진입은 같은 실패 관찰에 누적하고 새 성공을 만들지 않는다). 관찰자 예외는 보고서에만 흡수한다.
- 대응표 `SavedStateFileWrite.cpp` 행 note에 E1858을 기록했다(partial 유지 — checkpoint 제품 부모는 e2c3/e3에 남는다).

## 검증

- 신규 `elecpj/tests/saved-state-observation-guard.test.mjs` 10건. 실제 한글 임시 사용자 루트·실제 main `SavedStateFile`·E1780 CPP 65요청/976바이트 입력으로 확인했다.
  - 전체 성공: 관찰 2회 통지, Begin 때 파일 미생성, 끝 성공·이미지＝파일 976바이트·규칙 전부 참.
  - guard 거부: 파일·디렉터리 미생성, 이전 3000바이트·전역 보존, 끝 실패·미열림·요청 0, 예외 없음, guard에 `!state.dat` 경로 전달.
  - guard 예외: 그대로 전파, 끝 실패, 파일 보존.
  - OS 쓰기 오류(2번째): CRT식 0/ferror로 계속 진행, 끝 실패·스트림 오류·미완전, 요청 976 그대로.
  - 짧은 쓰기: 975바이트 보존, 끝 실패·미완전·스트림 오류 없음.
  - close 실패 EOF: 예외 없이 끝 실패·닫기 결과 -1.
  - 중첩 재진입: 통지 2회·끝 실패·파일 없음.
  - 관찰자 예외: 보고서에만 흡수(파일·본문 정상/예외 보존), Begin/End 예외 모두 끝 실패로 기록.
  - 100바이트 꼬리: 정상 꼬리도 요청 100으로 성공 게시 거부.
  - 계약 위반 TypeError·취소 표시 없는 실패의 재던지기·표시 취소의 조용한 소비.
- 연관 회귀: `general-battle-reconnect-write`(E1780 재내보내기 경로)＋`saved-state-file-write`(E1781 기본 경로) 46/46, `battle-reconnect-save-cycle`(E1857 주기 경로) 2/2, 웹 `raw-campaign-session`·`login-front` 47/47, 웹 `login-timer/client-packets/skirmish` 76/76. elecpj lint·`port-map`(226행)·`boundaries`(57파일·29곳) 통과. 게임 창 실행은 없다.
- 정기 전체 회귀는 다음 차수에 수행한다.

## 다음 단위

E1859 EL-9e2c3 서버 장애 저장·checkpoint 거래(복구 저장소와 함께). 재접속(e3)·메타 Source(c1b)·메타 장면(EL-9d)은 그 다음이다.
