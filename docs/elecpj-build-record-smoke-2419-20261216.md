# Electron 전투 건설 기록 실제 창 검사 — E2419

기준은 E2418 `d6e1c5d05`다. E2414에서 사용한 실제 캠페인 1-1 검사를 [smoke-build-record.mjs](../elecpj/tools/smoke-build-record.mjs)로 재현 가능하게 정리했다. 실행 전 AGENTS.md의 별도 창 확인·예외 규칙을 따른다.

```powershell
node elecpj/tools/smoke-build-record.mjs extracted/새-결과-경로
```

기존 결과 경로는 거부하며 인수를 생략하면 시간 기반 새 경로를 사용한다. Electron 사용자 데이터와 `0.rec`, JSON 보고는 결과 디렉터리에만 둔다. 캠페인 1-1에 진입해 실제 안내 버튼과 Pause 키로 진행한 다음, 시험에서만 `player.special=1`을 설정해 실제 Ctrl+F6으로 기록을 열고 닫는다. 레이블은 장치를 직접 호출한 합성 입력이며 유닛·다리 배치, 사제 포획/희생, 공격·승리는 수행하지 않는다. 자식 Electron 환경의 `ELECTRON_RUN_AS_NODE`와 `NODE_OPTIONS`만 제거한다.

`node elecpj/tools/smoke-build-record.mjs extracted/e2419-smoke-result`를 실제 Windows Electron 창에서 실행해 시작1·종료0, 합성 레이블의 실제 파일과 CRLF, 콘솔 오류0·프로세스 종료0을 확인했다(`extracted/e2419-smoke-result/report.json`). 기존 입력·서비스 관련 Node26 7/7, Electron lint·대응표/경계를 통과했다. 첫 lint에서 브라우저 `document` 전역 선언이 빠져 실패했고, 첫 수정 명령은 작업 디렉터리 오류로 실패했다. 선언을 추가한 뒤 lint가 통과했다. 이후 변경은 주석뿐이므로 실제 창을 다시 열지는 않았다.

이 검사는 인위 권한·합성 레이블을 사용하므로 자연 배치 기록이나 LAN 재생 전체 일치를 뜻하지 않는다.
