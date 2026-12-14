# E2277 — 건설 기록의 현재 Player 부착 경계

`startClientBuildReplay`는 E2276 프로세스를 만들고 바이트 판독이 끝난 뒤 현재 Player 기록과 battle owner를 읽는다. 해당 Player의 `+0x9c` DWORD가 WORD 범위인지 검사한 뒤 현재 재생 TYPE을 조회하고 같은 ProcessHost에 원문 flags `0x10`으로 부착한다. 부모가 비활성이어서 부착되지 않거나 Kernel 인계 전 실패하면 프로세스 context를 반납한다. Kernel 등록 뒤 Form 생성이 실패한 경우에는 이미 인계된 객체를 Kernel에 남긴다. playing은 C++처럼 이 반납만으로 0으로 바꾸지 않는다.

동일 풀·공장·Kernel·ProcessHost에서 기록 판독 → Player 기록 → owner → TYPE → host 조회 순서, 실제 source 부모/TYPE·Form 부착, source 범위 오류, 비활성 부모와 Kernel 등록 뒤 실제 Form 생성 실패를 검사했다. Node26.13.0·Node22.23.5 연관 검사 각각 26/26과 양쪽 lint·빌드, 웹 번들 최신성/배포 분리 3/3, 양쪽 대응표·Electron 경계가 통과했다. 실행 중인 게임이나 원본 파일을 변경하지 않았다.

이 함수의 입력은 현재 호출자가 공급하며 제품에는 아직 연결되지 않았다. 최신 `.rec` 선택과 안전한 파일 접근·F7 입력·제품 장치 및 실제 C++ 기록 재생 비교가 남는다. 이 검사는 인위적으로 만든 실제 JS 호스트 장면이며 C++/JS 전체 기록 재생 일치의 증거는 아니다.
