# E1807 장기 최초 자산 보상 실행기

2026-12-06. EL-9e1c3b3b2b1b3c2c2b 완료. 공개 장기 Reward와 최초 비용표·현재 TYPE/장부/SP를 연결했다. 실제 World가 이 장기 본체를 소비하는 단계와 Form/자산 부모는 후속이다.

## 구현과 근거

RawSurfaceStorage.reward는 Source를 먼저 요구한 뒤 같은 rewardState/SP·Pool·현재 TYPE·postPopState로 SquidReward를 한 번 구성한다. 최초 실제 GameAssets 비용표, 현재 HP 진단, 실제 refreshSp/creditWallet을 결합한다. 생성은 SP 초기화·난수·표시/지갑·전송을 선택하지 않는다. 실패 뒤 장치 등록 재시도와 준비 대여 반납에도 같은 실행기를 유지한다.

GameAssets는 완전한 파싱 정의가 있을 때 최초188TYPE을 생성하여 불변 보관한다. 현재 Storage.types의 비용 수정과 분리된다. 기존 이름/SHP 전용 불완전 자산은 허용하고, 실제 최초 표를 선택할 때 명시 오류로 거부한다. 웹 관련 첫 검사에서 이 기존 계약의 회귀1건을 발견하여 고쳤고 최종 관련78개가 통과했다.

기존 Electron NativeFortSaveVirtual의 순수 본체를 공유 raw-fort-save-virtual.js로 옮겼다. 기존 경로는 같은 클래스를 재수출한다. Storage.fortSaveVirtual도 같은 현재 Pool/TYPE/Hash/frames/GameAux를 빌리는 이 본체를 한 번 만든다. Reward의 virtualCount는 실제 가상80 조회의 signed DWORD이며 임시 World/Runtime이나 합성 개수를 사용하지 않는다.

## CPP 관측

- `elecpj/tools/reward-owner-probe.cpp`, `reward-owner-oracle.mjs`, `reward-owner-oracle/CMakeLists.txt`.
- `elecpj/tests/fixtures/reward-owner-cpp-20261206.tsv`·JSON과 독립 `reward-owner.test.mjs`.
- 214행/8,982바이트, SHA-256 `678e9588f3bd9f0f95d61ed7e143fb9f50309df819d9b40c49be9ced1198b3a0`.
- 실제 CPP GameAssets를 originals의 읽기 전용 TAFF/SHP와 공개 MakeRawSurfaceStorage로 구성했다. GUI·Frame·게임 실행은 없다. CPP 제품 라이브러리/EXE·DLL, 원본 입력 두 파일, 본문·probe/collector/CMake·독립 입력 SHA를 고정했다. 기존 fixture는 수정하지 않았다.
- Source/SP/Native 누락4행의 오류 순서와 실패 뒤 결합, 최초188비용/현재 HP와 동일 실행기/Pool/장부·SP 미초기화/난수 미소비1행을 대조했다.
- 효과21행은 base·상태7·Dais63/64/119/120·방향N/M/L·제단 후보 없음·미지원 VT, 상위 비트 비율·절반/사제1/4 HP·진단 정상/첫 예외·지갑/표시 첫 예외·fort/editor 고정 SP·준비 반납이다. 각 호출의 실제 결과/가상 횟수·같은 자원/SP DWORD·최종 단일 난수·효과 순서/원문·전체 슬롯을 비교한다.
- 구현 전 세 그룹 모두 실패했다. 최초 초안 관측은 무시 대상 out에 보존했고 최종 관측은 새 fixture에 수집했다. 실제 SP 초기화는 getter 뒤 명시 Set 위치에서만 수행한다.

## 검증

- 집중3/3, 0.4093064초. Node22 v22.23.5 집중3/3, 2.8982705초.
- 제품 관련55/55, 47.0297151초. 기존 가상54사례·자연 NoWorld Client·현재 World/Runtime/Fort·TCP27h 접두를 포함한다.
- 웹 최종 관련78/78, 7.5116388초. 자산 조회 계약과 비용/HP/SP·World/Storage·Content 수명을 포함한다.
- 양쪽 최종 lint/빌드 통과. 대응표/경계15/15, 16.330559초. 웹5,947,282바이트·Electron6,876,247바이트. 최종 CPP 출처19개의 SHA가 일치한다. Electron 정기 전체1,597/1,597, 418.6888931초(실패·취소·미실행·todo0). 다음 Electron 정기는 E1810이다. 번들 신선도1/1, 73.0794636초.

## 판정과 다음 작업

RawSurfaceReward 공개 API는 port로 마감한다. Electron 대응표219행(port110·adapt25·partial11·todo60·skip12·-1), root57(port45·adapt12)이다. 공유 경계 표지57파일·직접 throw29곳/15파일을 유지한다.

다음 E1808은 장기 Depend/Gump/Content 및 수명/현재 약한 통지·pin이다. DefaultProcessAssetHooks/ProcessFormDispatch·자산 실제 효과/선택 해제, Regular와 현재 World 장기 부모, private writer 최초 Host 결선·Client3장치/Native Session·실제 제품 설치/guard·두 Ready는 남는다. 다음 웹 Node26/22 정기는 E1808이다.

원본/CD·다른 채팅 변경과 공격/포획·희생·승리 검사 제한을 보존했고 push하지 않았다.

## E1808 후속 수정

예정된 웹 정기 전체에서 GameAssets가 잘못된 숫자를 Session 자산 구성보다 먼저 거부한 회귀1건을 발견했다. 최초 정의를 값으로 보존하되 실제 표 요청에서 검증하도록 E1808에서 수정했다. 최초 비용/현재 TYPE 분리와 CPP214행 결과는 유지하며, SP 우선·잘못된 자산의 반복 getter 실패도 확인한다. 최종 결과는 [E1808](elecpj-form-devices-1808-20261206.md)에 기록한다.
