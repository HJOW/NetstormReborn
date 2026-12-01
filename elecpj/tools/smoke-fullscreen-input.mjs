// 실제 전체화면에서 원본 커서/F12·레터박스 밖 모니터 가장자리 스크롤·옵션 꺼짐을 확인한다.
// 사용: node elecpj/tools/smoke-fullscreen-input.mjs [새 결과 폴더]. 기존 두 언어 전환/재실행 검사도 함께 수행한다.
process.env.NETSTORM_FULLSCREEN_INPUT = '1';
await import('./smoke-fullscreen.mjs');
