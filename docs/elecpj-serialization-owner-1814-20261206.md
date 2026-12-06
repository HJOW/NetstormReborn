# E1814 Storage의 현재 직렬화 owner

2026-12-06. 공개 BindSerializationGlobals와 현재 loadingDepth 참조를 연결했다. RestoreDeletionGlobals/실제 CommonDeletion 소비는 후속이며 이 단위는 장기 owner 결합/조회·쓰기 경계를 다룬다.

## 구현

RawSurfaceStorage는 같은 FortSerializationGlobals를 장기 보유한다. null·이미 결합된 다른 owner·대여 중 최초 결합은 거부하며, 같은 owner 재등록은 대여 중에도 허용한다. 결합할 때 전역값·권한·GameAux·전송 장치를 읽거나 초기화하지 않는다. CPP처럼 Native 전송 장치 유무를 관문에 덧붙이지 않는다.

loadingDepth getter/setter는 결합된 실제 현재 DWORD만 읽고 쓴다. owner가 없는 독립 입력은 CPP의 장기 지역 초기1을 사용한다. 대여/반납·일반 fresh가 같은 결합을 끊거나 loadingDepth를 초기값으로 덮지 않는다. 다른 판본/범위·두 저장 마스크도 변경하지 않는다.

## CPP 관측

- 기준 CPP 제품1448 `36f16c42a`, 라이브러리 SHA `7318d345de0a22a5d21b3124b79b3a29bb5843aca461420bcc43628773d00052`.
- 실제 공개 RawSurfaceStorage/BindSerializationGlobals/LoadingDepth 참조·Acquire/AcquirePrepared와 같은 실제 FortSerializationGlobals를 사용했다. 게임/World/GUI·원본 파일 변경은 없다.
- `serialization-owner-probe.cpp`·collector/CMake·독립 JS 입력과 새 TSV/JSON, 96행/25,826바이트. SHA `aa05f501d2cc3831dd6f7e3047794d9617aedba4347c730400d1cdb5c3532235`, 최종 출처11개다.
- Native 유무×네 전체 DWORD(0·1·80000000·ffffffff)×12변형이다. null/같은/다른 owner·반복·대여 중 최초/기존 결합·반납 후 재시도·결합 전후 일반/prepared 대여·결합 뒤 null 거부를 포함한다.
- 실제 loadingDepth 참조에 쓰고 owner 값을 읽은 뒤 owner를 다시 바꿔 현재 값을 조회한다. CPP의 실제 포인터 별칭 여부도 관측하며 JS는 같은 쓰기/재조회로 대조한다. 높은 DWORD의 정상 별칭/후속 읽기 도달 조건도 fixture에서 확인한다. 다른 네 직렬화 전역·대여/세대/Native 장치 상태와 실제 외곽 호출0도 비교한다. 외부 전송이 선택되면 예외다.
- 기존 fixture는 바꾸지 않았다. 준비88행과 최종96행은 구별하며 초안은 out에 보존했다. 실제 owner/참조를 사용하고 성공값·SP/Frame/소켓 결과를 합성하지 않았다.

## 검증

반영 전 정상 첫 입력의 미연결 공개 owner/조회가 독립 대조에서 실패했다. 반영 뒤 CPP96행 집중1/1, 0.3754352초·Node22 v22.23.5 집중1/1, 0.9548526초·저장소/월드/직렬화/보상/Form 관련67/67, 5.7760766초가 통과했다. 양쪽 lint·대응표/경계15/15, 17.2174825초·양쪽 빌드(웹5,954,817바이트·Electron6,883,782바이트)·번들 신선도1/1, 68.0925132초가 통과했다. 최종 출처11개 SHA와 fixture SHA가 일치했다. 정기 전체 다음 차수는 Electron·웹 Node26/Node22 모두 E1816이다.

## 남은 경계

현재 owner를 실제 삭제 상태의 loading/fort/silent/surface 주소로 다시 연결하는 RestoreDeletionGlobals와 장기 CommonDeletion/약한 forward·pin은 남는다. E1813에서 발견한 외부 Graph 진단 교체 뒤 BindChecking 기본 진단 재설치는 [E1815](elecpj-checking-refresh-1815-20261206.md)에서 완료했다. PostPop/삭제 최초 장치·기본 자산/Form/Regular·현재 World·private writer/Client3장치/Native Session·최초 제품 설치/두 Ready도 남는다.

Storage 분할 행은 partial을 유지한다. 대응표226행(port114·adapt25·partial14·todo60·skip12·-1), root57(port45·adapt12), 공유 표시57파일·직접 throw29곳/15파일이다. 원본/CD·다른 채팅 변경과 실제 공격/포획·희생·승리 제한을 보존하며 push하지 않는다.
