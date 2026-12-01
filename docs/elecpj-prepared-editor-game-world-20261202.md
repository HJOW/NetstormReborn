# 실제 GameWorld의 명시 지연 설치 — WB04-E1580

CPP `GameWorld.cpp`의 지연 생성/PreparingFort/CompleteFortInstall(a3bea51fa0729e30332302799c4fdedf16effe93)을 공유 GameWorld의 플랫폼 중립 API로 연결했다. `services.deferInstallation`은 준비된 같은 Client/World와 실제 packetTransport·비로그인 계약을 요구한다. 기존 캠페인 로그인은 기존 경로를 유지한다. Editor 전용 코드/모드 선택은 Electron의 서비스 조립에만 있다.

지연 World는 실제 Session·카메라·자산 표시기를 만들되 connecting/preparingInstallation을 유지한다. 기존 프레임 관문과 별도 자원 프레임 관문으로 최종 설치 전 실행을 막는다. `completeDeferredInstallation(commit)`은 실제 UI/State commit이 동기 정상 복귀하고 같은 Session의 실제 loaded가 공개된 뒤에만 대기 팔레트·표시 목록을 갱신하고 두 관문을 연다. `session.installationReady()`는 loaded를 조회할 뿐 State/World/UI를 완료하지 않는다. 완료 callback/비동기/후단 실패는 이미 수행한 효과와 설치 대기를 유지한다.

추가3건은 실제 Native 준비·같은 Client 서비스·기존 TEST01/신규 checkpoint·UI/State ret·GameWorld 최종 공개·입력 생성·Kernel 프레임 준비/표시 목록을 연결한다. GameWorld가 같은 전체 Runtime 배송 owner로 공개된다. 잘못된 지연 계약은 Client 대여/Player 쓰기 전에 거부하며 callback 실패와 반납 뒤 조회도 검사한다. 처음 시험에서 실제 CameraHome이 필요로 하는 화면 장치 경계가 빠진 오류를 발견해 실제 카메라 목표를 Renderer/snapshot에 적용하는 시험 장치를 연결했다. 게임 계산을 임시 성공으로 바꾸지 않았다.

Node26 집중3/3(13.806초, `elecpj/out/e1580-focused.log`)을 통과했다. Node22 같은3/3(30.040초, `elecpj/out/e1580-node22-focused.log`)·기존 캠페인 GameWorld5/5(32.358초, `extracted/webpj-e1580-node22-game-world.log`), 양쪽 lint/빌드·Electron 전체272/272(141.499초, `e1580-electron-tests.log`)·웹 대응표1160행 오류0/전자판210행·경계57파일을 통과했다. 실패/취소/미실행0이다. 웹 번들5,908,495BYTE·Electron5,928,671BYTE이며 정기 Node26 전체도 이 최종 공유 소스/번들에서7,118/7,118(821.390초, `extracted/webpj-e1580-node26-tests.log`)을 완료했다. 그동안E1581은Electron 전용 소스/시험만 변경했다. 실제 창/DOM·편집 입력·State4 제품 프레임은 후속이다.

공유 소스를 바꾸기 전에 이전E1576 정기 Node26→Node22 전체는 각각7,118/7,118(832.848초·1,016.832초)으로 완료했다. 실패/취소/미실행0이다. 두 로그는 `extracted/webpj-e1576-node26-tests.log`·`webpj-e1576-node22-tests.log`이며 이 결과를E1580 이후 소스의 전체 회귀로 대신하지 않는다.
