# E1813 Storage의 장기 Graph와 이웃 탐색기

2026-12-06. 장기 공통 부모에 앞서 공개 Graph/Neighbors getter와 삭제 상태 owner를 연결했다. 집중·관련·빌드/정기 Electron 전체 검사를 마쳐 이 getter/기본 연결 범위를 완료했다.

## 구현

RawSurfaceStorage.graphRuntime은 같은 Graph 기록255행·flood4096DWORD와 Pool/Hash/spot을 빌리는 실제 RawGraph를 첫 사용에 한 번 만든다. CPP처럼 FullPool 정책과 현재 TYPE·checking/진단·현재 trace/clock·postPopState.graphsEnabled/deletionState.rebuildGraph를 연결한다. 원래 공개 graph 물리 저장소는 같은 객체로 유지한다.

neighbors는 최초 조회 시 현재 frames의 코드 값을 복사하고 현재 TYPE 배열만 계속 빌린다. Graph는 별도 codes 배열의 최초 값을 복사한다. Storage.frames는 FrameCodeTable 값으로 복사하고 codes도 원본 frames와 코드 레코드까지 값으로 분리했다. 기존 얕은 복사는 codes의 side를 바꿀 때 frames까지 바꾸어 CPP의 독립 vector 값 소유와 달랐다.

공개 deletionState는 선택/분할/손실 상태를 장기 보유하며 손실 X/Y는 같은 GameAux를 읽고 쓴다. prepared 대여/반납은 보존하고 일반 fresh만 CPP의 같은 주소 값 대입 의미로 기본 상태를 복원하고 외부에서 교체한 손실 포인터도 실제 GameAux로 다시 연결한다. Graph/Neighbors 실행기와 기록/스택/Pool/Hash 객체 정체성은 대여가 바꾸지 않는다. 현재 typed World의 지역 실행기 소비와 제품 Native 활성화는 후속이다.

## CPP 관측

CPP 제품1448 `36f16c42a`, 라이브러리 SHA `7318d345de0a22a5d21b3124b79b3a29bb5843aca461420bcc43628773d00052`의 공개 RawSurfaceStorage 생성/Graph/Neighbors/Acquire/AcquirePrepared와 실제 RawGraph.Detach를 사용했다. Source/World/GUI는 만들지 않았다. `surface-spatial-probe.cpp`·collector/CMake·독립 JS 입력과 새 TSV/JSON을 추가했다.

최종19행/188,019바이트, SHA `bb940fea880307cfc2a32cff34ff898150ebdd5de818a8892485d3a1546861f0`, 최종 CPP 본문/라이브러리·probe/collector/CMake/입력 출처17개다. 정상·현재 TYPE 변경 전후·현재 frames 교체 전후·별도 codes 변경 전후·prepared/fresh/두 번째 fresh·외부 손실 포인터 변경 뒤 prepared/fresh·생성자 입력 frames 변경·삭제 비활성/활성·현재 rebuild·시계 효과가 rebuild를 바꾸는 경우·첫/두 번째 시계 예외를 포함한다.

생성 전후 전체 물리 불변, 기록/스택·Pool/Hash·TYPE 주소와 실행기 동일성, 이웃 발자국/중심 float32 비트·Graph/Neighbors의 각각 프레임, 전체255행/4096DWORD·선택/분할/손실·활성 전역·대여/세대/할당 수를 비교한다. 삭제는 실제 할당된 dead 상태의 표면을 같은 해시에 입력해 두 시계 조회까지 도달한다. 초기 void/dead 정책에서 먼저 멈춘 입력은 out에 보존하고 유효한 최종 입력에서 두 시계 도달 조건을 확인했다. 시계 첫/두 번째 예외는 앞선 분할 상태를 남긴다. Frame/World/SP/소켓·성공 반환을 합성하지 않았고 기존 fixture는 바꾸지 않았다.

## 검증

반영 전에는 실제 장기 삭제 상태/getter가 없어 독립 대조가 실패했다. 준비 사본은 별도 Graph 상수 import를 바로잡은 뒤 일치했고, 최초16행에서 놓친 외부 손실 포인터/입력 frames 변경을 보완한 최종19행과 저장소 집중14/14, 0.3915336초·최종 Node22 v22.23.5 집중1/1, 0.7637561초가 통과했다. 16/18행 관측은 out에 보존했고 최종19행으로 새 수집했다. 제품 관련22/22, 5.605968초·웹 관련127/127, 35.4592944초·양쪽 lint가 통과했다. 대응표/경계15/15, 15.4548029초가 통과했다. 최종19행/저장소·월드·보상·Form 관련59/59, 5.2103185초도 통과했다. 최종 양쪽 lint와 대응표/경계15/15, 15.7344567초·양쪽 빌드(웹5,954,459바이트·Electron6,883,424바이트)·최종 번들 신선도1/1, 69.8551111초·Electron 전체1,614/1,614, 431.9887307초가 통과했다. 실패·취소·미실행·todo0이며 다음 Electron 전체는 E1816, 웹 Node26/Node22도 E1816이다. 최종 출처17개 SHA가 일치했다.

## 남은 작업

Storage 분할 행은 실제 PostPop·공통 삭제/기본 자산·Form/Regular·현재 World와 최초 Native 제품 결선이 남아 partial을 유지한다. 대응표226행(port114·adapt25·partial14·todo60·skip12·-1), root57(port45·adapt12), 공유 표시57파일·직접 throw29곳/15파일이다.

추가 확인: 공개 Graph.bindDiagnostics로 외부 진단을 설치한 뒤 Storage.bindChecking을 호출하면 CPP RefreshChecking은 기본 Client 진단을 다시 설치한다. E1813 시점에는 JS 기본 checking closure만 현재 값을 읽고 외부 교체 후 재설치가 남았다. 이 별도 RefreshChecking 경계는 [E1815](elecpj-checking-refresh-1815-20261206.md)에서 CPP24행으로 대조·완료했다.

다음은 최초 PostPop/삭제 장치와 현재 serialization owner, 실제 장기 공통 부모/약한 파생 전달 및 pin이다. 기존 Form 최초 장치/본문·Reward·공통 삭제 본문은 E1806~E1812 완료이며 그 실제 장기 부모 소비를 이어간다. private writer·Client3장치·Native Session 경로와 두 Ready도 남는다. 원본/CD·다른 채팅 변경과 실제 공격/포획·희생·승리 제한을 보존하며 push하지 않는다.
