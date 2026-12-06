# E1806 장기 HP/SP 장치와 보상 전역

2026-12-06. EL-9e1c3b3b2b1b3c2c2a 완료. 장기 Content/Form 부모가 필요로 하는 보상 장치와 전역 뷰를 연결했다. 실제 최초 자산/비용표의 Reward 실행기와 현재 World 소비는 남는다.

## 선행 조건과 구현

CPP ProcessFormDispatch는 Native ContentLifetime을 등록하며, 이 객체는 실제 Reward를 요구한다. Reward는 최초 GameAssets와 SP owner가 필요하므로 현재 자산 통지를 연결하기 전에 공개 BindRewardDevices/RewardState 경계를 구현했다.

RawSurfaceStorage.bindRewardDevices는 Native 송신 장치, 실제 ScrambledSpStore·editor DWORD owner와 refreshSp/creditWallet을 검증하고 최초 한 번 값으로 보관한다. 보상 장치/실행기 또는 대여가 이미 있으면 거부하며, CPP처럼 기존 Process 저장소의 존재는 허용한다. 등록은 SP·난수·현재 게임값을 소비하거나 쓰지 않는다.

기존 SquidRewardState를 장기 저장소에서 한 번 소유한다. fort/battle은 같은 ownerMode를, editor는 같은 owner의 value를, 비율/자원·사제 HP 모드/특별 TYPE은 같은 GameAux를 빌린다. checking은 현재 장치를 계속 읽는다. 실제 SP 장치 전 rewardState 조회는 CPP와 같은 누락 오류로 거부한다. 자원 쓰기도 같은 GameAux의 signed DWORD에 반영한다.

## CPP 근거

- `elecpj/tools/reward-devices-probe.cpp`, `reward-devices-oracle.mjs`, `reward-devices-oracle/CMakeLists.txt`.
- `elecpj/tests/fixtures/reward-devices-cpp-20261206.tsv`와 JSON, 독립 입력 `reward-devices.test.mjs`.
- 14행/5,120바이트, SHA-256 `ed62021b30f0dd19e40cfdadcf1bf3be7f9ce0a18c5d7ec673b8c1b0590d8b08`.
- CPP 공개 RawSurfaceStorage/보상 상태와 실제 SP 저장소·GameRandom을 사용했다. GUI·게임 Frame·SP 초기화는 실행하지 않았다. 재시드/전송/표시/지갑 함수는 조기 선택되면 기록 뒤 실패한다.
- Native/네 장치 누락·중복·대여 거부·값 복사·실패 후 재시도·Process 선행 허용을 비교한다. 결합 전 조회는 실제 SP owner 누락으로 실패한다.
- 같은 상태 정체성과 현재 fort/battle/editor·비율·signed 자원·HP 모드·TYPE 여섯 DWORD·checking을 전후 비교한다. 상위 비트·editor80000000과 checking 교체, prepared/일반 대여 반납과 상태에서 GameAux로 쓰는 경로를 포함한다.
- 조기 외부 호출0·SP Initialized=false·난수12345678 유지도 비교했다. 입력은 실제 pointer/함수 owner이고 World/Ready 성공을 합성하지 않았다. CPP/라이브러리·EXE/DLL·probe/collector/CMake/독립 입력 SHA를 고정했으며 기존 fixture는 바꾸지 않았다.

## 검증

- CPP14행 집중1/1, 0.2666879초. Node22 v22.23.5 집중1/1, 0.8248038초.
- 제품 관련27/27, 37.1392078초. 실제 World/Runtime/Fort 복귀·TCP27h 접두와 이전 Native 장기 장치를 포함한다.
- 웹 관련79/79, 6.2662071초. 기존 보상 원문/현재 비용·특별 TYPE·SP와 Storage/World·Content 수명을 포함한다.
- 양쪽 lint·빌드 통과. 대응표/경계13/13, 15.9219348초. 번들 신선도1/1, 57.9585829초. 웹5,943,035바이트·Electron6,875,235바이트. 최종 입력을 포함한 CPP 출처14개의 SHA가 일치한다. 다음 정기는 Electron E1807·웹 Node26/22 E1808이다.

## 다음 작업

RawSurfaceReward.cpp를 Electron 분할 원천에 추가했다. 대응표219행(port109·adapt25·partial12·todo60·skip12·-1), root57(port45·adapt12)이다. 새 행은 장치/상태만 완료되어 partial이다.

다음은 최초 로딩 GameAssets 비용표와 실제 Reward getter다. 이어 장기 Depend/Gump/Content·DefaultProcessAssetHooks/ProcessFormDispatch를 연결해 실제 선택 해제를 대조한다. 기본 자산/Regular·현재 World 소비, private 기본 writer/첫 Host 결선·Client 장기3장치·Native Session·제품 최초 설치/guard·두 Client TCP 전체 재시도는 남는다.

원본/CD·다른 채팅 변경 보존·push 금지와 공격/포획·희생·승리 검사 제한을 유지했다. 실제 GUI는 실행하지 않았다.
