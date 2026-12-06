# E1810 공통 자산 Pre의 현재 선택과 로컬 owner

2026-12-06. EL-9e1c3b3b2b1b3c2c2d1a 완료. 장기 공통 자산 부모의 선행인 Native 선택/배치 기억·로컬 owner 경계와 함수 소유권을 복원했다. 공유 전역·최초 비용/목록/Graph와 장기 getter 소비는 후속이다.

## 구현

SquidDestroyLifecycle은 최초 외곽 함수 값을 복사한다. Native는 실제 selectedRaw의 전체 DWORD를 SID와 비교하고, abstract/buried이면 원시 X/Y DWORD와 현재 TYPE을 실제 rememberPlacement로 전달한다. flags2 판정은 CPP처럼 이 실제 UI 장치 안의 책임이다. 장치가 없을 때만 기존 typed 배치 기억을 사용한다.

UI clear 효과 뒤 Native selectedRaw가 있으면 state.selected를 임의로0으로 쓰지 않는다. 실제 Client가 enabled0 등으로 자연 반환한 상태를 보존한다. Root의 후행 비교도 같은 현재 전체 DWORD를 다시 읽는다. 현재 localOwner는 Native의 각 통계/손실 판정 위치에서 다시 조회하며 높은 비트를 BYTE/SID로 줄이지 않는다. 선택/기억/clear 효과가 바꾼 현재 TYPE·owner·ordinary 상태도 다음 소비 위치에서 읽는다. 독립 typed 경로와 선택 함수가 없는 Native의 기존 state/장부 fallback은 유지한다.

## CPP 근거

- `elecpj/tools/asset-pre-current-probe.cpp`, `asset-pre-current-oracle.mjs`, `asset-pre-current-oracle/CMakeLists.txt`, `elecpj/tests/asset-pre-current.test.mjs`.
- 새 fixture `asset-pre-current-cpp-20261206.tsv`·JSON, 272행/72,100바이트. SHA-256 `0815a9235c98a8936bff85360fc1a0e9f4163eaf3135e94cdcc4fe0572499078`.
- Native/typed×네 선택 DWORD(0·같은SID·상위비트|SID·ffffffff)×두 ordinary/abstract 상태×17변형이다. 선택 첫/후행 예외·논리 선택 변경·기억 첫 예외/현재 TYPE/owner/ordinary 변경·clear 첫 예외/no-op/owner 변경·높은 local owner/첫 예외·장부 억제·원 함수 값 복사·선택/기억/owner 함수 누락과 배치 분류 flags2=0도 포함한다. Native는 이 경우 실제 기억점 장치를 선택하고 typed는 분류 관문을 유지한다.
- 실제 CPP RawSquidDestroy Root와 SquidDestroyLifecycle·Pool/Unpop/장부를 사용했다. 전체 슬롯·원문 오류/효과 순서·선택 함수 존재/호출 수·논리 선택·기억점 원시 비트(-0/NaN payload)·현재 owner·배치 flag·비용/4통계·pre/post 깊이/할당 수를 비교한다.
- NO_REFUND/NO_GRAPH/CLIENT flags와 비활성 Graph를 명시하여 경제·소리·전파를 선택하지 않는다. 해당 외곽이 선택되면 실패한다. SP/World/Frame/GUI/소켓 성공을 합성하지 않았다. 실제 Root가 SID를 반납하고 부분 예외는 앞선 쓰기를 남긴다.
- CPP 라이브러리/EXE·DLL·본문과 최종 probe/collector/CMake/독립 입력 SHA13개를 고정했다. 기존 fixture는 바꾸지 않았다. 초안208/256행은 out에 보존한다. 구현 전 원 함수 객체 변경을 보존하지 못하는 실패를 기록했다.

## 검증

최종 logger 연결 CPP272행 집중1/1, 0.4148914초. 제품 관련27/27, 51.7901918초·웹 관련95/95, 29.1679425초·양쪽 lint·대응표/경계15/15, 17.3745356초가 통과했다. 최종 입력 Node22 v22.23.5 집중1/1, 0.5837772초·제품 lint 재검사·양쪽 빌드가 통과했다. 웹5,951,462바이트·Electron6,880,427바이트다. 최종 출처13개의 SHA가 일치하며 첫 Electron 전체/관측의 한계와 최종 재검사는 아래 보완 기록을 따른다. 최종 logger 입력의 Electron 전체1,607/1,607, 419.2334544초가 통과했다(실패·취소·미실행·todo0). 다음 정기 Electron 전체는 E1813이다. 번들 신선도1/1, 66.7411558초는 제품 본문 불변 상태에서 통과했다. 웹 다음 정기는 Node26 E1812·Node22 E1816이다.

## 남은 작업

SquidDestroyLifecycle을 Electron 분할 원천의 partial로 추가했다. 대응표226행(port113·adapt25·partial15·todo60·skip12·-1), root57(port45·adapt12)이다. 공유 경계는 표시57파일·직접 throw29곳/15파일이며 이 모듈의 변경 해시만 갱신한다.

다음은 Native loading/fort/silent/surface 전체 DWORD·현재 장부 억제·최초 비용/목록 압축·Graph 경계다. 이어 실제 PostPop/삭제 장치·현재 serialization owner와 같은 장기 CommonDeletion을 구성해야 한다. 장기 Form getter/통지·pin·DefaultProcessAssetHooks/ProcessFormDispatch·83자산 실제 효과·Regular/현재 World·private writer/첫 Host·Client3장치/Native Session·제품 Native 설치와 두 Ready도 남는다. 현재 선택 장치의 저장은 E1805 완료이며 실제 부모 전체 소비는 미완료다.

원본/CD·다른 채팅 변경과 공격/포획·희생·승리 검사 제한을 보존했고 push하지 않았다.

## 관측 경계 보완

후속 입력 검토 중 최초 Native 관측이 실제 로그 장치 누락에서 공통 Pre보다 먼저 멈췄음을 발견했다. 그272행과 첫 Electron 전체1,607/1,607(415.4026928초)은 이 한계를 가진 관측 이력으로 보존하며 최종 완료 검사로 합산하지 않는다. CPP/JS 모두 실제 logger 관찰 함수를 연결하여 로그 원문/순서를 비교하고, 정상 Native와 flags2=0의 배치 기억 사례가 예외 없이 기억/반납까지 도달하는지 fixture 자체의 도달 조건도 추가했다.

최종 logger 연결272행 집중1/1, 0.4148914초가 통과했다. 이전208/256행과 로그 경계에서 멈춘272행은 out에 그대로 보존했다. 제품 본문은 변경 없이 실제 Native Pre의 선택/기억/owner 경로가 일치함을 재확인했다. 최종 입력의 제품 lint와 Node22 v22.23.5 집중1/1, 0.5837772초가 통과했고 같은 고정 소스의 Electron 최종 전체1,607/1,607, 419.2334544초가 통과했다. 최종 출처13개 SHA와 fixture SHA를 다시 확인했다.
