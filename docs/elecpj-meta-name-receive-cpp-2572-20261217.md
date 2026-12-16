# E2572 메타 이름 수신 C++ 직접 대조

`elecpj/tools/meta-name-probe/receive.cpp`는 실제 cpppj `ClientChallengeGlobals`와 `ReceiveNativeMetaParticipantName`에 성공·비활성·미발견·종료 NUL이 없는 88h 입력을 전달한다. 실패 여부·번역/기술/지정 표시/정보 갱신 순서와 참가자 기록 460바이트 전체를 관측했다. 4행 3,746바이트 fixture `elecpj/tests/fixtures/meta-participant-receive-cpp-20261217.tsv`의 SHA-256은 `7f1451ea6630b8639d091e485a949d6a5ec1501bf7397469e6c998eb35ba249b`다. `extracted/e2572-meta-name-build`에서 실제 cpppj 제품 정적 라이브러리를 링크한 MSVC x64 Release 관측이며 원본 PE 실행은 아니다.

JS는 네 기록의 전체 바이트·실패와 호출 순서가 일치하며 잘린 입력의 부분 복사도 보존했다. Node26·22 관련 각 9/9, Electron lint·빌드·대응표·경계 통과. 실제 패킷 수신·표시 장치 결선과 참가자 생성/이동/삭제는 EL-9-22에 남는다. 제품 소스 변경이나 게임 창 실행은 없고 기준은 E2571 `835f4d9df`다.

정기 차수는 Electron 2/3, 웹 Node26 4/4, Node22 1/8이다. 다음은 웹 Node26 정기 전체 회귀다.
