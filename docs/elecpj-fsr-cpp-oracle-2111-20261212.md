# C++ FSR 픽셀 비교 기준 (E2111)

기존 cpppj `GpuPresenter`의 실제 Direct3D 11 FSR 1.0 EASU·RCAS 경로를 호출하는 독립 검사기를 만들었다. 숨은 검사 창에서 8×6 직접 색 입력을 48×36으로 확대하고 위쪽부터 RGBA8로 저장한다. 입력은 평탄색, 네 사분면, 비대칭 그라데이션, 대각선 네 종류다. 안티앨리어싱은 끄고 RCAS 선명도는 cpppj 기본 0.2를 사용한다. 게임 실행이나 사용자 설정 파일은 사용하지 않는다.

현재 cpppj `netstorm` Release 라이브러리 빌드를 확인한 뒤 Windows x64의 AMD Radeon(TM) Graphics에서 네 결과를 두 번 얻었고 각 파일의 SHA-256이 실행 간 일치했다. 48×36 크기·불투명 알파·평탄색과 사분면 방향, 소스와 출력의 해시를 Node26·22에서 검증했고 Electron lint도 통과했다. 검사 빌드·실행 기록은 `extracted/e2111-fsr-*`에 있다.

기준은 이 호스트와 드라이버의 실제 GPU 결과이므로 다른 GPU와 WebGL의 부동소수점 반올림이 완전히 같다고 가정하지 않는다. 아직 WebGL 픽셀은 비교하지 않았다. 원본 게임과 커스텀 맵 편집기의 유닛·다리 배치는 시험하지 않았다. [검사기](../elecpj/tools/fsr-cpp-oracle.cpp) · [입력과 해시](../elecpj/tests/fixtures/fsr-cpp-2111/manifest.json) · [검증](../elecpj/tests/fsr-cpp-fixtures.test.mjs)

E2113에서 소스 해시는 UTF-8의 CRLF를 LF로 정규화한 뒤 계산하도록 고쳤다. RGBA 파일은 Git의 텍스트 변환·텍스트 병합을 끄고, Windows `core.autocrlf=true` 별도 체크아웃에서 네 파일의 바이트 일치와 Node26·22 검사를 확인했다. 이전 E2111 해시 방식은 새 체크아웃과 다른 OS의 줄바꿈에서 실패할 수 있었다.

**2027-01-01 재확인.** CP1607이 `GpuPresenter.cpp`를 바꿔 기록한 소스 해시가 낡았고 전체 회귀에서 이 시험 1건이 실패했다. 현재 cpppj Release 라이브러리로 검사기를 다시 빌드해 두 번 실행한 결과, 네 그림이 저장된 기준과 바이트까지 같았다(같은 PC와 GPU). FSR 1.0의 결과는 그대로이므로 `manifest.json`의 그 해시만 갱신했다. `GpuPresenter.cpp`나 `FsrConstants.cpp`를 바꾸면 이 확인을 함께 한다.
