// 실제 두 언어 메뉴·취소/15초 복구·Alt+Enter·전체화면 재실행을 같은 PID/정상 종료 드라이버로 확인한다.
// 사용: node elecpj/tools/smoke-fullscreen.mjs [새 결과 폴더]. AGENTS의 실제 창 실행 규칙을 따른다.
process.env.NETSTORM_QUIT_CASES = 'en-fullscreen,ko-fullscreen';
await import('./smoke-quit.mjs');
