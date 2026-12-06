# E1812 공통 삭제의 Native 현재 목록

2026-12-06. EL-9e1c3b3b2b1b3c2c2d1c의 Native 목록 차이를 복원하고 완료했다. 현재 Graph TYPE/H 대체 범위는 E1811에서 대조했다.

## 구현

SquidDestroyLifecycle만 사용하는 Native removeDeletionList를 더했다. 기존 SquidPostPopList.removeAll의 typed 사전 검사는 유지한다. 실제 PATCH는 signed 현재 count가 양수인 반복에서만 현재 storage를 얻고, 같은 반복에서 읽은 포인터에 압축 값을 저장한다. count<=0이면 용량/포인터를 읽지 않는다. 물리가 부족하면 도달한 위치에서 명시 오류를 내고 선행 쓰기를 남긴다. 마지막에는 현재 count에서 제거 개수를 DWORD로 빼며 음수 count와 inactive 꼬리를 정상화하거나 지우지 않는다.

소유자 작업장→현재 수/전역 수→공급원→현재 AI→전체 작업장 순서를 유지했다. 실제 현재 AI가 TYPE를 바꾸면 후행 작업장 판정과 post 비용은 그 현재 TYPE를 읽는다. AI·목록 장치가 예외를 내면 완료한 앞선 장부만 남고 깊이 완료/반납을 앞당기지 않는다.

## CPP 관측

- CPP 제품1448 `36f16c42a`, 실제 라이브러리 SHA `7318d345de0a22a5d21b3124b79b3a29bb5843aca461420bcc43628773d00052`.
- 공개 RawSquidDestroy Root·SquidDestroyLifecycle·Pool/Unpop/실제 장부와 각 목록의 CurrentBinding을 사용했다. `deletion-lists-probe.cpp`·collector·CMake·독립 JS 입력과 새 fixture TSV/JSON을 추가했다.
- Native/typed×owner/provider/factory/all×20변형=160행/82,080바이트. SHA `51a91da3d15c9302940de86588e90ecb729b0b732406043748651c8da52816aa`, 최종 CPP 본문/라이브러리·probe/collector/CMake/입력 출처17개다.
- 정상 중복·중복 없음·전부 중복, 0/ffffffff/80000000/7fffffff count, 짧은/빈 물리, capacity0·용량/포인터/개수/쓰기 첫 예외·두 번째 포인터 예외, count 축소/증가·반복별 포인터 교체, AI 현재 TYPE 변경/첫 예외를 포함한다.
- 세 목록의 전체 두 배열(비활성 꼬리 포함)·현재 개수·getter/쓰기 횟수와 전체 효과 순서, 비용/더티/통계·깊이·Pool/전체 슬롯 BYTE를 비교한다. 정상 Native가 실제 압축/반납을 마치고 음수 count에서 용량/포인터 호출이0이며 양수 물리 부족 오류가 실제 해당 위치에서 나는지 fixture 자체의 도달 조건도 확인한다.
- 경제/Graph/소리는 NO_REFUND/NO_GRAPH/CLIENT flags로 선택하지 않으며 해당 외곽 장치가 선택되면 실패한다. Frame/World/SP/소켓 성공을 합성하지 않았다. 기존 커밋된 fixture는 수정하지 않았다. 초기 도달 조건의 SID를 실제 할당15000으로 바로잡은 관측은 out에 보존하고 최종 입력으로 새 수집했다(실제 TSV BYTE는 동일).

## 검증

반영 전 정상 Native owner 목록의 포인터/용량 호출 수 차이로 독립 대조가 실패했다. 반영 뒤 CPP160행 집중1/1, 0.3391714초·Node22 v22.23.5 집중1/1, 1.385016초·제품 관련27/27, 6.0274693초·웹 관련128/128, 31.8285175초·양쪽 lint·대응표/경계15/15, 18.7892394초가 통과했다.

양쪽 빌드(웹5,953,300바이트·Electron6,882,265바이트)와 웹 Node26 v26.13.0 정기 전체7,185/7,185, 465.2947374초가 통과했다. 전체에는 번들 신선도도 포함하며 실패·취소·미실행·todo0이다. 다음 Node26 전체는 E1816이다. 다음 Electron 전체는 E1813, 웹 Node22는 E1816이다. 최종 출처17개 SHA가 일치했다.

## 남은 경계

공개 SquidDestroyLifecycle의 Native 현재 선택/전역/비용/목록·Graph 경계를 E1810~E1812에서 대조해 Electron 분할 행을 port로 바꿨다. 대응표226행(port114·adapt25·partial14·todo60·skip12·-1), root57(port45·adapt12), 공유 표시57파일·직접 throw29곳/15파일이다. 실제 장기 CommonDeletion 소비는 RawSurfaceDeletion/Storage partial의 후속이며 공개 실행기 완료와 구분한다.

다음은 실제 PostPop/삭제 장치·현재 serialization owner와 장기 CommonDeletion/약한 파생 전달 및 pin이다. 기본 자산 효과·장기 Form getter/통지·ProcessFormDispatch·Regular/현재 World·private writer·Client3장치/Session·Native 제품 최초 설치와 두 Ready는 남는다. 원본/CD·다른 채팅 변경과 실제 공격/포획·희생·승리 제한을 보존하며 push하지 않는다.
