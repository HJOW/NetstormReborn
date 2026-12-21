# 최신 CPP 세 창 같은 입력 재생 통과와 연결 관측 판 3(E2895)

HJOW-Athlon, Node v26.13.0. EL-9-74 뒤 새 CPP 자료(E2889)의 재생 최초 차이였던 peer begin Registry `delay-queue-content`(지연 큐 내용 미관측)를 관측 확장으로 해소하고, **현재 CPP 세 창 수집을 같은 입력으로 끝까지 재생해 통과**했다.

## 변경

- 연결 Registry 관측 **판 3**: 노드 행에 열13(지연 큐 대기 수)·열14(대기 항목 `sender:selectedType:deadline비트16hex:packet hex`, 쉼표 연결, 없으면 `-`)를 더했다. 판 1(13열)·판 2(14열) 자료도 그대로 읽는다.
  - C++ 관측기 `elecpj/tools/lan-scene-oracle/observed-connection-registry.cpp`: 관측 전용 TU에서 `RawPacketDelayQueue`의 비공개 ring 위치와 원래 `Entry`와 같은 레이아웃을 읽기만 한다(제품 소스·라이브러리 무변경).
  - Python 분리기 `cpp_connection_registry_observation.py`, JS 파서/덤프/비교기 `cpp-connection-registry*.mjs`, 읽기 전용 `RawPacketDelayQueue.snapshot()`(`elecpj/src/network/raw-packet-delay.js`, 기존 `pending()` 재사용), 합류 관측 `cpp-runtime-joined-observation.mjs`(원문 판과 같은 판으로 읽음).
  - 비교기는 판 3이면 대기 항목 내용(packet 바이트·deadline 비트 포함)까지 비교하며, 내용을 볼 수 없는 판 1/2에서만 대기가 있는 큐를 미해결로 남긴다.
- 새 정규 fixture `elecpj/tests/fixtures/cpp-lan-socket-input-e2895`(101파일·2.65MB, 원시 바이트 보존, 기존 15캡처와 e2889 불변)와 정식 시험 `실제 세 LAN 앱의 독립 입력 e2895는 연속 프레임/Ready의 C++ 경계와 같다`(`cpp-runtime-crt-start.test.mjs`, 종료 프레임749·작업4,376).

## 수집

관측 변경 뒤 새 관측 빌드(`extracted/lan-current-2895-build`, 제품 소스 `e1a3c421c` 그대로)로 HJOW-Athlon에서 세 창을 격리 사용자 루트로 정상 시작/자연 3초 대기만 실행했다(공격·포획·희생 없음, 각 소유 프로세스 정상 종료). 앞선 판 1/2 수집에서도 peer·remote begin은 큐가 비어 있었고 host settled에 대기 1건이 보여 판 3으로 내용 관측을 더했다. 판 3 수집은 모든 지점의 큐가 비어 있었고 내용 비교 경로는 JS 단위 시험(packet 한 바이트·deadline 차이 검출)으로 확인했다.

## 결과

- 새 시험 1/1 통과(53.5초): host·peer·remote의 begin/settled에서 전체 Session·Gameplay 전역·표면 TYPE/공간/목록/청크·LocalState·연결 Registry(미해결 0) 차이0.
- Electron 전체(7그룹, 소스 `7c16aa3f5`+작업 트리): 일반 4,047/4,047, 새 e2895 1/1, 기존 LAN 과거 캡처 15건은 이전과 같은 실패(과거 조기 저장 오라클 대 현재 저장 차단 계약). 실패 회차이므로 정기 차수에는 합산하지 않는다. 원시: `extracted/reg-20261222-e2895/`(Git 제외).
- lint 통과, 관련 연결 관측 시험 13/13.

## 남은 일

- 기존 LAN 과거 캡처 15건(E2874·E2876·E2882·E2888)은 더 이전 CPP의 조기 저장 시각 오라클이다. 현재 CPP 캡처가 같은 단계를 대신 검사하므로 폐기/대체 여부를 사용자가 정해야 한다(비교 약화이므로 임의로 지우지 않았다).
- 다른 시작·자연 저장 Deck·다른 Factory(EL-9-06~10), Subscriber·배지 CPP 대조(EL-9-05)는 별도 수집이 필요하다.

## 현재 CPP 자연 전투(E2897): 신전·골렘·다리·수입

같은 관측 빌드(`extracted/lan-current-2895-build`, 판 3)로 `capture-cpp-lan-scene.py --remote-income`을 현재 CPP에서 다시 수집했다(HJOW-Athlon, 격리 사용자 루트, 정상 종료0/0/0). 과거 E2291의 C++ 치명 예외(운반체 이동 하위 미연결)는 더 이상 재현되지 않았다. 두 번째 참가자(소유자2)가 사제 메뉴→Wind 신전→골렘→간헐천 방향 다리를 만들고 자원이 반납돼 SP 1,100→1,300(+200)이 입금됐다. 공격·포획·희생·승리는 없다.

- 새 정규 fixture `elecpj/tests/fixtures/cpp-lan-socket-input-e2897`(101파일·3.25MB, 원시 바이트 보존)와 시험 `실제 세 LAN 앱의 독립 입력 e2897는 연속 프레임/Ready의 C++ 경계와 같다`(종료 프레임2,804·작업9,897). e2303의 메뉴/생산/배치/칸 클릭 분기를 같이 쓰고(첫 메뉴 명령 프레임 1,082) SID 고정 단언은 e2303 전용으로 둔다.
- 통과(110초): 세 Client begin·settled의 전체 Session·Gameplay·표면·State·Registry 차이0, 원격 수입 최초 할당 입력 완전 소비.
- Electron 전체(8그룹): 일반 4,047/4,047, e2895 1/1, e2897 1/1, 기존 과거 캡처 15건은 변함없이 같은 15건 실패. 실패 회차라 정기 차수에 합산하지 않는다(원시 `extracted/reg-20261222-e2897/`).
- 의미: [EL-9-09](elecpj-factory-state-combos-2896-20261222.md)의 조합 1의 한 부분(세 소유자 중 한 소유자의 신전·골렘 생산, 소유자 필터 C와 내용물 F의 일부)에 현재 C++ 자연 전투의 같은 입력 대조가 생겼다. 금지 목록(D)·무료 기술0(B)·작업장 용량(E)·자연 저장 Deck(G·H)은 아직 별도 수집이다.
