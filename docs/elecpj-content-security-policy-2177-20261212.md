# Electron 콘텐츠 보안 정책과 모드 실행 (E2177)

Electron 진입 문서에 CSP를 추가했다. 게임 자료·글꼴·스크립트는 앱 출처를 사용하고, 이미지·미디어의 데이터/Blob, 모드 iframe과 Blob Worker에 필요한 경로를 허용한다. `connect-src 'self'`로 임의 HTTP 연결을 제한하며 객체·base URL·폼 제출을 차단한다. LAN은 Electron의 별도 제한 IPC를 사용하므로 HTTP 허용으로 대체하지 않는다.

현재 모드는 불투명 `srcdoc` iframe의 인라인 bootstrap과 Blob Worker 안의 SES 컴파일을 사용하며 부모 정책도 자식에게 상속된다. 따라서 부모의 `script-src`에 `unsafe-inline`과 `unsafe-eval`을 허용해야 현 구조가 동작한다. 이는 최상위 문서에도 적용되는 보안상 제약이며, 개발 Electron은 `unsafe-eval` 보안 경고를 표시했다. 모드 iframe 자체에는 기존 `connect-src 'none'` 등 별도 정책과 sandbox가 적용된다. 이 변경만으로 인라인 스크립트나 eval 공격을 차단한다고 주장하지 않는다.

격리 사용자 자료의 실제 Electron에서 모드를 설치하고 캠페인 1-1에 진입해 시작·반복·종료 이벤트와 여섯 SP 사본을 확인했다. 125 게임초 관찰 동안 모드 오류·페이지/콘솔 오류·CSP 위반은 없었고 정상 종료 코드 0이었다(`extracted/e2177-csp-mod/report.json`). 시험은 공격·포획·승리를 재현하지 않았다. 별도 실제 창에서 로컬 HTTP 테스트 주소에 대한 fetch가 `connect-src` 위반으로 거부되는 것도 확인했다(`extracted/e2177-csp-block-final/report.json`); 이것은 의도한 차단 시험으로 정상 실행 위반 0과 구분한다.

Electron lint와 웹 경계 검사가 통과했다. 재현은 `node elecpj/tools/smoke-mod-sp.mjs <새 결과 폴더>`와 `node elecpj/tools/smoke-csp-policy.mjs <새 결과 폴더>`다. 실제 창 실행은 AGENTS.md의 확인 규칙과 호스트 예외를 따른다. 실제 모든 모드·플랫폼의 호환성을 보장하는 결과는 아니며, 인라인/eval 허용을 없애려면 모드 bootstrap과 Worker 제공 구조를 바꾼 뒤 다시 검증해야 한다.
