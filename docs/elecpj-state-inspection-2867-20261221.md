# 복구 상태의 독립 조회 reader(E2867)

CPP1527의 `InspectSavedStateWithHooks`를 Electron의 실제 `makeClientSavedStateReader`에 반영했다. EL-CP1527-2의 reader 기반만 완료했다. 시작 안내/broker가 아직 Apply를 호출하므로 EL-CP1527-1 전체와 실제 안내 통계 보존은 미완료다. HJOW-Athlon, 2026-12-21. [CPP 계약](testing/cpp-fort-inspection-1527-20261221.md), 실제 `SavedStateFileRead.cpp:52`의 독립 출력/원문 호출을 대조했다. CPP·원본·기존 fixture는 변경하지 않았다.

새 `inspect()`·`inspectImage(image)`는 원래976BYTE reader 본문과 같은 디스크/이미지 I/O를 사용한다. Player9×180·이전 이름256BYTE·owner/subscriber·세 꼬리 DWORD를 매번 독립 물리로 두고, CPP처럼 pending/metadata는 예약하지 않으며 실제 Core 초기화 함수를 쓴다. 현재 Client의 Player/Core/캐시/메타데이터/이름/복구 전역을 빌리지 않는다. 경로 이름 고리는 원문 I/O의 효과로 계속 소비한다. 기존 `read()`·`readImage()`는 Apply를 유지한다. 이미지 검증/안정 사본/FILE 공급은 공통 함수로 정리했으며 손상 입력을 Apply나 Legacy로 우회하지 않는다.

새12검사는 디스크/이미지 × 참가자1/2 × 종료0/1의8조합, 부재, 실제13번째 read의 예외/한 번 close, 손상 이미지 선거절, 현재 출력 getter 접근 자체 금지를 다룬다. signed 시각80000000의 반환, 비영 현재 통계/Player/Core/장부/캐시/현재 포인터/이름/복구 전역 불변과 원본 파일 불변을 확인한다. 이어 같은 자료를 Apply로 다시 읽어 원래 전체 출력과 반환0 뒤 부분 효과도 확인한다. 경로 고리는 읽기마다2, 부재1, 이미지 선거절0이다.

첫 새 검사 준비에서 Player 저장소를 초기화하지 않아 빈 기록에 쓰다가 범위 예외가 났다. 실제 Player 초기화를 명시하고 비영 입력을 그 뒤에 썼다. 두 번째 실행의 파일 비교는 Buffer/Uint8Array 하위 타입 차이로 실패했으며 동일 BYTE 사본으로 비교를 바로잡았다. 보존/SP/부분 효과 단언을 약화하지 않았다. 최초 실패는 `extracted/state-inspect-2867-focused-r1.log`·`-r2.log`에 보존했다.

새 검사와 기존 Client Apply·원본538관측/선택중단/예외 반납·실제 파일을 합쳐 Node26/22 각각29/29다. Electron lint/build·host/map·경계를 확인했다. 공유 웹 제품은 바뀌지 않아 웹 번들은 E2866의6,173,963바이트 그대로다. [JSON](elecpj-state-inspection-2867-20261221.json)에 로그/해시를 기록한다.

다음은 정기 Electron·Node26 전체 뒤 `RemoteLanRecovery`/실제 broker의 Inspect 선택과 두 startup 호출자 연결, 안내 열기/취소/실제 Apply·실제 창을 검증한다. 이 단위는 비회귀1이므로 Electron3/3·Node26 4/4·Node22 7/8이다. 실제 창·공격·포획·희생·승리·편집기 배치를 실행하지 않았다.
