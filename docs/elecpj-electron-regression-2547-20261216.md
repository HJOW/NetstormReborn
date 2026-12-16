# E2547 Electron 정기 전체 회귀 실패

고정 소스 `fee0503c122a5c320dabbb3eea49fde6c9a29350`, Node.js 26.13.0, 사용자 자료 `extracted/e2547-electron-user-data` 격리. `node --test 'tests/*.test.mjs'` 결과 3,730/3,731 통과, 실패 1·취소/skip/todo 0, 1,460,937.92ms, 종료 코드 1이다. 로그는 `extracted/e2547-electron-full.log`다.

실패는 `netstorm-editor-state.test.mjs`의 Electron 합성 장면이 웹 Client 전역을 초기화한 다음 플랫폼을 Electron으로 교체하여 새 제품 NSInfo 공장에 웹 전역을 전달한 경우다. 실제 제품의 플랫폼 선행 초기화 순서를 시험 장면에 적용하는 E2548에서 수정한다. 이 결과는 전체 회귀 통과로 세지 않는다.
