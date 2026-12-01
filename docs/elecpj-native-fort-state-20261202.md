# 실제 Native Fort 준비 부모 — WB04-E1577

CPP `UberEditor.inc`의 `PrepareNativeFortState`(452b8a9d4122f8104060daeb6d202a639041b463)를 Electron 전용 `native-fort-state.js`에 연결했다. 같은 `cleanupClientStateWorld(0)`가 실제 Client 연결/Player/Kernel/Core/Pool/Template을 정리한다. Editor 진입은 기존 `prepareNativeEditorEntry`로 출처·배경 첫BYTE·이전 Battle 통지를 처리한다. Chat 부모 숨김과 이전 listener 반납 뒤 새 `EditorLocalTransport`를 만들고, Client 공통 기본값 설치 후 현재 포트로 연다.

같은 Fort 모드·Editor 선택 DWORD·server/boss·Player1 Core·Native 카메라·청크·87BYTE 옵션·FC4를 원문 순서로 갱신한다. State3 공통 경로는 Editor 전용 앞단과 네 DWORD 쓰기를 생략한다. 기본 수신기는 E1575의 실제 공통12F이며 아직 이식하지 않은 Native/LAN 묶음을 임시 성공으로 채우지 않는다. `publishPacketSource`와 Chat/UI는 선택 위치에서 요구하는 외부 장치다. 제품 packet-source coordinator와 DOM 연결은 후속으로 유지한다.

context에는 공통 State cleanup의 장기 owner들과 같은 Client 메서드, `editor{transport,hooks()}`·HTML 전역·미션 옵션87BYTE를 전달한다. 클라이언트의 화면 폭/높이 메서드는 실제 Native 카메라 초기화 위치에서 읽는다. 새 전송은 실제 Client Player/Registry를 사용하며 자기 양끝을 직접 정리한다. 누락된 선택 장치는 도달 위치에서 실패하고 앞선 cleanup/Player 변경/부분 전송을 되돌리지 않는다.

새5건은 실제 전체 정리 뒤 Player 재생성·Core/기본F·카메라/청크/옵션, 이전 listener가 있는 State3 재진입, 잘못된 State/누락 장치, 포트·화면·옵션의 늦은 실패를 검사한다. Native prefix에서 만든 같은 Client를 외곽 Session과 전체 TEST01 checkpoint에 직접 이어 World 완료도 확인했다. 그 시점의 loaded는 계속 false이며 최종 State/UI 공개를 합성하지 않는다.

Node26 집중5/5(14.757초, `elecpj/out/e1577-focused.log`)·Node22 같은5/5(30.482초, `e1577-node22-focused.log`), Electron 전체259/259(122.954초, `e1577-electron-tests.log`)와 Electron lint/빌드를 통과했다. 실패/취소/미실행0이다. 새 부모는 제품 bootstrap 밖이며 번들은5,927,755BYTE로E1576과 같다. 공유 웹 소스/번들은 수정하지 않았고 E1576 정기 Node26→Node22는 그 소스로 계속 순차 실행한다.

초기 새 시험에서 미등록 snapshot의 NULL·읽기 전용 getter 호출 계약과 전체 cleanup의 출처0 쓰기를 잘못 기대한 부분을 수정했다. 제품 계산은 바꾸지 않았다. 외부 UI/오디오/시계 장치는 호출을 관측하고, 정리·Player·Core·전송·카메라·청크·옵션·World는 실제 구현을 사용했다. 게임 창은 실행하지 않았다.
