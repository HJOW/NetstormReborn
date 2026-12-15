# 전체 재생 입력·표면 목록 관측 빌드 — WB E2373

E2365의 검사 실행본은 표면 원문을 관측하지만 시각·소켓 등 재생 기록은 꺼져 있었다. 기존 빌드를 보존하고 `extracted/e2373-full-scene/`에 별도 Release 실행본을 빌드했다. 패킷·시간·프레임·CRT clock·State/SP 할당·소켓과 GameAux·Session 사건·Gameplay·표면 TYPE/공간·LocalState·Registry·표면 목록을 함께 켰다. 원격 수입 할당은 선택하지 않았다.

CMake 구성과 Release 빌드가 성공했고 선택 플래그를 캐시에서 확인했다. 실행 파일 SHA-256은 `2c3bb6ecee3fba54b388780e8854df5df59c215bb6984fb0658bfa546a3a0ee4`다. Electron lint·대응표·공유 경계가 통과했다. 빌드 로그는 `extracted/e2373-full-scene-configure.log`, `extracted/e2373-full-scene-build.log`다.

실제 세 참가자 수집·원문 보존·같은 입력 재생은 이 빌드만으로 완료되지 않는다. 사용자 저장 루트와 원본 파일은 변경하지 않았다.
