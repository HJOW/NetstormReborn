// 실제 Electron PID/메뉴/창 닫기 드라이버로 영어·한국어 해상도 즉시 적용을 검사한다.
// 사용: node elecpj/tools/smoke-display.mjs [새 결과 폴더]. AGENTS의 실제 창 실행 확인 규칙을 따른다.
process.env.NETSTORM_QUIT_CASES = 'en-display,ko-display';
await import('./smoke-quit.mjs');
