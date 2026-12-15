# 건설 기록 CRT 서식 — WB E2406

Electron 건설 기록에서 사용할 원본 `%s (%f, %f) canon=%d rotation=%d delta=%f`의 한 줄을 좁은 이름 바이트, float32의 소수 여섯 자리 및 부호 있는 32비트 정수로 만든다. float의 이진 값을 정수 비율로 반올림해 음수 0과 큰 값·무한대·NaN도 보존한다. 반환은 LF 종료 원문이며 Windows 파일의 CRLF 변환은 실제 파일 장치가 맡는다. 웹에서 제외된 Ctrl+F6과 기록 파일 기능은 바꾸지 않았다.

별도 Windows x64 CRT 관측기 세 개를 `elecpj/tools/observed-build-record-format/`에 보존했다. 결정된 float32 비트 4,096개·특수값 12개·전체 기록 네 줄의 실제 출력과 해시는 `elecpj/tests/fixtures/build-record-format-cpp-20261216/`에 있다. 같은 소스의 새 Release 빌드가 세 원문 바이트를 그대로 재현했다. 이는 전체 float32 공간을 빠짐없이 검사한 결과는 아니다.

신호 NaN 입력의 프로젝트 JIT 제한 검사와 기본 JIT 50회 반복 검사를 포함해 Node26·22 각 4/4, Electron lint/build·대응표·경계가 통과했다. `core.autocrlf=true` 체크아웃에서도 fixture 네 파일의 SHA-256이 모두 같다. 원본 자료와 EXE별 해시는 fixture manifest에 기록했다.

이 서식은 아직 실제 건설 기록기에 연결되지 않았다. 기록기 생성·파일 수명·IPC·Ctrl+F6·배치와 레이블, 실패 처리 및 실제 LAN 재생은 미완료다. E2396의 기록기 token을 임의로 주입한 기존 진단은 정상 구현이나 전체 일치로 취급하지 않는다.
