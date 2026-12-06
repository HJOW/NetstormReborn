# E1790 Native 로그인 관측 코드의 실제 BYTE 보존

2026-12-06, E1789 후속 바이트 감사를 완료했다. `native-login-receivers-probe.cpp`의 컴파일 당시 입력은 UTF-8/CRLF였으나 새 `text eol=lf` 속성 때문에 E1789의 Git 객체만 LF로 정규화됐다. 실제 관측 JSON에 기록한 소스 SHA와 다음 checkout의 소스 SHA가 달라지는 문제다.

해당 관측 코드 한 파일에 `-text`를 적용해 실제 컴파일한37개 CRLF/6,613BYTE를 보존했다. 기존 공백 검사 세 가지는 유지하고 `cr-at-eol`만 추가해 CR을 끝 공백으로 오인하지 않도록 했다. `git add --renormalize`로 기존 인덱스의 정규화 캐시도 갱신했다. 게임 JS·CPP 제품 본문·관측 fixture/부속 JSON·번들은 바꾸지 않았다.

인덱스의 소스 SHA256은 관측 JSON의 `e7aedfe0a9bd6d13635d83f42af777034845debf30760eaaadb1b2d788bbc139`와 일치한다. 동일 실제 CPP 실행물을 새 out 경로에 재실행해45행/13,415BYTE 전체가 기존 고정 fixture와 같음을 확인했다. fixture SHA는 `e61dd1caeb07c45ec68ea3b35977667cae1ec7982da1c0f204922a95d3b7f7ef` 그대로다. Native 집중6/6도2.9463184초에 통과했다.

양쪽 lint와 최종 인덱스 해시 감사가 통과했다. 관측 코드·수집기·CMake·독립 JS 입력 네 파일의 인덱스 SHA가 기록한 컴파일/수집 입력과 일치한다. 제품 코드 변경이 없어 번들/전체 회귀를 다시 실행하지 않으며, 다음 정기는 Electron·웹 Node26/22 모두 E1792를 유지한다. 다음 구현은 E1791의 장기 Client67h(c3b2)다.
