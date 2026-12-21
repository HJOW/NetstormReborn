# Electron 난이도 파일 호환과 새 ZIP 확인(E2821)

소스 `168621a0c`에서 새 Windows x64 배포본을 만들고 HJOW-Athlon의 실제 창으로 EL-DIFF-1을 마쳤다. 이번 제품 소스 변경은 없으며 파일 호환 회귀 검사1개를 추가했다. 공유 계산/결과 해금은 E2817~E2820이고 자연 최종 승리는 계속 사용자 확인이다.

`package-windows.ps1 -Architecture x64 -OutputFile <새ZIP>`을 실행했다. ZIP은315,149,299바이트·2,252항목이고 SHA-256은 `18744f9a91f3a8d9192d6b655c701c02edaad9a5716339ef02db6a29c89b4f5a`다. 압축 해제 Netstorm.exe SHA-256은 `9c3f651dd0d5d4de21583b8a9fcc3e75e0936b6f9b4a2efbf8e4c106649ecf39`다. 패키지 검증을 거쳐 개발 소스 대신 이 실행 파일을 사용했다. [집계/실제 관측](elecpj-difficulty-package-2821-20261221.json)

## 실제 파일과 창

프로필은 모두 `extracted/elecpj-difficulty-2821/user-*-r2`다. 두 해금 키를 사전 저장한 프로필과 키가 없는 프로필을 기존 OptionsFileStore로 준비하고, 독립 게임 프로세스4회를 순서대로 실행했다.

- 잠긴 저장 선택5는 실제 Options에서 보통에 체크했고 쉬움/보통/어려움만 보였다. 스커미시 AI별 목록에도 양끝이 없었다. 실제 쉬움 선택 후 종료해 native 파일의 difficulty1·해금0/0을 확인했다.
- 사전 해금 프로필은 한국어5단계가 순서대로 보였고 아주 어려움5에 체크했다. 실제 메인 선택을 아주 쉬움4, 스커미시 AI1을 아주 어려움5로 바꾼 뒤 종료했다. 별도 Config 객체로 실제 options.cfg를 재읽어4·1·1·5를 확인했다.
- 같은 파일의 별도 게임 재실행에서 아주 쉬움 체크와 AI1 아주 어려움을 복구했다. Reset All 취소는 해금을 보존했다. 다시 확인 후 초기화는 게임을 종료하고 settings 값들을 비웠다.
- 초기화한 파일로 네 번째 실행에서 두 해금0/0·기본 난이도0(유효 보통)을 확인했다. 각 실행의 정상 종료0, pageerror/console error0·외부HTTP 요청0이다. 실제5단계/AI별 선택 PNG도 열어 배치/문구를 확인했다.

이 단위의 해금 UI/저장은 사전 해금 프로필 확인이다. 실제 결과를 통한 해금은 웹 E2820의1-3 Failed 검증과 공유 구현을 사용하며 Electron의 최종 자연 승리를 대신하지 않는다.

## 검사와 실패 교정

`options-file-store.test.mjs`에 기존 Config 구현으로5단계 저장 번호·공통 해금 키·AI별 값·잠긴 값 해석·Reset All을 재읽는 회귀 검사를 추가해7/7·Electron lint가 통과했다. 새 인코딩/해독 구현이나 파일 형식 변경은 없다.

첫 파일 대조와 첫 실제 실행의 디스크 대조에서 GameData와 Config의 API를 혼동해 `Config.getInt`를 호출했다. 제품 문제가 아니라 검사 코드 오류였으며 기존 `getRaw` 결과의 정수 읽기로 고쳤다. 첫 실제 게임은 잠금 목록 확인/정상 종료0까지 마쳤고, 첫 실패 보고는 별도 보존했다. 새 r2 사용자 루트에서 전체4회 검사를 다시 실행했다.

ZIP/압축 해제본·원시 보고/PNG·검사 스크립트는 `extracted/elecpj-difficulty-2821/`과 `extracted/elecpj-difficulty-2821-smoke.mjs`에 있다(Git 제외). 파일 검사 로그는 `extracted/elecpj-difficulty-2821-file-r2.log`다. 전체 회귀와 실제 창을 겹치지 않았다. 현재 차수는 Electron2/3·웹 Node26 4/4·Node22 5/8이며 다음은 웹 Node26 전체 회귀다.
