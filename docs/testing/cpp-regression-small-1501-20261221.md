# cpppj 소규모 회귀 실패 판정 (1501)

2026-12-18의 세 묶음을 제품 1500 기반 Release로 다시 빌드해 판정했다. 제품 실행 코드는 수정하지 않았다.

- 채팅: `ChatWindowClient_EnterActualPacketQueueRelayAndSharedLog`는 실제 `EditorLocalTransport`를 만들었으나 Client의 실제 `ClientPacketSources` 장부에 공개하지 않아 연결 노드의 수명 조회가 예외로 끝났다. 검사에서 같은 장치를 `shared_ptr`로 소유하고 제품과 같은 경로에 공개했다. 패킷 큐·중계·로그·무시·행동 메시지 단언을 유지했으며 전체 69/69 통과했다.
- 메시지: 기존 미지원 검사 입력 18은 이미 자원 지급 안내로 구현되었다. 아직 지원하지 않는 19로 바꾸고 미지원 예외 및 생성 전 효과 없음, 별도 Challenge 이름 장치 누락의 효과 순서 단언을 유지했다. 전체 75/75 통과했다.
- MOD: 두 Web 파일의 Git 저장 바이트와 C++ 복사본은 LF로 같으나 Windows `core.autocrlf` 체크아웃만 CRLF로 바뀌어 바이트 비교가 실패했다. `.gitattributes`에서 두 Web 파일을 LF로 고정하고 현재 작업본도 LF로 맞췄다. 원문 바이트 동일 검사 자체를 유지했고 전체 13/13 통과했다.

각 대상의 전체 통과는 이 세 묶음에 한정한다. 1481의 주 CTest 중단과 다른 월드·건설 묶음은 별도 항목으로 남는다.
