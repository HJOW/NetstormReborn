# FSR 배포 고지 (E2121)

Electron 배포 스크립트는 AMD FSR 1.0의 `LICENSE.txt`와 원본 `ffx_a.h`, `ffx_fsr1.h`를 배포 폴더의 `licenses/amd-fsr1`에 복사한다. 공통 헤더에 있는 AMD 외 기여자의 고지까지 그대로 전달하기 위한 것이다. 기존 파일은 덮어쓰지 않으며 배포 검증은 세 파일의 바이트를 원본과 비교한다.

Node 26·22 집중 검사는 각각 복사 바이트, 추가 기여자 고지 및 재복사 거부를 통과했다. Electron lint도 통과했다. 실제 Windows x64 패키지 생성과 필수 자료·고지 검증도 성공했다(`extracted/e2121-packages/build-1Ztqds/Netstorm-win32-x64`). 이 패키지는 당시 기존 제품 번들이며, 독립 FSR 장치를 사용자 화면에 연결한 패키지는 아니다.
