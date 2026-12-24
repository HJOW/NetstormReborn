# CP1572 배포판 갱신(CP-AI20-Z1)

2026-12-24, HJOW-Athlon. 제품 1572/11.01(20차 개선 AI와 후속: 다리 우회·적 섬 연결)의 배포 ZIP을 새로 만들고 압축을 푼 설치본으로 실행을 확인했다. 제품 코드는 1572 커밋(`7b1b9bed1`) 그대로이며 이 단위에서 바꾸지 않았다. 원본 게임·기존 fixture·`AGENTS.md`는 수정하지 않았다.

| 항목 | 결과 |
| --- | --- |
| ZIP | `extracted/cpp-final-package-1572/NetstormReborn-11.01-cpppj-1572.zip`(Git 제외) |
| 크기/SHA-256 | 209,802,467바이트 / `90752b3be60478968dfae0d1a8565e9d8fd64c407a18153a37dba78a6d364fa0` |
| 포장 | `cpppj/package-cpppj.ps1 <경로> -NoBuild`, 항목 2,138개 |
| 전수 검사 | `tools/verify_cpp_package.py … --extract … --json …` 통과(원천 대조·필수 항목·금지 항목·EXE 글꼴 내장 0·BUILD_INFO 해시 일치) |
| 해제 | 2,138파일·254,573,957바이트 일치 |
| 실행 파일 | Netstorm.exe `33813422c4e847ce21bb459b70689a3763f7e48d6f1ad4fd3e09b79f3a020f6c`, R.exe `c7a71455dbeecfafddbd59379ef8046fcd8364def3d20e94f27af78c769415a7` |
| CLI | 설치본 `Netstorm.exe --help` 종료 0 |
| 메뉴 | 설치본 `--run game --window --frames 400`(고정 25ms) 종료 0 |
| 개선 AI | 설치본으로 캠페인 1-1을 아군 어려움·적 어려움 10000프레임: 두 AI 모두 `improved` 등록·평가, 종료 0·AI 원본 진단 0·오류 로그 0 |
| 기존 AI | 설치본으로 캠페인 1-2를 테스트 아군 없이 옵션 난이도(보통) 10000프레임: 개선 AI 등록 0, 종료 0·진단 0·오류 0 |
| 설치 불변 | 실행 전후 설치본 2,138파일의 SHA-256 목록이 같다 |

모든 실행은 `extracted/cpp-final-package-1572/` 아래 별도 `NETSTORM_USER_DATA`를 썼다. 기본 전체 회귀는 같은 제품 빌드의 1572 결과(5,553/5,553, 실패 0)다.

**1568과 달리 하지 않은 것:** 여섯 언어 표시·생산 비용·동봉 MOD·R/Node 멀티플레이의 설치본 재확인은 하지 않았다. 1572의 제품 변경은 AI 전략 계층뿐이고 그 경로들의 소스는 1566 뒤로 바뀌지 않았다. 필요하면 1568 절차([문서](cpp-final-package-1568-20261224.md))로 되풀이한다.
