# LEFT_JOBS.webpj — webpj·elecpj 현행 상태와 남은 작업

**2026-12-17 사용자 요청 중지 인계 — E2756 웹 Node26 회귀 완료 후 목표 중지.** 목표 전체는 미완료다. 웹 Node26·22 전체 각 7,412/7,412, Electron 최신 전체 3,862/3,862 통과다. **재개 시 먼저 Electron 정기 전체 회귀**를 실행한다(E2753 동기 LAN 이름 변경 뒤 미실행). 그 뒤 메타 State19 실제 분배기·나머지 EL 작업과 사용자/물리 장치 확인을 이어간다. 기존 실행·시험 제한과 `NETSTORM_USER_DATA` 격리는 유지한다. [웹 Node26](docs/webpj-node26-regression-2756-20261217.md) · [웹 Node22](docs/webpj-node22-regression-2750-20261217.md) · [Electron 회귀](docs/elecpj-electron-regression-2748-20261217.md).

**이번 재개에서 완료:** E2741 비동기 LAN 조회 반납·E2733 메타 Core 대여 준비·E2735/2736 Players 본문/결선·E2745/2747 개발/배포 두 창·E2749 랭크 진단·E2751/2752 레벨 차이 판정·E2753 동기 LAN 이름. 실제 다른 PC, 메타 자연 진입, D11 결정과 사용자 확인은 미완료다. [동기 이름](docs/elecpj-sync-lan-name-2753-20261217.md) · [메타 Core](docs/elecpj-meta-world-core-2733-20261217.md) · [Players](docs/elecpj-general-players-menu-2736-20261217.md) · [레벨 판정](docs/elecpj-players-core-comparison-2751-20261217.md).

- **LAN 이름 조회(E2741·E2753 완료).** 비동기 링크 조회의 문서별 취소·실제 UDP 닫힘과 Player 동기 이름의 로컬 전용 조회를 반영했다. 같은 PC 모의 응답·개발/배포 두 창까지 확인했고 실제 다른 PC는 UV-5다.
- **메타 Session의 Core 대여(E2733 준비 완료).** 공통 준비 World의 명시 Core 선택과 실제 Session 생성 검사, Electron 메타 설치 장치를 반영했다. 실제 State19 분배기 호출, 설치 전 표시/선택·HUD·자연 진입과 반납 후 장치 수명은 남는다(EL-9-17·20).
- **Players 목록(EL-9-42 완료).** 원본 530행 대조와 현재 Client 결선 뒤 개발·배포 실제 두 창에서 F9/메뉴막대를 확인했다. 단위 시험의 임시 전투 모드와 실제 LAN 창은 구분하며, 두 창 레벨 차이는 E2751/2752에서 현재 Core 차이로 판정했다.
- **기타 미반영 초안.** `extracted/e2653-*`~`e2678-*`에는 메타 참가자·전투·항해·연결 수신 초안, `e2700-*`~`e2706-*`과 `e2710-*`~`e2713-*`에는 오류·설명·객체 입력 초안, `e2716-*`·`e2722-*`~`e2725-*`에는 실제 입력·명령 장치 초안이 있다. 제품 상태와 의존 관계를 다시 대조하고 단위별 검증해야 한다. 자연 입력은 항해·존 확인·State19 부모까지 연결되기 전 활성화하지 않는다.
- `extracted/` 초안과 회귀 로그는 Git 제외 로컬 자료이며 커밋에 포함되지 않는다. 재개 시 파일 유무와 현재 소스를 확인한다. D11 조각 회전 대체는 사용자의 명시 보류 상태다. E2636 MCP 첫 실패와 E2444 포트 충돌의 원인은 계속 미확정이다.

**2026-12-17 E2738 — Electron 정기 전체 회귀 완료.** 고정 소스 `ba79dc92d`, 격리 사용자 자료에서 3,847/3,847 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이다. [근거](docs/elecpj-electron-regression-2738-20261217.md).

**2026-12-17 E2734 — 비동기 LAN 이름 해석의 외부 DNS 제거.** LAN 소켓 이름 조회에서 OS DNS를 제거하고 숫자·자기 주소와 동일 링크 LLMNR/mDNS만 사용한다. 응답 이름·ID·출처·서브넷·패킷과 제한 시간·소켓 반납을 검사했다. Player 메뉴의 별도 동기 이름 조회는 다른 PC를 아직 지원하지 않으며 실제 다른 장치 확인도 남는다. [LLMNR 명세](https://www.rfc-editor.org/rfc/rfc4795.html) · [mDNS 명세](https://www.rfc-editor.org/rfc/rfc6762.html). Node 26.13.0·22.23.5 관련 각 50/50 통과, Electron lint·빌드·대응표·경계 통과. [근거](docs/elecpj-link-local-name-2734-20261217.md).

**2026-12-17 E2737 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `0b9972a23`, 격리 사용자 자료에서 7,409/7,409 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 별도로 남는다. [근거](docs/webpj-node22-regression-2737-20261217.md).

**2026-12-17 E2696 — 메타 상태 표시 예약 결선.** 같은 Client의 세 상태 예약에 주기 Poll·존 장면 구축·NSInfo 갱신을 연결하고 실제 장치와 수명·재진입 경계를 확인했다. 자연 메타 진입은 남는다. Node 26.13.0·22.23.5 관련 각 42/42 통과, Electron lint·빌드·대응표·경계 통과. [근거](docs/elecpj-meta-poll-reservations-2696-20261217.md).

**2026-12-17 E2695 — 메타 주기 표시 Client 결선.** 같은 현재 Client·World·Session·Gump·Renderer를 빌려 주기 표시를 수행하며 실제 존 이름표의 표시와 클리핑 변화를 확인했다. 상태 예약 호출은 남는다. Node 26.13.0·22.23.5 관련 각 5/5 통과, Electron lint·빌드·대응표·경계 통과. [근거](docs/elecpj-meta-poll-client-2695-20261217.md).

**2026-12-17 E2732 — Electron 정기 전체 회귀 완료.** 고정 소스 `699f5a82f`, 격리 사용자 자료에서 3,840/3,840 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이다. [근거](docs/elecpj-electron-regression-2732-20261217.md).

**2026-12-17 E2731 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `c074ae30d`, 격리 사용자 자료에서 7,409/7,409 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 별도로 남는다. [근거](docs/webpj-node26-regression-2731-20261217.md).

**2026-12-17 E2694 — 메타 주기 표시 원문 본문.** 참가자·전투섬·존 투영, 클립·종료 경계와 잘못된 serial 진단을 독립 C++ 15관측과 비교했다. 실제 Client의 Poll 연결은 남는다. Node 26.13.0·22.23.5 관련 각 6/6 통과, Electron lint·빌드·대응표·경계 통과. [근거](docs/elecpj-meta-poll-native-2694-20261217.md).

**2026-12-17 E2729 — 메타 장면 Form 호스트 수명 검사.** 준비 전 편집 World에서 Form 생성·삭제 호스트가 연결되지 않은 채 메타 장면을 만들면 반납 오류가 나는 것을 확인했다. 현재 Player가 알려졌을 때 같은 Session Form 호스트를 부분 생성 전에 확인하며, playerKnown 0의 원문 조기 반환은 유지한다. 연결된 실제 장면과 미연결 World를 함께 검사했다. Node 26.13.0·22.23.5 관련 각 42/42 통과, Electron lint·빌드·대응표·경계 통과. [근거](docs/elecpj-meta-scene-form-lifetime-2729-20261217.md).

**2026-12-17 E2730 — 메타 Sprite 팔레트 문맥 순서.** 버전 글자의 색 문맥은 번역 전에 고정하고 설명 글자는 번역 후 현재 팔레트를 읽도록 수정했다. 독립 C++ 27관측과 실제 한국어 픽셀을 비교했으며, 기존 코드와 각 단독 수정이 모두 실패하는 재진입 사례도 확인했다. Node 26.13.0·22.23.5 관련 각 5/5 통과, Electron lint·빌드·대응표·경계 통과. [근거](docs/elecpj-meta-sprite-palette-2730-20261217.md).

**2026-12-17 E2726 — Electron 정기 전체 회귀 완료.** 고정 소스 `537ce374e`, 격리 사용자 자료에서 3,837/3,837 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이다. [근거](docs/elecpj-electron-regression-2726-20261217.md).

**2026-12-17 E2719 — 메타 Sprite 렌더러 수명.** 같은 World의 일반 Sprite 출력과 선택 픽셀 경로에 메타 출력기를 연결하고 장면 반납 시 해제한다. 픽셀 선택의 하위 경계는 전투섬 불투명 TYPE 플래그를 시험에서 일시 해제해 검사했으며, 기본 타입의 실제 판정과 구분한다. 자연 메타 진입은 남는다. Node 26.13.0·22.23.5 관련 각 4/4 통과, Electron lint·빌드·대응표·경계 통과. 웹 lint·빌드·대응표·경계 및 번들 신선도 검사를 함께 통과했다. [근거](docs/elecpj-meta-sprite-render-2719-20261217.md).

**2026-12-17 E2721 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `ca4cea475`, 격리 사용자 자료에서 7,409/7,409 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 별도로 남는다. [근거](docs/webpj-node26-regression-2721-20261217.md).

**2026-12-17 E2718 — 메타 Sprite 실제 픽셀 장치.** 같은 Client의 실제 SHP·CS Image·소멸 Rig·한국어 설명과 좌석 오버레이를 독립 기준 표면과 픽셀 단위로 비교했다. 실제 렌더러 호출과 장면 소유 수명은 남는다. Node 26.13.0·22.23.5 관련 각 3/3 통과, Electron lint·빌드·대응표·경계 통과. [근거](docs/elecpj-meta-sprite-client-2718-20261217.md).

**2026-12-17 E2717 — 메타 Sprite 원문 그리기.** 참가자 Image·전투섬 설명과 호환 버전·좌석 순서, 숨김·잘못된 번호·배율 경계를 독립 C++ 25관측과 비교했다. 실제 Client 픽셀 장치와 자연 렌더러 결선은 남는다. Node 26.13.0·22.23.5 관련 각 4/4 통과, Electron lint·빌드·대응표·경계 통과. [근거](docs/elecpj-meta-sprite-native-2717-20261217.md).

**2026-12-17 E2715 — Electron 정기 전체 회귀 완료.** 고정 소스 `c5f0d64dc`, 격리 사용자 자료에서 3,832/3,832 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이다. [근거](docs/elecpj-electron-regression-2715-20261217.md).

**2026-12-17 E2714 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `2a90fc19a`, 격리 사용자 자료에서 7,409/7,409 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 별도로 남는다. [근거](docs/webpj-node22-regression-2714-20261217.md).

**2026-12-17 E2689 — 메타 장면 소유 수명.** 같은 Client의 존 이름표 생성·재구축·이탈과 World 반납을 연결하고 중첩·세대 교체·반납 뒤 재생성을 검사했다. Node26·22 관련 각 41/41, Electron lint·빌드·대응표·경계 통과. 자연 진입은 EL-9-20에 남으며 Electron 및 웹 Node22 정기 회귀 차례다. [근거](docs/elecpj-meta-scene-owner-2689-20261217.md).

**2026-12-17 E2685 — 메타 존 장면 Client 결선.** 같은 현재 Client·Session·Pool·실제 글자 Gump와 카메라를 연결하고 존 마커 재구축을 확인했다. Node26·22 관련 각 5/5, Electron lint·빌드·대응표·경계 통과. 장면 소유자와 자연 메타 진입은 EL-9-20에 남는다. [근거](docs/elecpj-meta-scene-client-2685-20261217.md).

**2026-12-17 E2709 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `a416de66e`, 격리 사용자 자료에서 7,409/7,409 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 별도로 남는다. [근거](docs/webpj-node26-regression-2709-20261217.md).

**2026-12-17 E2684 — 메타 존 이름표 수명.** 실제 공통 한 줄 TextGump·GumpForm과 글꼴·등록·정리를 연결하고 한국어 바이트도 확인했다. Node26·22 관련 각 3/3, Electron lint·빌드·대응표·경계 통과. Client 장면 호출은 EL-9-20에 남고 웹 Node26 정기 회귀 차례다. [근거](docs/elecpj-meta-scene-gumps-2684-20261217.md).

**2026-12-17 E2708 — Electron 정기 전체 회귀 완료.** 고정 소스 `806d19fb0`, 격리 사용자 자료에서 3,828/3,828 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이다. [근거](docs/elecpj-electron-regression-2708-20261217.md).

**2026-12-17 E2683 — 공통 TextGump 명시 문맥 추가.** 기존 한 줄 글자 본문을 실제 Client UI에서 명시 문맥으로 사용할 수 있도록 했다. Node26·22 웹 관련 각 33/33·Electron 각 2/2, 양쪽 검사·빌드·번들 일치 통과. 메타 존 결선은 EL-9-20에 남고 Electron 정기 회귀 차례다. [근거](docs/webpj-client-text-append-2683-20261217.md).

**2026-12-17 E2658 — 메타 전투섬 23h Client 결선.** 현재 Client의 전투 객체·Rig와 메타/일반 두 전송표를 연결했다. Node26·22 관련 각 37/37, Electron lint·빌드·대응표·경계 통과. 자연 메타 TCP와 다른 전투 수신은 EL-9-23에 남는다. [근거](docs/elecpj-meta-battle-add-client-2658-20261217.md).

**2026-12-17 E2656 — 메타 전투섬 추가 본문.** CPP 다섯 사례의 실제 전투·객체·패킷과 호출 순서 및 값 인자 캡처를 대조했다. Node26·22 관련 각 4/4, Electron lint·빌드·대응표·경계 통과. 실제 Client·23h 전송표는 EL-9-23에 남는다. [근거](docs/elecpj-meta-battle-add-2656-20261217.md).

**2026-12-17 E2699 — Electron 정기 전체 회귀 완료.** 고정 소스 `2b3b49895`, 격리 사용자 자료에서 3,824/3,824 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이다. [근거](docs/elecpj-electron-regression-2699-20261217.md).

**2026-12-17 E2698 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `bfe4c788a`, 격리 사용자 자료에서 7,409/7,409 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 별도로 남는다. [근거](docs/webpj-node26-regression-2698-20261217.md).

**2026-12-17 E2692 — Sprite 선택 표시 슬롯 수정.** 선택과 다중 선택 정리의 표시 호출이 같은 실제 슬롯을 사용한다. 기존 두 실패와 실제 Client 정리·선택을 확인했고 Node26·22 웹 각 37/37·Electron 각 4/4, 양쪽 검사·빌드·웹 번들 일치 통과. 확인하지 않은 표시 경로와 자연 메타 장면은 EL-9-20에 남으며 웹 Node26·Electron 정기 회귀 차례다. [근거](docs/webpj-sprite-selection-live-slot-2692-20261217.md).

**2026-12-17 E2691 — Sprite 프레임 표시 슬롯 수정.** 현재 Pool 사본 대신 실제 슬롯을 전달해 메타 Sprite 프레임 지정이 중단되지 않도록 했다. 기존 실패·실제 Client와 원본 프레임 관측을 확인했고 Node26·22 웹 각 9/9·Electron 각 5/5, 양쪽 검사·빌드·웹 번들 일치 통과. 다른 호출 경로와 자연 메타 장면은 EL-9-20에 남는다. [근거](docs/webpj-sprite-frame-live-slot-2691-20261217.md).

**2026-12-17 E2697 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `33ae2cfd8`, 격리 사용자 자료에서 7,409/7,409 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 별도로 남는다. [근거](docs/webpj-node22-regression-2697-20261217.md).

**2026-12-17 E2693 — 메타 이식 대응표 갱신.** 기존 CPP 대조와 Client 결선 네 행을 todo→partial로 반영하고 관련 메모를 현재 구현과 일치시켰다. 228행 집계는 port120·adapt30·partial32·todo33·skip12·제외1. Node26·22 대응표 검사 통과, 실제 메타 장면과 TCP 종단은 남는다. [근거](docs/elecpj-meta-port-map-2693-20261217.md).

**2026-12-17 E2690 — Electron 정기 전체 회귀 완료.** 고정 소스 `3ebcda193`, 격리 사용자 자료에서 3,821/3,821 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이다. [근거](docs/elecpj-electron-regression-2690-20261217.md).

**2026-12-17 E2682 — 메타 존 장면 본문.** 참가자·전투 선행 표시, 존 마커 정리·두 링 투영·이름표와 카메라 예약을 CPP 열여섯 사례의 존 표 전체·객체·호출 순서와 대조했다. Node26·22 관련 각 4/4, Electron lint·빌드·대응표·경계 통과. 실제 Client·Gump와 자연 메타 장면 결선은 EL-9-20에 남고 Electron 정기 회귀 차례다. [근거](docs/elecpj-meta-scene-2682-20261217.md).

**2026-12-17 E2688 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `4f4ea1a1a`, 격리 사용자 자료에서 7,409/7,409 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 이 회귀로 대체하지 않는다. [근거](docs/webpj-node26-regression-2688-20261217.md).

**2026-12-17 E2687 — 현재 카메라 배율 조회 수정.** `CameraView`가 현재 64BYTE의 Q16 배율을 돌려주도록 하여 실제 메타 Sprite 무효화가 한 픽셀로 줄어들던 문제와 카메라 배율 변경 감지를 교정했다. 기존 실패 및 실제 Client의 화면 영역을 확인했다. Node26·22 웹 각 23/23·Electron 각 4/4, 양쪽 lint·빌드·대응표/경계·웹 번들 일치 통과. 웹 Node26 정기 회귀 차례다. [근거](docs/webpj-camera-current-zoom-2687-20261217.md).

**2026-12-17 E2686 — Pop Sprite 표시 슬롯 오류 수정.** Pop 표시가 복사본 대신 현재 Pool 슬롯을 전달하도록 수정해 실제 Electron 존 Sprite 배치가 더 이상 슬롯 정체성 오류로 중단되지 않는다. 기존 실패와 수정 후 실제 Client, 웹 원본 Pop 관측을 확인했다. Node26·22 웹 각 19/19·Electron 각 3/3, 양쪽 lint·빌드·대응표/경계·웹 분리/번들 일치 통과. 다른 표시 호출 경로 및 자연 메타 장면은 EL-9-20에 남는다. [근거](docs/webpj-sprite-pop-live-slot-2686-20261217.md).

**2026-12-17 E2681 — Electron 정기 전체 회귀 완료.** 고정 소스 `22c008751`, 격리 사용자 자료에서 3,817/3,817 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패 원인은 미확정이다. 별도 실제 Client 시험에서 발견한 Sprite 슬롯 사본 오류는 다음 작업으로 수정한다. [근거](docs/elecpj-electron-regression-2681-20261217.md).

**2026-12-17 E2674 — State19 비동기 완료 경계.** 기존 CPP 관측 순서를 유지하며 팔레트·파일 등 실제 비동기 장치의 완료와 현재 소유권을 검사한다. 대기 중 State·소유자 교체, 동기 시계·검사 계약 및 거절 Promise를 확인했다. Node26·22 관련 각 20/20, Electron lint·빌드·대응표·경계 통과. 실제 장치와 분배기 결선은 EL-9-17에 남고 Electron 정기 회귀 차례다. [근거](docs/elecpj-meta-state-async-2674-20261217.md).

**2026-12-17 E2679 — 메타 존 글리프 크기.** 현재 TYPE/SHP 프레임의 부호 있는 폭·높이와 진단 뒤 재조회로 크기를 계산한다. CPP 여덟 관측 및 실제 Client 자산·교체 경계가 Node26·22 각 4/4, Electron lint·빌드·대응표·경계 통과. 실제 존 배치와 메타 장면 결선은 EL-9-20에 남는다. [근거](docs/elecpj-meta-glyph-extent-2679-20261217.md).

**2026-12-17 E2680 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `0b1f51cc5`, 격리 사용자 자료에서 7,407/7,407 통과, 실패·취소·skip·todo 0 및 종료0. 실제 메타 장면과 사용자 수동 확인은 이 회귀로 대체하지 않는다. [근거](docs/webpj-node26-regression-2680-20261217.md).

**2026-12-17 E2668 — 메타 연결 State28~33 본문.** 로그인 성공·거부, 수신 대기, 방장과 원격 연결 인계의 물리·호출을 CPP 21관측과 대조했다. 비동기 완료·소유권 교체와 UTF-8 버퍼 경계도 확인했으며 Node26·22 각 8/8, Electron lint·빌드·대응표·경계 통과. 실제 Client·TCP·화면 결선은 EL-9-17·20에 남고 웹 Node26 정기 회귀 차례다. [근거](docs/elecpj-meta-connected-state-2668-20261217.md).

**2026-12-17 E2673 — Electron 정기 전체 회귀 완료.** 고정 소스 `d0f9c9839`, 격리 사용자 자료에서 3,798/3,798 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패의 원인은 미확정이며 자연 메타 화면은 이 회귀로 대체하지 않는다. [근거](docs/elecpj-electron-regression-2673-20261217.md).

**2026-12-17 E2647 — 메타 State19 준비 본문.** 요청 세 갈래의 파일·UI 호출 순서와 현재 owner 재조회 및 부분 물리를 CPP 세 관측과 대조했다. 할당 실패 후 진행·장치 누락도 확인했으며 Node26·22 각 3/3, Electron lint·빌드·대응표·경계 통과. 실제 비동기 장치와 상태 분배기 결선은 EL-9-17에 남고 Electron 정기 회귀 차례다. [근거](docs/elecpj-meta-state-2647-20261217.md).

**2026-12-17 E2672 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `c951e92f9`, 격리 사용자 자료에서 7,407/7,407 통과, 실패·취소·skip·todo 0 및 종료0. 자연 메타 장면과 사용자 수동 확인은 이 자동 회귀로 대체하지 않는다. [근거](docs/webpj-node22-regression-2672-20261217.md).

**2026-12-17 E2648 — 메타 방장 선택 본문.** 현재 전투 여덟 좌석의 첫 bit4 참가자와 로그인 사유 번역 순서를 CPP 13개 관측으로 대조했다. Node26·22 각 2/2, Electron lint·빌드·대응표·경계 통과. 실제 상태·소켓·화면 결선은 EL-9-17·20에 남으며 웹 Node22 정기 회귀 차례다. [근거](docs/elecpj-meta-master-2648-20261217.md).

**2026-12-17 E2643 — 메타 참가자 88h 이름 수신 결선.** 현재 Client의 CS·번역·기술·참가자 표시와 두 실제 전송표를 연결하고 실제 일반 Fort Client의 합성 메타 참가자·Gump로 확인했다. Node26·22 전송 관련 각 35/35, Electron lint·빌드·대응표·경계 통과. 자연 메타 화면·TCP와 이동 수신은 EL-9-17·20·22에 남는다. [근거](docs/elecpj-meta-participant-name-client-2643-20261217.md).

**2026-12-17 E2665 — Electron 정기 전체 회귀 완료.** 고정 소스 `d237baf9b`, 격리 사용자 자료에서 3,792/3,792 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 첫 실패의 원인은 미확정이며 자연 메타 화면은 이 회귀로 대체하지 않는다. [근거](docs/elecpj-electron-regression-2665-20261217.md).

**2026-12-17 E2664 — 웹 Node26 정기 전체 재회귀 완료.** E2663 추적 목록 교정 뒤 고정 소스 `e0674ec6b`, 격리 사용자 자료에서 7,407/7,407 통과, 실패·취소·skip·todo 0 및 종료0. 다음은 Electron 정기 전체 회귀다. [근거](docs/webpj-node26-regression-2664-20261217.md).

**2026-12-17 E2663 — 채팅 관측 이식 목록 누락 교정.** E2662 웹 Node26 전체 첫 실행은 7,406/7,407로 실패했다. E2645의 새 CPP 채팅 fixture가 이식 추적 목록에서 누락된 것이 원인이며 목록에 경로·해시·소스·소비자를 등록했다. Node26·22 목록/채팅 각 4/4 통과. 실패 실행은 정기 통과에 세지 않고 웹 Node26 전체를 재실행한다. [근거](docs/webpj-fixture-manifest-2663-20261217.md).

**2026-12-17 E2646 — 메타 참가자 21h 제거 결선.** 현재 Client의 채팅 기록·전투 표시·섬 Rig와 21h 고정 수신/송신 관찰을 메타 및 일반 전투 전송표에 연결했다. 실제 일반 Fort Client의 합성 메타 참가자에서 기록 삭제와 이탈 예약을 확인했다. Node26·22 집중 각 7/7, 전송 관련 각 34/34 및 Electron lint·빌드·대응표·경계 통과. 자연 메타 장면·이동 수신은 EL-9-17·20·22에 남으며 웹 Node26 및 Electron 정기 회귀 차례다. [근거](docs/elecpj-meta-participant-remove-client-2646-20261217.md).

**2026-12-17 E2645 — 공통 Chat 기록 제거.** ID 0과 중복을 포함해 일치하는 모든 48BYTE 행만 지우는 원본 `Forget`을 추가했다. CPP 4,800BYTE 전체와 관찰 효과를 두 단계에서 대조했다. Node26·22 웹 관련 각 8/8·Electron 각 5/5, 양쪽 lint·빌드·대응표/경계·웹 분리/번들 일치 통과. 메타 참가자 제거 실제 호출은 EL-9-22에 남는다. [근거](docs/webpj-chat-forget-2645-20261217.md).

**2026-12-17 E2644 — 메타 참가자 21h 제거 본문.** 참가자 범위·전투 좌석·Chat/Rig·이미지 정리와 송신 관찰을 CPP 제거 여섯·관찰 세 사례의 전체 물리와 순서로 대조했다. Node26·22 관련 각 7/7, Electron lint·빌드·대응표·경계 통과. 실제 채팅 제거·Client/Rig와 수신표 결선은 EL-9-22에 남는다. [근거](docs/elecpj-meta-participant-remove-2644-20261217.md).

**2026-12-17 E2652 — Electron 정기 전체 회귀 완료.** 고정 소스 `68763e8a2`, 격리 사용자 자료에서 3,789/3,789 통과, 실패·취소·skip·todo 0 및 종료0. E2636 MCP 검사는 이번에도 통과했으나 첫 실패 원인은 미확정이다. 다음은 참가자 21h 제거 본문이다. [근거](docs/elecpj-electron-regression-2652-20261217.md).

**2026-12-17 E2639 — 메타 표시 이탈 정리 결선.** State 정리에서 현재 Electron Client의 존·참가자·전투 객체와 이미지 배열을 원문 순서로 반납한다. CPP 정상·변경·부분 실패 세 사례와 실제 Client·Session/Gump 정리 확인. Node26·22 Electron 각 7/7·웹 각 12/12, 양쪽 lint·빌드·대응표/경계·웹 분리/번들 일치 통과. 실제 메타 장면과 State7 전체 인계는 EL-9-17·20·21에 남으며 Electron 정기 전체 회귀 차례다. [근거](docs/elecpj-meta-leave-2639-20261217.md).

**2026-12-17 E2651 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `b10b06c0e`, 격리 사용자 자료에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료0. 다음은 메타 이탈 정리 결선이다. [근거](docs/webpj-node26-regression-2651-20261217.md).

**2026-12-17 E2637 — 메타 참가자 20h 수신 결선.** 현재 Client의 참가자 생성·전투 좌석·채팅·표시를 메타 및 일반 전투의 실제 고정 수신표에 연결했다. 일반 모드 조기 반환, 원격·자기·전투 좌석 및 Gump 반납과 관찰기 보존을 확인했다. Node26·22 집중 각 9/9, 전송 관련 각 34/34 및 Electron lint·빌드·대응표·경계 통과. 실제 메타 장면·TCP 종단은 EL-9-17·20·22에 남으며 웹 Node26 정기 회귀 차례다. [근거](docs/elecpj-meta-participant-add-client-2637-20261217.md).

**2026-12-17 E2650 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `c7f100f2f`, 격리 사용자 자료에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료0. 다음은 메타 참가자 20h 수신 결선이다. [근거](docs/webpj-node22-regression-2650-20261217.md).

**2026-12-17 E2638 — 메타 경고 참가자 이름 장치.** Electron 경고가 호출한 앱의 현재 CS에서 원문 이름 뷰를 빌리도록 연결했다. 두 앱의 독립 이름·활성·범위·반납, 웹 기본 오류와 호스트 인수는 Node26·22 Electron 각 2/2·웹 각 20/20 통과. 양쪽 lint·빌드·대응표/경계·웹 분리/번들 일치 통과. 메타 실제 장면은 EL-9-17·20·22에 남으며 웹 Node22 정기 회귀 차례다. [근거](docs/elecpj-meta-warning-name-2638-20261217.md).

**2026-12-17 E2642 — Electron 정기 전체 재회귀 완료.** 고정 소스 `be69e3f60`, 격리 사용자 자료에서 3,780/3,780 통과, 실패·취소·skip·todo 0 및 종료0. E2636의 MCP 검사는 이번에 통과했으나 첫 실패의 원인은 미확정이다. 다음은 메타 경고 이름 장치 적용이다. [근거](docs/elecpj-electron-regression-2642-20261217.md).

**2026-12-17 E2641 — MCP 검사 실패 진단 보강.** 요청·응답 종료 시각을 실패 메시지에 기록하며 의도적인 2.5초 응답 지연에서 검색 기한과 같은 빈 목록 및 미완료 연결을 확인했다. E2636 당시 원인은 여전히 미확정이다. Node26·22 단독 각 1/1, Electron lint 통과. 전체 재회귀가 필요하다. [근거](docs/elecpj-mcp-regression-diagnostic-2641-20261217.md).

**2026-12-17 E2636 — Electron 정기 전체 회귀 첫 실행 실패.** 고정 소스 `3275f824d`, 격리 사용자 자료에서 3,779/3,780, 실패1·종료1이다. MCP 페이지 목록 검사에서 빈 배열이 반환됐고 단독 재실행은 1/1 통과했다. 고정 서버에는 2초 검색 기한이 있지만 당시 원인은 확인되지 않았다. 정기 통과로 세지 않고 같은 기준을 새 격리 경로에서 재실행한다. [근거](docs/elecpj-electron-regression-failure-2636-20261217.md).

**2026-12-17 E2634 — 메타 전투 좌석 위치.** 실제 Client의 CS·Renderer·SHP 포구에 좌석 계산을 연결하고 CPP 32행의 float 비트·호출 순서를 대조했다. Node26·22 관련 각 5/5, Electron lint·빌드·대응표·경계 통과. 메타 수신·항해 입력 종단은 EL-9-17·20·22·24에 남으며 Electron 정기 전체 회귀 차례다. E2635 웹 회귀 뒤 적용했다. [근거](docs/elecpj-meta-seat-2634-20261217.md).

**2026-12-17 E2635 — 웹 Node26 정기 전체 회귀 완료.** 격리 사용자 자료·기준 소스 `e3ec03a3f`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 0. 다음은 메타 좌석 계산 E2634 제품 결선이다. [근거](docs/webpj-node26-regression-2635-20261217.md).

**2026-12-17 E2633 — 메타 참가자 표시.** 실제 Client의 참가자 객체·이름표 표시를 연결하고 CPP 16개 사례에서 여덟 좌석·문맥·전체 물리와 호출 순서를 대조했다. Node26·22 관련 각 7/7, Electron lint·빌드·대응표·경계 통과. 실제 메타 World·수신 종단은 EL-9-17·20·22에 남으며 웹 Node26 정기 회귀 차례다. [근거](docs/elecpj-meta-participant-display-2633-20261217.md).

**2026-12-17 E2632 — 메타 전투섬 표시.** 전투 기록·실제 Pool·카메라 갱신을 Client에 연결하고 CPP 여섯 사례의 물리·호출 순서를 대조했다. Node26·22 관련 각 7/7, Electron lint·빌드·대응표·경계 통과. 실제 메타 장면·수신 호출은 EL-9-17·20·22·26에 남는다. [근거](docs/elecpj-meta-battle-display-2632-20261217.md).

**2026-12-17 E2631 — Electron 정기 전체 회귀 완료.** 격리 사용자 자료·기준 소스 `137dc9137`에서 3,774/3,774 통과, 실패·취소·skip·todo 0 및 종료 0. 다음은 임시 초안의 메타 전투 표시(E2632)·참가자 표시(E2633)·좌석(E2634)을 차례로 제품에 적용하는 것이다. [근거](docs/elecpj-electron-regression-2631-20261217.md).

**2026-12-17 E2630 — 메타 참가자 입장 감시 Client 결선.** 자기 참가자 생성의 기본 감시가 현재 Client 설정·이름·Chat manager 및 창 포커스 장치를 사용한다. Node26·22 관련 각 6/6과 Electron lint·빌드·대응표·경계 통과. 실제 메타 수신·창 포커스·채팅 종단은 EL-9-17·20·22에 남으며 Electron 정기 전체 회귀 차례다. [근거](docs/elecpj-meta-participant-monitor-client-2630-20261217.md).

**2026-12-17 E2629 — 메타 그림·참가자 실제 Client 결선.** 현재 Client의 표면·카메라·Gump와 지형/객체/이름표 생성 장치를 묶었다. 합성 원격·자기 입력의 실제 Fort Client 검사 및 Node26·22 관련 각 7/7, Electron lint·빌드·대응표·경계 통과. 실제 메타 World·20h 수신과 CPP 전체 장면은 EL-9-17·20·22·26에 남는다. [근거](docs/elecpj-meta-participant-client-2629-20261217.md).

**2026-12-17 E2628 — 웹 Node26 정기 전체 회귀 완료.** 격리 사용자 자료·기준 소스 `f426dcf38`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 0. [근거](docs/webpj-node26-regression-2628-20261217.md).

**2026-12-17 E2627 — 메타 그림 갱신 본문.** 메타·일반 Sprite 영역과 Form 갱신의 CPP 여섯 사례가 일치한다. Node26·22 각 2/2 및 Electron lint·빌드·대응표·경계 통과. 실제 화면 장치·Draw·메타 수신은 EL-9-20·22·26에 남으며 웹 Node26 정기 회귀 차례다. [근거](docs/elecpj-meta-sprite-refresh-2627-20261217.md).

**2026-12-17 E2626 — Electron 정기 전체 회귀 완료.** 격리 사용자 자료·기준 소스 `1195c3828`에서 3,769/3,769 통과, 실패·취소·skip·todo 0 및 종료 0. [근거](docs/elecpj-electron-regression-2626-20261217.md).

**2026-12-17 E2625 — 웹 Node22 정기 전체 회귀 완료.** 격리 사용자 자료·기준 소스 `1eee46399`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 0. 다음은 Electron 정기 회귀다. [근거](docs/webpj-node22-regression-2625-20261217.md).

**2026-12-17 E2624 — 실제 제단 건설 기록 검증.** 격리 Electron 캠페인 1-1에서 실제 배치·파일과 같은 입력의 MSVC CRT 출력이 일치했다. 기본 기록 재생 완공도 확인했고 Node26·22 관련 각 9/9, Electron lint·대응표·경계 통과. EL-9-52 완료, E2396의 868/832 차이는 여전히 남는다. [근거](docs/elecpj-build-record-placement-2624-20261217.md).

**2026-12-17 E2623 — 메타 참가자 입장 감시 본문.** 경고 우선 관문과 채팅 이름·256바이트 경계를 이식했다. Node26·22 관련 각 3/3, Electron lint·대응표·경계 통과. 실제 장치·CPP 직접 대조·수신 연결은 EL-9-20·22에 남는다. [근거](docs/elecpj-meta-participant-monitor-2623-20261217.md).

**2026-12-17 E2622 — 참가자 bitmap Client·Session 결선.** 실제 일반 Fort Session과 같은 외곽 지형을 pin해 편집 모드 없이 bitmap을 만든다. Node26·22 일반 Fort 관련 각 9/9, Electron lint·빌드·대응표·경계 통과. 메타 World owner 등록과 20h 호출은 EL-9-17·20·22에 남는다. [근거](docs/elecpj-meta-participant-bitmap-client-2622-20261217.md).

**2026-12-17 E2621 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `849a474bd`에서 3,766/3,766 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2621-20261217.md).

**2026-12-17 E2620 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `0e177f5ad`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 회귀다. [근거](docs/webpj-node26-regression-2620-20261217.md).

**2026-12-17 E2619 — 메타 이름표 실제 객체 Form 수명.** 실제 Client·Fort World에서 이름표의 객체 참조·부착과 Form 동반 반납을 확인했다. Node26·22 각 2/2, Electron lint·대응표·경계 통과. 자연 메타 수신·CPP 전체 생성 직접 대조는 EL-9-20·22에 남으며 웹 Node26·Electron 정기 회귀 차례다. [근거](docs/elecpj-meta-participant-gump-form-2619-20261217.md).

**2026-12-17 E2618 — 메타 참가자 이름표 공장.** 실제 공유 다중 줄 글자·Slider·등록표의 생성·선택·반납을 연결했다. Node26·22 Electron 각 2/2·웹 각 21/21, 양쪽 lint·빌드·대응표/분리/번들/경계 통과. 실제 객체 참조·수신 호출과 CPP 전체 생성 수명은 EL-9-20·22에 남는다. [근거](docs/elecpj-meta-participant-gumps-2618-20261217.md).

**2026-12-17 E2617 — 메타 참가자 bitmap 본문.** 실제 Session에서 편집 모드 없이 독립14×14 지도와 owner0 bitmap을 만들고 기존 후보 결과와 대조했다. Node26·22 관련 각 4/4, Electron lint·빌드·대응표·경계 통과. CPP 부모 직접 대조·실제 참가자 생성 연결은 EL-9-20·22에 남는다. [근거](docs/elecpj-meta-participant-bitmap-2617-20261217.md).

**2026-12-17 E2616 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `cd2597e32`에서 3,764/3,764 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2616-20261217.md).

**2026-12-17 E2615 — 섬 Rig Gump 등록 범위 교정.** 배열 밖 ID를 빈 항목 대신 CPP처럼 범위 오류로 처리하고 실제 Client·World 시험으로 확인했다. Node26·22 관련 각 4/4, Electron lint·빌드·대응표·경계 통과. 정상 메타 화면 종단은 EL-9-20에 남으며 다음은 Electron 정기 회귀다. [근거](docs/elecpj-meta-island-gump-range-2615-20261217.md).

**2026-12-17 E2614 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `1dcaf0e2d`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node26-regression-2614-20261217.md).

**2026-12-17 E2613 — 메타 섬 Rig Client 결선.** 실제 Client·Fort World의 Pool·Host·화면 장치로 부착·재사용·프레임·반납을 확인했다. Node26·22 관련 각 4/4, Electron lint·빌드·대응표·경계 통과. 실제 Gump·kill 및 메타 참가자 호출은 EL-9-20·22에 남으며 다음은 웹 Node26 정기 회귀다. [근거](docs/elecpj-meta-island-client-2613-20261217.md).

**2026-12-17 E2612 — 웹 Node22 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `ddfa9ac1e`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node22-regression-2612-20261217.md).

**2026-12-17 E2611 — 섬 Rig Gump 분기 C++ 대조.** Gump 숨김·표시·삭제 요청의 호출과 물리가 세 경계에서 일치한다. Node26·22 각 3/3, Electron lint·대응표·경계 통과. 실제 Client 화면·World 결선은 EL-9-20에 남으며 다음은 웹 Node22 정기 회귀다. [근거](docs/elecpj-meta-island-gump-cpp-2611-20261217.md).

**2026-12-17 E2610 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `6b9fad406`에서 3,762/3,762 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2610-20261217.md).

**2026-12-17 E2609 — 섬 Rig Host 수명 C++ 직접 대조.** 공통 Host 부착·이미지 복사·재사용·진행·반납·kill 요청의 물리와 결과가 일치한다. Node26·22 각 2/2, Electron lint·대응표·경계 통과. 실제 Client·화면 Gump·장면은 EL-9-20에 남으며 다음은 Electron 정기 회귀다. [근거](docs/elecpj-meta-island-host-cpp-2609-20261217.md).

**2026-12-17 E2608 — 메타 섬 Rig 본문.** 한 CPP 입력의 생성·목표·프레임 전체 물리와 효과를 대조하고 공통 Host의 이미지 복사·재사용·반납을 확인했다. Node26·22 관련 각 7/7, Electron lint·빌드·대응표·경계 통과. 실제 Client·장면 및 이미지/Gump·kill 분기 CPP 대조는 EL-9-20에 남는다. [근거](docs/elecpj-meta-island-rig-2608-20261217.md).

**2026-12-17 E2607 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `a6d0d5f20`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node26-regression-2607-20261217.md).

**2026-12-17 E2606 — 메타 참가자 생성 본문.** 원격·자기·길드/입장 생략 세 CPP 사례의 전체 기록·객체·호출 순서를 대조했다. Node26·22 관련 각 3/3, Electron lint·빌드·대응표·경계 통과. 실제 이미지·표시·Rig와 수신 등록은 EL-9-20·22에 남으며 다음은 웹 Node26 정기 회귀다. [근거](docs/elecpj-meta-participant-create-2606-20261217.md).

**2026-12-17 E2605 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `d2c4c7ea3`에서 3,759/3,759 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2605-20261217.md).

**2026-12-17 E2604 — 참가자 추가 20h 수신 본문.** 네 독립 CPP 사례의 참가자·전투 전체 바이트와 호출 순서를 대조했다. Node26·22 관련 각 3/3, Electron lint·빌드·대응표·경계 통과. 실제 생성·화면 장치와 수신 등록은 EL-9-20·22에 남으며 다음은 Electron 정기 회귀다. [근거](docs/elecpj-meta-participant-add-2604-20261217.md).

**2026-12-17 E2603 — 참가자 추가 20h 송신 관측.** 네 CPP 사례의 패킷 전체·진단이 일치하며 실제 메타·캠페인 전송표에 연결했다. Node26·22 관련 각 28/28 및 캠페인 각 8/8, Electron lint·빌드·대응표·경계 통과. 20h 수신·메타 장면은 EL-9-20·22에 남는다. [근거](docs/elecpj-meta-participant-observer-2603-20261217.md).

**2026-12-17 E2602 — 참가자 Core C++ 직접 대조.** 실제 cpppj Client의 조기 반환·갱신 네 경계에서 장부 144바이트 전체가 일치한다. Node26·22 각 1/1, Electron lint·대응표·경계 통과. 참가자 생성 수신과 실제 장면은 EL-9-20·22에 남는다. [근거](docs/elecpj-meta-participant-core-cpp-2602-20261217.md).

**2026-12-17 E2601 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `b81c17ee1`에서 3,755/3,755 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2601-20261217.md).

**2026-12-17 E2600 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `0eacb9161`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 회귀다. [근거](docs/webpj-node26-regression-2600-20261217.md).

**2026-12-17 E2599 — 메타 참가자 Core 장부 갱신.** 같은 전투의 활성 참가자 Core를 현재 Client 장기 장부에 반영한다. Node26·22 관련 각 2/2, Electron lint·빌드·대응표·경계 통과. CPP 직접 대조·참가자 생성 호출은 EL-9-20·22에 남으며 웹 Node26·Electron 정기 회귀 차례다. [근거](docs/elecpj-meta-participant-core-2599-20261217.md).

**2026-12-17 E2598 — 웹 Node22 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `f0b4ac858`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node22-regression-2598-20261217.md).

**2026-12-17 E2597 — 메타 카메라 Client 결선.** 현재 참가자/Player 부모와 실제 장기 카메라·Kernel을 사용하고 Client 수명에 호출을 노출한다. Node26·22 관련 각 4/4 및 추가 부모 각 1/1, Electron lint·빌드·대응표·경계 통과. 실제 메타 장면 생성 호출은 EL-9-20에 남으며 다음은 웹 Node22 정기 회귀다. [근거](docs/elecpj-meta-camera-client-2597-20261217.md).

**2026-12-17 E2596 — 카메라 공장 C++ 직접 대조.** 실제 cpppj 공장과 생성·재사용·두 번째 부모 소멸·반납의 네 결과 행이 일치한다. Node26·22 관련 각 3/3, Electron lint·대응표·경계 통과. 예외와 실제 Client·메타 장면 연결은 EL-9-20에 남는다. [근거](docs/elecpj-meta-camera-factory-cpp-2596-20261217.md).

**2026-12-17 E2595 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `3bcae6873`에서 3,753/3,753 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2595-20261217.md).

**2026-12-17 E2594 — 메타 카메라 Rig 공장.** 현재 Kernel·Form·부모로 기존 Rig를 재사용하거나 새 Rig를 부착하며 조기 반환 시 소유권을 정리한다. Node26·22 관련 각 3/3, Electron lint·빌드·대응표·경계 통과. 공장의 CPP 직접 대조·실제 Client와 장면 연결은 EL-9-20에 남으며 다음은 Electron 정기 회귀다. [근거](docs/elecpj-meta-camera-rig-factory-2594-20261217.md).

**2026-12-17 E2593 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `012459efa`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node26-regression-2593-20261217.md).

**2026-12-17 E2592 — 카메라 Rig 실제 공통 호스트 수명 검사.** 독립 장면의 실제 ProcessHost·Kernel에 원문 플래그로 부착해 완료 반납을 확인했다. Node26·22 관련 각 2/2, Electron lint·대응표·경계 통과. Client 공장·실제 메타 장면 결선은 EL-9-20에 남으며 다음은 웹 Node26 정기 회귀다. [근거](docs/elecpj-meta-camera-rig-host-2592-20261217.md).

**2026-12-17 E2591 — 메타 카메라 Rig 본문.** 생성·진행·목표 변경·반납의 전체 물리와 카메라 효과를 독립 CPP와 대조했다. Node26·22 관련 각 6/6, Electron lint·빌드·대응표/경계 통과. 실제 Host·Client·장면 연결은 EL-9-20에 남는다. [근거](docs/elecpj-meta-camera-rig-2591-20261217.md).

**2026-12-17 E2590 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `01a6a19db`에서 3,750/3,750 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2590-20261217.md).

**2026-12-17 E2589 — 메타 spring 연속 진행 대조.** 120개 목표·시간 조합의 두 차례 실행, CPP 240행 반환·92바이트 전체가 일치한다. Node26·22 각 6/6, Electron lint·빌드·대응표/경계 통과. 실제 Rig·장면 결선은 EL-9-19·20에 남으며 다음은 Electron 정기 회귀다. [근거](docs/elecpj-meta-spring-matrix-2589-20261217.md).

**2026-12-17 E2588 — 메타 spring 시간 진행.** 1/30초 엄격 경계·가속·도착·높이 고정의 CPP 7사례 반환과 전체 92바이트가 일치한다. Node26·22 각 5/5, Electron lint·빌드·대응표/경계 통과. 실제 Rig·메타 장면 결선은 EL-9-19·20에 남는다. [근거](docs/elecpj-meta-spring-advance-2588-20261217.md).

**2026-12-17 E2587 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `a505c717c`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node26-regression-2587-20261217.md).

**2026-12-17 E2586 — 메타 spring 초기화·목표.** 실제 92바이트 필드·현재 시각/빠른 높이를 사용하며 독립 CPP 6사례 전체가 일치한다. Node26·22 각 3/3, Electron lint·빌드·대응표/경계 통과. 시간 진행·실제 Rig 연결은 EL-9-19·20에 남으며 다음은 웹 Node26 정기 회귀다. [근거](docs/elecpj-meta-spring-target-2586-20261217.md).

**2026-12-17 E2585 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `6faf6f04d`에서 3,747/3,747 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2585-20261217.md).

**2026-12-17 E2584 — 웹 Node22 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `d60f83c41`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 회귀다. [근거](docs/webpj-node22-regression-2584-20261217.md).

**2026-12-17 E2583 — 현재 Client 메타 투영 경계.** 실제 Renderer·viewport·화면·장기 CS와 Pool 물리를 사용하도록 연결했다. Node26·22 관련 각 46/46과 Electron lint·빌드·대응표/경계 통과. 실제 메타 표시 호출은 EL-9-19·20에 남으며 웹 Node22·Electron 정기 회귀 차례다. [근거](docs/elecpj-meta-projection-client-2583-20261217.md).

**2026-12-17 E2582 — 26h 송신 관측 C++ 직접 대조.** 정상·수신 방향·진단 중 변경·장치 누락·짧은 패킷 5사례의 오류·호출·전체 바이트가 일치한다. Node26·22 각 6/6, Electron lint·빌드·대응표/경계 통과. 실제 메타 장면 종단은 EL-9-19·20에 남는다. [근거](docs/elecpj-meta-geometry-observer-2582-20261217.md).

**2026-12-17 E2581 — 26h 실제 Client 수신 결선.** 메타·캠페인 등록표에서 현재 Client 화면·카메라·장기 배치를 사용한다. Node26·22 관련 각 49/49과 추가 연결 수명 각 26/26, Electron lint·빌드·대응표/경계 통과. 독립 송신 관측과 실제 메타 장면 종단은 EL-9-19·20에 남는다. [근거](docs/elecpj-meta-geometry-client-2581-20261217.md).

**2026-12-17 E2580 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `8e0d9ee2f`에서 3,743/3,743 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2580-20261217.md).

**2026-12-17 E2579 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `de40644c6`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 회귀다. [근거](docs/webpj-node26-regression-2579-20261217.md).

**2026-12-17 E2578 — 메타 배치 통지 본문.** 26h의 Renderer 한계·원점/반경 수신 5사례를 CPP 관측과 대조하고 송신 길이 재조회도 검사했다. Node26·22 각 9/9, Electron lint·빌드·대응표/경계 통과. 실제 패킷·Renderer 결선은 EL-9-19에 남으며 웹 Node26·Electron 정기 회귀 차례다. [근거](docs/elecpj-meta-geometry-2578-20261217.md).

**2026-12-17 E2577 — 메타 보정·객체 배율 저장.** 최초 보정과 정규화·고정소수 쓰기·후행 클리핑을 이식하고 CPP 6사례 전체 비트·raw와 대조했다. Node26·22 각 7/7, Electron lint·빌드·대응표/경계 통과. 실제 Renderer·CS·객체 연결은 EL-9-19에 남는다. [근거](docs/elecpj-meta-projection-object-2577-20261217.md).

**2026-12-17 E2576 — 메타 원근 좌표 계산.** 높이별 분모·두 중심·원근·평면 클리핑을 이식하고 독립 cpppj 6사례의 float 비트와 대조했다. Node26·22 각 6/6, Electron lint·빌드·대응표/경계 통과. 보정·객체 배율과 실제 표시 결선은 EL-9-19에 남는다. [근거](docs/elecpj-meta-projection-2576-20261217.md).

**2026-12-17 E2575 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `a2f72d979`에서 3,739/3,739 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2575-20261217.md).

**2026-12-17 E2574 — 메타 수신 NSInfo 제품 갱신.** 별도 제공자가 없을 때 실제 HUD를 Push한 뒤 현재 슬롯을 재조회해 표시·부착한다. 메뉴 부재 오류와 기존 67h C++ 대조를 포함해 Node26·22 각 72/72 및 Electron lint·빌드·대응표/경계 통과. 메타 장면·객체 표시와 LAN 종단은 EL-9-22·46·51에 남으며 다음은 Electron 정기 회귀다. [근거](docs/elecpj-ns-info-refresh-2574-20261217.md).

**2026-12-17 E2573 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `d38d74163`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node26-regression-2573-20261217.md).

**2026-12-17 E2572 — 메타 이름 수신 C++ 직접 대조.** 성공·비활성·미발견·잘린 88h 네 입력에서 참가자 460바이트 전체와 실패·호출 순서가 일치한다. Node26·22 각 9/9, Electron lint·빌드·대응표/경계 통과. 실제 수신·표시 결선은 EL-9-22에 남으며 다음은 웹 Node26 정기 회귀다. [근거](docs/elecpj-meta-name-receive-cpp-2572-20261217.md).

**2026-12-17 E2571 — 웹 Node22 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `46d7bdb4d`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node22-regression-2571-20261217.md).

**2026-12-17 E2570 — 메타 이름표 C++ 직접 대조.** 정상·긴 길드·경고·작은 버퍼의 실제 cpppj 출력 4행과 JS 전체 목적지·호출 순서가 일치한다. Node26·22 각 8/8, Electron lint·빌드·대응표/경계 통과. 88h 직접 대조와 실제 수신·표시 결선은 EL-9-22에 남으며 다음은 웹 Node22 정기 회귀다. [근거](docs/elecpj-meta-name-cpp-2570-20261217.md).

**2026-12-17 E2569 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `ccab66315`에서 3,735/3,735 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2569-20261217.md).

**2026-12-17 E2568 — LAN 진입 전 메뉴 관측.** 격리 CPP 실제 창과 E2396 JS 재생에서 메인 메뉴 count/serial은 각각 185/371·167/335, 첫 NSInfo 루트 serial은 200·182다. CPP 실제 Gump 메인메뉴와 웹 별도 UI의 생성 차이는 원인 후보이며 정확한 단계·각 노드 대조는 EL-9-46·51에 남는다. 다음은 Electron 정기 전체 회귀다. [근거](docs/elecpj-lan-menu-serial-2568-20261217.md).

**2026-12-17 E2567 — HUD 선행 serial 관측.** host frame 57의 C++ 분할선 373~375·NSInfo 루트 385와 JS 분할선 337~339·루트 349는 모두 36 차이다. 현재 NSInfo 생성 이전부터 차이가 있으며 정확한 단계와 원인은 미확정이다. 창 없는 Node26 진단과 실제 보고 원문을 기록했고 EL-9-46·51은 남는다. [근거](docs/elecpj-lan-hud-serial-2567-20261217.md).

**2026-12-17 E2566 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `c8ab2f82e`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node26-regression-2566-20261217.md).

**2026-12-17 E2565 — E2396 Fort 선행 관측.** host frame 57의 C++ 보고와 JS slot 2는 count가 모두 201이고 serial은 각각 592·556이다. 같은 처리 단계인지는 미확정이며 이후 host begin의 36 차이도 여전히 실패한다. 제품 변경 없이 창 없는 진단을 실행했으며 EL-9-46·51에 원인과 종단 비교가 남는다. 다음은 웹 Node26 정기 회귀다. [근거](docs/elecpj-lan-fort-counters-2565-20261217.md).

**2026-12-17 E2564 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `636b0f926`에서 3,735/3,735 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. E2563의 진행창 차이는 EL-9-46·51에 남는다. [근거](docs/elecpj-electron-regression-2564-20261217.md).

**2026-12-17 E2563 — E2396 진행창 재진단.** 현재 HUD 적용 후 host begin serial은 JS 832 대 C++ 868로 여전히 실패한다(E2412 JS 312). 자료 범위 내 재생이며 남은 36의 원인과 다른 참가자·안정화 대조는 EL-9-46·51에 남는다. 원자료·Gump 검사 Node26·22 각 4/4, 다음은 Electron 정기 회귀다. [근거](docs/elecpj-lan-serial-diagnostic-2563-20261217.md).

**2026-12-17 E2562 — 메타 참가자 이름표 본문.** 길드 길이 제한과 88h 수신·활성 참가자 갱신을 이식하고 실제 CS로 Node26·22 각 7/7, Electron lint·빌드·대응표/경계 통과. 실제 패킷·표시 결선 및 독립 C++ 직접 대조는 EL-9-22에 남는다. [근거](docs/elecpj-meta-participant-name-2562-20261217.md).

**2026-12-17 E2561 — 메타 Player 메뉴 현재 Client 결선.** World 도킹 전 자기 명령과 현재 CS·Session을 사용하는 다른 참가자 메뉴를 연결하고 Gump 수명의 장기 상태를 보존했다. Node26·22 웹 각 14/14·Electron 각 8/8 및 양쪽 lint·빌드·대응표/경계 통과. 시험 Session을 사용했으며 실제 메타 장면과 LAN 종단은 EL-9-46·22·51에 남는다. [근거](docs/elecpj-meta-player-menu-client-2561-20261217.md).

**2026-12-17 E2560 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `b3316ad03`에서 3,732/3,732 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2560-20261217.md).

**2026-12-17 E2559 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `f8a194daf`에서 7,406/7,406 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 전체 회귀다. [근거](docs/webpj-node26-regression-2559-20261217.md).

**2026-12-17 E2558 — Player 식별자 현재 메타 기록 조회.** 메타 조회에 도달할 때 현재 CS를 지연 조회하고 기존 고정 배열 경로를 보존했다. Node26·22 웹 각 10/10·Electron 각 11/11, 양쪽 lint·빌드·대응표/경계·웹 분리/번들 통과. 제품 메타 메뉴 결선은 EL-9-46에 남으며 Node26·Electron 전체 회귀 차례다. [근거](docs/webpj-player-identity-current-meta-2558-20261217.md).

**2026-12-17 E2557 — 웹 Node22 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `0b91d100b`에서 7,405/7,405 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node22-regression-2557-20261217.md).

**2026-12-17 E2556 — Player 메뉴 장기 상태 대여.** 실제 Session이 기존 기본 상태 외에 호출자의 별도 상태를 빌리도록 연결하고 혼합되지 않는 것을 검사했다. Node26·22 웹 각 10/10·Electron 각 8/8, 양쪽 lint·빌드·대응표/경계·웹 분리/번들 통과. 실제 메타 메뉴 결선은 EL-9-46에 남으며 Node22 정기 회귀 차례다. [근거](docs/webpj-player-menu-state-2556-20261217.md).

**2026-12-16 E2555 — 제품 NSInfo 130개 자식 대조.** 제품 공장 최초 생성·재생성에서 각각 원본 C++과 같은 130개 Gump를 확인했다. 독립 입력/출력 관측과 정리 순서를 포함해 Node26·22 각 24/24, Electron lint·빌드·대응표·경계 통과. World 없는 메타의 공유 Player 메뉴 경로와 실제 장면 종단은 EL-9-46·22에 남는다. [근거](docs/elecpj-ns-hud-count-2555-20261216.md).

**2026-12-16 E2554 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `f25adda91`에서 3,732/3,732 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2554-20261216.md).

**2026-12-16 E2553 — LAN State7 NSInfo HUD 재생성 시점.** 두 실제 TCP 제품 Client에서 직전 State6·현재 State7 정리 중 이전 World 반납 전 새 NSInfo가 생성되고 새 Session 도킹은 아직 없는 것을 확인했다. Node26·22 각 1/1과 Electron lint·빌드·대응표·경계 통과. EL-9-50 완료, 실제 메타·C++ 화면 종단은 남으며 Electron 전체 회귀 차례다. [근거](docs/elecpj-lan-replace-uber-2553-20261216.md).

**2026-12-16 E2552 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `f769c1f48`에서 7,405/7,405 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node26-regression-2552-20261216.md).

**2026-12-16 E2551 — 전투 옵션 C++ 관측 자료 보존.** EL-9-49의 독립 cpppj 144행과 probe를 보존하고 기존 제품 구현의 결과·87BYTE·음향 순서를 대조했다. Node26·22 관련 각 8/8과 Electron lint·빌드·대응표·경계 통과. 메타 장면 종단은 EL-9-23·46에 남으며 Node26 정기 회귀 차례다. [근거](docs/elecpj-battle-option-observation-2551-20261216.md).

**2026-12-16 E2550 — 제품 NSInfo HUD 구조·출력 확인.** 실제 공장의 숨김 루트·참가자 8행·버튼 표면 출력·재생성/반납을 확인하고 독립 C++ 입력·출력 관측과 관련 검사 Node26·22 각 16/16, Electron lint·빌드·대응표·경계 통과. 대응표 3행을 partial로 갱신했으며 실제 메타 장면·화면 종단 대조는 EL-9-46에 남는다. [근거](docs/elecpj-ns-hud-product-check-2550-20261216.md).

**2026-12-16 E2549 — Electron 정기 전체 회귀 완료.** 격리된 사용자 자료와 기준 소스 `f3743aed6`에서 3,731/3,731 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. E2547 실패 시험도 통과했다. [근거](docs/elecpj-electron-regression-2549-20261216.md).

**2026-12-16 E2548 — Electron 합성 시험 초기화 순서 교정.** E2547 실패 장면은 웹 Client 초기화 후 Electron 플랫폼을 교체하던 시험이었으며, 실제 제품처럼 플랫폼을 먼저 설치하도록 고쳤다. Node26·22 관련 각 26/26과 Electron lint 통과. E2547 전체 실패는 보존하며 전체 회귀를 다시 실행한다. [수정](docs/elecpj-editor-platform-fixture-2548-20261216.md) · [실패 결과](docs/elecpj-electron-regression-2547-20261216.md).

**2026-12-16 E2546 — 미션 퇴장 뒤 반복 오류 수정.** 퇴장 후 남은 게임 중 연결 단계가 없는 World에 활동 신호를 보내던 오류를 재현하고, 정리 성공 뒤 해당 단계만 해제했다. Node26·22 집중 각 9/9, 양쪽 lint/빌드·대응표/경계·웹 번들/분리 통과. Chromium 운영 번들과 격리 Electron 실제 창에서 ESC→미션 나가기→메인 메뉴 뒤 오류 없는 메뉴 조작, 웹 재진입을 확인했다. Electron 전체 회귀 재실행 차례다. [근거](docs/webpj-mission-leave-health-2546-20261216.md).

**2026-12-16 E2545 — 사용자 우선 요청으로 Electron 전체 회귀 중단.** 기준 `30cfd64a0` 재생은 E2267까지 통과 후 중단했으며 전체 결과로 세지 않는다(`extracted/e2545-electron-full.log`). 캠페인 ESC → 게임 → 미션 나가기 → 메인 메뉴의 반복 오류를 먼저 재현·수정하고 이후 Electron 정기 회귀를 다시 실행한다.

**2026-12-16 E2544 — 미션 선택 직후 로딩 표시.** webpj·elecpj에서 진행 창을 먼저 한 프레임 그린 뒤 초기화하며 취소·스커미시 에셋 대기 수명을 보존한다. Node26·22 웹 각 19/19·Electron 각 4/4, 양쪽 lint/빌드·대응표/경계·웹 분리/번들 통과. Chromium Tutorial1·1-1·스커미시 및 격리 Electron Tutorial1 실제 진입을 확인했다. 중단한 Electron 전체 회귀를 재실행한다. [근거](docs/webpj-mission-loading-first-2544-20261216.md).

**2026-12-16 E2543 — 사용자 우선 요청으로 Electron 전체 회귀 중단.** 기준 `e9c89e35c`의 회귀는 진행 중 중단했으며 전체 결과로 세지 않는다. 로그 `extracted/e2543-electron-full.log`에 부분 출력이 있다. 캠페인·튜토리얼 선택 직후 로딩 표시 개선을 먼저 수행하고, 이후 Electron 정기 회귀를 재실행한다. EL-9-46의 실제 메타 장면·C++ 대조도 남는다.

**2026-12-16 E2542 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `3180d2246`에서 7,401/7,401 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 전체 회귀다. [근거](docs/webpj-node26-regression-2542-20261216.md).

**2026-12-16 E2541 — Electron NSInfo 제품 공장 등록.** 실제 생산 HUD가 같은 Client NSInfo를 생성·재생성·정리하도록 등록했다. Node26·22 LAN/HUD 집중 각 45/45 및 Electron lint·빌드·대응표·경계 통과. 실제 메타 장면·네트워크 종단 확인은 EL-9-46에 남으며 Node26·Electron 정기 회귀 차례다. [근거](docs/elecpj-ns-hud-product-2541-20261216.md).

**2026-12-16 E2540 — 웹 Node22 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `de2ff534a`에서 7,401/7,401 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 제품 HUD 공장 등록이다. [근거](docs/webpj-node22-regression-2540-20261216.md).

**2026-12-16 E2539 — NSInfo HUD 입력 조립 공장.** 루트·참가자·전투 입력을 같은 Client와 공유 메뉴에 결합해 실제 Gump에서 확인했다. Node26·22 관련 각 14/14 및 Electron lint·빌드·대응표·경계 통과. 제품 등록·실제 메타 장면은 EL-9-46에 남으며 Node22 정기 회귀 차례다. [근거](docs/elecpj-ns-hud-factory-2539-20261216.md).

**2026-12-16 E2538 — BattleInfo 제외 메뉴 현재 장치.** 현재 Session TYPE·생산 상태와 Client 전역 제외·번역/치환을 공유 메뉴에 연결했다. 시험 Session과 실제 자산·메뉴에서 현재 값 변경과 길이 경계, Node26·22 각 12/12 및 Electron lint·빌드·대응표·경계 통과. 실제 메타 장면·제품 HUD 공장은 EL-9-46에 남는다. [근거](docs/elecpj-battle-exclude-client-2538-20261216.md).

**2026-12-16 E2537 — Electron 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `a3721908a`에서 3,726/3,726 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 제외 메뉴 실제 장치 결선이다. [근거](docs/elecpj-electron-regression-2537-20261216.md).

**2026-12-16 E2536 — 메타 제외 메뉴 현재 TYPE 별칭.** 공유 Session이 CPP의 16개 주소를 현재 소유자에서 조회하도록 연결하고 실제 미션 Session에서 검사했다. Node26·22 각 4/4, 양쪽 lint·빌드·대응표/경계·웹 번들/분리 통과. 실제 메타 메뉴 소비·제품 HUD는 EL-9-46에 남으며 Electron 정기 회귀 차례다. [근거](docs/webpj-meta-menu-types-2536-20261216.md).

**2026-12-16 E2535 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `7155e777c`에서 7,401/7,401 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 제외 TYPE·제품 HUD 결선이다. [근거](docs/webpj-node26-regression-2535-20261216.md).

**2026-12-16 E2534 — BattleInfo 선택 메뉴 현재 값.** 같은 Client 선택 좌표·번역·현재 옵션 BYTE를 공유 메뉴에 연결하고 선택 행 비활성화를 확인했다. Node26·22 관련 각 8/8과 Electron lint·빌드·대응표·경계 통과. 제외 TYPE 및 제품 HUD 공장은 EL-9-46에 남으며 Node26 정기 회귀 차례다. [근거](docs/elecpj-battle-option-client-2534-20261216.md).

**2026-12-16 E2533 — NSInfo 선택 좌표·메타 카메라 교정.** 원문처럼 Client 선택 좌표를 읽고 World 없는 메타도 현재 Session·공통 카메라 장치로 중심을 이동한다. 실제 Gump 좌표와 시험 Session 카메라 순서, Node26·22 각 11/11 및 Electron lint·빌드·대응표·경계를 확인했다. 실제 메타 장면·제품 공장은 EL-9-46에 남는다. [근거](docs/elecpj-ns-camera-pointer-2533-20261216.md).

**2026-12-16 E2532 — Electron 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `913f2f23c`에서 3,725/3,725 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 원문 대조에서 발견한 NSInfo 선택 좌표·World 없는 메타 카메라 경계 수정이다. [근거](docs/elecpj-electron-regression-2532-20261216.md).

**2026-12-16 E2531 — BattleInfo 현재 Client 입력 장치.** 실제 Gump에서 전투 옵션 변경·시험 송신·재부착과 공유 정렬 메뉴 입력을 확인했다. Node26·22 관련 각 5/5와 Electron lint·빌드·대응표·경계 통과. 실제 네트워크·나머지 메뉴 상태·제품 HUD 공장은 EL-9-46에 남으며 Electron 정기 회귀 차례다. [근거](docs/elecpj-battle-info-client-2531-20261216.md).

**2026-12-16 E2530 — PlayerInfo 현재 Client 입력 장치.** 실제 Gump 분배기·CS·버튼·시험 송신으로 준비 입력과 한국어 추방 확인 메뉴를 검사했다. Node26·22 관련 각 4/4와 Electron lint·빌드·대응표·경계 통과. 제품 공장·실제 메타 송신·BattleInfo 입력은 EL-9-46에 남는다. [근거](docs/elecpj-player-info-client-2530-20261216.md).

**2026-12-16 E2529 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `4d426ffcd`에서 7,401/7,401 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 실제 PlayerInfo 입력·HUD 결선이다. [근거](docs/webpj-node26-regression-2529-20261216.md).

**2026-12-16 E2528 — NSInfo 공유 Player 메뉴 현재 소유자.** 같은 Session의 Player 메뉴 생성기와 정보 명령을 공유 UI에서 지연 조회하고 루트 메뉴 기본 장치에 연결했다. 실제 Session 연결·전후 수명과 Node26·22 웹 각 5/5·Electron 각 10/10, 양쪽 lint·빌드·대응표/경계·웹 번들/분리 통과. 실제 메타 장면·제품 공장은 EL-9-46에 남으며 Node26 정기 회귀 차례다. [근거](docs/elecpj-ns-player-menu-owner-2528-20261216.md).

**2026-12-16 E2527 — Electron 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `d8b1b574f`에서 3,720/3,720 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 실제 HUD·Player 메뉴 결선이다. [근거](docs/elecpj-electron-regression-2527-20261216.md).

**2026-12-16 E2526 — 웹 Node22 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `bd02b8b76`에서 7,400/7,400 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 전체 회귀다. [근거](docs/webpj-node22-regression-2526-20261216.md).

**2026-12-16 E2525 — NSInfo 루트·참가자 메뉴 조립.** 실제 루트 행 입력에서 같은 Client의 자기 참가자 메뉴를 작성·부착했다. Node26·22 관련 각 9/9와 Electron lint·빌드·대응표·경계 통과. 명령·타인 메뉴는 시험 장치이며 제품 공장과 나머지 입력은 EL-9-46에 남는다. Electron·Node22 정기 회귀 차례다. [근거](docs/elecpj-ns-root-menu-2525-20261216.md).

**2026-12-16 E2524 — NSInfo HUD 루트 입력 분배.** 실제 생성 루트에서 현재 정렬 CS·마우스 좌표와 기본 입력을 같은 장치에 전달했다. Node26·22 관련 각 7/7과 Electron lint·빌드·대응표·경계 통과. 메뉴는 시험 대역이며 제품 공장·PlayerInfo/BattleInfo 입력 결선은 EL-9-46에 남는다. [근거](docs/elecpj-ns-hud-root-input-2524-20261216.md).

**2026-12-16 E2523 — CP1472 웹 시작 화면 세 행 판정.** 원본 EXE GDI 로딩과 동기식 향상 프레임 보류 해제는 웹 Canvas 로딩·비동기 타이틀에 해당하지 않는다. `ClientMain`·`ClientTitleBitmaps`·`Screen` 대응표 base/메모를 갱신하고 전체 1,160행 오류·미판정 0, 타이틀 4/4, Electron 대응표·경계를 확인했다. 제품 변경은 없고 다음은 EL-9-46이다. [근거](docs/webpj-cp1472-startup-audit-2523-20261216.md).

**2026-12-16 E2522 — Electron 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `5690688d7`에서 3,718/3,718 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 CP1472 웹 대응표 판정과 EL-9-46 실제 HUD 결선이다. [근거](docs/elecpj-electron-regression-2522-20261216.md).

**2026-12-16 E2521 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `a0252f9ab`에서 7,400/7,400 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 전체 회귀다. [근거](docs/webpj-node26-regression-2521-20261216.md).

**2026-12-16 E2520 — 메타 참가자 메뉴 Form 부착.** 공유 메뉴의 꺼낸 토큰을 실제 Form 생성·객체 연결·가상 부착 경로로 전달하고 Electron 타인 분기에 연결했다. Node26·22 웹 집중 각 3/3·Electron 각 5/5, 양쪽 lint·빌드와 웹 번들/분리 검사 통과. 제품 HUD와 실제 Player 메뉴 생성은 EL-9-46에 남는다. 웹 대응표의 CP1472 시작 화면 두 행은 별도 판정이 필요하며 Electron·Node26 정기 회귀 차례다. [근거](docs/elecpj-meta-menu-object-attach-2520-20261216.md).

**2026-12-16 E2519 — NSInfo 추방 음향 인자 보존.** E2516의 HUD 간편 음향 함수가 우선순위를 버리므로 현재 SoundPlayer에 여섯 인자를 그대로 전달하도록 교정했다. Node26·22 관련 각 4/4와 Electron lint·빌드·대응표·경계 통과. 제품 입력 결선은 EL-9-46에 남는다. [근거](docs/elecpj-ns-root-sound-2519-20261216.md).

**2026-12-16 E2518 — 메타 참가자 공유 메뉴 장치.** 같은 Client 공유 작성기로 자기 메뉴를 작성하고 타인 메뉴 토큰을 부착 경계에 전달한다. Node26·22 관련 각 5/5와 Electron lint·빌드·대응표·경계 통과. 실제 Form·제품 호출자와 입력 결선은 EL-9-46에 남는다. [근거](docs/elecpj-meta-participant-menu-client-2518-20261216.md).

**2026-12-16 E2517 — Electron 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `0241b5fb5`에서 3,716/3,716 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 실제 NSInfo HUD·참가자 메뉴 결선이다. [근거](docs/elecpj-electron-regression-2517-20261216.md).

**2026-12-16 E2516 — NSInfo 루트 현재 Client 장치.** 좌표·World·네트워크를 입력 시점에 조회하고 HUD 음향·기본 입력과 참가자 메뉴를 전달하는 장치를 준비했다. Node26·22 관련 각 4/4와 Electron lint·빌드·대응표·경계 통과. 제품 호출자·실제 참가자 메뉴 결선은 EL-9-46에 남으며 Electron 정기 회귀 차례다. [근거](docs/elecpj-ns-root-devices-2516-20261216.md).

**2026-12-16 E2515 — 웹 Node26 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `ee12e5b1c`에서 7,399/7,399 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 실제 NSInfo HUD 결선이다. [근거](docs/webpj-node26-regression-2515-20261216.md).

**2026-12-16 E2514 — NSInfo HUD 실제 메타 배치 장치.** 별도 콜백이 없으면 같은 Client의 실제 CS·공유 UI 배치를 사용하며 실제 자식 부착으로 확인했다. Node26·22 관련 각 6/6과 Electron lint·빌드·대응표·경계 통과. 제품 공장과 실제 입력은 EL-9-46에 남으며 Node26 정기 회귀 차례다. [근거](docs/elecpj-ns-hud-meta-device-2514-20261216.md).

**2026-12-16 E2513 — 웹 Node22 정기 전체 회귀 완료.** 격리된 사용자 데이터와 로그를 지정해 기준 소스 `04251f555`에서 7,399/7,399 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 실제 NSInfo HUD 결선이다. [근거](docs/webpj-node22-regression-2513-20261216.md).

**2026-12-16 E2512 — NSInfo 메타 자식 부착 종류 수정.** 실제 생성기가 전달하는 플레이어·전투 숫자 종류 0·1을 메타 배치에 연결하고 실제 Client 부착으로 확인했다. Node26·22 관련 각 5/5와 Electron lint·빌드·대응표·경계 통과. 제품 HUD 결선은 EL-9-46에 남으며 Node22 정기 회귀 차례다. [근거](docs/elecpj-ns-meta-child-kind-2512-20261216.md).

**2026-12-16 E2511 — Electron 전체 회귀 완료.** E2510 뒤 격리된 사용자 데이터와 로그를 지정해 기준 소스 `8f2a2702a`에서 3,713/3,713 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 실제 NSInfo HUD 결선이다. [근거](docs/elecpj-electron-regression-2511-20261216.md).

**2026-12-16 E2510 — 사용자 요청으로 일시 중지.** EL-CP1472-1 장부 이동 구현과 실제 Windows x64 패키지 이동·Edit 최초/재진입·재시작 검증을 마쳤다. 집중 23/23, Electron lint·경계 통과; 웹 Node26 전체 7,399/7,399는 격리 환경 변수와 로그 파일을 지정하지 않아 정기 회귀로 세지 않는다. Electron 전체는 사용자 중지 요청에 따라 중단했고 집계가 없다. 재개 후 격리·로그를 지정해 Electron 전체와 정기 차수를 다시 검사하고 EL-9-46 NSInfo 실제 HUD 결선을 이어간다. [근거](docs/elecpj-editor-relocation-2510-20261216.md).

**2026-12-16 E2509 — E2507 Electron 전체 회귀 실패 해결.** E2508의 EOF 검사 수정 소스 `d600404ba`에서 전체 3,711/3,711 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 이번 요청 범위인 마지막 회귀 실패 건을 마감한다. 남은 NSInfo 실제 HUD 작업은 미완료 상태를 유지한다. [근거](docs/elecpj-electron-regression-2509-20261216.md).

**2026-12-16 E2508 — E2507 TCP 종료 검사 경쟁 조건 수정.** Root 로그인 완료와 EOF 처리를 같은 시점으로 가정하던 검사를 수정했다. 실제 EOF 응답을 지연해 Root가 열린 채 Challenge 로그인까지 진행되는 조건을 재현하고, 전달 후 실제 Root Poll로 노드 정리를 기다린다. Node26·22 네트워크 Client 각36/36 통과. Electron 전체 재검사는 E2509에서 3,711/3,711 통과했다. [근거](docs/elecpj-root-eof-regression-2508-20261216.md).

**2026-12-16 E2507 — 사용자 요청에 따른 일시 중지.** 진행 중 Electron 전체 회귀는 3,710/3,711 통과·실패 1로 종료했다. 당시 Root 조회 TCP10 종료 시점 단정이 실패했고 원인은 미확정이었다. E2508에서 EOF 처리 시점의 검사 경쟁 조건을 수정하고 E2509 전체 회귀 통과로 해결했다. 당시 실패 실행은 이력으로 보존한다. 현행 차수는 0.1 표를 따르며 NSInfo 실제 입력·메뉴/HUD 결선은 남는다. [실행 근거](docs/elecpj-electron-regression-2507-20261216.md).

**2026-12-16 E2506 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `a7db2b64f`에서 7,399/7,399 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/webpj-node26-regression-2506-20261216.md).

**2026-12-16 E2505 — NSInfo 루트 현재 CS 입력 장치.** 같은 Client 정렬표·참가자와 메뉴/중심/송신/음향 경계를 연결했다. 실제 HUD와 선택 효과 장치 결선은 남으며 웹 Node26 회귀는 E2506에서 완료했다. Electron E2507의 1건 실패는 E2508 수정·E2509 전체 재검사로 해결했다. [근거](docs/elecpj-ns-root-client-2505-20261216.md).

**2026-12-16 E2504 — 현재 메타 송신 소유자 노출.** 같은 Client의 준비된 Runtime으로 상태·자료 송신을 전달하고 미준비·반납 상태를 거절한다. NSInfo 입력 호출자 결선은 남는다. [근거](docs/elecpj-meta-send-owner-2504-20261216.md).

**2026-12-16 E2503 — 전투 메뉴 공유 작성기 연결.** 실제 Client 공유 메뉴의 controlled 스택·현재 좌표·항목 작성에 연결하고 정렬 메뉴를 실제 객체에서 확인했다. 현재 CS/TYPE·입력·제품 HUD 결선과 다른 메뉴의 실제 객체 시험은 남는다. [근거](docs/elecpj-battle-menu-client-2503-20261216.md).

**2026-12-16 E2502 — Electron 정기 전체 회귀 완료.** 고정 소스 `483ed714d`에서 3,708/3,708 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/elecpj-electron-regression-2502-20261216.md).

**2026-12-16 E2501 — 전투 메뉴 C++ 독립 대조.** 정렬·전체/단일 옵션·제외 해제·제외 목록의 작성 결과가 실제 cpppj 관측과 일치한다. 실제 메뉴/HUD 결선은 남으며 Electron 정기 회귀는 E2502에서 완료했다. [근거](docs/elecpj-battle-menu-probe-2501-20261216.md).

**2026-12-16 E2500 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `aba13aad5`에서 7,399/7,399 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/webpj-node26-regression-2500-20261216.md).

**2026-12-16 E2499 — 전투 제외 유닛 목록 이식.** 현재 전역·TYPE 분류와 원본 CRT 정렬 및 다섯 하위 메뉴 순서를 이식했다. 독립 C++ 대조와 실제 메뉴/HUD 결선은 남으며 웹 Node26 정기 회귀는 E2500에서 완료했다. [근거](docs/elecpj-battle-exclude-menu-2499-20261216.md).

**2026-12-16 E2498 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `1d6b628ee`에서 7,399/7,399 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/webpj-node22-regression-2498-20261216.md).

**2026-12-16 E2497 — 전투 정보 메뉴 작성기 일부 이식.** 정렬·전체/단일 옵션·제외 해제 메뉴의 현재 선택 정체성과 효과 순서를 이식했다. 유닛 제외 목록·독립 C++ 대조·실제 HUD 결선은 남으며 Node22 정기 회귀는 E2498에서 완료했다. [근거](docs/elecpj-battle-info-menus-2497-20261216.md).

**2026-12-16 E2496 — Electron 정기 전체 회귀 완료.** 고정 소스 `7b7430d97`에서 3,703/3,703 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/elecpj-electron-regression-2496-20261216.md).

**2026-12-16 E2495 — 메타 참가자 메뉴 C++ 독립 대조.** 자기·타인·subscriber 0의 메뉴 효과와 신뢰도가 실제 cpppj와 일치한다. 실제 메뉴 결선은 남으며 Electron 정기 회귀는 E2496에서 완료했다. [근거](docs/elecpj-meta-player-probe-2495-20261216.md).

**2026-12-16 E2494 — 메타 참가자 메뉴 부모 이식.** 자기·타인 메뉴 부착과 신뢰도 계산을 현재 CS 분기로 이식했다. 실제 메뉴 연결과 C++ 대조는 남는다. [근거](docs/elecpj-meta-player-menu-2494-20261216.md).

**2026-12-16 E2493 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `da1fff1cd`에서 7,399/7,399 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/webpj-node26-regression-2493-20261216.md).

**2026-12-16 E2492 — NSInfo 메타 배치 실제 장치 조립.** 같은 Client CS·색·글자·버튼과 루트/참가자/전투 배치를 연결하고 실제 객체에서 확인했다. 입력 장치·제품 HUD 등록과 전체 메타 경계 검증은 남는다. 웹 Node26 정기 회귀는 E2493에서 완료했다. [근거](docs/elecpj-ns-meta-layout-client-2492-20261216.md).

**2026-12-16 E2491 — Electron 정기 전체 회귀 완료.** 고정 소스 `eeaed5417`에서 3,698/3,698 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/elecpj-electron-regression-2491-20261216.md).

**2026-12-16 E2490 — NSInfo 메타 글자 장치.** 같은 Client의 실제 스크롤 버퍼와 문맥·플래그·행을 배치 본문에서 빌리는 장치를 마련했다. 실제 CS·배치 전체 결선은 남으며 Electron 정기 회귀는 E2491에서 완료했다. [근거](docs/elecpj-ns-meta-text-2490-20261216.md).

**2026-12-16 E2489 — 전투 옵션 원문 문자열 표 이식.** 22개 이름·선택값과 번역 조건을 연결하고 옵션 변경 상한도 같은 표에서 읽는다. 실제 HUD 결선·독립 C++ 대조는 남는다. [근거](docs/elecpj-battle-option-text-2489-20261216.md).

**2026-12-16 E2488 — NSInfo 공유 다중 줄 추가 장치.** 같은 Client 버퍼에 명시 문맥·기본 문맥과 메타데이터를 추가하는 경로를 열었다. 실제 메타 목록·하위 배치 결선은 남는다. [근거](docs/webpj-ns-text-append-2488-20261216.md).

**2026-12-16 E2487 — Electron 정기 전체 회귀 완료.** 고정 소스 `af3597b6c`에서 3,696/3,696 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/elecpj-electron-regression-2487-20261216.md). 다음은 NSInfo 실제 장치 결선이다.

**2026-12-16 E2486 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `ac8cec167`에서 7,399/7,399 통과, 실패·취소·skip·todo 0 및 종료 코드 0. Electron 정기 회귀는 E2487에서 완료했다. [근거](docs/webpj-node26-regression-2486-20261216.md).

**2026-12-16 E2485 — Electron 한국어 섬 배치 대화상자 수정.** 한국어 `PlacingIslands` 누락으로 자동/메뉴 생성이 모두 예외로 중단되던 문제와 HTML 설명의 UTF-16 절단을 수정했다. 새 Windows x64 배포판의 한국어·영어 실제 창에서 신규 자동·메뉴 재열기·기존 맵 메뉴와 안내문을 확인했다. Node26 웹 회귀는 E2486에서 완료했고 Electron 정기 회귀가 남았다. [근거](docs/elecpj-korean-island-dialog-2485-20261216.md).

**2026-12-16 E2484 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `721b9ea06`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0. 사용자 보고 Electron 섬 배치 대화상자 문제는 E2485에서 수정했다. [근거](docs/webpj-node22-regression-2484-20261216.md).

**2026-12-16 E2483 — PlayerInfo 배치 C++ 독립 대조.** 빈 슬롯·준비 마스터·다른 참가자 세 분기의 출력과 기하가 실제 cpppj와 일치한다. 패널 높이는 같은 공통 노드 장치에 쓰도록 교정했다. Node22 회귀는 E2484에서 완료했고, 다음은 사용자가 보고한 Electron 편집기의 섬 배치 대화상자 미표시를 우선 조사한다. [근거](docs/elecpj-player-layout-probe-2483-20261216.md).

**2026-12-16 E2482 — PlayerInfo 메타 배치 이식.** 빈 슬롯·준비·마스터와 아이콘·글자·자식 기하 본문을 이식했다. 다른 상태의 독립 C++ 대조와 실제 장치 결선은 남는다. [근거](docs/elecpj-player-info-layout-2482-20261216.md).

**2026-12-16 E2481 — Electron 정기 전체 회귀 완료.** 고정 소스 `3c4ff3f48`에서 3,693/3,693 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/elecpj-electron-regression-2481-20261216.md).

**2026-12-16 E2480 — BattleInfo 배치 C++ 독립 대조.** 비활성·활성 전투의 출력·호출 순서·자식 기하가 실제 cpppj와 일치한다. 실제 장치 결선은 남으며 Electron 정기 회귀는 E2481에서 완료했다. [근거](docs/elecpj-battle-layout-probe-2480-20261216.md).

**2026-12-16 E2479 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `dbfefe86c`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/webpj-node26-regression-2479-20261216.md).

**2026-12-16 E2478 — BattleInfo 메타 배치 이식.** 현재 전투 옵션·제외 목록과 스크롤·자식 배치를 작성한다. 실제 장치 결선과 독립 C++ 대조는 남으며 웹 Node26 정기 회귀는 E2479에서 완료했다. [근거](docs/elecpj-battle-info-layout-2478-20261216.md).

**2026-12-16 E2477 — NSInfo 메타 루트 C++ 독립 대조.** 대기실과 마스터가 있는 전투의 자식 호출·기하·표시·선택 상태가 실제 cpppj와 일치한다. 실제 하위 패널과 제품 HUD 결선은 남는다. [근거](docs/elecpj-ns-layout-probe-2477-20261216.md).

**2026-12-16 E2476 — Electron 정기 전체 회귀 완료.** 고정 소스 `ae39dd90d`에서 3,689/3,689 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/elecpj-electron-regression-2476-20261216.md).

**2026-12-16 E2475 — NSInfo 메타 루트 배치 이식.** 대기실 목록과 전투의 마스터 우선·남은 패널 숨김 배치 본문을 이식했다. 실제 자식·HUD 결선과 C++ 독립 대조는 남으며 Electron 정기 회귀는 E2476에서 완료했다. [근거](docs/elecpj-ns-meta-layout-2475-20261216.md).

**2026-12-16 E2474 — NSInfo 목록 C++ 독립 대조.** 비활성 관문·레벨·동률 기술 세 입력에서 출력과 전체 정렬표가 실제 cpppj와 일치한다. 실제 HUD 배치 결선은 남는다. [근거](docs/elecpj-ns-roster-probe-2474-20261216.md).

**2026-12-16 E2473 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `f19d25951`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/webpj-node26-regression-2473-20261216.md).

**2026-12-16 E2472 — NSInfo 참가자 목록 정렬 이식.** 현재 CS에서 원본 39×39 교환과 색·정렬 행 메타데이터를 작성한다. 실제 HUD 결선과 C++ 독립 대조는 남는다. 웹 Node26 정기 회귀는 E2473에서 완료했다. [근거](docs/elecpj-ns-roster-2472-20261216.md).

**2026-12-16 E2471 — Electron 정기 전체 회귀 완료.** 고정 소스 `a44d47240`에서 3,684/3,684 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/elecpj-electron-regression-2471-20261216.md).

**2026-12-16 E2470 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `776751b8e`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0. Electron 정기 회귀는 E2471에서 완료했다. [근거](docs/webpj-node22-regression-2470-20261216.md).

**2026-12-16 E2469 — NSInfo HUD 입력 분배 연결.** 종류별 장치를 받은 HUD가 같은 Client 등록표와 공유 버튼 분배기를 사용하며 실제 생성 루트 입력을 확인했다. 실제 메타 장치·배치와 제품 HUD 등록은 남는다. Node22 회귀는 E2470에서 완료했고 Electron 정기 회귀가 남았다. [근거](docs/elecpj-ns-hud-input-2469-20261216.md).

**2026-12-16 E2468 — NSInfo 파생 입력 분배.** 같은 Client의 루트·참가자·전투·특수 버튼·배경 입력을 각 처리기로 분배한다. 실제 메타 장치 주입과 HUD 결선은 남는다. [근거](docs/elecpj-ns-input-dispatch-2468-20261216.md).

**2026-12-16 E2467 — NSInfo 공유 태그 사건 초기화.** 실제 공유 ScrollingText의 커서·왼쪽·오른쪽 태그 사건을 원본 Client 값으로 설정했다. HUD 실제 호출·입력 분배는 남는다. [근거](docs/elecpj-ns-tag-events-2467-20261216.md).

**2026-12-16 E2466 — Electron 정기 전체 회귀 완료.** 고정 소스 `eeddc20e7`에서 3,682/3,682 통과, 실패·취소·skip·todo 0 및 종료 코드 0. [근거](docs/elecpj-electron-regression-2466-20261216.md).

**2026-12-16 E2465 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `8670952fb`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0. Electron 정기 회귀는 E2466에서 완료했다. [근거](docs/webpj-node26-regression-2465-20261216.md).

**2026-12-16 E2464 — BattleInfo 입력 C++ 독립 대조.** 실제 cpppj 입력 9개에서 반환·호출 순서·옵션 87BYTE가 JavaScript와 일치했다. 다른 입력 경계와 실제 HUD/메뉴 결선은 남는다. 웹 Node26 회귀는 E2465에서 완료했고 Electron 정기 회귀가 남았다. [근거](docs/elecpj-battle-input-probe-2464-20261216.md).

**2026-12-16 E2463 — 관측기 경로 교정.** E2462에서 기존 동명 도구를 덮은 것을 복원하고 새 도구를 별도 경로로 분리했다. 분리 후 다시 빌드해 같은 관측 파일과 바이트 일치를 확인했다. 형식 교정으로 정기 주기에는 포함하지 않는다.

**2026-12-16 E2462 — 전투 기본 설정 C++ 독립 대조.** 실제 cpppj 함수의 6가지 전투 종류·각 22쌍이 같은 JavaScript 입력 결과와 일치한다. BattleInfo 입력·옵션 변경 대조와 HUD 결선은 남는다. [근거](docs/elecpj-battle-settings-probe-2462-20261216.md).

**2026-12-16 E2461 — BattleInfo 입력 부모 이식.** 실제 옵션 변경·기본 설정과 송신·재부착 순서를 연결했다. 메뉴와 HUD 결선 및 독립 C++ 대조는 남는다. [근거](docs/elecpj-battle-input-2461-20261216.md).

**2026-12-16 E2460 — Electron 정기 전체 회귀 완료.** 고정 소스 `a1a7923e3`에서 3,678/3,678 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/elecpj-electron-regression-2460-20261216.md).

**2026-12-16 E2459 — 전투 종류별 기본 설정 이식.** 실제 BattleInfo 설정 쌍의 분기와 공통 쓰기를 이식했다. 실제 HUD 결선·독립 C++ 대조는 남으며 Electron 정기 회귀는 E2460에서 완료했다. [근거](docs/elecpj-battle-settings-2459-20261216.md).

**2026-12-16 E2458 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `f3aed750b`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node26-regression-2458-20261216.md).

**2026-12-16 E2457 — 전투 옵션 변경 이식.** 선택값 순환·설정 및 제외 목록 추가/제거/조회에서 현재 BYTE와 음향 전후의 쓰기 순서를 보존했다. 실제 BattleInfo 입력 결선은 남는다. 웹 Node26 정기 회귀는 E2458에서 완료했다. [근거](docs/elecpj-battle-option-mutation-2457-20261216.md).

**2026-12-16 E2456 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `a2758accf`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. [근거](docs/webpj-node22-regression-2456-20261216.md).

**2026-12-16 E2455 — 메타 상태·자료 송신.** 실제 메타 TCP11의 1fh 상태와 현재 Client 연결표를 통한 67h 자료 송신을 연결하고 로컬 TCP 패킷·연결 교체·길이 경계를 확인했다. NSInfo UI 호출자는 EL-9-46에 남는다. 웹 Node22 정기 전체 회귀는 E2456에서 완료했다. [근거](docs/elecpj-meta-send-2455-20261216.md).

**2026-12-16 E2454 — Electron 정기 전체 회귀 완료.** 고정 소스 `ddf927ad5`에서 3,672/3,672 통과, 실패·취소·skip·todo 0 및 종료 코드 0이다. E2444 포트 검사는 이번에도 통과했으나 원인 미확정은 EL-9-54에 남는다. 다음은 NSInfo의 실제 메타 송신 장치다. [근거](docs/elecpj-electron-regression-2454-20261216.md).

**2026-12-16 E2453 — 실제 Client NSInfo 조립 장치.** 현재 전역·번역·공유 메뉴와 특수/돌 버튼 실제 출력을 묶어 자식 130개 생성·출력·반납을 검사했다. 입력·메타 배치는 시험 장치이고 Electron 공장 미등록으로 EL-9-46은 미완료다. Electron 정기 전체 회귀 차례다. [근거](docs/elecpj-ns-hud-assembly-2453-20261216.md).

**2026-12-16 E2452 — NSInfo HUD 선택 공장·수명.** 호스트 공장이 있으면 생산 뒤 같은 HUD에 자식을 만들고 재생성·종료·부분 실패에서 공유 메뉴보다 먼저 반납한다. 시험 공장으로 실제 HUD 수명을 검증했으며 Electron 실제 NSInfo 공장 등록과 입력·출력은 EL-9-46에 남는다. [근거](docs/webpj-ns-info-hud-extension-2452-20261216.md).

**2026-12-16 E2451 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `fb0a074fc`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0이다. 다음은 EL-9-46 실제 NSInfo HUD 결선이다. [근거](docs/webpj-node26-regression-2451-20261216.md).

**2026-12-16 E2450 — 공유 돌 글꼴 측정 지연 초기화.** E2448이 메뉴 생성 때 추가로 요구한 측정 API를 실제 돌 버튼 측정 시점에만 요구하도록 고쳤다. 기존 초기화와 NSInfo 측정 양쪽을 검사했다. 다음은 웹 Node26 정기 전체 회귀다. [근거](docs/webpj-ns-stone-lazy-measure-2450-20261216.md).

**2026-12-16 E2449 — Electron 정기 전체 회귀 완료.** 고정 소스 `750d45791`에서 3,668/3,668 통과, 실패·취소·skip·todo 0 및 종료 코드 0이다. E2444 포트 검사는 이번에도 통과했고 원인 미확정은 EL-9-54에 남는다. 다음은 E2448 공유 글꼴 측정기의 지연 초기화 보완이다. [근거](docs/elecpj-electron-regression-2449-20261216.md).

**2026-12-16 E2448 — NSInfo 공유 돌 버튼 공장.** 생산 메뉴의 같은 버튼·텍스트 상태와 돌 공장을 대여하고 실제 글꼴 측정을 연결했다. 같은 공장으로 NSInfo 130개 Gump 생성·반납을 확인했으며 실제 HUD 호출은 EL-9-46에 남는다. Electron 정기 전체 회귀 차례다. [근거](docs/webpj-ns-info-shared-stones-2448-20261216.md).

**2026-12-16 E2447 — NSInfo 현재 전역 조회.** cpppj의 Client·버튼·메뉴 전역 조회를 실제 장기 소유자에서 현재 값을 읽는 장치로 분리했다. 실제 HUD 호출·메타 메뉴 전용 TYPE·입력과 번역은 EL-9-46에 남는다. [근거](docs/elecpj-ns-info-read-2447-20261216.md).

**2026-12-16 E2446 — NSInfo 특수 버튼 프레임 통지.** 같은 Gump 등록표의 특수 버튼 방송·idle을 공통 버튼 본문으로 위임하고 다른 파생 노드의 기본 빈 처리를 연결했다. 실제 HUD 생성·입력·출력 결선은 EL-9-46에 남는다. [근거](docs/elecpj-ns-button-frame-2446-20261216.md).

**2026-12-16 E2445 — Electron 정기 전체 재회귀 완료.** 고정 소스 `ebe2ebb13`에서 3,665/3,665 통과, 실패·취소·skip·todo 0 및 종료 코드 0이다. E2444의 포트 검사는 이번에 통과했지만 당시 충돌 원인은 미확정이라 EL-9-54로 추적한다. 다음은 EL-9-46 실제 HUD 결선이다. [근거](docs/elecpj-electron-regression-2445-20261216.md).

**2026-12-16 E2444 — Electron 정기 전체 회귀 실패.** 3,664/3,665, LAN 대기실의 취소 후 같은 포트 재할당 검사에서 Winsock 10048이 발생했다. 단독 60회는 통과해 원인을 확정할 수 없으며 재발 시 포트를 알 수 있도록 해당 실패 진단을 추가했다. 정기 완료로 세지 않고 새 격리 경로의 전체 재실행은 E2445에서 통과했다. [근거](docs/elecpj-electron-regression-failure-2444-20261216.md).

**2026-12-16 E2443 — 웹 Node26 정기 전체 회귀 완료.** 고정 소스 `58e317a5a`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 Electron 정기 전체 회귀다. [근거](docs/webpj-node26-regression-2443-20261216.md).

**2026-12-16 E2442 — 참가자 버튼 실제 표면 장치.** 같은 Client Gump·현재 클립·배경·TYPE/L 프레임·SHP 출력 장치를 연결하고 실제 표면의 단색·클립·활성 표식을 확인했다. HUD 호출은 남아 EL-9-46은 미완료다. Electron과 웹 Node26 정기 전체 회귀 차례다. [근거](docs/elecpj-player-button-output-2442-20261216.md).

**2026-12-16 E2441 — 웹 Node22 정기 전체 회귀 완료.** 고정 소스 `493967699`에서 7,398/7,398 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 실제 NSInfo HUD 결선이다. [근거](docs/webpj-node22-regression-2441-20261216.md).

**2026-12-16 E2440 — 참가자 버튼 독립 C++ 대조.** 실제 cpppj 출력 본문의 비활성·갱신·정수 경계 세 입력을 독립 빌드해 같은 JS 입력의 호출·결과와 일치시켰다. 실제 HUD·표면 결선은 EL-9-46에 남는다. Node22 정기 전체 회귀는 E2441에서 완료했다. [근거](docs/elecpj-player-button-draw-probe-2440-20261216.md).

**2026-12-16 E2439 — EL-9-46 선행 출력 본문.** PlayerInfo 특수 버튼 그리기 본문과 집중 검사 3건을 추가했다. 제품 HUD 호출·실제 표면 결선·독립 C++ 관측 대조는 남아 EL-9-46과 대응표는 미완료다. [근거](docs/elecpj-player-button-draw-2439-20261216.md).

**2026-12-16 E2438 — Electron 정기 전체 회귀 완료.** 중단된 E2436을 새 격리 경로에서 처음부터 다시 실행해 3,660/3,660 통과, 실패·취소·skip·todo 0 및 종료 코드 0을 확인했다. 다음은 EL-9-46 실제 NSInfo HUD 결선이다. [근거](docs/elecpj-electron-regression-2438-20261216.md).

**2026-12-16 E2437 — 사용자 제보 패키징 오류 수정 완료.** 오래된 CRLF fonts 체크아웃 대신 매니페스트에 등록된 글꼴·허가문은 검증한 웹 공개 자산으로 동봉한다. Windows x64 bat의 실제 ZIP 생성·510개 자산 해시 검증과 집중4/4·lint·대응표/경계 통과. 일반 목표 중지는 유지하며 E2436 전체 회귀는 미완료다. [근거](docs/elecpj-package-font-bytes-2437-20261216.md).

**2026-12-16 E2436 — 사용자 요청으로 목표 일시 중지.** Electron 정기 전체 회귀 도중 중단해 최종 집계가 없으며 통과로 세지 않는다(로그상 통과 표식 902·실패 표식 0). 재개 후 새 격리 경로의 전체 재실행은 E2438에서 완료했다. 다른 작업으로 보이는 cpppj 변경은 보존했다. [중단 인계](docs/elecpj-regression-interrupted-2436-20261216.md).

**2026-12-16 E2435 — 웹 Node26 정기 전체 7,398/7,398 통과.** 실패·취소·skip·todo0, 고정 소스 E2434다. 다음은 Electron 정기 전체 회귀이며 실제 HUD 결선은 EL-9-46에 남는다. [근거](docs/webpj-node26-regression-2435-20261216.md).

**2026-12-16 E2434 — EL-9-48 완료.** PlayerInfo 입력 본문과 cpppj 독립 관측 23행을 보존하고 재빌드·대조했다. 실제 UI·CS·송신 연결은 EL-9-25에 남으며, NSInfo HUD 결선은 EL-9-46이다. Electron 정기 전체 회귀 차례다(Node26은 E2435 완료). [근거](docs/elecpj-player-info-input-2434-20261216.md).

**2026-12-16 E2433 — EL-9-53 완료.** Uber HUD가 선택 지식 공장을 기존 생산 뒤·채팅 앞에 전달하며 생성·재생성·정리를 검사했다. 실제 NSInfo 장치는 아직 연결하지 않았고 다음은 EL-9-46이다. [근거](docs/webpj-uber-knowledge-hook-2433-20261216.md).

**2026-12-16 E2432 — EL-9-47 완료.** 기존 관측기의 여섯 미연결 참조를 현재 cpppj 정적 라이브러리와 Windows 시스템 라이브러리로 해결하고 새 빌드의 7행·688바이트 관측을 보존했다. 실제 UI 및 메타 배치 비교는 남는다. 다음은 EL-9-46 실제 HUD 결선이다. [근거](docs/elecpj-battle-settings-probe-2432-20261216.md).

**2026-12-16 E2431 — Electron 정기 전체 3,656/3,656 통과.** 고정 소스 E2430 `45e3907b1`·사용자 자료 격리로 실패/취소/skip/todo0·종료0을 확인했다([E2431](docs/elecpj-electron-regression-2431-20261216.md)). 다음은 EL-9-46 실제 장치·HUD 결선이다. **EL-9-45(E2430) 완료:** 실제 글자·스크롤·돌·배경 공장으로 Gump130개·독립 버퍼12개·플레이어8행·일반 기하·두 루트 공존/제거와 부분 실패 정리를 검사했다([E2430](docs/elecpj-ns-info-create-2430-20261216.md)). Node26/22 Electron 집중 각12/12·웹 연관 각24/24, Electron lint/build·대응표/경계 통과. EL-9-45의 실제 HUD 결선은 EL-9-46이다. **E2429 경과:** EL-9-43 NSInfo 정리 순서를 제품에 적용했다([E2426](docs/elecpj-ns-info-cleanup-2426-20261216.md)); Node22 정기 전체 7,397/7,397 통과(E2427), EL-9-44 공유 장치 대여를 마쳤다([E2428](docs/webpj-ns-info-borrow-2428-20261216.md)). Node26 정기 전체 7,397/7,397 통과(E2429) 뒤 EL-9-45(E2430)를 마쳤다. 이전 중지 시점 경과: E2321~E2425(105단위, 정기 회귀42회와 회귀 실패·중단·자료 교정4건 포함)에서 원격 수입 같은 입력 재생(EL-9-01, E2323)과 LAN 10행 판정(EL-9-37, E2325)을 마쳤고 CP1470·1471의 사제 이동 현재 권한·모드를 반영했다(E2331·E2332). 이어 덤프 밖 전역(Gameplay·표면 TYPE/공간/목록·섬/청크·LocalState/Registry)의 독립 관측기·같은 응답 수집·같은 시점 재생 결선을 만들고(E2326~E2401) 실제 C++ 세 참가자 자료를 다시 수집했으며(E2374 표면 목록·E2396 청크), Fort HUD 초기 도킹 순서(E2390)와 Client 장기 설정·Chat·주변음·시간 감시(E2377~E2404)를 고쳤다. E2396 같은 입력 재생을 막던 건설 기록기는 서식·파일·수명·Ctrl+F6 입력까지 이식했고(E2406~E2419), 재생이 host begin을 지나 State 진행창 Gump serial(C++868/JS312)에서 멈춘 원인 후보인 NSInfo HUD를 부품부터 이식하던 중(E2421 할당·E2423 루트 입력·E2424 줄바꿈) 사용자 요청으로 멈췄다. 그 밖에 Linux 실제 검증 EL-11-03~05(E2351)·WebGL2 미지원 EL-6-06(E2407)을 마쳤다. 최신 정기 회귀는 Electron E2431·웹 Node26 E2429·Node22 E2427이다. 재개 지시를 받으면 [재개 전 확인](#resume-check)을 본 뒤 [elecpj 순서1](#next-elecpj)부터 잇는다. 단위별 문단과 일시 중지 인계 원문은 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 머리와 각 단위 문서에 있다.

<a id="resume-check"></a>

**재개 전 확인(2026-12-16 일시 중지 인계 요약).**

- **멈춘 지점:** E2396 실제 세 참가자 같은 입력 재생이 host begin의 Gameplay·청크 비교를 지난 뒤 State 진행창 Gump serial C++868/JS312에서 실패했고(E2412, 해결로 표시하지 않음), C++ NSInfo root→Chat 토큰 간격142·직접 소유50과 달리 JS `ClientUberHud`에는 NSInfo 공장이 없다(E2418). 차이를 임의 보정하지 않고 NSInfo 실제 HUD를 이식해 다시 대조한다. 제품에 들어간 부품(E2421·E2423 모듈은 아직 시험에서만 호출, E2424 `setWrap`)·초안 파일 목록·적용 시 할 일은 [A-1 묶음 EL-9-43~52](#el-9-nsinfo)에 있다.
- **미커밋 초안:** Git 제외 미러 `extracted/e2401-monitor-draft/mirror/`(정리 순서·메뉴 장치 대여·생성 조립·PlayerInfo 입력·전투 옵션)와 계획 `extracted/e2421-ns-allocator-draft/followup-actual-parts.md`·`extracted/e243x-player-input-draft/PLAN.md`·`extracted/e243x-battle-option-draft/PLAN.md`·`extracted/e243x-battle-settings-draft/`가 있다(2026-12-16 정리 때 `test -e`로 모두 존재 확인). 초안은 제품 완료가 아니며 없으면 단위 문서와 cpppj 원문으로 다시 준비한다. 미러 junction·회귀 중 겹침 금지 규칙은 [재개 시 유지할 조건](#user-needed)에 있다.
- **정기 회귀 차례(E2425 뒤):** Electron 0/3·웹 Node26 2/4·Node22 7/8이다. 다음 비회귀 1단위(예: EL-9-43 적용) 뒤 Node22, 2단위 뒤 Node26, 3단위 뒤 Electron 차례다(0.1 표).
- **유지되는 제한:** 편집기의 유닛·다리 실제 배치 시험은 사용자 지시로 금지(EL-8-03·04, UV-2), D11 조각 회전 대안은 사용자 보류, 실제 창은 예외 호스트(HJOW-Athlon 등)에서 자율이되 `NETSTORM_USER_DATA`를 격리한다(아래 시험 제한).

**2026-12-15 구조 재편.** 남은 체크는 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(예 `EL-9-01`·`M4-03`)으로 다시 붙였고, 검증은 [0.13 검증 묶음](#verification-bundles)(EV·WV·UV)으로 묶었다. 옛 ID(`d2a3c2c2c2b`·`i3a2d2b2b3c3b2b3b2b2b9`·`EL-9e3c1i`·`EL-6a1b8b1` 등)는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 새 ID·묶음·상태로 찾는다.

- **시험 제한:** 사제 포획/희생·특정 적 공격·시나리오 승리는 캠페인 1-1~1-5 및 스커미시에서 아군 AI로만 시험한다. 그 밖의 해당 구간과 커스텀 맵 편집기 유닛·다리 배치는 사용자가 직접 확인한다. 단순 미션 진입·대기·생산·건설은 허용된다. 실제 창에서는 AGENTS.md의 확인 규칙/호스트 예외를 따르고 `NETSTORM_USER_DATA`를 격리한다.
- **회귀 주기:** 회귀 전용 작업은 다른 회귀 주기의 작업 횟수에 넣지 않는다. 현재 각 주기의 수치는 0.1 표를 따른다.
- **기존 사용자 자료(D13, 2026-12-15 정리):** 사용자 결정으로 실제 사용자 저장 루트의 `options.cfg`(기본 제공이 아니라 최초 실행 때 생성되어야 함)와 시험이 만든 `Saves/!state.dat`를 지워 폴더는 비어 있다. 실제 창·시험은 계속 `NETSTORM_USER_DATA` 격리 루트를 쓴다([기록](LEFT_JOBS.md#decisions)).

webpj·elecpj의 현재 상태·남은 작업·유효한 결정을 기록한다. 두 프로젝트의 커밋 코드는 WB다. 단위별 구현·검증은 `docs/webpj-*.md`·`docs/elecpj-*.md`와 각 [웹 대응표](webpj/PORT_MAP.tsv)·[Electron 대응표](elecpj/PORT_MAP.tsv)를 따른다. 정리 전 전문은 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)과 그 앞 날짜별 보관본에 보존했다. 공통·cpppj는 [LEFT_JOBS.md](LEFT_JOBS.md), dotnetpj는 [LEFT_JOBS.dotnetpj.md](LEFT_JOBS.dotnetpj.md)가 기준이다.

**읽는 순서:** [재개 전 확인](#resume-check) → 0.1 현재 값·[다음 작업](#next)(자율 진행 순서·사용자 개입 목록) → [0.13 검증 묶음](#verification-bundles)·[옛 ID 대응표](docs/elecpj-task-id-map-20261215.md) → [7절 Electron 진행판](#elecpj) → 3.1 웹 잔여 확인 → 0.5 작업 절차. 진행 요약은 각 프로젝트의 실행·플레이 가능 여부와 원본과의 동일성을 구분한다.

## 0. 한눈에 보기

### 0.1 현재 값 (2026-12-16 E2431, 재개)

**현재 위치(2026-12-16 E2431, 재개).** EL-9-43(E2426)·Node22 전체 회귀(E2427)·EL-9-44(E2428)·Node26 전체 회귀(E2429)·EL-9-45(E2430)·Electron 전체 회귀(E2431) 완료, 다음 EL-9-46. 위 머리 요약과 같다. elecpj는 EV-1(EL-9-02~05)의 실제 세 참가자 같은 입력 재생을 NSInfo 실제 HUD(EL-9-43~52) 이식으로 잇던 중이고, EL-9-02~05 전체와 EL-9의 다른 묶음은 남았다. Linux EL-11-03~05(E2351)·WebGL2 미지원 EL-6-06(E2407)은 완료했고 E2325·E2351에 새로 등록한 EL-9-42·EL-11-08은 남았다. webpj는 고정 기준선 이식 잔여0이며, 공유 웹 소스는 E2321~E2425 가운데13커밋(E2323·E2331·E2332·E2367·E2377·E2379·E2382·E2397·E2403·E2404·E2414·E2417·E2424)이 바꿨고 모두 번들을 같은 커밋에 넣었다. 단위별 경과는 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 머리·0.1절에 있다.

| 프로젝트 | 실행·플레이 | 원본과의 동일성·남은 확인 |
| --- | --- | --- |
| webpj | 클릭 시작·메뉴·설정·도움말·6개 언어, 일반31·데모3경로 진입과 스커미시가 동작한다. 생산·건설·주문·게임 메뉴·승패 흐름·진행 저장, 길게 눌러 오른쪽 클릭(E1906~E1921)과 생산 덱 최소2열(E2053~E2056)을 연결했다. | 고정 기준선의 이식 대상 partial/todo0. L2 세 화면비와 허용된 L3를 대조했다. 캠페인 목표 수행 전반의 동일성·소리 청취·물리 환경·사람 문장 검수는 미완료다. |
| elecpj | 개발 실행과 Windows x64 ZIP에서 메뉴·미션·파일 저장·정상 종료, 해상도/전체화면, FSR 1.0과 1920/2560/3840폭 고해상도12개 자동 확대가 동작하고, Linux x64 ZIP은 WSLg(E2185)와 Debian Wayland/X11(E2351)에서 실행했다(새 ZIP·실제 이름공간 제한 뒤 샌드박스 설정/실행·실제 아이콘 확인, setuid 공백 경로 제한 EL-11-08·macOS 실행 남음). 두 실행에서 1-1 아군 AI 자연 승리·진행 저장·재실행을 확인했다(E2132·E2134). Edit·Test Battle 왕복·시나리오 편집, User Made Campaigns, 앱 내부 기술 도움말, 내장 로컬 서버와 LAN 대기실, 로컬 MCP(electron-mcp-server)를 쓸 수 있다. LAN은 실제 두 창(개발·새 x64 배포)에서 대기실 Start·이동·원격 화면·건설·생산·시험 주문/치유와 호스트 장애 인수·시작 질문 Yes 재접속까지 확인했다(E1991~E2020). | 게임 코어는 웹 판정을 공유한다. 파일·패킷·저장/메뉴·복구 자료는 CPP 관측과 대조했다(복구 캡슐·`.lan`·Client 판정 E1988~E1990, 실제 C++ checkpoint E2195). FSR 1.0은 C++ 출력과 합성 입력 최대 오차7(E2115), 실제 메뉴 AMD 1080p/1440p/4K RGB 오차0(E2192)이며 SwiftShader 4K 최대41은 남았다(EL-6-01). LAN 시작 장면은 같은 입력 JS 재생으로 세 역할 전체 Session 일치(E2240)·Client 간 차이 원인 판정(E2241~E2245)·장기 전역/Session 사건 일치(E2252~E2287)·원격 수입 실제 수집(E2303)과 같은 입력 재생(E2323)까지 왔다. 덤프 밖 전역은 독립 관측·수집·재생 결선과 실제 세 참가자 재수집(E2326~E2401)까지 했으나 E2396 재생이 진행창 Gump serial 차이(NSInfo 미이식)에서 멈췄다. NSInfo 실제 HUD와 나머지 전역(EL-9-02~05·43~52)·다른 시작/자연 Deck/다른 Factory(EL-9-06~10), 재접속 장면/MOD/대응표 판정(EL-9-11~16), 메타 Source/장면·접속 인계(EL-9-17~30), 두 창 잔여·Players 표시·검색·교차 접속(EL-9-31~36·38~42), Electron 창의 CPP L2 직접 픽셀 대조와 나머지 자연 완주가 남았다. |

- **사용자 실제 완주(webpj):** 캠페인1-1~1-6·2-1~2-5·3-1·**3-3·3-4(2026-12-07 사용자 보고: 완주, 문제 없음)**, 사제 훈련 ‘비밀’ 제외8개. 자연 완주 보고는 L3/L4b 오라클 일치나 재실행 후 저장 확인으로 합산하지 않는다. [보고](docs/webpj-manual-play-results-20261201.md) · [사제 훈련 기록 보완](docs/webpj-priest-training-progress-20261201.md)
- **동일성 기준:** Tutorial1 Load/Start의 시드·덤프·논리 화면, 일반31미션 시작5/30/120프레임, 캠페인16개 브리핑/시작/대기1200프레임을 대조했다. L2는 4:3·16:9·16:10에서 화면 차이0픽셀, 덤프 허용 차이는 `sp 1`·`player:*`다. 과거 M1 메뉴는 E1541 확대 전 표시 조건으로 비교한다(3.3절). Tutorial4 `a220` 생산 하위 메뉴의 알려진8,656픽셀 차이는 유지한다.
- **현재 LAN 경계(7.4절 EL-9):** 모듈 port·CPP/Node 대조, 한 프로세스 두/세 제품 Client 검사(E1842·E1849·E1976~E1986)와 실제 두 창 관측(E1762 입장·E1991~E2020 Start/전투/재접속)을 구분한다. [두 창 Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [두 창 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md) · [두 창 재접속](docs/elecpj-packaged-resume-2020-20261212.md)
  - 완료 묶음은 2절 표와 7.3절 EL-9 행(E2425까지: Native 로그인 지연 수신·LAN 전송, 저장 마감, C++ 세 창 전체 장면·패킷 수집, 같은 입력 JS 재생의 세 역할 전체 Session 일치 E2240·Client 간 차이 원인 판정 E2241~E2245, 장기 전역·Session 사건의 같은 입력 일치 E2252~E2287, 건설 기록 재생 원인 판정 E2297, 원격 수입 실제 수집 E2303·같은 입력 재생 E2323, 덤프 밖 전역 관측·수집·재생 결선 E2326~E2401 포함)에, 남은 일과 착수 순서는 [elecpj 자율 진행 순서](#next-elecpj) 1~17번과 [0.13 검증 묶음](#verification-bundles)에 있다.

| 기준 값 | 최신 근거 |
| --- | --- |
| cpppj | 제품1471 `c13ecf66b`(사제 이동 현재 모드·두 TYPE;1470 현재 권한·1468 운반체 도착·1467 현재 송신); 최신 ZIP1431은 제품1428이라 이후 수정 미포함. 웹 고정 기준선은 제품1313 `225553df`다. CP1471의 Session/Halt/Priest3행은 E2332 웹②·EL②로 반영했고 PathCleanup은 CP1470 base다. |
| 웹 대응표 | 1,160행, 대상1,007단위(port275·session732), partial/todo0·오류0(2026-12-16 E2425 뒤 정리 `port-map` exit0). 제외153행은 Electron 범위로 추적한다. CP1468의 `RawCarrierArrival`·CP1470의 경로 정리·CP1471의 Session/사제 이동 세 행 base를 올려 판정 필요0행(① 자동5행만)이며 대응표 밖51파일은3.6절에 있다. |
| Electron 대응표 | 228행: port120·adapt30·partial35·todo30·skip12·제외1(E2734). mp는 port39·adapt5·partial32·todo15, edit는 port36·adapt3·partial2·todo1, host는 adapt10·partial1·skip12·todo14, root는 port45·adapt12. `port-map --check`는 원천 행 일치만 확인하며 실제 메타 장면 및 종단은 미완료다. |
| 번들·자료 | 웹 커밋 번들6,157,566바이트(E2736 소스와 같은 커밋, 한도9.9MB 통과). Electron renderer·host는 Git 제외다. 공개 자산510파일, 웹 fixture manifest1,350항목. 실제 수입 E2303 fixture는56파일·3,326,656바이트다. |
| 공유 경계 | 56파일·직접 throw28곳/15파일(E2237 집합 부모의 FIFO 제외 표지1개 해소·`boundaries` 재확인). 웹은 Electron 전용 모듈을 import하지 않는다. |

| 최신 검증 | 결과 | 다음 정기 차수 |
| --- | --- | --- |
| Electron 전체 E2748 정기, v26.13.0 | 3,862/3,862 | 1,453,977.5879ms·실패/취소/skip/todo0·종료0. `extracted/e2748-electron-full.log`·사용자 자료 격리, 소스 `db24bcafa` 고정. 비회귀 작업 3/3(E2749·E2751/2752·E2753), 다음 정기 차례. E2636 MCP 첫 실패와 E2444 충돌의 원인은 미확정이다. 회귀 전용 단위는 다른 주기에서도 제외. |
| 웹 Node26 E2662 첫 실행 실패, v26.13.0 | 7,406/7,407 | 177,646.4322ms·실패1·종료1. 채팅 fixture 이식 목록 누락, E2663에서 등록·집중 검사 통과, E2664 전체 재회귀 통과. `extracted/e2662-web26-full.log`. |
| Electron 전체 E2636 첫 실행 실패, v26.13.0 | 3,779/3,780 | 1,541,647.4711ms·실패1·종료1. MCP 페이지 목록 빈 배열, 단독 1/1 통과. 원인 미확정이며 정기 완료에 포함하지 않는다. `extracted/e2636-electron-full.log`. |
| Electron 전체 E2507 실패, v26.13.0 | 3,710/3,711 | 1,479,358.0486ms·실패1·종료1. Root 조회 TCP10 종료 단정 실패, 단독 실행은 1/1 통과. `extracted/e2507-electron-full.log` 및 `extracted/e2507-focused.log`; E2508에서 검사 시점의 경쟁 조건을 재현·수정했고 E2509 전체 3,711/3,711 통과로 해결했다. |
| 웹 Node26 E2756 정기, v26.13.0 | 7,412/7,412 | 173,649.3062ms·실패/취소/skip/todo0·종료0. `extracted/e2756-web26-full.log`·사용자 자료 격리, 소스 `8438e951f` 고정. 비회귀 작업 0/4. 회귀 전용 단위는 다른 주기에서도 제외. |
| 웹 Node22 E2750 정기, v22.23.5 | 7,412/7,412 | 215,548.7669ms·실패/취소/skip/todo0·종료0. `extracted/e2750-web22-full.log`·사용자 자료 격리, 소스 `057bc00ac` 고정. 비회귀 작업 2/8(E2751/2752·E2753). 회귀 전용 단위는 다른 주기에서도 제외. |
| 고정 시각 L2/L3 E1912 | 기존 메뉴·L2 9/9·허용 AI·튜토리얼 L3 5/5·캠페인16개 시작·대기16/16(WB-LPRC-3a). E1876의 기존 실패9건은 E1881~E1884에서 원인/허용 범위 집중 재생으로 마감 | 전 구간 재실행 아님 |
| E2052~E2425 단위별 집중 검사 | 단위마다 집중/연관·Node22 집중·양쪽 lint/build·웹 번들 일치·대응표/경계 통과. 수치는 단위 문서와 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)·[E2320 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320)·[E2289 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2289)·[E2248 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261214-through-wb04-e2248)·[E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195)·[E2189 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2189) 머리·0절 단위 문단 | — |

위 마지막 성공 Node 전체 검사는 실패·취소·미실행·todo0이다. 실패한 첫 실행은 정기 완료로 합산하지 않고 전체 회귀 중에는 번들을 빌드하지 않는다(E1825 Electron 첫 실행2,060/2,089·E1889 첫 실행3건 실패·E1895 첫 실행2,791개 시점 중단·E2293 Electron 첫 실행3,523/3,524 실패1 사례). 실패 첫 실행·부하 관측 이력은 [E1863 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)과 그 앞 보관본의 0.1절에 있다. 최신 집중 검사와 범위를 혼동하지 않는다.

<a id="next"></a>

#### 다음 작업

**이전 재개 위치(E2431, E2432·E2433과 위 검증 표가 우선):** EL-9-43(E2426)·EL-9-44(E2428)·EL-9-45(E2430)와 Node22(E2427)·Node26(E2429)·Electron(E2431) 전체 회귀를 마쳤다. 다음은 EL-9-46이며 Electron 0/3·Node26 1/4·Node22 2/8이다. 아래 E2425 시점 인계보다 이 현행 기록과 0.1 검증 표를 우선한다.

**재개 지점(2026-12-16 E2425 뒤).** 사용자의 재개 지시를 받으면 [재개 전 확인](#resume-check)을 거쳐 elecpj 순서1(NSInfo 실제 HUD, [A-1 묶음](#el-9-nsinfo))부터 잇는다. 미러 초안을 적용하는 첫 단위 뒤에는 Node22 정기 회귀 차례다. EL-9-02~05 전체는 미완료이며 E2346~E2362 무렵의 회귀 중 초안 가운데 아직 쓰이지 않은 것은 EL-9-04(Registry 버퍼·지연 큐)·EL-9-05(Subscriber·배지) 설명에 옮겼다.

- **실행 확인 기준:** 실제 게임·원본·cpppj·Electron 창을 띄우는 검증은 AGENTS 예외 호스트(10.0.0.15 vm-debian-codex·10.0.0.17 VM-W11-Codex·192.168.0.94 HJOW-Athlon)에서는 사용자 확인 없이 자율로 진행하고, 그 밖의 PC에서는 실행 목적·필요성을 설명해 사용자 확인을 받은 뒤 진행한다(`NETSTORM_USER_DATA` 격리는 어디서나 필수).
- **정기 전체 회귀(아래 모든 단계 사이에 끼움):** 최근 성공·차례는 0.1절 표만 기준으로 삼고 0.5절 규칙대로 센다(관측 도구·조사 단위도 비회귀 단위로 센다; 세는 방식 변경은 2026-12-15 사용자가 보류). E2425 뒤 Electron 0/3·웹 Node26 2/4·Node22 7/8이므로 다음 비회귀 1단위 뒤 Node22, 2단위 뒤 Node26, 3단위 뒤 Electron 차례다. 회귀만 한 단위(실패한 첫 실행 포함)·자료 목록/시험 준비/형식 교정(E2364·E2383·E2398)·혼합 소스 중단(E2388)과 주기 정정은 세지 않는다. 지난 회차 누락(E2281 뒤 Node26)·혼합 트리 결과(E2280 Electron) 사례는 [E2320 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320) 0.1절, E2383·E2398 실패 첫 실행과 E2388 중단은 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 머리에 있다.
- 막히면 사유를 해당 체크에 기록하고 다음 번호로 넘어간다.

<a id="next-elecpj"></a>

**elecpj 자율 진행 순서**

1. **NSInfo 실제 HUD와 E2396 진행창 재대조(EV-1, 일시 중지 직전 진행): EL-9-43 → 44 → 45 → 46 → 50 → 51** — [재개 전 확인](#resume-check)의 초안 존재·junction을 확인하고 미러 초안을 한 단위씩 제품에 적용한다(EL-9-43 적용 단위 뒤 Node22 정기 차례). 완료 기준: 각 항목 기준과, 끝으로 E2396 재생의 Gump 보고 시점 차이0 또는 원인 판정. [A-1 묶음](#el-9-nsinfo)
2. **정보창 초안 제품 이전 EL-9-48·49 → 메타 전투 설정 관측 EL-9-47** — 미러에 남은 PlayerInfo 입력·전투 옵션 초안을 원문·재현 소스·해시와 함께 옮기고(실제 UI/CS는 EL-9-25·23), 링크에 실패한 메타 전투 설정 관측을 정리한다. 완료 기준: 각 항목 기준. [A-1 묶음](#el-9-nsinfo)
3. **EV-1 나머지 전역 EL-9-02~05·건설 기록 자연 배치 EL-9-52** — 순서1의 재대조를 E2303·E2374·E2396 입력의 나머지 안정화 시점까지 넓혀 Gameplay·표면/청크·State/Registry·Player/Fort/UI 전역을 대조하고, 관측이 없는 전역은 한 번의 새 C++ 수집으로 묶는다. 완료 기준: 각 항목 기준(E2258 범위 목록).
4. **EV-2 다른 시작·자연 저장 Deck·다른 Factory: EL-9-09 → 06·07·08·10**(옛 d2f·b10·b11) — 조합 범위를 먼저 정해 한 번의 새 C++ 세 창 수집 계획으로 묶는다. 완료 기준: 각 항목 기준. 1~4가 닫히면 A 묶음(옛 i3a2d2)이 닫힌다.
5. **재접속 전체 복원 EV-3(EL-9-11·12·14·15) → EV-8(EL-9-16)**(옛 i3a3c·i3b·i3c; EL-9-13은 6번 메타 상태 뒤) — 완료 기준: 항목 기준과 `UberReconnect.inc` 행 판정으로 옛 EL-9e3c1i·EL-9e3이 닫힌다. [B 묶음](#el-9e3c1i)
6. **메타 장면 구현 EL-9-17 → 18 → 19 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 27**(옛 EL-9d·EL-9e1c1b) — 이어서 EL-9-13(EV-3). EL-9-22·23·25는 순서1·2의 NSInfo 부품을 이어 쓴다. 완료 기준: 각 항목 기준. [C 묶음](#el-9d)
7. **실제 메타 두 앱 EV-4: EL-9-28·29·30·EL-LPRC-2-01**(EL-9-17~27의 실제 장면 기준 포함) — 완료 기준: 실제 로컬 TCP 메타의 진입·표시·입력·우클릭/길게 누르기·접속 인계 관측. [EL-LPRC-2](#long-press-right-click)
8. **실제 두 창 잔여 EV-5: EL-9-31·34·35·36** — EL-9-32·42는 완료했다. 완료 기준: 개발/배포 두 실행 형태의 관측·판정 기록(EL-9-33 실제 다른 PC는 UV-5). [E 묶음](#el-9e4)
9. **cpppj 교차 접속 EV-6: EL-9-38·39** — 완료 기준: 순서별 검색·입장·Start 결과. [F 묶음](#el-9g)
10. **사용자 확인 준비 EL-9-40** — 완료 기준: 사용자가 따라 할 개발/배포 LAN 확인 절차(입장·Start·전투·재접속)가 단위 문서와 elecpj README에 있다(→ UV-2).
11. **멀티 버그 EV-7: EL-10-01~07** — 완료 기준: 건별 재현/수정 검사. [EL-10](#el-10b)
12. **종료 지연 원인 EL-5-01** — EV-5~EV-7 실제 창 종료 기록으로 원인을 구분한다(미재현만으로 완료하지 않음). [EL-5](#el-5)
13. **FSR·표시 품질 EV-9: EL-6-01·02·04** — 완료 기준: 각 항목 기준(EL-6-06은 E2407 완료). [EL-6](#el-6)
14. **Linux 공백 경로 EV-10: EL-11-08** — Debian 예외 호스트에서 샌드박스를 유지하는 안전한 경로 해결과 실제 이름공간 제한·공백 경로 재검사(EL-11-03~05는 E2351 완료, 기존 Windows PC의 WSL 복구 보류와는 별개). [EL-11](#el-11)
15. **편집기 원본 대조 EV-11: EL-8-01·02** — 완료 기준: 일치 또는 차이 판정 기록. [EL-8](#el-8b3b2)
16. **안티앨리어싱 EL-6-08·09(AGENTS 후순위) → EV-9 마무리** — 완료 기준: 기본 꺼짐·`options.cfg` 호환·C++ 출력 대조·화면 확인과 `GpuPresenter.cpp` 행 판정. [EL-6](#el-6)
17. **최종 보안 재감사 EV-12: EL-12-01** — 위 자율 항목을 마친 뒤. 완료 기준: CSP·IPC/preload·권한·외부 접속 최종 감사 기록. [EL-12](#el-12d)

<a id="next-webpj"></a>

**webpj 자율 진행 순서** (고정 기준선 이식 잔여0, 단독 구현 단위 없음)

1. **정기 웹 전체 회귀** — 위 차례대로 Node26(4단위)·Node22(8단위)를 순차 실행한다(elecpj 단위도 센다). 최근 성공과 다음 차례는 위 0.1절 표를 따른다. 완료 기준: 실패·취소·skip·todo0 결과를 0.1 표에 기록.
2. **공유 웹 소스 변경 관문** — elecpj 단위가 `webpj/www`를 바꿀 때마다 lint·`npm --prefix webpj run build`(번들 같은 커밋)·`port-map` 모듈 완전성·`elecpj-separation`·`bundle-fresh`를 통과시킨다. 완료 기준: 번들이 같은 커밋에 있고 `port-map` 오류0·exit0.
3. **cpppj 새 변경 판정** — 새 CP 커밋이 `cpppj/src`를 바꾸면 웹①②③과 elecpj 판정을 남긴다. 완료 기준: `port-map` 판정 필요0행. [3.6](#cpp-delta)
4. **대응표 밖51파일 등록(다음 재기준선, elecpj 순서를 마친 뒤)** — 모드 단독/관리11·LAN14·진단8·기존 판정14·메뉴 RGB2·길게 누르기2파일을 `webpj/PORT_MAP.tsv` 행으로 등록·분류하고 고정 기준선을 새 cpppj 제품으로 옮긴다(공통 인계 WB 행의 남은 일). 완료 기준: `port-map`의 ‘새 파일’0행과 행별 분류·판정 기록, 기존 완료율 분모와의 관계 기록. [3.6](#cpp-delta)
5. **DN–WB 모드 적합성 대조 WV-1(WB-MOD-02)** — DN MOD-2~4 결과(WB-MOD-01)가 나오면(dotnetpj 인계 담당, 현재 미착수) 같은 패키지·정규화 입력의 출력·RNG·수학 비트를 대조한다. 완료 기준: 일치 또는 계약 문서 판정. [3.7 14차](#modding-api) · [0.13](#verification-bundles)

그 밖의 webpj 잔여는 모두 아래 사용자 확인 묶음(UV-1·UV-3·UV-4)이다.

<a id="user-needed"></a>

**사용자 개입이 필요한 항목** (자동 검사 결과로 완료 처리하지 않는다)

- **재개·착수 시점**
  - 일시 중지 해제 완료 — 2026-12-16 사용자 목표 지시로 재개했다. EL-9-43(E2426)을 마쳤고 Node22 정기 전체 회귀 뒤 EL-9-44부터 잇는다.
  - dotnetpj 모딩 착수 — WV-1(WB-MOD-02)은 DN MOD-2~4(WB-MOD-01)가 있어야 한다. dotnetpj의 14차 모딩은 착수 시점을 사용자가 정한다([dotnetpj 사용자 개입 목록](LEFT_JOBS.dotnetpj.md#user-needed)).
  - 기존 Windows PC의 WSL 복구 — 2026-12-14 자원 부족으로 시작에 실패해 2026-12-15 사용자가 복구를 보류했다. Linux 검증 자체는 Debian 예외 호스트에서 E2351에 EL-11-03~05를 마쳤으므로 환경 대기는 해소됐다. 공백 경로 EL-11-08은 해당 Linux에서 자율 진행할 수 있다.
- **결정**
  - D11 조각 회전 대체(WB-LPRC-4·CP-LPRC-5) — 사용자가 대체 방안을 정해 알려 줘야 착수한다. [0.10](#long-press-right-click)
  - 기본값 유지 중인 선택(D-EL-1 elecpj 번들 Git 미추적·Credits AI 문구) — 바꾸고 싶을 때만 지시하면 된다.
- **사용자 확인 묶음**(한 번의 세션에서 처리, 절차와 완료 기준은 [0.13](#verification-bundles) 표)
  - UV-1 웹 직접 플레이 — 공개 배포 주소 첫 방문(WB-UC-02)으로 시작해 튜토리얼 후반(M4-01·02)·캠페인3-2·3-5(M4-03)·사제 훈련 ‘비밀’(M4-04)을 한국어로 진행하며 중간 안내 화면(M4-05)을 보고, 원본 F1·정보 패널의 마나 아이콘(WB-UC-01)과 사용자 제보 2건(전체 보내기·AI 에너지 부족 건설, [0.11](#user-reports-20261210))을 확인한다. 알려 줄 것: 미션별 완료 창·다음 미션 해제·저장과 지적 목록. [M4](#wb-m4) · [3.5](#wb-user-checks)
  - UV-2 Electron 직접 확인 — 편집기 유닛·다리 배치와 저장/재열기(EL-8-03·04, 2026-12-12 지시), 두 elecpj 실행본 LAN 전투(EL-9-41, EL-9-40 절차 준비 뒤). 알려 줄 것: 배치·저장/재열기 결과와 LAN 입장·Start·전투·재접속 결과. [EL-8](#el-8b3b2) · [EL-9](#el-9g)
  - UV-3 문장 검수 — 한국어 문장·용어(M4-06)와 독일어·프랑스어·스페인어 모국어 검수(WB-L13-01~03). 알려 줄 것: 언어별 지적 목록. [3.9](#web-language-expansion)
  - UV-4 물리 표시·음향 — 60/120Hz 등 실제 모니터·모니터 이동/OS 배율·와이드 전투 육안·청취(M5-01~04), Electron 다중 모니터 재실행(EL-5-02)·다른 DPI/두 번째 모니터 선택/복구(EL-6-07). 알려 줄 것: 측정·확인 기록(현재 DISPLAY1 하나). [M5](#wb-m5) · [EL-5](#el-5) · [EL-6](#el-6)
  - UV-5 다른 장치 — 다른 물리 GPU 픽셀·성능(EL-6-03·05), 같은 LAN의 이름 있는 다른 PC(EL-9-33), Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02), macOS Apple Silicon에서 `./elecpj/package-mac-arm64.sh`(E2270)와 압축 해제 실행(EL-11-06·07). 알려 줄 것: 장치별 실행·측정 결과. [EL-11](#el-11)
- **자료**
  - 10차 NB 자료 미확정14건(3.7절 10차) — 재현 자료·제보.
  - 지도·지형 회전2/3의 실제 원본 저장 사례(4절) — 해당 fort 자료.

**재개 시 유지할 조건**

- 실제 공격·사제 포획/희생·승리 자동 재현은 캠페인1-1~1-5·스커미시에서 아군 AI로 진행할 수 있다. 그 외 스테이지의 해당 검사는 사용자 직접 플레이로 남긴다. 단순 진입·일정 시간 대기·생산·건설 검사는 진행한다.
- **2026-12-12 사용자 지시:** 커스텀 맵 편집기에서 유닛이나 다리를 배치하는 검사는 건너뛰고 사용자가 직접 확인한다. 이 제한은 일반 게임의 생산·건설 시험이나 편집기의 다른 조작을 일괄 금지하지 않는다. 해당 검사를 완료했다고 표시하지 않는다.
- Git 상태·현재 테스트/커밋 번호·자료 경로를 다시 확인한다. 원본/CD·기존 fixture·다른 채팅 DN 변경은 보존하고 push하지 않는다. `extracted/`·`webpj/extracted/`의 조사 자료·오라클은 Git 제외로 유지한다. 디스크 부족과 자료 복원은 E1663~E1664에서 해결됐으며 과거 여유 공간을 현재 값으로 사용하지 않는다.
- 실제 OS 완료·소유권·종료를 확인하고 임의 성공값/flag로 대체하지 않는다. 다른 채팅의 TCP 점유 충돌은 OS 오류/점유 상태를 기록한 뒤 새 임시 포트로 재시험하며 그 채팅 프로세스는 종료하지 않는다.
- 전체 회귀와 실제 창 검사는 순차 실행한다. 호스트 번들을 읽는 집중 검사도 renderer build의 clean과 순차 실행한다(E1890의 모듈 부재2건 교정). 집중/연관·lint는 변경 단위마다, 정기 전체는 Electron3단위·웹 Node26 4단위/Node22 8단위 주기(0.5절)다. 중단/실패 검사를 정기 통과로 합산하지 않는다.
- **임시 미러·초안(2026-12-16 일시 중지 인계):** `extracted/`의 초안·미러는 Git 제외 임시 자료이며 영속 배포 자료가 아니다. 미러의 일부 디렉터리는 실제 소스에 연결된 junction이므로 어떤 파일을 쓰거나 복사하기 전에 그 파일과 모든 상위 경로의 `LinkType`을 확인한다(E2388 혼합 소스 중단). 정기 전체 회귀 중에는 추적 소스 변경·번들 빌드·다른 전체 회귀·실제 창 실행을 겹치지 않는다.
- `thewarbegins.fort`는 캠페인1-1이고 `tutorial1`의 Fort는 `BridgeTheGap`이다. [식별 근거](docs/webpj-session-login-shipped-forts-20261118.md)

<a id="e951-e1081"></a>

#### 완료 이력 요약

전체 단계 요약은2절, Electron 완료 묶음은7.4절, 단위별 근거와 재개/중지·회귀 차수 이력은 날짜별 보관본의 머리·0.1·7.4절에 있다: [E2425](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)(E2321~E2425)·[E2320](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320)(E2290~E2320)·[E2289](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2289)(E2249~E2289)·[E2248](LEFT_JOBS.webpj.old.md#archive-webpj-20261214-through-wb04-e2248)(E2196~E2248)·[E2195](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195)(E2190~E2195)·[E2189](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2189)(E2052~E2189)·[E2051](LEFT_JOBS.webpj.old.md#archive-webpj-20261212-through-wb04-e2051)(E1906~E2051)·[E1905](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1905)(E1887~E1905)·[E1886](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886)(E1874~E1886)·[E1873](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1873)(E1864~E1873)·[E1863](LEFT_JOBS.webpj.old.md#archive-webpj-20261209-through-wb04-e1863)(E1829~E1863)·[E1828](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828)(E1825~E1828)·[E1824](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1824)(E1820~E1824)·[E1819](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819)(E1817~E1819)·[E1816](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1816)(E1773~E1816)·[E1772](LEFT_JOBS.webpj.old.md#archive-webpj-20261206-through-wb04-e1772)(E1760~E1772)·[E1759](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759)(그 이전). 각 보관본 머리의 소개 문단이 그때 옮긴 범위(단위 문단·끝난 `[x]` 세부 원문·재검사·정리 기록)를 적고, 이전 보관본은 같은 문서의 날짜별 앵커에서 이어진다. 최근 둘: E2425 보관본은 머리 일시 중지 인계13줄과 단위 문단93개·0.1 현재 위치 연쇄와 E2351/E2323 검증 행·다음 작업의 E2365 재개 인계와 초안 문단·3.6 CP1467~1471 네 줄과 E2320 재검사·7.4 EL-9-02~04 경과와 `[x]` EL-6-06 줄·8절 E2320 정리 기록을, E2320 보관본은 정리 전 깊은 체크 구조 전체와 옛 ID 원문을 담는다.

### 0.2 webpj 단계 진행판

`n/m`은 보관된 완료 항목을 포함한 상위 체크 수다. 2026-12-16 E2425 뒤 정리 재검사에서도 고정 기준선 `225553df` 대상의 partial/todo는 **0단위 / 0줄**이다(대응표 오류0, 3.6절). 기준선 이후 CPP 변경은3.6절에서 따로 판정하며, CP1465 생산 덱2행은 E2056에서 판정해 현재 판정 필요0행이다(CP1450~1456 9행은 E1907~E2011에서 소비). 튜토리얼 조건 안내·출력 프레임·모딩과 길게 눌러 오른쪽 클릭([0.10](#long-press-right-click), WB-LPRC-1~3 완료 E1906~E1921·4는 D11 보류)·생산 덱 최소2열([WB-DECKCOL-1](#wb-el-deck-columns), E2053~E2056 완료)은 이식 대상 밖 추가 기능이다. Electron은 [7.3절](#elecpj-board)을 따른다.

| 순서 | 단계 | 체크·상태 | 남은 단위 / 줄 | 남은 상위 체크(3.1) |
| --- | --- | --- | --- | --- |
| 1~3 | M1·월드 선행 부품 | 완료 | — | — |
| 4 | 4-A 자료·4-B 적재·4-C 전송·4-R 재기준선 | 완료 | — | — |
| 4 | **4-D Session 조립·Tutorial1 Load/Start** | **85/85, L2·Tutorial 자동 검사 허용 범위 닫음** | 0 / 0 | 건너뛴 공격·포획·희생·승리는 사용자 확인 |
| 5 | 5-A 렌더러·Draw | 46/46 | 0 / 0 | — |
| 5 | 5-B 카메라·HUD·미니맵·커서 | 13/13 | 0 / 0 | — |
| 5 | 5-C 화면 허브·미션 진입 | 6/6 | 0 / 0 | — |
| 6 | 입력·게임 메뉴·경제·건설 | 10/10 | 0 / 0 | — |
| 7 | 전투·의식·AI | 7/7 | 0 / 0 | — |
| 8 | 미션 수명·대본·오디오·도움말 | 8/9 → M4 | 0 / 0 | M4 |
| 9 | 표시 품질·브라우저/OS·배포 | 자동 검증·WB-FR-1~3 완료, 물리 확인 미완료 | 0 / 0 | M5(3.2절) |
| 10 | AGENTS 후순위 웹 요구 | 3.7절(5·7·11·12·15차와 13차6개 언어 구현·자동 검증 끝, 8·9차 웹 제외 → elecpj) | 0 / 0 | 4차 와이드 종합(=M5-03·04)·6차 한국어 사람 검수·10차 자료 미확정14건·13차 신규3개 언어 사람 확인·14차 DN 적합성 대조 |
| **합계** | | | **0 / 0** | **1**(3.1절 M4; M5·3.7절 남은 일은 위 두 행) |

### 0.3 이식량

고정 기준선 `225553df`의 대상1,007단위는 **port 이상1,007(100%; port275·session732), partial/todo0**이다(2026-12-16 E2425 뒤 재확인). 제외153단위(멀티73·Edit42·호스트37·구판1)를 합쳐 대응표는1,160행이다. 제외153단위와 cpppj root57단위·LAN 분할18단위(`UberReconnect.inc`·`ClientCampaignTransport.cpp`·`NativeLoginPacketReceivers.cpp`·`NativeGameplayPacketReceivers.cpp`·`NativeConstructionPacketReceivers.cpp`·`NativeCarrierPacketReceivers.cpp`·`RawSurfaceStorage.cpp`·`RawProcessHostStorage.cpp`·`SquidFormDispatch.cpp`·`RawSquidDestroy.cpp`·`RawSurfaceReward.cpp`·`RawSurfaceDepend.cpp`·`RawSurfaceGump.cpp`·`RawSurfaceContent.cpp`·`GumpFormHost.cpp`·`DependFormHost.cpp`·`ContentFormLifetime.cpp`·`SquidDestroyLifecycle.cpp`)는 Electron 대응표228행으로 추적한다. `session`은 Tutorial1 4:3 130프레임 V8 커버리지에서 행의 웹 모듈이 모두 실행된 판정이고 오라클 일치의 의미는 아니다(`oracle`0). [판정 근거](docs/webpj-port-map-session-20261123.md)

| 범위 | port / 대상 | partial | todo |
| --- | --- | --- | --- |
| `o/` 월드·규칙 | 573 / 573 | 0 | 0 |
| `client/` 세션·UI·표시 | 433 / 433 | 0 | 0 |
| `zacket/` 내부 미션 전송 | 1 / 1 | 0 | 0 |

### 0.4 기준선과 자료

- **이식 기준선**은 cpppj 제품1313(11.01) `225553df`다. 이후 변경은3.6절에서 판정한다. CP1384 오라클(`3f12a2bd4`, `webpj/tests/fixtures/cpppj/resolution-1280-20261128/`)은E1488에서 추가했다. 별도 빌드는 HJOW-Athlon의 `extracted/webpj-oracle/225553df/Netstorm.exe`에 있다(SHA-256 `5b52d96d…b77eb46`, Git 제외; 옛 위치 복원 뒤2026-12-04 E1663에서 해시와 고정 시각 검사를 확인했다).
- **자료 추적**은 [PORT_MAP.tsv](webpj/PORT_MAP.tsv)와 [fixture manifest](webpj/tests/fixtures/manifest.json) 1,350항목(구 AI 비교 입력6 포함, E2237 원본 fixture2개 추적 보완, E2383 C++ BYTE 문자열 자료 등록)을 기준으로 한다. 이식 자료는 cpppj 소스·fixture·문서를 사용한다. elecpj의 cpppj 이식 단위는 [elecpj/PORT_MAP.tsv](elecpj/PORT_MAP.tsv)가 추적한다.

### 0.5 단위 착수와 종료

1. AGENTS.md와 공통·dotnetpj·이 문서를 읽고 Git 상태·원격 변경을 확인한다. 같은 작업 트리의 다른 세션 변경을 고려해 파일명을 지정해 stage한다.
2. `webpj/www`에 모듈을 새로 추가/분리했으면 Electron 작업 중에도 웹 대응표의 모듈 완전성을 집중 검사한다(E1792의 E1789 동맹 모듈 누락 교정). webpj는 대응표 검사와 기준선 뒤 변경을, elecpj는 `npm --prefix elecpj run port-map`·`run boundaries`를 확인한다. 경계 표지/오류가 있는 웹 소스가 바뀌면 판정 후 `node elecpj/tools/feature-boundaries.mjs --write`로 목록/정규화 해시를 갱신한다. 3.1절·7.4절의 순서와 선행 조건에 맞춰 기준선 cpppj 코드, 기존 시험, fixture, 단위 문서를 읽는다. 큰 단위는 공개 API 경계로 나눈다.
3. 원본/클론·오라클 수집·별도 창 실행(**elecpj 창 실행 포함**)에는 AGENTS.md의 확인·예외 규칙을 적용한다. webpj·elecpj 이식에는 디컴파일 소스 분석이 필요 없다. **cpppj·elecpj를 실제로 실행할 때(오라클·탐색·smoke 포함)는 먼저 `NETSTORM_USER_DATA`를 `extracted/` 아래 새 경로로 지정해** 실제 사용자 `%USERPROFILE%\Saved Games\Netstorm`(CustomMaps·Editor 카탈로그·`Saves/options.cfg`)을 쓰지 않는다(E2050 첫 cpppj 탐색이 격리 없이 실행돼 434파일·Editor 카탈로그를 만들고 options.cfg를 다시 썼다, [LEFT_JOBS.md D13](LEFT_JOBS.md#decisions)).
4. 단위 문서에 근거 커밋·fixture/오라클·검사·실패와 교정·미연결 경계를 기록한다. 대응표(webpj는 web·base·status·메모, elecpj는 elec·base·status·note)와 해당 manifest를 갱신한다. 현행 인계에는 현재 값·다음 작업·검증과 해당 체크만 갱신하고 완료 항목 상세는 정리 때 이관한다. **새 남은 항목은 체크 깊이 2단계(상위 → 작업 항목)와 평면 ID `<상위 ID>-NN`(다음 빈 번호)으로 등록하고, 검증은 [0.13](#verification-bundles)의 해당 묶음(없으면 새 묶음)에 추가한다. 더 쪼개야 하면 하위 단계를 만들지 말고 같은 깊이의 새 번호 항목으로 나눈다(2026-12-15 재편 규칙).**
5. 각 작업 단위마다 집중 검사와 연관 검사를 수행한다. 실제 창 도구와 무거운 전체 회귀도 서로 순차 실행한다(E1696). **elecpj를 바꾸거나 공유 소스를 바꾼 단위는 집중·연관 검사와 lint를 통과시키며, Electron 전체는 완료 단위3회당1회만 수행한다(2026-12-04 사용자 지시). 최신 결과와 다음 정기 차수는 0.1절 표에서만 갱신한다. 실패 재시험은 별도 정기 회차로 합산하지 않는다.** 각 주기는 각각의 마지막 성공 이후 완료한 비회귀 작업 단위만 센다. 다른 프로젝트나 다른 Node 버전의 전체 회귀만 수행한 단위와 그 회귀 결과 기록·커밋은 어느 주기의 작업 횟수에도 포함하지 않는다(2026-12-12 사용자 지시). 회귀와 실질 구현·분석을 함께 끝낸 단위는 해당 구현·분석을 한 번만 센다. 주기 규칙만 정정하는 인수인계 기록도 작업 횟수에서 제외한다. 기존 이력은 이 기준으로 재계산하고 다음 차수는 고정 E번호 대신 남은 작업 수로 표시한다. HJOW-Athlon에서는 완료된 작업 단위 4회마다 Node v26 전체 회귀를, 8회마다 Node v22 전체 회귀를 순차로 수행한다(동시 실행 금지). 다른 PC에서는 사용 가능한 최신 Node로 4회마다 전체 회귀를 수행하되, DESKTOP-HJOW처럼 10분 넘게 걸리는 전체 회귀가 어려운 PC에서는 다음 단위로 넘긴다는 기록을 남긴다. 신호 NaN 비트 대조 시험은 맨 위에 `import './nan-exact.mjs'`를 둔다(2026-11-19 사용자 지시).
6. `webpj/www` 소스를 바꾼 단위는 `npm --prefix webpj run lint`를 통과시킨 뒤 `npm --prefix webpj run build`로 번들(`www/dist/netstorm.bundle.js`)을 다시 만들어 함께 stage한다(번들 Git 추적, `tests/bundle-fresh.test.mjs`). 공유 소스를 바꿨다면 `npm --prefix elecpj run build`도 성공해야 한다(elecpj 번들은 Git 제외). 완료 후 당일 최대 번호를 확인하고 `YYYYMMDD-NN WB 요약`으로 로컬 커밋한다. 기존 커밋의 공동 작성자 표기와 AGENTS.md의 push 금지 규칙을 따른다.

### 0.6 제품 공통 요구

11.01 표기·Credits 세 번째 항목과 HJOW/AI 문구·`Copyright 2026 HJOW`, 시작 클릭 화면, 공개 루트 내 실행 자산, 외부 접속 문서화·유효성 검사 비활성화, 15차 Reset All(E863), 설정·진행 JSON 복사/불러오기(E1487)를 반영했다. Credits AI 문구는 사용자가 다시 지시할 때 수정한다. [제품 11.01](docs/webpj-product-1101-20261105.md) · [외부 접속](docs/webpj-external-access-20261105.md) · [초기화](docs/webpj-reset-all-20261119.md) · [JSON](docs/game-user-followups-20261128.md)

<a id="favicon"></a>

- **favicon(완료, E1446·E1524):** 실제 Chrome 탭의 원본 아이콘을 시각 확인했고 웹/공통 ICO 바이트 동일과 원본 PE 동일성(E894)을 유지한다. [웹 근거](docs/webpj-favicon-20261119.md). elecpj도 원본 ICO를 favicon·Windows 창에 연결했고 실제 응답 바이트·창16/32픽셀 차이0·제목 표시줄을 확인했다([EL-11e](docs/elecpj-icons-20261201.md)). 실행 파일 PE 아이콘은E1523 EL-11a다.

<a id="about-version"></a>

- **About ▸ 버전 창 Copyright(완료, E1289):** `NetStorm 11.01 Patch by HJOW.`와 `Copyright 2026 HJOW`를 한 번만 넣었다(cpppj 1330과 같음). [근거](docs/webpj-about-version-copyright-20261123.md)

<a id="wb-el-deck-columns"></a>

- **생산 덱 최소2열(2026-12-12 공통 사용자 결정, 완료 E2053~E2062):** 유닛 항목 24개 초과 시 최소2열을 보장한다(네 판본 공통, 높은 화면/작은 다리 영역의 원본1열을 개선한 의도적 차이, cpppj는1465). 웹 WB-DECKCOL-1(격자 규칙 E2053·Chromium 경계/클릭 E2054·패널 재배치와 웹 대응표 `InventoryGump`·`RawProductionControls` 두 행 E2056)과 Electron EL-DECKCOL-1(편집 실제 창 E2057·E2060, 일반 게임 24/25/48과 단독 로그인 수신기 오류 수정 E2062)이다. 공유 `inventory-gump.js`는 E2050 셀 높이 규칙 대신 `minimumTwoColumns`(유닛 덱만)를 쓰고 Electron 편집 다리 칸 동기화(`syncBridgeSlots`)는 유지한다. 세부 ID·체크 원문은 [E2189 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2189)·[E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195). [공통 규칙](docs/production-deck-columns-20261212.md) · [재배치](docs/webpj-deck-columns-reflow-2056-20261212.md) · [일반 게임](docs/elecpj-solo-login-deck-2062-20261212.md)

<a id="korean-font-change"></a>

### 0.7 한국어 갈무리11

제공된 일반·굵은 WOFF2와 라이선스를 공개 데이터에 넣어 로딩·Canvas·자료 준비가 같은 글꼴 설정을 공유한다(E896, [구현·검증](docs/webpj-korean-galmuri11-20261117.md)). 12px 설계 격자, 숫자·영문·공백은 원본 비트맵 글리프, 한글 기준선 `max(원본, 배율×11)`, 굵은 글꼴에 없는 8,271자는 일반 갈무리11 대체, 게임 안 글자는 브라우저 글꼴 설정과 무관한 고정 크기다(E1244·E1254·E1259~E1261·E1288, [12px 격자](docs/webpj-korean-glyph-grid-20261123.md)). 전역 번역 누락 재점검은 E1485에서 했다(사람 문장 검수 완료를 뜻하지 않음, [근거](docs/webpj-global-korean-audit-20261128.md)).

- **사용자 결정:** 굵기는 보통체 유지(2026-11-23), 고해상도 글자 층 미도입(2026-11-24). cpppj와 다르게 둔 점은 근거 문서에 있다. elecpj는 같은 코드·같은 글꼴 파일을 쓰되 글꼴을 배포판 `fonts` 폴더에서 읽으며, 일본어도 웹의 Google Fonts 대신 로컬 `fonts/NotoSansJP-VariableFont_wght.ttf`를 쓴다(E1508, AGENTS elecpj 항목과 `309ffd034` 공통 글꼴 줄, 7.5절 D-EL-4).

<a id="tutorial-objective-port"></a>

### 0.8 사용자 추가 요구 — 튜토리얼 다음 단계 조건 안내

**완료(WB-TUT-1~4, E1386~E1389).** 공식 Tutorial1~6/40단계의 다음 조건을 우측 하단에 표시하며 진행/승패를 바꾸지 않는다. 39키는 6개 언어 모두에 있다. 후반 목표 수행은 사용자 확인으로 남긴다. [공통 계약](docs/tutorial-objectives-porting-20261127.md) · [검증](docs/webpj-tutorial-objective-verification-20261127.md)

<a id="web-output-frame-quality"></a>

### 0.9 출력 프레임 — 기본만 사용·향상 잠금(WB-FR-1~3)

**완료(E1503).** 메인/ESC Options의 숫자 FPS 선택을 **기본/향상**으로 바꿨다. 기본이 유일한 유효 모드이며 원본10.78 내부75 기준 일정을 유지하고, 향상은 잠금 문구와 비활성 행으로 표시한다(설정·백업·직접 Tell 우회 차단). 물리 주사율별 결과는 M5-01(옛 M5-a)이다. [공통 계약](LEFT_JOBS.md#output-frame-quality) · [구현/검증](docs/webpj-frame-output-basic-20261129.md)

<a id="long-press-right-click"></a>

### 0.10 사용자 추가 요구 — 길게 눌러 오른쪽 클릭(WB-LPRC-1~4·EL-LPRC-1~2, 2026-12-06 등록·WB-LPRC-1~3·EL-LPRC-1·2a 완료 E1906~E1924)

**2026-12-06 사용자 요청(네 판본 공통).** 오른쪽 버튼을 쓸 수 없는 환경(터치스크린, 제스처 지원 브라우저 등)을 위해 왼쪽 버튼을 오래 누르면 오른쪽 버튼과 똑같이 처리한다. 기본 켜짐, 기준 기본1.5초·0.5초 단위1.0~3.0초이며 설정은 메인 메뉴 Options에만 둔다(게임 중 Options 제외). 대상은 ① 월드(편집 포함, elecpj는 메타맵도) 객체 ② UI 오른쪽 클릭(버튼 도움말·생산 메뉴 아이콘 정보 등)이다. ③ 조각을 든 상태의 회전은 변환하지 않으며, 그 대체 방안은 사용자가 나중에 결정해 알려 줄 때까지 보류한다(D11, [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)). 오른쪽 대상 위 왼쪽 누름은 판정 동안 보류했다가 뗄 때 실행한다(사용자 수용). 확정값(키 `longPressRightClick`·`longPressRightClickMs`·이동 허용치8논리픽셀 등)과 대응 위치는 [공통 계약](docs/long-press-right-click-20261206.md) 2.4~2.7·3절에 있다. cpppj가 [CP-LPRC-1~4](LEFT_JOBS.md#long-press-right-click)를1450~1456에 완료해 **선행이 충족**됐다(CP-LPRC-5는 D11 보류). 2026-12-11 사용자 결정으로 바로 다음 작업이 되어 **E1906~E1924에서 웹 WB-LPRC-1~3과 Electron EL-LPRC-1·2a를 마쳤다**(남은 것은 메타맵 EL-LPRC-2-01(옛 EL-LPRC-2b)과 D11 보류 WB-LPRC-4). 공유 소스를 바꾸므로 webpj·elecpj 양쪽 검사를 통과해야 한다.

- **완료(E1906~E1924).** WB-LPRC-1 설정·메인 Options(두 키·Reset All 기본값·토글/시간 행·한국어, 게임 중 ESC Options 미노출, E1906~E1907) · WB-LPRC-2 Pointer Events 변환(상태기계·대상 조회·물리 허브/폴링·모바일, E1908~E1911; WebMCP 합성 DOM·직접 큐는 변환하지 않음) · WB-LPRC-3 검증(회귀·고정 시각 L2/L3 E1912, 월드12종·UI3종 실제 세 입력 E1913~E1921) · EL-LPRC-1 `options.cfg` 양방향·실제 창 Reset All(E1922) · EL-LPRC-2a(E1923~E1924, 아래). 자연 생성 크리스탈·실물 모바일/iOS 터치는 M5 사용자 확인이다. 세부 ID와 체크 원문은 [E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195)·[E2189 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2189) 0.10절. [설정](docs/webpj-long-press-settings-1906-20261211.md) · [물리/폴링](docs/webpj-long-press-input-1910-20261211.md) · [회귀](docs/webpj-long-press-regression-1912-20261211.md) · [Electron 설정](docs/elecpj-long-press-options-1922-20261211.md)

- [ ] **WB-LPRC-4 조각 회전 대체(D11 보류 — 사용자 결정 통보·CP-LPRC-5 뒤).** 완료 기준은 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11)과 같다(elecpj는 공유 소스로 포함).
- [ ] **EL-LPRC-2 Electron 전용 경로(WB-LPRC-2 뒤).** 완료 기준: 편집기·직접 큐(2a)와 메타맵(EL-LPRC-2-01)의 Electron 집중 검사와 실제 창(별도 창 실행 확인 규칙).
  - 완료: EL-LPRC-2a 편집기·직접 큐(E1923~E1924; EL-LPRC-2a1 로그인 표시기·편집 이름 창의 원래 왼쪽 사건·물리 변환기 독립과 로그인 수정 키 교정 · EL-LPRC-2a2 계약 2.7절 편집3종 객체 메뉴·생산 정보 메뉴의 우클릭·마우스/터치 길게 누르기). [2a1](docs/elecpj-long-press-direct-queue-1923-20261211.md) · [2a2](docs/elecpj-long-press-editor-1924-20261211.md)
  - [ ] **EL-LPRC-2-01 메타맵 길게 누르기** (EL-LPRC-2b) [구현·검증] — 계약 2.7절 메타3종(바다 항해·챌린지 링·참가자 섬). 메타 기본 이름 공유 API는 E2011 완료, 메타 입력 EL-9-24 뒤. 완료 기준: 실제 로컬 TCP 메타의 메뉴/명령 일치 기록. EV-4.

<a id="user-reports-20261210"></a>

### 0.11 사용자 제보 2건 — 전체 보내기·AI 에너지 부족 위치 건설 (WB·EL, 2026-12-10 등록, E1875~E1884 완료)

**2026-12-10 사용자 제보(webpj에서 확인)와 결과.** ① 다른 플레이어에게 스톰파워를 보내는 메뉴 중 "전체 보내기"(All)가 동작하지 않았다. ② 적 인공지능이 에너지 공급원(제네레이터·신전 등)이 부족한 위치에도 건설했다. 코드 경로·재현 틀·완료 기준은 [공통 계약](docs/user-reports-sendall-ai-energy-20261210.md)을 따른다. cpppj 쪽은 [CP-SENDALL·CP-AIPOW·CP-MODSP-1](LEFT_JOBS.md#user-reports-20261210)(CP1458~1462 완료), dotnetpj는 [DN-SENDALL-1·DN-AIPOW-1](LEFT_JOBS.dotnetpj.md#user-reports-20261210)(DN 맨 뒤)이다. 체크별 원래 범위·완료 기준 원문은 [E1886 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261211-through-wb04-e1886) 0.11절에 있다.

- 완료: WB-SENDALL-1·WB-SENDALL-2(E1875; 미션 All 항목 `Tell` 인자의 정적 토큰 `0x005cad98`을 웹이 해석하지 않은 이식 결함, cpppj는 [CP1458](docs/exe/cpp-sendall-1458-20261210.md) 정상) · WB-AIPOW-1·WB-AIPOW-2(E1876; 저장 후보 실행의 최종 TYPE·좌표·owner 에너지 재검사를 CP1459 확인과 사용자 승인으로 CP1460처럼 `raw-ai-drop-actions.js`·공유 Session에 반영) · WB-AIPOW-3(E1878; D12 `raw-ai-collectors.js` `placeInHome` 공급 검사) · WB-MODSP-1(E1880; `modding/mod-game-host.js` 공개 SP 사본 정규화) · WB-L3-1(E1881~E1884; 고정 시각 L3 기존 실패9건의 첫 깨짐·비교 조건·허용 재생 구간 고정) · EL-SENDALL-1·EL-AIPOW-1(E1877)·EL-AIPOW-2(E1879)의 Electron 실제 창 확인. 수치·L3 사례 이름·세부 링크는 [E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 0.11절. [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [저장 후보](docs/webpj-ai-energy-recheck-1876-20261210.md) · [Electron 확인](docs/elecpj-user-reports-1877-20261210.md)
- 남은 한계: 사용자 제보 장면 자체는 재현하지 않았다(E1876 기록). 2026-12-11 사용자가 웹에서 직접 확인하기로 했다(결과를 받으면 새 단위로 판정한다). CP1460·1461 에너지 검사로 AI 결정론 결과가 원본과 달라지는 것은 승인된 차이로 기록한다(공통 계약). WB-L3-1에서 자동 재생하지 않은 튜토리얼 후반(공격/포획·희생·승리)은 3.1절 M4 사용자 확인이다.

### 0.12 사용자 제보 — 왼쪽 덱 하단 외관 차이 (2026-12-14)

- [x] **EL-DECK-VISUAL-1은 dotnetpj 결함으로 판정·DN에서 수정(2026-12-14), WB·EL 코드 변경 없음.** 사용자가 문제를 본 창은 병행 중이던 DN 시험 실행(`dotnetpj/.../Netstorm.exe --ui-script`)이었다. 수정과 남은 확인은 [DN-DECK-VISUAL-1·2](LEFT_JOBS.dotnetpj.md#dn-deck-visual)에 있다. E2289의 Electron 관찰은 [분석 문서](docs/elecpj-hud-minimap-diagnosis-2289-20261214.md#dn-finding)에 남긴다. 67h HUD 재생성 뒤 다시 도킹하지 않는 것은 cpppj 코드(`UberHud.inc` `InstallHud`: 첫 World 대여만 모드3)와 같아 결함 항목으로 두지 않는다(실제 67h 화면 대조는 안 함).

<a id="verification-bundles"></a>

### 0.13 검증 묶음과 새 작업 ID (2026-12-15 E2320 뒤 정리)

남은 체크는 **깊이 2단계**(상위 `EL-n`·`M4`·`WB-…` 또는 M5 목록 → 작업 항목)와 **평면 ID `<상위 ID>-NN`**(상위마다 두 자리 일련번호, 다음 빈 번호로 추가)으로 적는다. 항목 표지는 [구현]·[검증]·[판정]·[문서]·[사용자]·[장치]이고, 검증은 아래 묶음에 모아 **같은 실행 환경·도구·입력으로 한 번에** 확인한다. 묶음 실행 중 결함이 나오면 해당 항목에서 고치고(구현 단위로 셈) 같은 묶음 입력으로 다시 확인한다. 옛 ID(`d2a3c2c2c2b`·`i3a2d2b2b3c3b2b3b2b2b9`·`EL-9e3c1i`·`EL-6a1b8b1`·`EL-9e4c6b2` 등)는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)에서 새 ID·묶음·상태를 찾는다. 실제 게임·원본·cpppj·Electron 창 실행은 AGENTS 확인 규칙(예외 호스트는 자율)과 `NETSTORM_USER_DATA` 격리를 따른다.

**자율 검증 묶음(EV: elecpj, WV: webpj)**

| 묶음 | 포함 항목 | 한 번에 할 절차(도구) | 완료 기준 | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| EV-1 같은 입력 재생·나머지 전역 | EL-9-01(E2323 완료)·EL-9-02~05·EL-9-43~46·50~52(남음) | 실제 C++ 세 창 입력 fixture(원격 수입 `elecpj/tests/fixtures/cpp-lan-socket-input-e2303`, 표면 목록 `cpp-lan-socket-input-e2374`, 청크 `cpp-lan-socket-input-e2396`; 수집 `elecpj/tools/cpp_remote_income.py`, 보존 `pack-cpp-lan-socket-fixture.py`의 `--client-globals`·`--game-aux*`·`--session-event`·`--income-allocation` 등 관측)를 `elecpj/tests/cpp-runtime-crt-start.test.mjs`의 JS 세 Client 재생으로 끝까지 진행하고, 같은 begin/settled 관측 시점에서 Gameplay·표면/청크·State/Registry·Player/Fort/UI 전역과 Gump 보고(`cpp-lan-gump-reports-e2396`)를 함께 비교한다. 관측이 없는 전역은 C++ 수집 관측을 늘린 한 번의 재수집으로 묶는다. 2026-12-16 현재 E2396 재생은 State 진행창 Gump serial(868/312)에서 멈춰 NSInfo 실제 HUD(EL-9-43~46) 뒤 EL-9-51로 다시 대조한다 | 전체 Session·관측 전역·Gump 보고 차이0 또는 원인 판정과 필요 전역(E2258 범위 목록)의 같은 입력 대조 기록(차이 임의 보정·성공 주입 없음) | 없음(진행 중, 일시 중지) | 자율 |
| EV-2 새 C++ 세 창 수집: 다른 시작·자연 Deck·Factory 조합 | EL-9-06~10 | EL-9-09로 조합을 정한 뒤 다른 시작 상태(첫 SP 읽기/쓰기 순서)·항목 있는 자연 저장 Deck·Factory/상태 조합을 한 번의 새 실제 C++ 세 창 수집 계획(`capture-cpp-lan-scene.py`·`finish-cpp-lan-scene.mjs` 전체 장면, `cpp_remote_income.py` 계열 입력 수집)에 넣고 같은 입력 JS 재생으로 대조한다 | 항목별 무시0/차이0 또는 원인 판정(합성 Deck 없음) | EV-1(재생 경로·관측기 확정) | 자율 |
| EV-3 재접속 세 Client C++↔JS | EL-9-11~15 | 호스트 끊김→선출 인수/원격 재입장 장면을 실제 C++ 세 창에서 MOD 끔/켬 두 구성으로 수집하고(초안 `extracted/lan-battle-reconnect-three-draft-1903.mjs`를 i3a1 시간 소켓 검사와 합침) 같은 입력 JS 세 Client로 재생한다 | 항목별 차이0 또는 원인 판정, 포트/수명 반납(차이 임의 마스킹·성공 주입 없음) | EV-1의 재생 장치, EL-9-13은 EL-9-17 | 자율 |
| EV-4 실제 로컬 TCP 메타 두 앱 | EL-9-17~27의 실제 장면 기준·EL-9-28~30·EL-LPRC-2-01 | 내장 서버의 개발/배포 두 앱으로 메타 진입·표시·참가자/전투 목록·항해·챌린지 링 우클릭·길게 누르기3종·메타 진입 전체 저장/State 인계를 한 세션군에서 관측한다(`smoke-multiplayer-lobby.mjs`·`packaged-test-session.mjs` 계열 실제 창 도구) | 항목별 기준과 Client 종료0·포트 반납 | EL-9-17~27 구현 | 자율 |
| EV-5 실제 elecpj 두 창 LAN 잔여 | EL-9-31·32·34·35·36·42·EL-5-01 | 개발/새 배포 두 실행본(`smoke-lan-battle-start.mjs`·`packaged-test-session.mjs`·`native-test-window.mjs`)으로 검색34/35 재송신·만료·실패·중복·재시도, Start 직후 Fort 준비 순서, 전투 중 주문 자연 획득, 로컬 이름 해석(모의 대상)과 Players 막대/F9 표시를 관측하고 모든 종료 시간을 기록한다 | 항목별 기준. EL-5-01은 EV-5~EV-7의 실제 창 종료 기록으로 원인 구분 | EL-9-32·42 구현 | 자율 |
| EV-6 cpppj 교차 접속 | EL-9-38·39 | 현재 CPP 제품 R.exe/Netstorm.exe(격리 사용자 자료)와 elecpj 내장 서버/Client를 서버 선기동·Client 선기동 두 순서로 교차한다 | 순서별 검색·입장·Start 결과 | EV-5(검색 마감) | 자율 |
| EV-7 멀티 버그 재현·수정 | EL-10-01~07 | NB별 재현 시나리오를 두 창(필요하면 C++ 대조)으로 한 번에 수집해 재현/미재현을 판정하고 결함은 고친 뒤 같은 시나리오를 다시 실행한다. 공격·포획 등 사용자 제한 검사에 걸리는지 먼저 확인한다 | 건별 재현/수정 검사 | EL-9 A~E 묶음 | 자율 |
| EV-8 대응표 정적 판정 | EL-9-16·EL-9-37 | `npm --prefix elecpj run port-map`·Electron 대응표 note·단위 문서의 행별 판정(창 실행 없음) | 행 판정 기록 | EL-9-16은 EV-3, EL-9-37은 없음 | 자율 |
| EV-9 FSR·표시 품질(이 PC AMD) | EL-6-01·02·04, AA 뒤 EL-6-08·09 | C++ FSR 검사기(`elecpj/tools/fsr-image-oracle`)와 `compare-fsr-image.py`·`probe-fsr-gather.mjs`로 SwiftShader 4K 잔여·다른 실제 장면을 대조하고, 같은 실행 묶음에서 `smoke-fsr-mission-frames.mjs`로 전투 장면 연속 프레임, 별도 프로세스 WebGL2 미지원 시작은 E2407에서 완료했다 | 항목별 기준(임의 마스킹·표시 호출 횟수만의 합격 없음) | AA 항목은 EL-6-08·09 구현 | 자율 |
| EV-10 Linux 실행 | EL-11-03~05 완료(E2351)·EL-11-08 남음 | Debian에서 새 ZIP·Python7/7·실제 이름공간 제한/실패133·두 권한 조치 뒤 기본 Wayland 실행·X11 아이콘 차이0을 확인했다. 남은 것은 setuid 도우미의 공백 경로 제약 해결·같은 제한에서 재검사다 | 각 확인 기록(`--no-sandbox` 우회 없음) | Linux 실행 환경 있음, 호스트/시험 데이터 격리 유지 | 자율 |
| EV-11 원본 10.78 편집기 관측 | EL-8-01·02 | 원본 편집기(`originals`, analyzeManager 또는 직접 조작, 격리 사용자 자료)를 같은 맵·위치로 한 번 띄워 간헐천 저장 소유자/중립화와 회복 주문 저장/로딩을 함께 관측하고 Electron 쪽 `smoke-editor-geyser.mjs`·`smoke-editor-spell.mjs` 결과(E2138~E2144)와 비교한다 | 일치 또는 차이 판정 | 없음 | 자율(예외 호스트) |
| EV-12 최종 보안 재감사 | EL-12-01 | CSP·IPC/preload·권한·외부 접속 문서를 다시 감사하고 E2175~E2179 실제 창 검사(`smoke-csp-policy.mjs`·`smoke-navigation-policy.mjs`·`smoke-permission-policy.mjs`)를 재실행한다 | 최종 감사 기록 | EL-6·8·9·10·11의 남은 자율 항목 | 자율 |
| WV-1 DN–WB 모드 적합성 대조 | WB-MOD-02 | DN 결과와 공통 적합성 입력(`shared/modding/v0/conformance`)의 정규화 출력·RNG·수학 비트를 대조한다 | 일치 또는 계약 문서 판정 | WB-MOD-01(DN MOD-2~4, 착수 시점 사용자 결정) | 자율(선행 뒤) |

**사용자 확인 묶음(UV: 사용자·물리 장치, 자동 검사로 완료 처리하지 않음)**

| 묶음 | 포함 항목 | 한 번의 세션에서 할 일 | 알려 줄 결과(완료 기준) | 선행 | 주체 |
| --- | --- | --- | --- | --- | --- |
| UV-1 웹 직접 플레이 | WB-UC-02·M4-01~05·WB-UC-01·0.11 제보 2건 | 공개 배포 주소를 처음 방문해 시작 화면을 보고, 한국어로 튜토리얼 후반·캠페인3-2·3-5·사제 훈련 ‘비밀’을 진행하며 중간 안내를 보고, 원본 F1·정보 패널의 마나 아이콘과 전체 보내기·AI 건설 위치를 확인한다 | 미션별 완료 창·다음 미션 해제·저장, 화면·지적 목록 | 없음 | 사용자 |
| UV-2 Electron 직접 확인 | EL-8-03·04·EL-9-41 | 편집기에서 유닛·다리를 배치해 저장/재열기하고, EL-9-40 절차로 두 elecpj 실행본 LAN 입장·Start·전투·재접속을 한다 | 배치·재열기 결과와 LAN 확인 결과·지적 | EL-9-41은 EL-9-40 | 사용자 |
| UV-3 문장 검수 | M4-06·WB-L13-01~03 | 한국어 문장·용어와 독일어·프랑스어·스페인어 문장을 모국어 화자가 검수한다 | 언어별 지적 목록(반영은 새 단위) | 없음 | 사용자 |
| UV-4 물리 표시·음향 | M5-01~04·EL-5-02·EL-6-07 | 60/120Hz 등 실제 모니터·두 번째 모니터·OS 배율·스피커 앞에서 웹 기본 표시/속도·모니터 이동·와이드 전투·청취와 Electron 다중 모니터 재실행·다른 DPI 선택/복구를 확인한다 | 측정·확인 기록 | 없음 | 사용자·물리 장치 |
| UV-5 다른 장치 | EL-6-03·05·EL-9-33·EL-11-01·02·06·07 | 다른 GPU에서 FSR 대조·성능, 같은 LAN의 이름 있는 다른 PC에서 Player 메뉴 이름 입력, Windows/Linux ARM64와 macOS Apple Silicon에서 패키징·압축 해제 실행 | 장치별 실행·측정 결과 | EL-9-33은 EL-9-32 | 사용자·장치 |

## 1. 범위와 유지되는 결정

- **범위.** webpj는 일반 31경로와 데모 3경로를 대상으로 한다. 단독 미션의 같은 프로세스 안 내부 전송·패킷·Login·Zone·서버/클라이언트는 포함한다. LAN TCP·멀티플레이 UI·재접속/메타, 공식 검증 서버, Edit·커스텀 맵·User Made Campaigns, 설치/CD·Quit, 옵션 해상도/전체화면은 웹 범위에서 제외하며, 그중 AGENTS가 정한 것은 elecpj가 맡는다(7절). 스커미시의 MP 시작 규칙과 Outpost는 12차에 포함한다.
- **이식.** cpppj의 파일과 API 경계, 부작용과 호출 순서, 정수 폭과 저장 시 정밀도, 난수 소비를 보존한다. 단독에서 도달하는지 확인해 웹 제외 분기에는 명시 오류를 유지한다(EL-2c 확장 지점도 미등록이면 같은 오류라 웹 동작은 그대로). 현재 단계가 직접 요구하는 부품만 앞당긴다.
- **웹 구조.** `netstorm.js`가 앱 수명을 맡는다. 모든 스크립트는 webpack 번들 하나(`www/dist/netstorm.bundle.js`, 진입 `www/bootstrap.js`)로 묶어 `index.html`이 그것만 불러온다(번들 Git 추적, `www` 폴더를 그대로 배포). 번들 없는 디버그 페이지는 `www/debug.html`이다. 코어를 DOM·Canvas·Web Audio에서 분리하고 8비트 논리 화면과 최종 표시를 구분한다. **`webpj/www`는 elecpj를 import하지 않는다**(`webpj/tests/elecpj-separation.test.mjs`).
- **시간·입력·수명.** 시작 입력에서 오디오를 활성화한다. 탭이 숨으면 진행을 멈추고 복귀 시 시계를 다시 잡는다. `requestAnimationFrame`은 표시 기회다. 가장자리 스크롤은 활성 미션과 게임 영역 안의 포인터에서 동작한다.
- **자산·설정·언어.** `assets/game-data`·`fonts`·`webpj/translations`에서 `webpj/www/data`를 준비하며 느슨한 파일→TAFF 조회 순서를 유지한다. 버전 있는 `netstorm.settings`·`netstorm.progress` JSON은 localStorage에 두며 오류 시에도 계속할 수 있게 한다. 언어별 누락은 영어로 대체하고(6개 언어) 미션 문구는 cpppj 확정본을 기본으로 삼는다.
- **외부 링크.** Tell/도움말의 `http:`·`https:`·`mailto:` 링크는 새 탭/창으로 열고 다른 주소의 제외 사유는 console에 기록한다(elecpj는 같은 세 프로토콜만 OS 기본 프로그램으로 연다). [외부 접속 7절](docs/webpj-external-access-20261105.md)
- **사용자 확인 범위.** 실제 승리·저장은 1-1·1-2·1-5·스커미시가 자동 확인으로 완료다. 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(3-3·3-4는 2026-12-07 사용자 보고)와 사제 훈련 ‘비밀’ 제외 8개는 사용자 실제 완주로 확인했다. 캠페인3-2·3-5·사제 훈련 ‘비밀’과 튜토리얼 후반의 공격·포획·희생·승리는 사용자 직접 확인으로 남긴다. 후속 검증에서는 단순 진입/대기/생산/건설을 진행하고, 허용된 캠페인1-1~1-5·스커미시에서만 아군 AI를 쓸 수 있다. 전체 외관/음향 동일성과 한국어 사람 검수는 별도 사용자 확인 범위다.
- **보호·분담.** AGENTS.md·원본/CD·기존 fixture·공통 인계·dotnetpj 파일을 보존한다. cpppj 동시 작업은 사용자의 목표 지시를 기준으로 하며 별도 언급이 없으면 필요한 cpppj 수정이 가능하다. README 공통 상태는 일괄 갱신 때 반영한다. 새 문서와 코드는 UTF-8, 새 코드의 한국어 주석은 설명·사용법을 먼저 쓰고 추가·수정 시점과 이유를 뒤에 쓴다(elecpj 포함).

## 2. 완료 범위 요약

행마다 대표 근거만 남겼다. 행별 세부·근거 링크 원문은 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)·[E2320 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320) 2절에 있다.

| 범위 | 확인한 결과 |
| --- | --- |
| WB00~WB04-D5c | 시작·메뉴·설정/진행·도움말·언어/제품 표기, 자산/TAFF/Fort 조회, SID·난수·Kernel·Form/Process 공통층. [기반과 단위 링크](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E1~E328 | 월드 규칙 부품, 자료·타입 표, Fort·지형·섬과 단독 미션 전송 앞단. [순서 3 및 4-A~4-C](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E329~E632 | 이동·비행·전투·의식 선행 부품, 렌더러·Gump·카메라/HUD, 제품 1313으로 재기준선, typed Session 생성자. [선행 부품과 재기준선](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801) |
| E633~E801 | typed `Load()`·Login/Ready·Start, 출하 스크립트 32종의 Fort 로그인, 사제·골렘·벌룬 이동과 워크샾 완공, Session 카메라·입자·튜토리얼 게이트, World 입력. [typed Load](docs/webpj-session-load-20261118.md) · [Start](docs/webpj-session-mission-start-20261118.md) |
| E802~E950 | 입력 클릭·GameWorld 프레임·운반 유닛 도착·워크샾 완공, Session 덤프와 오라클 시나리오, 앱 Guide·State7·Gump 루트·팔레트·입력 큐·TextEntry/IME·갈무리11, Reset All, 하위 경로 배포. [E1081 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261120-through-wb04-e1081) |
| E951~E1339 | 미션 앱 프레임·브라우저 입력/카메라, 31개 미션·데모·스커미시, 생산·건설·객체/게임 메뉴·승패 흐름·도움말, 한국어, HUD 도킹·채팅 창, partial 34→0행(E1328), 고정 시각 L2·Tutorial1~3 L3, webpack 번들. [E1380 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261127-through-wb04-e1380) |
| E1340~E1505 | Tutorial5·6 허용 구간·캠페인16개 L3, WebMCP·튜토리얼 조건 안내·자동 허용 승리·스커미시/Outpost·모딩·6개 언어·출력 프레임·사제 훈련 완료 기록. [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) |
| E1506~E1602 | Electron EL-0~4·EL-5 기본 기능·Windows 패키징/아이콘, Edit 진입·저장·CPP 양방향 열기·편집 입력. [계획](docs/elecpj-plan-20261201.md) · [교차 열기](docs/elecpj-fort-cpp-cross-20261202.md) |
| E1603~E1721 | 타이틀 RGB·아크 스파이어 예외, Edit 로딩/섬/지형·Test Battle·시나리오·특별 복귀, EL-9a 서버·EL-9b 전송/수명, 종료 진단·검색/내부 서버/36·38 접속. [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261204-through-wb04-e1721) |
| E1722~E1796 | LAN 검색·접속·일반 전투 시작 앞단(EL-9c·EL-9e1): 검색34/35·로그인·LAN 옵션, 전체 Native 저장·Fort/서버 선택·State6·Connect0, 대기실과 두 앱 입장/취소, 일반 전투 완료 규칙·State7·Login·Fort·섬(CP1448 reader 관문 교정)·Native Join, 제품 Start 경로, Native 로그인 수신. [두 앱 입장](docs/elecpj-multiplayer-menu-1762-20261205.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md) |
| E1797~E1849 | Native 장기 송신과 제품 활성화: 송신 장치·장기 Form 부모·기본 Regular 87/87VT, World 소비·Client 장기 장치·Native Session 결선, 제품 설치·guard·실제 루프백7Ah·두 World/Ready·Session/건설 위임, MOD 전투, 두 앱 Start 제품 기준(한 프로세스 두 Client). [기본 Regular](docs/elecpj-default-regular-1824-20261207.md) · [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md) |
| E1850~E1905 | 저장·복구·재접속 제품 배선(EL-9e2·EL-9e3): 전투 주기/서버 장애 저장, 복구 캡슐·저장소·세션 묶음·읽기 판정, checkpoint 거래·재접속 결정/인계, State15 인수·원격 게시·거절 Tell, 세션 반납·출하 복구·LAN MOD 수명·재접속 입력·감시 Poll, 전체 복원 앞부분(E1852~E1854 번호는 쓰지 않음, 형식 밖 커밋 `322d1a9c6`). [세션 묶음](docs/elecpj-lan-recovery-session-1862-20261209.md) · [출하 IPC](docs/elecpj-remote-recovery-1889-20261211.md) · [63h 복원](docs/elecpj-reconnect-receive-1902-20261211.md) |
| E1875~E1884 | 사용자 제보 2건·D12·MOD SP(0.11)와 고정 시각 L3 기존 실패9건의 첫 깨짐 확정·비교 조건/허용 재생 구간 고정(WB-L3-1, 제품/CPP 자료 불변). [전체 보내기](docs/webpj-sendall-static-token-1875-20261210.md) · [수송 유닛](docs/webpj-ai-collector-energy-1878-20261210.md) |
| E1906~E1924 | 길게 눌러 오른쪽 클릭(0.10): 설정·6개 언어, 상태기계·대상 조회·Pointer Events/폴링, 모바일 터치, 회귀·허용 L2/L3, 월드12종·UI3종 실제 세 입력, Electron `options.cfg` 교차·직접 큐·편집 창. [물리/폴링](docs/webpj-long-press-input-1910-20261211.md) · [크리스탈](docs/webpj-long-press-crystal-1921-20261211.md) |
| E1925~E1975 | Native 건설·Carrier 장기 결선(옛 EL-9e3c1i3a2b·c): 현재 Player 비용/Bounds·World 없는 장기 본체, Client 장치·전역·Runtime/Session 대여, 장기 배치/난수/보상/영역/신전 상승, 제품 장치·owner·Session 자동 대여·선행 guard·배치/보충, Carrier15F. [본체](docs/webpj-construction-body-owner-1930-20261211.md) · [Session 대여](docs/webpj-construction-session-runtime-1940-20261211.md) |
| E1976~E1990 | 한 프로세스 두/세 Native Client: 초기 배치·선출 인수·원격 입장, SP·시각·TCP 재bind·압축 객체·지형 캐시·비영 seed·+42·난수9,124호출 C++ 대조, 복구 실패 로그 누락 수정과 복구 캡슐·`.lan`·Client 판정 C++ 교차. [선출](docs/elecpj-three-client-election-1978-20261212.md) · [난수](docs/elecpj-reconnect-random-trace-1986-20261212.md) |
| E1991~E2004·E2014~E2020 | 실제 두 Electron 창 LAN: 비동기 Poll 재진입·시각 역행 수정과 개발/배포 Start, 이동·원격 화면·신전 건설·생산·완공·Player 메뉴 로컬 이름·시험 주문/치유와 배포본 재검증, 호스트 장애 인수·섬 사제 중복 생성 수정·재접속 비동기 설치/미니맵 crop 수정과 개발/배포 Yes 재접속. [Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [건설](docs/elecpj-lan-construction-1995-20261212.md) |
| E2005~E2012·E2030~E2048 | 세 Client 동일 조건 C++ 부분 대조(초기 풀50BYTE·+4 링크·종속 ProcessForm/Regular 부착·종속 목록 C++ 순회·부착 프레임·지형 캐시·CRT/재시드·생성기·전투 난수·덱 열기 난수·실제 Deck 입력·빈 Deck C++ 로드·TEST01 범위), 메타 객체 기본 이름 공유 API(E2011)·복구 안내 `MoveDialog,br` 배치(E2012). [초기 풀](docs/elecpj-three-client-initial-pools-2005-20261212.md) · [C++ 순회](docs/elecpj-three-client-chains-cpp-2031-20261212.md) |
| E2021~E2028 | EL-7 로컬 MCP: Electron45.5.0 WebMCP 미지원 판정(E2021), electron-mcp-server 대상 조회 경계·고정 로컬 설치(E2022·E2025), 게임 도구5·마우스/키·PNG·소리 포함 WebM 녹화(E2027~E2028). [판정](docs/elecpj-webmcp-capability-2021-20261212.md) · [사용법](docs/elecpj-mcp-local-2025-20261212.md) |
| E2050·정기 단위 | 생산 덱 셀 높이18 미만 두 열과 Electron 편집 다리 칸 동기화(E2050, 2026-12-12 최소2열 결정 이전 기준). 단위 문서 없이 정기 전체 회귀만 기록한 단위: Electron E2010·E2013·E2016·E2019·E2023(E2022 재실행)·E2026·E2029·E2037·E2040·E2043·E2046·E2049, 웹 E2019·E2024·E2043·E2047·E2051. [E2050](docs/webpj-production-grid-columns-2050-20261212.md) |
| E2052~E2062 | 생산 덱 최소2열(2026-12-12 공통 결정): 웹 공유 격자 규칙 교체(E2053)·Chromium 경계/클릭(E2054)·패널 재배치와 웹 대응표 두 행(E2056), Electron 편집 실제 창(E2057·E2060)·일반 게임과 단독 로그인 수신기 오류 수정(E2062). [정책](docs/webpj-deck-columns-policy-2053-20261212.md) · [재배치](docs/webpj-deck-columns-reflow-2056-20261212.md) |
| E2065~E2075 | 세 Client 동일 조건 C++ 부분 대조 계속(옛 i3a2d2b): 실제 TCP 세 Client의 저장 Deck 단일 항목·항등 변환표·TypeNames 생성·빈 Factory 생산 재계산·실제 두 창 Factory 재계산·비항등150↔153 변환·지형 생성 사이 긴 난수 구간. [단일 항목](docs/elecpj-populated-deck-cpp-2065-20261212.md) · [TypeNames](docs/elecpj-type-names-cpp-2068-20261212.md) |
| E2076·E2079·E2136~E2144 | 편집기 확인(EL-8): 새 맵 섬·객체 이동/삭제·재열기(E2076), 2026-12-12 사용자 지시로 편집기 유닛·다리 배치 자동 검사 제외와 새 맵 다리 탐색 중단(E2079, `extracted/e2079-new-map-bridge1`), 사제 Construct·Wind Temple 건설과 Save as 재열기·간헐천 위치/저장 소유자0의 C++ 중립화 조건·회복 주문 `fullDeck=1` 분기(E2136~E2144). [새 맵 삭제](docs/elecpj-new-map-delete-2076-20261212.md) · [신전](docs/elecpj-editor-temple-save-2137-20261212.md) |
| E2080~E2108 | Electron 확대 출력·옵션·고해상도(EL-6a1~a3): 대체 확대 장치·기본 꺼짐 결선과 지원 탐색·`fsr1` 파일/IPC/선택·공유 Options 호스트 행 경계(웹 기본 목록 불변)·영어/한국어 메뉴·끔 복귀 첫 프레임·크기 한도/큰 출력·큰 해상도 변환/파일/창 거래/후보 판정·제품 고해상도12개·자동 확대·재시작. [결선](docs/elecpj-adaptive-output-2081-20261212.md) · [메뉴](docs/elecpj-upscale-menus-2091-20261212.md) |
| E2110~E2151 | FSR 1.0(EL-6a1b): AMD 헤더 WebGL2 컴파일·C++ 출력 기준·합성 입력 픽셀 대조 최대 오차7·독립 EASU/RCAS·배포 고지·메뉴 1080p/1440p/4K·제품 연결·배포판 시작 크기 수정·강제 배율과 크기 반올림 보정·1-1 대기 표시 호출·실제 메뉴4K C++ 대조와 gather 오프셋/EASU 단계 조사. [픽셀 기준](docs/elecpj-fsr-webgl-pixels-2115-20261212.md) · [제품](docs/elecpj-fsr-product-2123-20261212.md) |
| E2131~E2134 | Electron 싱글 승리·진행 저장(EL-SPV-1): 1-1 검사 전용 아군 AI의 원래 자금·이름·동맹·기술 보존(E2131)·개발 실행 자연 승리/완료 파일/별도 프로세스 재시작/1-2 브리핑(E2132)·새 Windows x64 ZIP 같은 확인(E2134). [시작](docs/elecpj-ally-campaign-start-2131-20261212.md) · [개발](docs/elecpj-ally-campaign-victory-2132-20261212.md) |
| E2152~E2173 | 10차 Edit·UCM·LAN 버그(EL-10): NB07 새 맵 이름 중복·NB08 User Made Campaign 열거/IPC/Tell/제품 목록·NB24 긴 제목79바이트·NB14 멀티 요새 편집 차단·NB33 아이스 타워 섬 삭제 수정·NB31 LAN 해상도 변경 해당 없음 판정과 두 창 확인. [UCM](docs/elecpj-user-campaign-product-2159-20261212.md) · [NB14](docs/elecpj-editor-multiplayer-guard-2164-20261212.md) |
| E2175~E2187 | 보안·문서·배포: 권한 출처·CSP·탐색/새 창·외부 접속 감사(EL-12a~c, 상위는 E2180에서 최종 재감사로 재개방), 실행 파일·도구 사용법·앱 내부 기술 도움말(TechnicalHelp 두 행 adapt)·대응표 출처 문구 복구(EL-13), Linux x64·ARM64 ZIP 스크립트와 x64 WSLg 실행(EL-11c1). [CSP](docs/elecpj-content-security-policy-2177-20261212.md) · [외부 접속](docs/elecpj-external-access-2179-20261212.md) |
| E2052~E2189 정기 단위 | 회귀만 기록한 단위(단위 문서 없음): Electron29회(E2052~E2188; E2186 첫 실행3,329/3,330 실패 → E2187 수정), 웹 Node26 21회(E2055~E2189), Node22 10회(E2059~E2184). 번호 목록은 보관본 2절에 있고 E2079(사용자 지시 기록)는 주기 횟수에서 뺐다. |
| E2190~E2195 | FSR·저장 계층·C++ 전체 장면 수집: FSR 대응표 두 행 판정(EL-6a4), SID 소진 dump/Tell의 CD 10.72 전용 판정, FSR CPU 단정도 상수·RCAS 화면 밖0 표본 복원으로 실제 메뉴 AMD RGB 오차0, C++ 검사 실행본의 실제 세 창 전체 장면·Native 패킷505건/LoginBegin seed, 저장 계층 두 행 adapt와 C++ checkpoint 교차39건(EL-9e2 마감). [FSR 경계](docs/elecpj-fsr-cpu-border-2192-20261213.md) · [C++ 장면](docs/elecpj-cpp-three-scene-capture-2193-20261213.md) |
| E2196~E2240 | 같은 입력 C++↔JS LAN 시작 재생(옛 i3a2d2 b8): 동일 실행 입력 검증·메타 미배정13행 배정(E2197)·시각 테이프/프레임 경계·Runtime 원점/첫 Capture/제목·메뉴·첫 입력/세 Client 시각 결속·Multiplayer/Fort 입력·LAN 준비/대기실/Connect63/Host70·Native HTML 공장·실제 IO·Winsock 관측·채널 시계/부팅 설정/CRT/첫 Ready/TYPE 기술 비트/집합 지연·State 할당과 세 Ready·여섯 전체 Session 무시0/차이0. 공유 웹 소스 교정은 E2200·E2204~E2206·E2210~E2212·E2232~E2237·E2240(번들 같은 커밋). [입력](docs/elecpj-correlated-lan-input-2196-20261213.md) · [시각 테이프](docs/elecpj-lan-clock-tape-2198-20261213.md) |
| E2241~E2248 | 전체 슬롯 원인 판정과 덤프 밖 전역(옛 b9): 서버 +4/+6 링크·간헐천 프레임/거주 구역 +42·같은 Client 예측 지형 변화·Client 간 예측 그림 선택·시간 수신/보정(추가 시계 이식 결함 없음), 지형/SP 관측 도구·같은 실행 원자적 관측·시작3관측 접두와 중지 인계. [링크](docs/elecpj-server-link-causes-2241-20261214.md) · [시계](docs/elecpj-clock-flow-2245-20261214.md) |
| E2249~E2269 | 덤프 밖 장기 전역 대조(옛 b9c3·b9c3d): 별도 C++ 전투 프레임 호출자/기한, 번개 효과의 OS 벽시각 두 번 조회를 고정 프레임 벽시각으로 수정(E2252), 최초 SP 할당 입력과 물리 차이 분류, Native 애시드 TYPE·비행체 전역·Gump TYPE·원격 수입 헤더·거주 사건 소유자 결선 수정, 장기 전역 범위 목록, GameAux 103필드·다섯 배열·송신 헤더/버퍼·별도 소유자의 같은 입력 재생 차이0, Native Regular 지정21VT 분배·pin9범위 반납(중단 인계 `db2b36f25`). 정기 회귀는 E번호 없는 회귀 기록 커밋15건. [번개](docs/elecpj-thunder-frame-clock-2252-20261214.md) · [SP](docs/elecpj-sp-allocation-replay-2255-20261214.md) |
| E2270 | 사용자 지정 EL-11 선착수: 맥 `package-mac-arm64.sh`·`tools/package-mac.sh`(맥 표시 버전11.01·번들 버전/아이콘/arm64 검증)와 Linux ZIP `run-netstorm.sh` 이름공간 제한 안내, elecpj README 맥·Linux 안내. Windows 대역 검사까지이며 macOS·제한 Linux 실행은 전이다. [근거](docs/elecpj-deploy-scripts-2270-20261214.md) |
| E2271~E2289 | 별도 Session 사건·수입·기록(옛 d2a3c2c2c): 원격 수입 최초 할당 입력 경계·헤더 복사 순서, 건설 기록 재생 장기 TYPE·바이트 판독·Kernel/Form 프로세스·현재 Player 부착·고정 기록 파일 IPC·Ctrl+F7 제품 입력, 실제 1-1 창에서 드러난 Native 단독 Runtime pin 누락 수정(E2279), C++ 수입 할당 관측 장치·fixture 보존, Session 사건 관측·실제 수집·같은 입력 재생 일치(E2285~E2287), 사용자 중지 전 회귀(E2288)·덱 외관 제보 분석과 dotnetpj 결함 정정(E2289, 0.12). 커밋 -169~-197은 제목에 E번호가 없다. [Runtime pin](docs/elecpj-native-solo-runtime-pin-2279-20261214.md) · [입력·실제 창](docs/elecpj-build-replay-product-2280-20261214.md) |
| E2290~E2320 | 원격 수입·건설 기록(옛 d2a3c2c2c2·c3): 건설 기록 파일 수명·실제 완성·같은 기록 C++ 경로·전체 차이 원인 판정과 웹 대응표 두 행 메모(E2292~E2297), 원격 수입 실제 수집기·C++ 송신 선행 결함 재현(E2291·E2299)·CP1467 현재 송신 반영(E2301)·CP1468 현재 도착 권한 반영과 실제 c2a 수집·fixture56파일(E2303), 같은 입력 JS 재생 EL-9-01(화면 입력·수입 할당 장치·시작 접두·사제 메뉴·비용 표시 프레임 시각·Native 경로 송신 버퍼와 신전 완성·골렘 생산/배치·첫 다리·골렘 이동, E2305~E2320). 정기 회귀: Electron E2293(재접속 SP 수신 비교 경계 교정 포함)·E2298·E2304·E2308·E2313·E2319, 웹 Node26 E2290·E2295·E2302·E2309·E2316, Node22 E2300·E2314(E2290·E2295·E2298·E2300·E2302는 단위 문서 없음). [c3c2](docs/elecpj-build-replay-context-2297-20261215.md) · [CP1467 반영](docs/elecpj-current-carrier-sender-2301-20261215.md) |
| E2321~E2334 | 원격 수입 같은 입력 재생 완료(EL-9-01: 두 번째·세 번째 다리·이동·자연 수입 remote6440까지20,384작업, Native 내용물·HP/보상·공통 삭제의 장기 소유자 수정, E2321·E2323), LAN 10행 판정과 Players 표시 누락 분리(EL-9-37·42, E2325), Gameplay22필드·배열 관측/수집(E2326·E2328), CP1470·1471 반영(E2331·E2332), Gameplay 하위 owner 관측기(E2333), 사용자 요청 중지 전 회귀(E2334). [수입 재생](docs/elecpj-native-content-income-2323-20261215.md) · [10행](docs/elecpj-lan-delta-audit-2325-20261215.md) · [CP1470](docs/elecpj-motion-current-authority-2331-20261215.md) · [CP1471](docs/elecpj-priest-current-modes-2332-20261215.md) |
| E2335~E2401 | 덤프 밖 전역의 독립 관측·같은 응답 수집·같은 시점 재생 결선: Gameplay 하위 owner(E2335·E2337), 표면 TYPE·풀/해시/spot(E2338~E2344), LocalState·Registry(E2346~E2361, 미등록 노드 물리는 미해결로 분리), 정적 SID 목록·섬(E2362·E2365·E2368·E2370), 청크 지도(E2387·E2391·E2392·E2395), 실제 C++ 세 참가자 수집(E2373·E2374 표면 목록, E2396 청크), 관측 교정(E2367 결합 부작용·E2375 boolean·E2401 청크 방향), C++ 로비 지도 영역 관측(E2385)과 Fort HUD 초기 도킹 순서 수정(E2390), 사용자 요청 Linux 검증 EL-11-03~05와 Wayland 시작 수정(E2351). [표면 목록 수집](docs/elecpj-surface-lists-live-2374-20261215.md) · [Registry 재생](docs/elecpj-registry-replay-2361-20261215.md) · [청크 수집](docs/elecpj-chunk-map-live-2396-20261215.md) · [Fort HUD](docs/elecpj-fort-hud-order-2390-20261215.md) · [Linux](docs/elecpj-linux-verification-2351-20261215.md) |
| E2377~E2404 | Client 장기 설정·UI 전역(공유 웹 소스): 메뉴 설정 LocalState 동기화(E2377), 고정 BYTE 설정 문자열(E2379)·테스트 전투 주소(E2380), 시간 감시 설정(E2382)·프레임/채팅(E2404), Chat 최초 초기화(E2397), 주변음 장기 상태(E2403). [메뉴 설정](docs/webpj-client-menu-options-2377-20261215.md) · [Chat](docs/webpj-chat-startup-2397-20261215.md) · [시간 감시](docs/webpj-monitor-frame-2404-20261216.md) |
| E2406~E2424 | 건설 기록 CRT 서식·파일·교체/preload·Client 기록기 수명·전투/메뉴 Ctrl+F6 입력·실제 창 도구(E2406·E2409·E2411·E2412·E2414·E2417·E2419, 특수 권한·레이블은 합성), WebGL2 미지원 별도 프로세스 시작(EL-6-06, E2407), E2396 Gump 보고 원문 보존(E2418), NSInfo 할당 경계·루트 입력·다중 줄 줄바꿈(E2421·E2423·E2424, 실제 HUD 결선 전). [CRT 서식](docs/elecpj-build-record-format-2406-20261216.md) · [기록기](docs/elecpj-build-recorder-owner-2412-20261216.md) · [WebGL2](docs/elecpj-webgl-unavailable-2407-20261216.md) · [Gump 보고](docs/elecpj-gump-report-2418-20261216.md) · [NSInfo 할당](docs/elecpj-ns-info-allocations-2421-20261216.md) |
| E2321~E2425 정기 단위 | 회귀만 기록한 단위(E2334만 단위 문서): Electron20회(E2324·E2329·E2334·E2339·E2345·E2350·E2354·E2360·E2366·E2372·E2376·E2381·E2389·E2394·E2400·E2405·E2410·E2416·E2420·E2425; E2388 혼합 소스 중단), 웹 Node26 15회(E2322·E2330·E2336·E2343·E2349·E2357·E2363·E2371·E2378·E2386·E2393·E2402·E2408·E2415·E2422), Node22 7회(E2327·E2341·E2355·E2369·E2384·E2399·E2413; E2383·E2398 첫 실행 실패와 자료 목록·시험 준비 교정). 형식 교정 E2364·`4a05c8edd`와 일시 중지 인계 `aa8eaa5d2`는 주기에서 뺐다. |

## 3. webpj 남은 작업과 실행 순서

### 3.0 개발 방식

Tutorial1 하나를 Load→Start→표시→입력→진행까지 먼저 확인하고 전체 34경로로 넓혔다. cpppj 클래스 단위로 기존 시험을 옮기고 원본 x86 fixture를 직접 읽는다. 플랫폼 경계는 대응표의 `adapt`로 판정한다. 생성 표는 생성 도구의 `--check`로 대조한다.

### 3.1 단계별 항목 목록

단계 안에서 선행 조건을 따라 위에서부터 진행한다. 막힌 사유를 기록하고 다음 항목으로 간다. 여러 독립 작업을 묶은 항목은 `- [ ]` 세부 단위로 나누고 세부마다 완료 기준을 적는다(세부 단위는 머리 수에 넣지 않는다).

**완료한 단계(머리 수에 포함).** 항목별 완료 체크와 근거 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.1절과 그 앞 보관본([E1329](LEFT_JOBS.webpj.old.md#archive-webpj-20261124-through-wb04-e1329)·[E1336](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336)·[E1288](LEFT_JOBS.webpj.old.md#archive-webpj-20261123-through-wb04-e1288)·[E1166](LEFT_JOBS.webpj.old.md#archive-webpj-20261121-through-wb04-e1166)·[E801](LEFT_JOBS.webpj.old.md#archive-webpj-20261118-through-wb04-e801))에 있다.

| 단계 | 체크 | 닫은 내용 | 대표 근거 |
| --- | --- | --- | --- |
| 4-D Session 조립·Tutorial1 Load/Start | 85/85 | 4D-1~4D-10(외곽·Load·Login·전송·카메라/프레임·수명·GameWorld·ClientMain·RawSurface·Native 분기·덤프/오라클·L2 판정 E1283), 4D-4b Tutorial 자동 검사 허용 범위(E1304~E1346) | [고정 시각](docs/webpj-fixed-time-mode-20261123.md) · [Tutorial6](docs/webpj-l3-tutorial6-crossbow-build-20261126.md) |
| 5-A 렌더러·Draw | 46/46 | 미션 화면 출력 순서·Kencloud(E1298), 파편·건물·골렘 캡처와 EvilRay·연소·섬 투하(E1316) | [Kencloud](docs/webpj-menu-kencloud-20261124.md) · [섬 투하](docs/webpj-drop-island-session-20261124.md) |
| 5-B 카메라·HUD·미니맵 | 13/13 | UberHud(E1255)·미니맵(E1248)·생산 컨트롤(E1257)·커서와 가장자리 스크롤 L3(E1366) | [가장자리 스크롤](docs/webpj-l3-campaign-edge-scroll-20261126.md) |
| 5-C 화면 허브·미션 진입 | 6/6 | Uber 허브·미션 진입·허브 fixture·타이틀 상태·메뉴 컨트롤(E1325)·M2/L4a(E1323) | [메뉴 컨트롤](docs/webpj-menu-controls-close-20261123.md) |
| 6 입력·게임 메뉴·경제·건설 | 10/10 | 입력 본체·게임 메뉴·공장/지식·객체 우클릭·방향키·ESC 한국어·건설/생산/경제·M3/L3·사제/운반/경로(E1367) | [L3](docs/webpj-l3-tutorial1-20261123.md) |
| 7 전투·의식·AI | 7/7 | 파괴·주문 효과·의식·AI 잔여·전용 시험·주문/포획·전투 바인딩(E1385)·AI 세션 결선(E1370) | [전투 바인딩](docs/webpj-construction-memory-input-20261127.md) · [AI](docs/webpj-campaign-ai-telemetry-20261126.md) |

#### 8 미션 수명·안내·대본·소리·채팅·도움말 (8/9)

완료한 체크: 대본·대화창(E1263)·소리 본체(E1261)·음악(E1258)·글자·설정·그림(E1261)·적응 fixture(E1263)·도움말·Tell(E1197~E1240)·동영상(E1202 웹 제외)·미션 수명(E1085~E1161). 실제 청취 판정은 사용자 확인 범위이다.

- [ ] **M4**<a id="wb-m4"></a> — 일반 31 + 데모 3경로의 진입·진행·저장과 한국어 미션 문구를 확인한다. 자연 완주는 1절의 사용자 확인 범위다.
  - 완료: 31개 미션 연속 시작(E1121·E1157), 장시간 진행과 서비스 연결(E1122~E1124·E1158), 데모 진행·재시작(E1125), 시계 정지 누수(E1132~E1133), 몽키 시험(E1128·E1134·E1165), 승패 뒤 흐름과 진행 저장·다음 미션 해제(E1152·E1161), 한국어31미션 첫 안내 줄폭(E1430). [모든 미션 시작](docs/webpj-all-missions-start-20261120.md) · [승패 흐름](docs/webpj-mission-outcome-flow-20261121.md)
  - 완료(자연 승패·저장): 자동 승리·저장 1-1·1-2·1-5(E1394·E1369·E1371)·스커미시(E1439), 사용자 실제 완주 캠페인1-1~1-6·2-1~2-5·3-1·3-3·3-4(2026-11-29~12-07 보고; 재실행 후 저장·오라클 대조 결과는 없고 1-3/1-4 자동 미승리 관측은 보존), 사제 훈련 ‘비밀’ 제외8개 자연 완주(2026-12-01)와 1·2단계 성공 기록 보완(E1505), 한국어 자동 점검(E1430·E1462·E1485). [보고](docs/webpj-manual-play-results-20261201.md) · [자동 관찰](docs/webpj-supported-autoplay-pause-20261129.md) · [사제 훈련](docs/webpj-priest-training-progress-20261201.md)
  - [ ] **M4-01 Tutorial2·3 후반** [사용자] — E1883이 고정 시각 L3 재생을 Tutorial2 4900·Tutorial3 3000프레임까지로 줄여 Tutorial2 4920 이후 회수·5400 승리와 Tutorial3 3150 이후 적 섬 무기 배치·공격·포획·승리·Tutorial4 해제를 넘겼다([범위표](docs/webpj-l3-tutorial-policy-1883-20261210.md)). 완료 기준: 두 미션의 완료 창·다음 미션 해제 기록. UV-1.
  - [ ] **M4-02 Tutorial4~6 후반** [사용자] — Tutorial4 E1·Tutorial5 D·Tutorial6 E 이후의 공격·포획·희생·승리(E1884 Tutorial6 L3는 건설6100·생산5600까지). 완료 기준: 세 미션의 완료 창·다음 미션 해제 기록. UV-1.
  - [ ] **M4-03 캠페인3-2·3-5** [사용자] — 완료 기준: 미션별 승패·저장·다음 미션 해제 기록. UV-1.
  - [ ] **M4-04 사제 훈련 마지막 ‘비밀’ 스테이지** [사용자] — 완료 기준: 자연 완주·완료 기록 확인(9개 중 마지막). UV-1.
  - [ ] **M4-05 한국어 중간 안내 실제 화면** [사용자] — 미션 본문 줄 나눔 포함. 완료 기준: 안내별 화면 확인 기록과 지적 반영. UV-1.
  - [ ] **M4-06 한국어 문장·용어 사람 검수** [사용자] — 3.7절 6차. 완료 기준: 지적 목록과 반영 단위 기록. UV-3.

### 3.2 실행 순서와 남은 마일스톤

M1 → 4-D L2 → M2 → M3 → M4 → M5 순으로 진행했다. 9단계(M5)는 원본 시계를 유지하며 [기본 출력·향상 잠금](#web-output-frame-quality), 성능·메모리, 브라우저/GUI Linux와 정적 배포를 검증한다. 숫자 60/120 선택 검증은 2026-11-29 사용자 결정으로 대체했다.

**M5 완료(자동 검증 범위):** 네 브라우저 하위 경로 배포·새로고침·캐시(E945·E1395·E1394), Linux GUI 세 화면비·저장·모드(E1397·E1402·E1468·E1484), 시계·메모리(E1403·E1404·E1435), 와이드 승리·화면비 복귀·성능 52.6~54.9FPS·고DPI·1280 논리 상한(E1443·E1449~E1462·E1488). 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 3.2절.

<a id="wb-m5"></a>

**M5 남음(물리 환경·사람 확인):**
- [ ] **M5-01 물리 주사율별 기본 표시** (M5-a) [장치] — 실제 60/120Hz 등 모니터에서 기본 모드의 표시·게임/음향 속도를 측정하고 향상이 잠겨 있는지 확인한다. 완료 기준: 물리 표시 환경의 측정 기록(원격 32Hz·headless·Xvfb 결과로 대체하지 않음, E1460). UV-4.
- [ ] **M5-02 물리 모니터 이동·OS 배율 변경** (M5-b) [장치] — 완료 기준: 사용자 확인 기록(E1461·E1462는 브라우저 배율 변경까지). UV-4.
- [ ] **M5-03 와이드 전투 육안** (M5-c1) [사용자] — 모든 교전의 16:9 표시. 완료 기준: 사용자 확인 기록. UV-4.
- [ ] **M5-04 효과음·음악·위치음향 청취** (M5-c2) [사용자] — 완료 기준: 사용자 확인 기록. UV-4.
- 보존한 한계: E1468 반복 debug 탐색의 60초 실패 2건은 원인 미확정 관측 한계로 남긴다.

### 3.3 cpppj 오라클 사용법

- **같은 조건.** 자료 해시·언어·화면 크기·옵션·시드·프레임과 입력을 맞춘다. 기준선 실행 파일은 0.4절의 별도 빌드를 쓴다. 독립 `NETSTORM_USER_DATA`와 `--mute-audio`로 소리 장치 상태를 보존한다.
- **수집·비교.** `tools/cpp-oracle.mjs` 시나리오에서 `--ui-script`의 `snapshot`·`report`·`session-dump`를 수집하고 `tools/screen-compare.mjs`로 논리 화면을 비교한다. 웹은 고정 시각 모드(`?fixed=25`, `stepFixedFrames`)로 같은 프레임을 만든다. L2는 `e2e/fixed-time.spec.js`, L3는 `e2e/l3-*.spec.js`와 공통 틀 `e2e/l3-common.js`·`tools/l3-collect.mjs`이며 웹 입력은 클릭 N+1·키 N−1 프레임에 넣는다. [오라클 비교](docs/webpj-cpp-oracle-20261107.md) · [덤프·고정 시각](docs/exe/cpp-session-state-dump-20261109.md) · [난수 추적](docs/webpj-state-install-rng-20261123.md)
- **실행·추적.** 창을 띄우는 수집은 AGENTS.md의 확인과 호스트 예외를 적용한다. 결과·cpppj 커밋·EXE SHA-256·명령줄을 manifest에 남긴다.

과거 M1 원래크기 비교에는 `screen-compare.mjs --historical-title-size`를 명시한다(E1544). 기본 headless/제품은 E1541 높이 확대를 유지하며 과거 그림의 일치를 현행 확대 메뉴 전체 동일성으로 세지 않는다. [사용법·검증](docs/webpj-historical-menu-oracle-20261202.md)

### 3.4 cpppj 현황과 기준선 관계

cpppj는 제품1471·최신 ZIP1431(제품1428)이고 웹 기준선은 제품1313 `225553df`다. 전역 기준선/오라클은 유지하며 행별 base로 판정한다(3.6절). [공통 인계](LEFT_JOBS.md)

- **기준선 뒤 CP 변경 판정은 모두 소비했다(웹·Electron):** CP1467·1468·1470·1471 현재 운반체 송신·도착 권한과 사제 이동 현재 권한·모드(3.6절, E2301·E2303·E2331·E2332) · CP1464~1465 생산 덱 최소2열(1465 `InventoryGridNode.minimumTwoColumns`; 웹 두 행 E2056, Electron [EL-DECKCOL-1](#wb-el-deck-columns) E2057~E2062) · CP1450~1456 길게 누르기 CP-LPRC-1~4와 `RawCampaignSession::ObjectBaseName` 결선 교정(판정 필요9행은 E1907·E1909·E1910·E2011에서 소비, 메타맵 EL-LPRC-2-01·EL-9-28은 메타 입력 EL-9-24 뒤; CP1451은 `prepare-assets`로 번역 사본4개·manifest만 갱신) · CP1458~1462 사용자 제보 대응([0.11](#user-reports-20261210), 1458·1459는 `cpppj/src` 변경 없음) · CP1448 Surrounded 영역 읽기 관문(E1774, `RawFortWorldLoad.cpp` base `36f16c42a`) · CP1446~1447 UDP 첫 bind 공유·strict compact 지연·메타 삭제(E1731, 실제 교차 접속은 EL-9-38·39). 항목별 원문은 [E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 3.4절. [생산 덱](docs/production-deck-columns-20261212.md) · [길게 누르기](docs/long-press-right-click-20261206.md) · [제보](docs/user-reports-sendall-ai-energy-20261210.md) · [CP1448](docs/exe/cpp-surrounded-territory-reader-1448-20261206.md) · [CP1447](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- CP1433~1444의 사제 훈련 완료 키·타이틀 높이/RGB·Edit 첫 이관 로딩·아크 스파이어 예외와 앞선 모딩/언어/출력 판정의 경과는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.4·3.6절에 있다. LAN 모딩/복구 변경은 Electron EL-9의 입력으로 남긴다.

### 3.5 사용자 확인과 결정 대기

<a id="wb-user-checks"></a>

**남은 사용자 확인.** 자동 검사 결과로 완료 처리하지 않는다.
- **자연 완주·실제 사제 포획/희생·공격·승리:** 3.1절 M4 하위 체크를 따른다. 단순 진입/첫 안내는 모든 캠페인에 허용한다.
- **미션 문장:** 한국어는 cpppj K1~K5 확정본이 기본이며 사람 확인은 M4-05·M4-06, 독일어·프랑스어·스페인어는 3.9절이 맡는다.
- **와이드·물리 표시·청취:** M5-01~04(3.2절). WebMCP는 E1372에서 Document API 지원 Chromium156의 실제 입력·캡처·소리 포함 녹화까지 완료했다([사용법](docs/webpj-webmcp-20261126.md)).
- [ ] **WB-UC-01 도움말·안내 마나 아이콘(E1336) 육안 대조** [사용자] — 완료 기준: 원본 F1·정보 패널과 웹 화면의 비교 결과가 기록된다. UV-1.
- [ ] **WB-UC-02 시작 화면 안정화(E1300·E1308)의 배포본 처음 방문** [사용자] — 완료 기준: 배포 주소 첫 방문의 확인 기록이 있다. UV-1.

**유지되는 사용자 결정.** 채팅 로그는 앱 수명 동안 유지하고 DestroyPatch 진단 뒤 계속한다. 일반 프레임 예외는 기록 후 다음 프레임으로 진행하며, 검사 helper는 실제 Session AI를 활성화한다. 16:10 논리 상한1280×800·글자 보통체/고정 격자·출력 기본/향상 잠금·6개 언어를 유지한다. 메인 메뉴 타이틀은 원래 비율로 화면 높이에 맞춰 중앙에 그리고 시작 화면도 같은 배경을 쓴다([E1541](docs/main-menu-full-height-20261201.md)). Electron의 즉시 해상도 적용·MCP 대안 등은7.5절을 따른다. 예전 자동 플레이 제한/관측은 [보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.5절에 남기고, 후속 자동 검증 허용 범위는0.1의 최신 지시(캠페인1-1~1-5·스커미시)를 적용한다.

**결정 완료 — webpj 글꼴 문구는 현행 유지(AGENTS `309ffd034`, 2026-12-02 사용자 결정).** 공통 글꼴 줄이 ‘webpj, elecpj는 woff2 파일이 없는 글꼴은 Google Fonts CDN’에서 ‘webpj는 Google Fonts CDN을 대신 이용, elecpj는 fonts의 웹폰트’로 바뀌었다. 현재 webpj는 갈무리11 woff2(일반·굵은)를 공개 데이터 `www/data/fonts`에서 제공하고 일본어 Noto Sans JP만 CDN(`www/assets/japanese-asset-config.js`)을 쓴다. 2026-12-02 사용자 결정으로 이 현행(갈무리11 woff2 직접 제공·일본어 CDN)을 유지하며 변경 단위를 열지 않는다.

<a id="cpp-delta"></a>

CP1444 아크 스파이어0×0 중심 예외는 E1611에서 공유 코어에 반영했다. 웹/Electron은 적용 완료이며 DN은 현행 DN 인계의 후속 확인을 따른다. [근거](docs/arc-spire-zero-footprint-20261202.md)

### 3.6 cpppj 변경 재반영

- **CP1467·1468·1470·1471 웹②·EL② 완료(E2301·E2303·E2331·E2332):** 현재 운반체 송신(`RawCampaignSession`)·도착 권한(`RawCampaignSession`·`RawCarrierArrival`, 실제 수입 c2a 수집)·사제 이동/경로 정리의 현재 권한(`RawPriestHalt`·`RawPriestArrival`·`RawPathCleanup`·Session)·현재 모드와 두 운반체 TYPE(Session·Halt·Priest3행)을 같은 owner에 연결하고 cpp+h 전체 diff를 대조해 base를 올렸다. 현재 base는 `RawCampaignSession`·`RawPriestHalt`·`RawPriestArrival` `c13ecf66b`, `RawPathCleanup` `bca1adb10`, `RawCarrierArrival` `db18ae19b`이며 판정 필요0행이다. 검사 수치는 단위 문서와 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 3.6절. [CP1467](docs/elecpj-current-carrier-sender-2301-20261215.md) · [CP1468](docs/elecpj-carrier-arrival-authority-2303-20261215.md) · [CP1470](docs/elecpj-motion-current-authority-2331-20261215.md) · [CP1471](docs/elecpj-priest-current-modes-2332-20261215.md)

- **E1878 에너지 변경 판정 보완:** CP1460(`c079c3601`) 저장 후보는 E1876 이식을 재대조해 `RawAiDropActions` 행 base를 보완했다. CP1461(`bd0661f36`) 수집자 본섬 공급 검사는 이번 공유 구현과 함께 `RawAiCollectors` 행 base를 올렸다(각 웹②·EL②). `RawCampaignSession`의 두 에너지 결선도 ②로 기록했고, 해당 행 base는 CP1456 판정과 함께 E2011에서 `bd0661f36`으로 올렸다. CP1462 MOD 공개 SP는 WB-MODSP-1(E1880)에서 공유 호스트 사본(`www/modding/mod-game-host.js`)으로 반영·검증했다(CPP `ClientMods.cpp`·새 `ModStormPower.h`는 대응표 밖). CP1458·1459는 `cpppj/src` 변경이 없다.

- 완료: **WB/EL-CP1456-1 메타 객체 기본 이름 결선(E2011).** CP1456 실제 TCP 메타맵 챌린지 링 우클릭 종료와 같은 웹 공유 관문(`raw-campaign-session-ai-actions.js::objectBaseName`의 `owner.objectNames`)을 WB-CP1456-1a가 고쳐, 같은 Session의 실제 풀·현재 TYPE/언어/번역/설정 치환으로 기본 이름을 조회한다(79바이트 허용·80바이트 거절, Node26·22 각17/17). `RawCampaignSession.cpp` 행은 웹②·EL② base `bd0661f36`이다. 실제 Electron 메타 우클릭은 7.4절 EL-9-28(옛 EL-CP1456-1b, EV-4)이다. 체크 원문은 [E2195 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261213-through-wb04-e2195) 3.6절. [CP 수정·검증](docs/exe/cpp-long-press-meta-1456-20261207.md) · [E2011](docs/webpj-meta-object-base-name-2011-20261212.md)

대응표 검사에서 행 base 이후 변경을 확인한다. ① 웹 영향 없음, ② 웹 재반영, ③ 해당 소비 단계에서 처리로 판정하고, 근거를 대응표와 단위 문서에 기록한다. **elecpj 신설 뒤로는 같은 행에 elecpj 판정을 따로 남긴다**: 웹에서 ①인 LAN·Edit 변경도 elecpj에는 반영 대상일 수 있으므로, elecpj 판정은 해당 EL 단계(LAN은 EL-9, Edit은 EL-8)의 단위 문서에 적는다.
- **2026-12-16 E2425 뒤 정리 재검사(오류0):** 웹1,160행·port275/session732·partial/todo0·오류0(`port-map` exit0), 판정 필요0행이다. E2320 뒤 `cpppj/src` 변경은 CP1470 `bca1adb10`(`RawCampaignSession.cpp`, `RawPathCleanup`·`RawPriestArrival`·`RawPriestHalt` cpp+h)과 CP1471 `c13ecf66b`(`RawCampaignSession.cpp`, `RawPriestArrival`·`RawPriestHalt` cpp+h)뿐이며 위 줄(E2331·E2332)에서 웹②·EL② base를 올려 남은 반영이 없다(두 커밋이 함께 고친 `elecpj/tools/carrier-request-probe.cpp`는 관측 도구). 제외 분류 ① 자동5행(`EditorMapCatalogFiles`·`SoloMapCatalog`·`RawPacketDelay`·`RawRootLoginReply`·`ClientMetaPointerInput`)과 대응표 밖51파일은 같고 `cpppj/src/app/main.cpp`·`CMakeLists.txt`는 대응표 대상 밖이다. 웹 소스는 E2321~E2425 가운데13커밋이 바꿨고(새 모듈 없음, 0.1절) 모두 번들을 같은 커밋에 넣었다(마지막 E2424 `fb3a552fd`, 6,152,291바이트). Electron228행은 원천과 일치하며(`npm --prefix elecpj run port-map` exit0, 상태 변동 없음) E2421·E2423의 NSInfo 부품은 시험에서만 호출되어 해당 todo 행을 바꾸지 않았다. Electron 도구는 base 신선도를 검사하지 않으므로 새 CPP 변경은 이렇게 따로 감사한다(FSR 두 행은 E2190 EL-6a4, 저장 두 행은 E2195 EL-9e2d에서 판정). E2320 이전 시점 재검사 원문은 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)·[E2320 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320) 3.6절과 그 앞 날짜별 보관본에 있다.
- **이전 재검사:** E1819 단위(웹7행·Electron Storage1행 근거 추가)와 2026-12-06 E1816 뒤 정리(CP1448 E1774 반영)의 전문은 [E1819 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261207-through-wb04-e1819) 3.6절에 있다.
- **CP1447 판정 완료(E1731):** `ClientCampaignTransport` 웹①·EL②(기존 strict compact 보정), `RawCampaignLifetimeBindings` 웹①·EL②(기존 E1215 같은 VT50c9f0 공통 삭제), `RawCampaignSession` 웹②·EL②(공유 상세 진단). 세 행 base를 `798369eb4`로 올렸다. 실제 메타 장면·교차 접속/종료는 EL-9-17~30·EL-9-38·39에 남긴다. [행별 근거](docs/webpj-cpp1447-audit-1731-20261205.md)
- **대응표 밖51파일:** 모드 단독/관리11(CP1462 `ModStormPower.h` 포함)·LAN14·진단8·기존 판정14·메뉴 RGB2·길게 누르기2파일(`LongPressRightClick.cpp`·`.h`, CP1450~1452)이다. LAN14파일(7쌍)은 `ModLanSnapshot`·`ModLanAdmission`·`ModLanBattle`·`LanBattleRoutes`·`LanRecoveryCapsule`·`LanRecoveryStore`·`ClientLanRecovery`이며 EL-9f2에서 7쌍 모두 판정했다(E1700~E1987). 다음 재기준선 전까지 기존 완료율 분모에 섞지 않는다.
- E1511의20행/제외13행, 메뉴/로딩/언어/출력 등의 지난 판정과 E1721 시점 대표 cpp/헤더 base 표기 차이는 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 3.6절과 [기존 근거](docs/webpj-cpp-delta-20261201.md)에 보존했다.

### 3.7 AGENTS 후순위 요구(4~15차)의 웹 처리

elecpj의 차수별 적용(AGENTS elecpj 항목)은 [7.1절](#elecpj)에 있다.

| 차수 | webpj 상태와 남은 일 |
| --- | --- |
| 4 | 논리 화면은 화면비별 최대 1280×720·800·960·1024이고 더 큰 창은 CSS/DPR 확대(E1488, FSR 웹 제외). 카메라·HUD 13/13(E1366)과 WebMCP(E1372) 완료. 와이드 전투 종합 확인은 M5-03·04. [해상도](docs/resolution-policy-1280-20261128.md) |
| 5 | localStorage 설정·진행 저장·오류 대응·Reset All 완료. 실제 승리의 완료값 저장·새로고침·다음 미션 해제(E1394·E1369·E1371)와 사제 훈련 완료 키 보완(E1505) 확인. |
| 6 | 메뉴·Tell·도움말·대본·게임 안 문구·글자 품질·M2 오라클·첫 안내 줄폭·고DPI·전역 누락 점검(E1485)까지 구현. 중간 안내 실제 화면과 사람 검수가 남았다(M4). |
| 7 | 초기화·적재·프레임·이벤트·화면 관찰·오디오 오류를 console에 보고하고 프레임 예외 뒤 계속 진행(E862·E944·E1338). 남은 일 없음. |
| 8·9 | 웹 범위 제외(AA/FSR, Edit 시나리오 편집) → elecpj EL-6·EL-8. |
| 10 | NB 34개 대조(E1455): 웹 수정 7·자료 필요 10·미재현 4·웹 제외 13. 자료 미확정 14건은 사용자 제보/재현 자료 범위, 웹 제외 13건 중 멀티·Edit 관련은 elecpj EL-10. [개별 판정](docs/webpj-known-bugs-scope-audit-20261127.md) |
| 11 | 쉬움/보통/어려움 계산·연결·Options·실제 예약 배율(E1418)·채취 유닛 절반(E1436) 완료, 미션 중 변경 차단(E1487). [난이도](docs/webpj-skirmish-difficulty-20261121.md) |
| 12 | 스커미시 UI·무작위 섬·간헐천·AI 진행·패배·아군 AI 승리(E1439)·Outpost 연결(E1434·E1447·E1448) 완료. [규칙](docs/webpj-skirmish-setup-20261120.md) · [Outpost](docs/webpj-outpost-construction-close-20261127.md) |
| 13 | 6개 언어 구현·브라우저 검증 완료(E1410·E1412·E1504). 모국어 문장 교정은 3.9절 사람 확인. |
| 14 | QuickJS 불필요. webpj가 공통 모드 API 기준 구현이다(아래). |
| 15 | Reset All 확인 창·확정 가드와 모드 저장 키 삭제(E863·E1251·E1480·E1483), JSON 두 행(E1487) 완료. |

<a id="modding-api"></a>

- **14차 모딩 API 기준 구현(2026-11-28 사용자 결정).** WB가 공통 명세를 주도한다. [공통 API v0.1.0](docs/netstorm-common-mod-api-v0-20261128.md)·[이름/한도](shared/modding/v0/contract.json)·[선언 스키마](shared/modding/v0/manifest.schema.json)·[예제](shared/modding/v0/examples/session-observer.nsmod.json). WB 쪽 공개 계약·이름 정렬·모드 로드·관리 화면은 E1471~E1483에서 끝났다([근거](docs/webpj-mod-session-math-20261128.md) · [사용법](docs/webpj-mod-options-20261128.md)). cpppj는 CP-MOD-1~5를 끝냈고([LEFT_JOBS.md 0.10](LEFT_JOBS.md#cpp-modding)), DN은 MOD-1만 완료했다([DN 3.1](LEFT_JOBS.dotnetpj.md#dotnet-modding)). CP1431의 `tools/validate_mod_package.mjs`는 WB `www/modding/mod-package.js`의 `readModPackage`를 직접 import하므로 그 API를 바꿀 때 함께 확인한다. elecpj는 같은 모드 실행기(sandbox iframe·Worker)를 쓰며 Node API를 노출하지 않는다.
- [ ] **WB-MOD 공통 적합성 시험** — 같은 모드 스크립트를 webpj와 dotnetpj·cpppj에서 돌려 결과를 비교한다. 완료 기준: WB 시험 통과와 DN MOD-4·CP-MOD-4 대조 결과 일치.
  - 완료: WB 쪽 — 공통 입력·순수 API(E1471), Chromium/Firefox 격리 5경계(E1478), 실제 Session 사건/장벽과 고정 JS 수학 285벡터(E1480) · CPP–WB 대조 — CP1397·1401·1407 일치, 계약 판정을 남길 차이 없음. [적합성 입력](shared/modding/v0/conformance/README.md)
  - [ ] **WB-MOD-01 DN 결과 수집** [DN 선행] — DN MOD-2~4 구현으로 같은 패키지·정규화 입력의 결과를 낸다(DN 인계 담당, 착수 시점 사용자 결정). 완료 기준: DN 결과가 공통 형식으로 남는다.
  - [ ] **WB-MOD-02 DN–WB 대조** [검증] — 완료 기준: 정규화 출력·RNG·수학 비트가 일치하고, 차이가 있으면 계약 문서에 판정을 남긴다. WV-1.

### 3.8 원본 관측 연결 이월

완료: 입력·장치(E1269)·렌더러·음악(E1263)·채팅 허브(E1169~E1175)·점 명령/HTML(E1192, HTML `$Input=`은 웹 범위 밖). 원문은 [E1336 보관본 3.8절](LEFT_JOBS.webpj.old.md#archive-webpj-20261125-through-wb04-e1336). [원본 fixture 감사](docs/webpj-fixture-audit-20261115.md)

<a id="web-language-expansion"></a>

### 3.9 13차 언어 확장 — WB-LANG-1~4(E1504)

**구현·자동 검증 완료.** 영어·한국어·일본어·독일어·프랑스어·스페인어 6개 언어를 지원하며, CP1392~1394의 원천 조사·공통 확정본을 `webpj/www` 공개 자산으로 썼다. 선택·자동 감지·저장, 메뉴/Tell·도움말·미션·11.01 UI·조건 안내39키, 악센트·합자 등 원본 비트맵 글리프를 확인했다. [웹 결과](docs/webpj-six-languages-20261129.md) · [공통 원천](docs/language-expansion-20261129.md)

- [ ] **WB-L13 신규3개 언어 사람 확인** — 모국어 문장 교정과 중간 안내·자연 플레이 화면. 영어 대체나 CP/DN 검증으로 대신하지 않는다. 완료 기준: 언어별 검수 결과와 지적 반영 단위가 기록된다.
  - [ ] **WB-L13-01 독일어** [사용자] — UV-3.
  - [ ] **WB-L13-02 프랑스어** [사용자] — UV-3.
  - [ ] **WB-L13-03 스페인어** [사용자] — UV-3.

## 4. 남은 차이와 검증 한계

영역별 서술 원문은 [E1505 뒤 정리 전 전문](LEFT_JOBS.webpj.old.md#archive-webpj-20261201-through-wb04-e1505-elecpj) 4절에 있다.

| 영역 | 남은 확인 |
| --- | --- |
| 지도·지형 | 회전2/3의 실제 원본 저장 사례는 자료가 없어 미입증(합성 검사는 별도). [근거](docs/webpj-terrain-residual-audit-20261128.md) |
| edgeFarm·보상/SP | 원격5a·보상 선택 UI는 웹 제외, 청취와 자연 의식/플레이는 사람 확인. [근거](docs/webpj-reward-sp-residual-audit-20261128.md) |
| 메뉴·입력 | 원본 와이드 위치·물리 OS 커서/터치 육안은 사용자 범위. [근거](docs/webpj-menu-help-residual-audit-20261128.md) |
| 도움말·Tell | mana8~11 원본 F1·정보 패널 외관 육안(3.5절). 특수 목록/다열은 웹 제외/한 열 적응 유지. |
| 소리·환경 | 실제 OS 모니터 이동·청취/위치음향과 사용자 문장 검수(M5·M4). |
| Credits | 영어 AI 문구 `OpenAI Codex, ChatGPT and Anthropic Claude Code`와 한국어 문구는 사용자 수정 지시까지 유지. 수정 시 `www/assets/product.js`와 `tests/product.test.mjs`를 함께 갱신한다. |

## 5. 검증과 완료 판정

| 단계 | 판정 |
| --- | --- |
| L1 모듈 | 원본 10.78 x86 fixture와 cpppj 검사로 반환값·슬롯·정수/float/double 비트·부작용·난수 순서를 대조한다. 체크섬 비교와 바이트 비교를 구분한다. |
| L2 시작 상태 | 같은 Fort·언어·옵션·시드 및 Load/Start 시점의 Session 덤프와 논리 화면을 비교한다. |
| L3 입력 진행 | 같은 프레임·입력 단계표의 상태·보고서·화면을 비교한다. 표시 주사율·비동기 자산 로딩과 게임 시계/난수를 분리한다. |
| L4 화면·소리 | L4a는 논리 화면과 cpppj snapshot, L4b는 소리 시점·곡 선택과 MCP 녹화를 비교한다. 전체 외관과 청취는 사용자 확인 범위다. |
| L5 자연 플레이 | 사용자가 자연 승패 → 새 완료값 저장 → 새로고침/재실행 → 다음 미션 해제를 확인한다. |

실제 브라우저·OS·논리/물리 해상도·DPI·음향/저장 환경과 검사 범위를 기록한다. 원본 fixture를 덮어쓰지 않고 미연결 장치, 웹 적응과 누락 fixture를 단위 문서에 남긴다. elecpj도 같은 단계를 쓰며, 게임 코어 동일성은 webpj 판정을 공유하고 elecpj 전용 기능(Edit·LAN·파일 저장)은 cpppj와의 파일·패킷 왕복으로 판정한다.

## 6. 작업 명령과 참고

```powershell
npm --prefix webpj start
npm --prefix webpj test
node webpj/tools/port-map.mjs
node webpj/tools/fixture-manifest.mjs
node webpj/tools/headless.mjs --scenarios webpj/tests/fixtures/cpppj/m1-scenarios.json --out <폴더>
node webpj/tools/screen-compare.mjs --diff <폴더>
npm --prefix webpj run check-assets
npm --prefix webpj run lint
npm --prefix webpj run build
npm --prefix webpj run test:e2e
# elecpj (webpj 의존성 설치가 선행 조건)
npm --prefix elecpj install
npm --prefix elecpj run build
npm --prefix elecpj test
npm --prefix elecpj run lint
npm --prefix elecpj run port-map
npm --prefix elecpj start   # 실제 창 — AGENTS 실행 확인 규칙 대상
npm --prefix elecpj run boundaries
npm --prefix elecpj run test:shell   # 실제 창 검사(test:quit·test:display·tools/smoke-*.mjs도) — 같은 확인 규칙
```

- 개발 서버는 `http://localhost:9803/`이다. `?map=savetheisland&mute&lang=ko&aspect=4:3`는 규칙 없는 개발용 미리보기다.
- 필요한 항목만 `node webpj/tools/fixture-manifest.mjs --write --only <아이디,아이디>`로 갱신한다. 자산 변경 시 `npm --prefix webpj run prepare-assets`를 쓴다.
- Node v22는 HJOW-Athlon의 webpj 폴더에서 `& "C:\Program Files\nodejs22\node.exe" --test "tests/*.test.mjs"`로 순차 실행한다.
- `webpj/node_modules`가 오래되면(예: 2026-11-28 추가된 `ses`·`@stdlib/*`·`@endo/*` 누락) webpj·elecpj 빌드가 모두 실패한다. `npm --prefix webpj install`로 잠금 파일 기준 의존성을 맞춘다(E1506에서 DESKTOP-HJOW 보충).
- [이식 대응표 사용법](docs/webpj-port-map-20261106.md) · [실행 자산](docs/runtime-resources.md) · [형식 목록](docs/formats/README.md) · [공유 명칭](assets/unit-names.korean.json) · [cpppj 소스 지도](cpppj/SOURCE_MAP.md) · [외부 접속 정책](docs/webpj-external-access-20261105.md) · [elecpj README](elecpj/README.md)

<a id="elecpj"></a>

## 7. elecpj — Electron 판 (2026-12-01 신설)

webpj 소스를 공유하고 웹에서 뺀 커스텀 맵(Edit)·LAN 멀티플레이·게임 종료·해상도/전체화면·파일 저장·로그·업스케일링을 더한 데스크톱 판이다. 대상은 Windows(x86-64·ARM64)·리눅스(x86-64·ARM64)·맥(애플실리콘)이다. 요구 사항 원문은 AGENTS.md elecpj 항목(`5920ad91b` 신설, `3d4fe4701`·`29286ba26`·`309ffd034` 보완), 설계 근거·위험·검증은 [elecpj 계획](docs/elecpj-plan-20261201.md), 폴더와 명령은 [elecpj/README.md](elecpj/README.md)에 있다.

### 7.1 AGENTS 요구 요약

- **공유·분리:** webpj 소스를 공유한다. 전용 소스·빌드 산출물은 `elecpj/`에 두고, `webpj/www`에는 elecpj 코드를 두지 않으며 webpj 배포물에 포함하지 않는다. 공유 소스 수정은 양쪽 검사를 모두 통과해야 하고 webpj 동작이 바뀌면 안 된다. Edit·멀티는 cpppj를 분석해 이식한다(디컴파일 불필요).
- **차수별 적용:** 4차 로컬 MCP는 webpj의 WebMCP 방식을 쓰고 electron-mcp-server 사용을 검토한다(`29286ba26`; WebMCP 미지원 시 사용은 사용자 지시로 확정, D-EL-3). 와이드 해상도는 cpppj와 같다. 5·7·9·15차는 cpppj 방식(설정·진행·커스텀 맵·로그 파일 저장, 초기화 후 종료)이고 리눅스·맥은 `$HOME/.netstorm`, Windows는 cpppj와 같은 경로라 같은 파일(options.cfg·커스텀 맵 등)을 cpppj와 같은 형식으로 읽고 쓴다. 8차는 FSR 1.0(WebGL2 등 셰이더 이식) 또는 준하는 업스케일링으로 기본 꺼짐·옵션 선택이며, 해상도 목록은 cpppj와 같다(실질 최대 1280×720·800·960·1024, 1920×1080·2560×1440·3840×2160 선택 시 실질 1280×720을 자동 업스케일). 안티앨리어싱은 후순위. 10차는 멀티·Edit 관련 버그 포함. 14차는 webpj JS 모드 API(QuickJS 없음). 그 밖의 webpj 기능(6·11·12·13차 포함)은 모두 포함.
- **화면·글꼴·아이콘:** “클릭하여 시작” 화면은 유지한다. 글꼴은 CDN 없이 배포판 `fonts`(맥 `Netstorm.app/Contents/Resources/fonts`)만 쓴다(AGENTS `309ffd034` 공통 글꼴 줄도 같은 내용: webpj는 Google Fonts CDN, elecpj는 fonts의 웹폰트, 7.5절 D-EL-4). 원본 실행 파일 아이콘을 favicon으로 탑재한다(`3d4fe4701`).
- **멀티:** TCP/IP 로컬 네트워크만. 로컬 서버(cpppj `R.exe`)도 elecpj 안에 구현해 모든 OS에서 별도 실행 파일 없이 연다. TCP가 어려울 때만 대체 통신(외부 서버 없이 로컬 네트워크, elecpj끼리).
- **보안·외부 접속:** 자동 업데이트·충돌 보고 업로드 등 외부 접속 기능을 쓰지 않고, 렌더러·모드 실행 환경에 Node.js API를 직접 노출하지 않는다. 로컬 서버 접속 외 외부 접속 기능은 문서화한다(공통 규칙, EL-12c).
- **배포:** Windows bat, 리눅스·맥 sh. 매개변수·저장 위치 입력·빈 값 취소·압축 해제 후 실행 규칙은 cpppj/dotnetpj와 같다. 맥 스크립트는 macOS에서 실행하고 공증 없이 ad-hoc 서명. Windows 실행 파일은 `Netstorm.exe`, 아이콘은 원본과 같다. 버전 표기 11.01.
- **실행 확인:** elecpj를 실제 창으로 띄우는 시험은 AGENTS “별도 창이 뜨는 작업” 확인 규칙을 적용한다.
- **공통 규칙(`3d4fe4701`):** 새 코드 주석 규칙, 작업 전 이 문서 읽기, 진행 요약(실행·플레이/동일성), 디컴파일 분석 불필요가 elecpj에도 적용된다.

### 7.2 구조와 공유 원칙(EL-0, E1506)

- `elecpj/main`(메인 프로세스: 창·앱 전용 주소 `netstorm-app://game/`·권한/외부 링크 정책·파일 저장/로그·종료/화면 IPC·Edit 장치, 내장 Root worker/존재 조회·LAN TCP/UDP MessagePort 세션·서버 목록/패킷 기록; Electron 프로필은 사용자 루트의 `ElectronProfile`), `elecpj/preload`(sandbox, `window.netstormHost`의 제한된 info/종료·storage/colorCache/log·display/screenMode·editorCatalog/editorFiles/savedState·rootServers/packetRecord/lan/localRoot·resetAll API 공개), `elecpj/src`(렌더러 진입 `bootstrap-electron.js`가 `webpj/www/netstorm.js`를 import, `platform/`·`host/`·`editor/`·`network/`·`root/` 이식 모듈), `elecpj/app`(index.html·Git 제외 dist), `elecpj/tests`, `elecpj/tools`(대응표 `port-map-seed.mjs`·경계·패키징·실제 창 smoke 도구)와 Windows 배포 bat 둘.
- 번들은 webpj의 webpack·Terser·ESLint 관문·모드 실행기 플러그인을 빌려 써서 webpack 인스턴스를 하나로 맞춘다. elecpj 번들은 Git에 넣지 않는다(D-EL-1).
- **elecpj 이식 대응표 228행:** mp91·edit42·host37·legacy1·root57. E2656 집계는 port120·adapt30·partial33·todo32·skip12·제외1이며 mp는 port39·adapt5·partial30·todo17, edit는 port36·adapt3·partial2·todo1, host는 adapt10·partial1·skip12·todo14, root는 port45·adapt12다. 원천 일치는 `npm --prefix elecpj run port-map`과 `elecpj/tests/port-map.test.mjs`가 검사한다. [E2693](docs/elecpj-meta-port-map-2693-20261217.md).
- **경계 검사:** `webpj/tests/elecpj-separation.test.mjs`(webpj 전체 회귀에 포함)가 `webpj/www`의 elecpj import·require를 막고 webpj 번들 진입·출력을 고정한다.

<a id="elecpj-board"></a>

### 7.3 elecpj 단계 진행판

선행 순서: EL-1 → EL-2 → EL-3·EL-4 → EL-5 → EL-11a·b·e → EL-8 → EL-9 → EL-6 → EL-7 → EL-10 → EL-11c·d → EL-13. EL-12(보안)는 단계마다 함께 확인하고 마지막에 닫는다. 상위 체크는 **7/14**(EL-0~EL-4·EL-7·EL-13 완료, EL-5·EL-6·EL-8·EL-9·EL-10·EL-11·EL-12는 세부 일부 완료)이다. EL-7은 계획 순서보다 앞서 E2021~E2028에, EL-13은 E2182~E2183에 끝났다(맥 ZIP 사용법은 E2270에서 elecpj README에 넣었고 실행 확인은 EL-11-06·07, Linux ARM64 사용법은 EL-11-02에서 실행 확인과 함께 보탠다).

| 단계 | 내용 | 상태 |
| --- | --- | --- |
| EL-0 | 계획·구조·대응표·경계 검사 | **완료(E1506)** |
| EL-1 | 실행 셸 검증(실제 창) | **완료(E1507)** |
| EL-2 | 공유 소스 확장 지점(a 플랫폼 객체·b 저장소 어댑터·c 명시 오류 지점) | **완료(E1508~1510)** |
| EL-3 | 파일 저장(5·15차) | **완료(E1512~1516, a~d)** |
| EL-4 | 로그 파일(7차) | **완료(E1517)** |
| EL-5 | 해상도·전체화면·종료 | 일부(a·b·c1·c2 기본 완료 E1519~1522, a1a 진단 기준선 E1718; 종료 지연 원인 EL-5-01·다중 모니터 EL-5-02 남음) |
| EL-6 | 업스케일링(8차)·안티앨리어싱(후순위) | 일부(옵션·FSR 1.0 제품 연결·고해상도12개·배포 시작·강제 배율 E2080~E2128, 대응표 두 행 판정 E2190, CPU 상수/RCAS 경계 수정으로 실제 메뉴 AMD 오차0 E2192·WebGL2 미지원 별도 프로세스 시작 EL-6-06 E2407 완료; 다른 장면·GPU 픽셀 잔여·연속 성능·다중 모니터·안티앨리어싱 EL-6-01~05·07~09 남음) |
| EL-7 | 4차 MCP(WebMCP, 미지원 시 electron-mcp-server) | **완료(E2021~E2028, WebMCP 미지원 → electron-mcp-server)** |
| EL-8 | Edit(5차 맵 목록·9차 시나리오) | 진행 중(목록·로딩창·편집 Session·저장/cpppj 교차·제품 진입/복귀·객체/섬/지형 편집·Test Battle 왕복·시나리오 UI E1526~E1625, 특별 복귀 EL-8b3a(E1626~E1631·E2012·E2018·E2020), 편집 Client 수명 E1717·결과별 LAN 복구 기록 삭제 E1870, 새 맵 객체 삭제 EL-8b4d E2076, 편집 중 건설·간헐천·주문 저장 EL-8b3b2a E2136~E2144 완료; 원본 동일 장면 직접 대조 EL-8-01·02와 유닛·다리 배치 사용자 확인 EL-8-03·04 남음) |
| EL-9 | LAN 멀티(3차·로컬 서버) | 진행 중(E1632~E2425: 서버·Client 전송/수명·대기실(EL-9c4)·일반 전투 시작·Native 장기 송신과 제품 활성화·LAN 전송(EL-9e1c3)·MOD 전투·저장(EL-9e2, E2195 마감)·복구 모듈·재접속 결정/인계·제품 배선 a~h·Native 건설/Carrier(i3a2a~c)·실제 두 창 Start/전투(EL-9e4a/b·c1~c5g)·실제 두 창 재접속(EL-9e3c2)·복구 자료 C++ 교차(EL-9g2c)·세 Client C++ 부분 대조(E2005~E2075)·C++ 세 창 전체 장면/패킷 수집(E2193~E2194)·같은 입력 JS 재생의 세 역할 전체 Session 일치(E2196~E2240)·Client 간 차이 원인 판정(E2241~E2245)·장기 전역 GameAux/SP/Session 사건 같은 입력 일치와 Native 전역 결선 수정(E2249~E2287)·건설 기록 재생 원인 판정과 원격 수입 실제 수집(E2290~E2303)·NB31 두 창(E2173) 완료, 묶음은2절; 원격 수입 같은 입력 재생 E2323·LAN 10행 판정 E2325 완료, 덤프 밖 전역 관측·수집·재생 결선과 실제 세 참가자 재수집(E2326~E2401)·건설 기록 장치(E2406~E2419)·NSInfo 부품(E2421~E2424) 진행; EL-9-02~36·38~52 남음: 같은 조건 장면 대조(NSInfo 실제 HUD·나머지 전역·다른 시작/자연 Deck/다른 Factory)·재접속 전체 복원·메타 Source/장면·접속 인계·두 창 잔여(주문 자연 획득·다른 PC 이름·Fort 순서)·검색 두 앱 마감·Players 표시·행별 판정·교차 검증·사용자 확인) |
| EL-10 | 10차 멀티·Edit 관련 버그 | 일부(EL-10a Edit·UCM 5건 E2152~E2172·NB31 EL-10b7 E2173 완료, 멀티 7건 EL-10-01~07은 EL-9 뒤) |
| EL-11 | 배포 스크립트·패키징 | 일부(a·b1·b2·e E1523~1525와 Linux x64 c1 E2185 완료; Windows ARM64(EL-11-01)·Linux ARM64(EL-11-02) 실제 실행, Linux 새 ZIP·이름공간 제한·아이콘(EL-11-03~05 E2351 완료, 공백 경로 EL-11-08 남음), 맥(EL-11-06·07) 실행 남음 — c3a·d1 코드는 E2270 사용자 지정 선착수) |
| EL-12 | 보안·CSP·외부 접속 문서 | 일부(EL-0 보안 기본값, E1703 LAN 이름 조회 접속 기록, CSP·탐색/권한·외부 접속 문서 EL-12a~c E2175~E2179 완료; 최종 재감사 EL-12-01(옛 EL-12d) 남음) |
| EL-13 | 문서·사용법 | **완료(E1722·E2182~E2183, README·실행 파일/도구 사용법·기술 도움말)** |

### 7.4 단계별 체크

끝난 세부 체크의 연결·검증 전문은 날짜별 보관본 7.4절(최근 [E2425](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)·[E2320](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320), 전체 목록은 0.1절 [완료 이력 요약](#e951-e1081))에 있고, 각 보관본에는 그때 완료 줄로 옮긴 `[x]` 세부 원문이 있다. **2026-12-15 E2320 뒤 정리부터 체크 목록은 최대 2단계**(상위 `EL-n` → 작업 항목 `EL-n-NN`)이고 그 아래는 설명 bullet 1단계만 둔다. 상위마다 ‘완료(…)’ 요약 줄과 남은 작업 항목을 두며(끝난 세부를 부모의 ‘완료:’ 줄로 모으는 2026-12-08 사용자 결정의 연장), 항목 끝 표지와 묶음 ID(EV·UV)는 [0.13](#verification-bundles), 옛 ID는 [ID 대응표](docs/elecpj-task-id-map-20261215.md)를 따른다. 모듈의 port와 제품 GUI/전투 caller 완료를 구분한다.

- [x] **EL-0 계획·구조(E1506).** 메인 프로세스·preload·렌더러 진입·번들·검사·이식 대응표 210행·webpj 경계 검사. [근거](docs/elecpj-plan-20261201.md)
- [x] **EL-1 실행 셸 검증(E1507).** 실제 창 기동(1a)·로컬 자산/모드(1b)·독립 프로필과 외부 요청0(1c). [근거·한계](docs/elecpj-shell-verification-20261201.md)
- [x] **EL-2 공유 소스 확장 지점(E1508~1510).** 2a `new Netstorm({ platform })` 선언·일본어 로컬 글꼴, 2b 플랫폼 저장소 어댑터, 2c 앱별 호스트 등록소·경계 표지(당시59파일, E1598 이후57, E2237 이후 현재56)/직접 오류29곳·host37행 판정. [2a](docs/elecpj-platform-declaration-20261201.md) · [2b](docs/elecpj-storage-adapter-20261201.md) · [2c](docs/elecpj-host-boundaries-20261201.md) · [기계 목록](elecpj/HOST_BOUNDARIES.json)
- [x] **EL-3 파일 저장(5·15차, E1512~1516).** 3a 사용자 루트·읽기 전용 설치, 3b native `Saves/options.cfg`·Captures, 3c Reset All 후 종료, 3d `Cache/!color.dat`. [3a](docs/elecpj-user-data-root-20261201.md) · [3b](docs/elecpj-native-options-20261201.md) · [3c](docs/elecpj-reset-all-20261201.md) · [3d](docs/elecpj-color-cache-20261201.md)
- [x] **EL-4 로그 파일(E1517).** 사용자 `logs/`의 14자리 UTF-8 파일·최근 활동1024·원인/스택/문맥, renderer 충돌·main 예외 기록 후 종료. [근거](docs/elecpj-error-logging-20261201.md)
- [ ] **EL-5<a id="el-5"></a> 해상도·전체화면·종료.** 완료 기준: 종료·해상도 목록·전체화면 확인과 전체화면 재실행 오류 없음.
  - 완료: EL-5a 종료(E1519, Quit·창/OS 닫기 게이트)·EL-5b 해상도 목록(E1520, CPP 일반7항목 즉시 적용·업스케일12항목은 EL-6)·EL-5a1a 종료 진단 도구/비교 기준선(E1718, 제품 코드 변경 없음)·EL-5c1 전체화면 전환·저장(E1521, 두 Options·Alt+Enter·15초 복구·cpppj 호환 왕복·전체화면 재실행)·EL-5c2 전체화면 입력(E1522, F12 원본 커서·레터박스 밖 모니터 끝 스크롤). [종료](docs/elecpj-quit-20261201.md) · [해상도](docs/elecpj-resolution-20261201.md) · [진단](docs/elecpj-quit-isolation-1718-20261204.md)
  - [ ] **EL-5-01 창 반납 뒤 간헐 종료 지연 원인** (EL-5a1b) [검증] — E1715 첫 개발/E1717 첫 배포의30초 초과와 E1762 배포 peer 약20초 지연의 원인은 미확정이다(E1718~E1721 실제 창·E1992 새 배포 두 차례 약148~182ms 종료0으로 재현 없음). 실제 OS 생존/창 반납·CDP 연결 해제 전후·잔류 자원으로 제품/검사 조건의 원인을 구분한다. 기한 연장·강제 종료·미재현만으로 완료하지 않고 다른 채팅 프로세스를 종료하지 않는다. 완료 기준: 새 지연의 원인 구분 기록(LAN 실물 검증 마감 전 재감사). EV-5. [E1762](docs/elecpj-multiplayer-menu-1762-20261205.md) · [E1992](docs/elecpj-packaged-lan-start-1992-20261212.md)
  - [ ] **EL-5-02 다중 모니터·재실행** (EL-5c3) [장치] — 완료 기준: 다른 모니터/해상도 전환 뒤 종료·재실행 오류 없음(원본 10.78의 전체화면 재실행 오류 재발 없음)과 물리 확인 기록(현재 DISPLAY1 하나). UV-4.
- [ ] **EL-6<a id="el-6"></a> 업스케일링(8차)·안티앨리어싱(후순위).** 완료 기준: FSR 1.0 또는 준하는 방식(WebGL2 표시 경로·EASU/RCAS 이식, 기본 꺼짐, 1920/2560/3840 자동, 미지원 환경 선택 차단)의 옵션·자동 전환·미지원 처리 검사와 화면 확인, 안티앨리어싱 옵션(기본 꺼짐)과 화면 확인.
  - 완료(E2080~E2192·E2407): 대체 확대 장치(EL-6a1a)·FSR 1.0 제품 결선과 C++ 픽셀 기준/대조·배포 시작(EL-6a1b1~b7, E2081~E2125)·옵션/미지원 처리(EL-6a2, E2082~E2091)·업스케일 해상도12개·재시작(EL-6a3a~c, E2095~E2108)·강제125/150/200% 배율(E2127~E2128)·대응표 판정(EL-6a4, E2190; `FsrConstants.cpp` adapt, `GpuPresenter.cpp`는 안티앨리어싱이 남아 partial)·CPU 단정도 상수/RCAS 범위 밖0 경계 수정으로 실제 메뉴 AMD 1080p/1440p/4K RGB 오차0(EL-6a1b8a, E2192)·WebGL2 미지원 실제 별도 프로세스의 고해상도 차단·설정 복구·기본 화면·종료0 두 차례(EL-6-06, E2407). [제품 FSR](docs/elecpj-fsr-product-2123-20261212.md) · [옵션 메뉴](docs/elecpj-upscale-menus-2091-20261212.md) · [고해상도](docs/elecpj-upscale-resolution-product-2108-20261212.md) · [WebGL2 미지원](docs/elecpj-webgl-unavailable-2407-20261216.md)
  - [ ] **EL-6-01 SwiftShader 4K 잔여** (EL-6a1b8b1) [검증] — 같은 수정의 SwiftShader 4K 메뉴 평균0.13166·최대41·16 초과84채널(합성4입력 최대3·평균 최대0.13744는 별도 결과). 완료 기준: 원인 판정 또는 허용 근거 기록(임의 마스킹 없음). EV-9.
  - [ ] **EL-6-02 다른 실제 게임 장면 AMD C++ 대조** (EL-6a1b8b2) [검증] — 메뉴 밖 장면(1-1 대기·전투 등). 완료 기준: 장면별 RGB 오차 기록과 차이의 원인 판정. EV-9.
  - [ ] **EL-6-03 다른 물리 GPU 픽셀 대조** (EL-6a1b8b3) [장치] — 완료 기준: 다른 GPU 장치의 같은 대조 기록. UV-5.
  - [ ] **EL-6-04 이 PC 전투 장면 연속 성능** (EL-6a1b9a) [검증] — E2122 4K 세 프레임 약56~92ms·E2146 1-1 대기 표시 호출34.7~35.6회/초·E2192 FSR 세 출력 초당31.72~31.96회는 GPU 완료·물리 주사율 측정이 아니다. 완료 기준: 전투 장면 연속 프레임의 표시 간격과 GPU 완료 시각 측정 기록(표시 호출 횟수만으로 합격 처리하지 않음). EV-9.
  - [ ] **EL-6-05 다른 GPU/기기 성능** (EL-6a1b9b) [장치] — 완료 기준: 다른 장치의 같은 측정 기록. UV-5.
  - [ ] **EL-6-07 다른 DPI·다중 모니터 선택/복구** (EL-6a3d2) [장치] — 완료 기준: 실제 다른 배율·두 번째 모니터에서 선택/복구 확인 기록. UV-4.
  - [ ] **EL-6-08 안티앨리어싱 옵션·저장** (EL-6b1) [구현] — cpppj `RawGameMenus`의 `antiAliasing` 토글과 같은 키를 쓴다. 완료 기준: 두 Options 기본 꺼짐·`options.cfg` cpppj 왕복·WebGL2 미지원 차단 검사.
  - [ ] **EL-6-09 안티앨리어싱 표시 경로** (EL-6b2) [구현] — cpppj `GpuPresenter`의 `PSAntiAlias` 대응 패스를 FSR 경로와 함께 연결한다. 완료 기준: C++ 출력 대조·실제 창 화면 확인(EV-9)과 `GpuPresenter.cpp` 행 판정.
- [x] **EL-7 4차 MCP(E2021~E2028).** WebMCP는 Electron 45.5.0 실제 앱에서 출처 격리 부족으로 미지원 판정(EL-7a, E2021)해 D-EL-3대로 [ohah/electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 고정 로컬 설치·Netstorm 전용 포트/페이지 제한으로 연결했고(EL-7b, 대상 조회 경계 E2022·연결 E2025), 명시 MCP 모드의 게임 도구5·마우스/키 입력·Canvas PNG·소리 포함 WebM 녹화와 게임 반납·재초기화를 실제 창에서 확인했다(EL-7c, E2027~E2028). [판정](docs/elecpj-webmcp-capability-2021-20261212.md) · [사용법·검증](docs/elecpj-mcp-local-2025-20261212.md) · [녹화](docs/elecpj-mcp-recording-2028-20261212.md)
- [ ] **EL-8 Edit(5차 맵 목록·9차).** 완료 기준: cpppj와 같은 fort/english 파일 왕복, Test Battle 진입·복귀, 새 맵 생성과 섬·다리 배치 조작.
  - 완료: EL-8a 맵 목록·파일(E1526~E1530; 기존 폴더와 사용자 `CustomMaps` 두 경로·무제한 목록·50행 두 열/작은 화면 스크롤·실제 영어/한국어503개 목록, a1 보호 파일 E1526·a2a 목록/메타 E1527·a2b 이관 장부 E1528·a3a 목록 IPC E1529·a3b `LoadEditable` 두 열 스크롤 E1530) · EL-8c 저장(E1602 CPP 양방향 교차, 전체7,269자산/896다리; `RawCampaignNewFort.inc` port, `NativeFortSnapshot.cpp`는 E1754에서 port, 실제 LAN/메타 caller 완료는 별도) · EL-8d Test Battle·편집 복귀(E1619~E1620, TEST01·English 없는 새 맵의 기본 English 생성·왕복/재열기) · EL-8e 시나리오 편집 UI(E1621~E1625, 초기 SP·기술·한글 AI·동맹·브리핑과 English 저장·Test Battle 반영, CPP 저장 바이트 대조) · <a id="el-edit-first-load"></a>**EL-EDLOAD 첫 Edit 목록 로딩창**(E1604~E1606, 공유 메뉴 진입점·실제 이관 계측·첫0%/4파일마다 진행률·재진입/재시작 표시, 두 열 목록은 원본 배치, [공통 계약](LEFT_JOBS.md#edit-first-load)) · EL-8f 같은 앱 재초기화의 편집 소비자 수명(E1717, 개발/새 x64의 Edit→메뉴→재초기화→Edit). [목록](docs/elecpj-editor-list-ui-20261201.md) · [교차](docs/elecpj-fort-cpp-cross-20261202.md) · [Test Battle](docs/elecpj-editor-test-battle-return-1620-20261203.md)
  - 완료(EL-8b 편집 세션·입력·섬/다리, E1531~E2144; `UberEditor`·`RawNewFort`·`NewFortManagerDevices`·`EditorFortFileDevices`·Editor island·`RawIslandAdd`/Placement·`RawBridgeEditor` 단위): 선택·신규 자료/Subscriber·Fort 장치·checkpoint와 실제 파일·등록 장치(EL-8b2, E1531~E1592), 보통/특별 진입·종료와 결과 음악·삭제 거래·이어 설치·Guide·`MoveDialog,br`·Yes 재접속(EL-8b3a, E1585~E1631·E1870·E2012·E2018·E2020), 같은 World 입력·팔레트·메뉴막대·객체 취득/이동/배치(EL-8b3b1, E1583~E1609), 편집 중 사제 Construct·Wind Temple·간헐천 저장 소유자0·회복 주문 `fullDeck=1`의 저장·재열기(EL-8b3b2a, E2136~E2144), 다리 품질·객체 메뉴·섬 창/드롭/저장·지형 삭제·새 맵 섬/거주 구역 이동·삭제(EL-8b4b~d, E1597~E1618·E2076; 섬 전체 이동/삭제는 원본에 없어 제외). [checkpoint](docs/elecpj-session-editor-checkpoint-20261202.md) · [복귀](docs/elecpj-editor-main-menu-exit-20261202.md) · [객체 입력](docs/elecpj-editor-object-input-1609-20261202.md)
  - [ ] **EL-8-01 간헐천 원본 동일 장면 대조**<a id="el-8b3b2"></a> (EL-8b3b2b1) [검증] — 원본 10.78 편집기의 같은 맵·위치에서 간헐천 위치·저장 소유자/중립화를 관측해 E2138·E2141 조건(C++ 복원 로더 대조까지)과 비교한다. 완료 기준: 일치 또는 차이 판정 기록(원본 실행은 AGENTS 확인 규칙). EV-11.
  - [ ] **EL-8-02 회복 주문 원본 동일 장면 대조** (EL-8b3b2b2) [검증] — 같은 맵에서 회복 주문 저장/로딩(`fullDeck=1`)을 관측해 E2142·E2144 조건과 비교한다. 완료 기준: 일치 또는 차이 판정 기록. EV-11.
  - [ ] **EL-8-03 편집 중 유닛·다리 배치** (EL-8b3b2c) [사용자] — 원본 편집 안내(`originals/d/Lg.english` ‘Using the Editor’)의 편집 Session 입력과 Save as 재열기. 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 완료 기준: 사용자 확인 기록. UV-2.
  - [ ] **EL-8-04 새 맵 다리 배치·저장/재열기** (EL-8b4e) [사용자] — 2026-12-12 사용자 지시로 자동 시험에서 제외했다. 기존 맵의 다리 이동/삭제 검사는 E1597~E1601·E1609이고, 중단된 E2079 탐색은 완료가 아니다. 완료 기준: 사용자 확인 기록. UV-2.
- [ ] **EL-9 LAN 멀티(3차).** 완료 기준: elecpj 두 실행본의 LAN 전투(사용자 확인), cpppj와의 교차 접속은 추가 확인으로 기록.
  - 완료: EL-9a 로컬 서버(E1632~E1692; root57단위(port45·adapt12)를 보호 내부 Node worker에 이식, 개발/최종 x64 창의 기동/reset/종료·재시작·포트 반납, 별도 R.exe 없음) · EL-9b Client 전송/수명(E1693~E1716; TCP/UDP·MessagePort·Client owner/기록/지연·MOD 입장·hostname/bind·MissionNetwork·Root 로그인/서버 목록·자연 Client 생성/반납, 개발/배포 두 앱 TCP·UDP, `MetaConnectionRuntime`의 나머지 메타 본문은 partial). [앱/배포](docs/elecpj-local-root-app-1692-20261204.md) · [TCP 앱](docs/elecpj-lan-app-port-1696-20261204.md) · [UDP 앱](docs/elecpj-lan-udp-app-1708-20261204.md)
  - 완료(EL-9c 검색·로비, E1719~E1762·E1991~E1992; `UberLan`·`LanBattleLobby`·`MultiplayerOptionsWindow`·`RawMenuMultiplayer`·`NativeLocalServerLaunch`(`LocalServerProcess`는 보호 내부 `LocalRootService` adapt)·`RawLocalServerDiscovery`): 검색 몸체/Client66h(EL-9c1)·내부 서버 시작(EL-9c2)·메뉴 선행/현재 전역(EL-9c3b)·발견36/로컬38 접속과 로그인(EL-9c3a1·a4)·검색34/35와 공통 확정의 선행(E1723~E1735)·옵션 창/전체 Native 저장/현재 이름·State6(EL-9c3c1~3)·Connect0/메뉴·Cancel(EL-9c3c4a·b)·일반 Fort 로컬 대기실(EL-9c4; 두 앱 입장·취소 E1762, 두 창 Start E1991~E1992). [검색](docs/elecpj-local-server-discovery-1719-20261204.md) · [존재 범위](docs/elecpj-root-presence-profiles-1729-20261205.md) · [메뉴/Guide](docs/elecpj-meta-state-handoff-1735-20261205.md)
  - 완료(EL-9e1 전투 시작·EL-9e2 저장, E1763~E2195; `RawOrdinaryBattleStart`·`RawStateBattleStart`·`NativeJoinTestBattle`, 저장 `SavedStateFiles`·`SavedStateFileWrite` adapt·`RawSavedStateWrite`·읽기 `SavedStateFileRead`·`RawSavedStateRead` port): 일반 완료 규칙·상태 시작 수신·MOD 전투·두 앱 Start 제품 기준(EL-9e1a·b·d·e), 일반 LAN Fort 앞단(EL-9e1c1a), World/owner·State7 후반·자기/원격 Fort·전투 섬·FortDescend 준비·Native Join/입력 caller·완료/제품 caller(EL-9e1c2a~d·c2c1~c4b), LAN 전송·Native 로그인 지연 수신·두 World Ready(EL-9e1c3, E1788~E2191), 진행 상태 저장과 실제 C++ checkpoint 교차39건(EL-9e2, E2195). Patch1078 `Bind*Devices`는 제품 `tryInstallProductNativeClientDevices`(`netstorm.js`)가, Runtime 대여15종은 `RawSurfaceWorld` `bindRuntime`이 호출한다(2026-12-09 grep). [일반 완료](docs/elecpj-ordinary-battle-start-1763-20261205.md) · [두 앱 Start](docs/elecpj-two-app-start-1849-20261209.md) · [메뉴 Start](docs/elecpj-general-battle-menu-start-1787-20261206.md)
  - <a id="el-9e3c1-progress"></a>완료(EL-9e3 재접속 a~h·실제 두 창, E1860~E2020): 복구 자료/저장소(EL-9e3a; `LanRecoverySession`·`ClientLanRecovery`)·재접속 결정/인계(EL-9e3b, `RawBattleReconnect` port)·제품 배선 a~h(State15 인수·원격 게시·거절 Tell·세션 반납·출하 복구 장치(`ProductLanRecoveryOwner`)·복구 캡처/LAN MOD 수명·StateReconnect/ForceServerDeath·입력 뒤 감시 Poll(`PollConnectionHealth`), E1874·E1885~E1900; `requestLanBattleReconnect`는 `elecpj/src/editor/netstorm-editor-state.js`의 일반 입력, `pollLanBattleReconnect`는 `webpj/www/netstorm.js`의 `battle.pollConnectionHealth`에서 호출, 2026-12-11 grep)·OS 서버 인수 대기 i1·63h 수신 복원 i2(E1901~E1902)·실제 개발/배포 두 창 인수와 시작 질문 Yes 재접속(EL-9e3c2, E2014~E2020). `UberReconnect.inc`는 Electron 행 partial(E1873). [캡슐](docs/elecpj-mod-lan-recovery-capsule-1860-20261209.md) · [요청 인계](docs/elecpj-battle-reconnect-request-1873-20261209.md) · [감시 Poll](docs/elecpj-health-frame-1900-20261211.md)
  - 완료(세 Client 일반 재접속의 선행, E1903~E1986): 장기 시간 수신기(i3a1)·Native 건설8F·ClientConstructionGlobals·Carrier15F(i3a2a~c, E1904~E1975)·두 Native Client 초기 배치(i3a2d1)·초기 전투 완료 비교·선출 인수/원격 입장(i3a3a·b)·SP 원본 비트·압축 객체·지형 캐시·+42·비영 seed·난수9,124호출·포트 재bind·직접 TCP UDP(i3a3c 일부, E1979~E1986). [시간 수신](docs/elecpj-clock-receiver-1903-20261211.md) · [Carrier](docs/webpj-native-carrier-session-lease-1975-20261212.md) · [선출](docs/elecpj-three-client-election-1978-20261212.md)
  - 완료(옛 i3a2d2 같은 조건 C++ 대조, E2005~E2303): 세 Client 초기 풀·링크·종속/부착·난수·Deck 부분 대조(E2005~E2075), C++ 세 창 전체 장면·Native 패킷505건(E2193~E2194), 같은 입력 JS 재생의 세 역할 전체 Session 무시0/차이0(b8, E2196~E2240), Client 간 차이 원인 b9a·b9b(E2241~E2245), 덤프 밖 전역 관측·시작 접두·번개 프레임 시각 수정·SP 물리(b9c1~b9c3c, E2246~E2255), 전역 범위 목록과 GameAux 필드/배열/송신/별도 소유자·Native 결선·Regular/pin·Session 사건의 같은 입력 일치(b9c3d0·d1·d2a1~d2a3c2c2c1, E2257~E2287), 건설 기록 재생(옛 d2a3c2c2c3: 파일 수명 c3a·실제 완성 c3b·같은 기록 C++ 대조/원인 판정 c3c, E2273~E2297; 전체 장면 L2 일치로 세지 않음), 원격 수입 실제 발생 수집(옛 d2a3c2c2c2a, E2303). [초기 풀](docs/elecpj-three-client-initial-pools-2005-20261212.md) · [C++ 장면](docs/elecpj-cpp-three-scene-capture-2193-20261213.md) · [전체 Session](docs/elecpj-full-scene-replay-2240-20261214.md)
  - 완료(EL-9e4 실제 두 창, E1991~E2004): 개발/배포 Start(EL-9e4a·b)·양방향 이동·원격 화면·신전 건설(c1~c4)·생산·배치·완공·시험 주문·치유와 배포본 재검증(c5a~g)·localhost/현재 PC 이름(c6a). [Start](docs/elecpj-lan-start-frame-1991-20261212.md) · [건설](docs/elecpj-lan-construction-1995-20261212.md) · [배포 전투](docs/elecpj-packaged-lan-gameplay-2002-20261212.md)
  - 완료(판정·교차 자료): 대응표 밖 LAN14파일 7쌍(EL-9f2, E1700~E1987)·복구 자료 C++ 교차(EL-9g2c, E1988~E1990)·메타 그림 삭제 대조(EL-CP1447-META, E1731)·<a id="el-mp-unassigned"></a>미배정 mp todo13행 담당 배정(EL-9d-ASSIGN-13, E2197; status todo 유지, 배정 행은 아래 C 묶음 항목에 적음). 서버의 첫 bind 공유 정책(D-EL-6)과 과거 Windows10013/10048 관측은 [E1759 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261205-through-wb04-e1759) 7.4절에 있다. [복구 판정](docs/elecpj-lan-recovery-audit-1987-20261212.md) · [Client 교차](docs/elecpj-recovery-client-cross-1990-20261212.md) · [배정](docs/elecpj-meta-todo-assignment-2197-20261213.md)
  - <a id="el-9e3c1i"></a>**A. 같은 조건 C++↔JS 전체 LAN 장면(옛 i3a2d2, EV-1·EV-2).** 완료 기준: 서버 +4/+6/+36/+42·예측 영역·Client 시계 차이와 덤프 밖 전역이 로컬 장식·시간차·실제 결함으로 원인별 판정되고 결함은 수정된다. C++↔JS 같은 역할 일치를 Client 간 동일성으로, 합성 지도·Deck·외부 장치 대조를 전체 장면 일치로 세지 않는다.
  - 완료(EL-9-01, E2323): E2303 실제 세 Client 입력의 두 번째/세 번째 다리·이동·자연 수입을 remote6440까지20,384작업 재생했다. Native 내용물·HP/보상·공통 삭제의 장기 소유자 누락 수정 후 Node26/22의 전체 Session6개·기존 관측 전역 차이0, 수입 할당1회·SP1100→1300을 확인했다. [근거](docs/elecpj-native-content-income-2323-20261215.md).
  - [ ] **EL-9-02 Gameplay 전역** (옛 d2b) [검증] — 22필드·권한·배열(E2326·E2328), 이동 현재 권한·모드·두 TYPE(CP1470·1471, E2331·E2332), 하위 owner(Player/커서/선택/finder/world/에너지·카메라/진단) 관측기·수집·재생 결선(E2333·E2335·E2337)까지 했다. E2396 재생에서 host begin의 Gameplay 비교는 통과했으나 이후 State 진행창 차이로 전체 대조 전이다(EL-9-51). 완료 기준: 같은 입력 C++↔JS 대조 기록. EV-1.
  - [ ] **EL-9-03 표면·건설 전역** (옛 d2c) [검증] — TYPE(E2338·E2340)·SID 풀/해시/spot(E2342·E2344)·정적 SID 목록·섬(E2362~E2370, 실제 수집 E2374)·청크 지도(E2387~E2395, 실제 수집 E2396·숫자 방향 교정 E2401)의 독립 관측·같은 요청 수집·재생 결선을 마쳤다. 남은 것은 새 실제 자료의 같은 입력 재생 대조(EL-9-51 뒤)와 Session 덤프 밖 배치·도장/투표·보상의 필요 물리·대여 수명이다. 완료 기준: 같은 입력 대조 기록. EV-1.
  - [ ] **EL-9-04 State·연결 전역** (옛 d2d) [검증] — LocalState·시계·활동(E2346·E2348·E2352·E2353)과 연결 Registry(E2347·E2356·E2358·E2359·E2361)의 독립 관측·C++ 결선·수집·재생 결선을 마쳤다(미등록 노드 물리는 미해결, E2356). 남은 것은 실제 새 수집 자료 대조, 버퍼·지연 큐·패킷 장부·복구 원문(회귀 중 검토 초안 `extracted/e2355-registry-review/PLAN.md`)과 재접속/메타 잔여의 구분이다. Client 장기 설정·Chat·주변음·시간 감시 연결(E2377~E2404)은 E2396 진단 차이 해소의 일부다. 완료 기준: 같은 입력 대조 기록. EV-1.
  - [ ] **EL-9-05 Player·Fort·UI 전역** (옛 d2e) [검증] — Player/Core/Fort/변환/배지와 해당 장면에서 활성인 입력·창·문자 전역. Subscriber·배지는 회귀 중 JS 합성 초안만 있다(`extracted/e2353-subscriber-draft/PLAN.md`·`extracted/e2354-badges-draft/PLAN.md`, C++ 원문 대조 전). 표시·오디오·미사용 메타는 기존 별도 작업에 연결한다. 완료 기준: 같은 입력 대조 기록. EV-1.
  - <a id="el-9-nsinfo"></a>**A-1. NSInfo 실제 HUD와 E2396 재생 진행창 대조(2026-12-16 일시 중지 직전 진행, EV-1).** E2412 재생의 진행창 serial C++868/JS312 차이의 원인 후보다. 아래 ‘미러’는 Git 제외 임시 자료 `extracted/e2401-monitor-draft/mirror/`이며 2026-12-16 정리 때 `test -e`로 모든 파일이 있음을 확인했다. 적용 전 미러 파일과 모든 상위 경로의 `LinkType`(junction)을 확인하고 최신 제품 파일과 비교한다. 적용 단위마다 단위 문서·대응표 note·커밋을 남기며, 시험용 대역을 쓴 부분은 제품 화면·LAN 일치로 세지 않는다.
  - [x] **EL-9-43 NSInfo 정리 순서 적용(E2426 완료)** [구현] — 미러 `elecpj/src/editor/client-ns-allocations.js`·`elecpj/tests/client-ns-allocations-diagnostic.test.mjs`. cpppj `RawMenuControls.cpp`의 `CloseNsInfo`처럼 등록 순서로 살아 있는 소유 노드를 모두 Kill 예약한 다음 Cleanup하고 미등록 물리만 반납한다(실제 Client 등록표에서 등록 순서·기존 삭제 예약·부분 생성 Node26/22 각8/8). 완료 기준: 추적 제품 파일 적용, Node26/22 집중·Electron lint/build·대응표/경계 통과와 단위 문서·커밋(이 단위 뒤 Node22 정기 차례). Node26/22 연관 각10/10·Electron lint/build·대응표/경계 통과. [완료 근거](docs/elecpj-ns-info-cleanup-2426-20261216.md). EV-1(EL-9-51).
  - [x] **EL-9-44 NSInfo 메뉴 장치 대여(공유 웹 소스, E2428 완료)** [구현] — 미러 `webpj/www/ui/client-production-menu.js`·`client-production-assembly.js`·`client-production-panel.js`·`elecpj/tests/ns-info-borrow-diagnostic.test.mjs`. World 없는 실제 HUD의 글자·스크롤·배경 장치 대여와 메뉴 종료 뒤 재대여 거부(Node26/22 각1/1). 완료 기준: 최신 제품 파일과 차이를 비교해 적용하고 웹 공유 소스 관문(lint·번들 같은 커밋·`port-map`·분리·`bundle-fresh`)·양쪽 build·Node26/22 집중 통과(웹 동작 불변). Node26/22 Electron 각10/10·웹 연관 각23/23, 양쪽 lint/build·대응표/분리/번들/경계 통과. [완료 근거](docs/webpj-ns-info-borrow-2428-20261216.md). EV-1(EL-9-51).
  - [x] **EL-9-45 NSInfo 실제 생성 조립(E2430 완료)** [구현] — 미러 `elecpj/src/editor/client-ns-create-controls.js`·`elecpj/tests/ns-info-real-parts-diagnostic.test.mjs`, 계획 `extracted/e2421-ns-allocator-draft/followup-actual-parts.md`. 실제 Client 글자·스크롤·돌 공장으로 Gump130개(count/serial 37/38→167/168)·별도 버퍼12개·플레이어8행·일반 기하·두 루트 교체·부분 실패 정리를 관찰했다(cpppj `NsInfoClientTests.cpp`와 같은 구성 수). 입력·번역·TYPE·그리기·메타 배치는 시험용 장치이고 C++ 토큰 간격142와 Gump serial은 다른 값이다. 완료 기준: 제품 적용·집중 검사와 대역 범위를 단위 문서에 명시(화면/LAN 일치로 세지 않음). 추적 모듈·시험 적용, Node26/22 Electron 각12/12·웹 연관 각24/24와 Electron lint/build·대응표/경계 통과. 돌 출력 결선 실패의 소유권 순서를 보완했다. [완료 근거](docs/elecpj-ns-info-create-2430-20261216.md). 실제 HUD는 EL-9-46. EV-1(EL-9-51).
  - [x] **EL-9-53 Uber HUD 선택 지식 공장(E2433 완료)** [구현] — 실제 장치를 제공할 자식 공장을 생산 뒤·채팅 앞에 전달하고 생성·재생성·해제를 검사했다. 실제 NSInfo 장치 결선은 EL-9-46에 남는다. [근거](docs/webpj-uber-knowledge-hook-2433-20261216.md).
  - [ ] **EL-9-46 NSInfo 실제 장치·HUD 결선** [구현] — `ClientUberHud`가 NSInfo 공장을 제공하고 가상 버튼 입력/특수 버튼 출력·번역/TYPE·그리기·같은 HUD 수명(생성·Kill·해제 순서)을 실제 장치에 연결한다(E2421 할당기·E2423 루트 입력은 현재 시험에서만 호출, E2424 줄바꿈 포함). 원문 루트·자식 처리와 버튼 생명주기를 대조한다. 완료 기준: 제품 호출자(grep)와 실제 이벤트/그리기/해제 순서의 cpppj 대조, Electron 대응표 해당 행 status·note 갱신. EV-1(EL-9-51). [E2421](docs/elecpj-ns-info-allocations-2421-20261216.md) · [E2423](docs/elecpj-ns-info-input-2423-20261216.md) · [E2424](docs/webpj-scroll-wrap-2424-20261216.md)
  - [x] **EL-9-47 메타 전투 설정 관측 빌드(E2432 완료)** [장치] — 현재 cpppj 정적 라이브러리로 링크해 새 빌드에 성공하고 7행 결과와 관측 소스를 보존했다. 실제 메타 배치 대조는 EL-9-22에 남는다. [근거](docs/elecpj-battle-settings-probe-2432-20261216.md).
  - [x] **EL-9-48 PlayerInfo 입력 초안 제품 이전(E2434 완료)** [구현] — cpppj 독립 관측23행과 비교하여 입력 본문·fixture·재현 probe를 보존했다. 실제 UI/CS/송신은 EL-9-25에 남는다. [근거](docs/elecpj-player-info-input-2434-20261216.md). EV-4.
  - [x] **EL-9-49 BattleInfo 선행 전투 옵션 관측 보존(E2551 완료)** [구현] — 독립 cpppj 144행·probe를 보존하고 기존 제품 구현의 전체 87BYTE·반환값·음향 순서를 Node26/22 각 8/8로 대조했다. 메타 장면의 메뉴·CS 종단은 EL-9-23·46에 남는다. [근거](docs/elecpj-battle-option-observation-2551-20261216.md). EV-4.
  - [x] **EL-9-50 `replaceUber` 경로 판정(E2553 완료)** [판정] — 실제 TCP 두 제품 Client의 State7 정리에서 이전 World 반납 전 새 NSInfo HUD를 생성하고 새 Session 도킹 전임을 Node26/22에서 관측했다. 실제 메타 장면과 C++ 전체 화면 대조는 EL-9-46·51에 남는다. [근거](docs/elecpj-lan-replace-uber-2553-20261216.md). EV-1.
  - [ ] **EL-9-51 E2396 재생 진행창 재대조** [검증] — EL-9-43~46·50 뒤 `elecpj/tests/fixtures/cpp-lan-socket-input-e2396` 입력을 다시 재생한다. E2418 Gump 보고(`elecpj/tests/fixtures/cpp-lan-gump-reports-e2396`, host frame57 201/592·대기 192/644·시작 175/947)와 JS 관측이 같은 처리 단계인지 먼저 확인하고 count/serial을 비교한다. 완료 기준: host·peer·remote의 Fort·대기·시작·안정화 시점 차이0 또는 원인 판정(임의 보정 없음)과 이어지는 재생 범위 기록. EV-1. [E2412](docs/elecpj-build-recorder-owner-2412-20261216.md) · [E2418](docs/elecpj-gump-report-2418-20261216.md)
  - [x] **EL-9-52 건설 기록 자연 배치(E2624 완료)** [검증] — 격리된 캠페인 1-1의 실제 사제 메뉴·제단 배치가 남긴 기록 전체 바이트를 같은 입력의 MSVC C++ CRT 출력과 대조했다. 특수 권한만 시험에서 설정했으며 편집기 유닛·다리 배치는 하지 않았다. EV-1. [완료 근거](docs/elecpj-build-record-placement-2624-20261217.md).
  - [ ] **EL-9-54 대기실 포트 반납 간헐 충돌** [판정·검증] — E2444 전체 회귀의 취소 뒤 같은 포트 재할당에서 Winsock 10048이 발생했다. 단독 60회와 E2445 전체 재회귀는 통과했으나 포트 점유와 listener 반납 지연은 구별하지 못했다. 완료 기준: 재현 또는 원인 판정과 필요한 수정·회귀. EV-5. [E2444](docs/elecpj-electron-regression-failure-2444-20261216.md) · [E2445](docs/elecpj-electron-regression-2445-20261216.md).
  - [ ] **EL-9-06 다른 시작 상태** (옛 d2f) [검증] — 첫 SP 읽기와 쓰기의 순서를 포함해 다른 실제 시작 상태를 골라 같은 입력 결과와 관측 범위를 판정한다. 완료 기준: 판정 기록. EV-2.
  - [ ] **EL-9-07 자연 저장 Deck C++ 입력 수집** (옛 b10a) [검증] — E2193 세 본문은00이었다. 완료 기준: 실제 C++ 세 창 LAN 전투에서 비어 있지 않은 Deck이 자연 저장되는 같은 실행의 입력/시각/IO·전체 장면을 독립 자료로 보존한 기록(합성 Deck 없음). EV-2.
  - [ ] **EL-9-08 자연 저장 Deck 같은 입력 JS 대조** (옛 b10b) [검증] — 완료 기준: EL-9-07 입력의 일반 로드·전체 Session을 JS 세 Client로 재생해 무시0/차이0 또는 원인 판정 기록. EV-2.
  - [ ] **EL-9-09 Factory/상태 조합 범위** (옛 b11a) [판정] — 완료 기준: 대조할 Factory/상태 조합 목록과 선정 근거(실제 C++ 경로, E2069~E2073 부분 대조와의 관계) 기록. EV-2 선행.
  - [ ] **EL-9-10 조합별 대조** (옛 b11b) [검증] — 완료 기준: EL-9-09 목록의 조합마다 실제 C++ 입력 수집과 같은 입력 JS 전체 장면 대조 기록. EV-2.
  - **B. 재접속 전체 복원(옛 i3a3c·i3b·i3c, EV-3·EV-8).** 완료 기준: 실제 세 Client의 호스트 끊김→선출 인수/원격 재입장→상태 복원을 주입 관찰 장치·성공 상태 주입 없이 확인하고 `UberReconnect.inc` 행을 판정해 옛 EL-9e3c1i·EL-9e3c1·EL-9e3c·EL-9e3이 닫힌다. 같은 필드의 원본 의미는 초기 전투 대조에서 판정됐다(서버 +4·+6 E2241, 거주 구역 +42 E2242, 같은 Client 예측 지형 변화 E2243).
  - [ ] **EL-9-11 재접속 예측 지형·난수·서버 내부값** (옛 i3a3c2b2b) [검증] — 전체 객체50BYTE 차이·비영 전투 seed·게임 난수 소비와 거주 구역·연결 필드를 동일 조건 CPP·실제 패킷과 대조한다. 원격 재입장 이후 차이를 임의 마스킹하지 않는다. 완료 기준: 차이0 또는 원인 판정. EV-3.
  - [ ] **EL-9-12 재접속 장면 호출 순서·예측 지형** (옛 i3a3c2c2b) [검증] — C++ 전체 장면이 생성하는 호출 순서·입력과 예측 지형 결과(재생성, C++ `RawTerrainStamp` 이후 영역 사이 난수 호출·재설정 포함)를 실제 재접속 장면에 비교한다. 완료 기준: 비교·판정 기록. EV-3.
  - [ ] **EL-9-13 메타 UDP 상속 복구 수명·반납** (옛 i3a3c3b2) [검증] — 메타 UDP를 상속하는 실제 복구에서 UDP와 다른 비동기 장치의 현재 수명·반납과 실제 소켓 포트. 완료 기준: 반납 기록. EV-3(EL-9-17 뒤).
  - [ ] **EL-9-14 MOD 고정 사본·불일치 진단** (옛 i3b1) [검증] — 완료 기준: MOD 켬 실제 세 Client 재접속에서 현재 전투 고정 사본 일치와 불일치/오류 거절 진단(Tell·중지)이 CPP와 같다. EV-3.
  - [ ] **EL-9-15 복구 뒤 MOD 실행 수명** (옛 i3b2) [검증] — 완료 기준: 원격 입장·복구 뒤 MOD 실행·종료·오류 중지와 반납이 CPP와 같다. EV-3.
  - [ ] **EL-9-16 `UberReconnect.inc` 행 최종 판정** (옛 i3c) [판정] — A·B 결과와 B 완료 기준을 대조해 Electron 대응표 행(현재 partial, elec 칸 `netstorm-lan-reconnect.js` 등 E1885~E1886 등록)의 완료/잔여를 판정한다. 완료 기준: 행 판정 기록. EV-8.
  - <a id="el-9d"></a>**C. 메타 장면(옛 EL-9d·EL-9e1c1b, 구현 뒤 EV-4).** 완료 기준: 실제 로컬 TCP 메타 장면의 전환·표시·입력. 배정13행(E2197)은 구현 완료가 아니며 착수 때 실제 호출 관계를 다시 확인한다.
  - [ ] **EL-9-17 메타 상태/연결 인계** (EL-9d1a) [구현] — `NativeMetaState`·`NativeMetaConnectedState`와 Runtime19/28~33. E2647·E2674는 State19 본문·CPP 세 사례와 비동기 경계를, E2668은 28~33 본문·CPP 21사례와 비동기 경계를 완료했다. 실제 장치·분배기는 남는다. 완료 기준: 현재/다음 상태·전송/owner 인계와 실패/종료 검사.
  - [ ] **EL-9-18 메타 Source 선택**<a id="el-9e1c"></a> (EL-9e1c1b1) [구현] — E1856 `currentNativeBattleSource()`가 명시 오류(`Native 전투의 실제 TCP/Meta Source 미연결(EL-9d)`)로 둔 메타 분기를 CPP `UberGump::CurrentNativeBattleSource`·`EnsureMetaConnectionSource`처럼 EL-9-17 위에 연결한다. 완료 기준: 메타 장면의 JoinTestBattle/ViewMeta Source가 실제 Meta owner와 같고 불일치·callback 예외가 CPP와 같다.
  - [ ] **EL-9-19 메타 기하/투영** (EL-9d1b) [구현] — `NativeMetaGeometry`·`NativeMetaProjection`의 실제 계산/보정과 배정 `NativeSpring3d`(같은0x5c 필드·float/시각 경계, EL-9-20 rig 소비). 완료 기준: CPP 좌표/float 비트·현재 CS 대조(초기 물리만으로 완료 처리하지 않음).
  - [ ] **EL-9-20 메타 장면/표시** (EL-9d1c) [구현] — `UberMeta.inc`·`NativeMetaScene`·`NativeMetaDisplay`와 배정 `NativeCameraRig`·`NativeIslandRig`(현재 Kernel/CS/이미지·입장/이동/종료 수명). E2679는 존 글리프 크기 계산과 실제 SHP 조회를, E2686은 Pop의 Sprite 실제 슬롯 전달을, E2682는 존 장면의 CPP 대조 본문을, E2684는 실제 존 이름표 수명을, E2685는 현재 Client 장면 결선을, E2689는 장면 소유·반납을, E2691은 프레임 갱신을, E2692는 선택·다중 선택 정리의 실제 슬롯 전달을 완료했다. E2717은 원문 Sprite 출력과 C++ 25관측을, E2718은 실제 SHP·Image·글자·좌석 픽셀을, E2719는 렌더러/선택 장치의 같은 World 설치·반납을 확인했다. E2729는 같은 Session의 Form 호스트가 없는 준비 전 장면의 부분 생성을 막았다. E2694는 CPP 15관측의 주기 표시 본문을, E2695는 실제 Client·Gump 연결을, E2696은 상태 표시 예약을 확인했다. 자연 메타 진입과 전체 표시 호출 경로는 확인이 남는다. 완료 기준: 실제 장면 진입/표시·창 수명·종료 검사.
  - [ ] **EL-9-21 State7 앞단 메타 정리·인계** (EL-9e1c1b2) [구현] — 메타 World/표시/입력 정리·장기 장치 인계·반납을 EL-9-20 장면 수명 뒤 같은 State7 앞단에 연결한다(값 경계의 Native token/현재 이름은 c1a 집중 검사에 포함했으며 실제 Meta 소비 완료로 세지 않음). 완료 기준: 정리/인계/반납 관측이 CPP와 같다.
  - [ ] **EL-9-22 메타 참가자** (EL-9d2a) [구현] — `NativeMetaParticipant*`4와 `ClientMetaPacketReceivers`의 해당 수신, 배정 `HudNsInfoMeta`(현재 정렬표/CS·참가자/전투 패널 배치·표시, EL-9-23과 공용). E2643은 88h 이름 수신을 두 전송표와 실제 Client/Gump에 결선했다. 완료 기준: 참가자 생성/이동/삭제의 현재 CS/표시 반영.
  - [ ] **EL-9-23 메타 전투 목록** (EL-9d2b) [구현] — `NativeMetaBattle*`4·`ClientMetaBattle*`2와 해당 수신, 배정 `RawBattleOptionMutation`·`RawBattleOptionText`(87BYTE 변경과22레코드 표시/번역·포인터 식별). E2656은 전투 추가 본문과 CPP 다섯 관측을 완료했다. E2658은 현재 Client 객체·Rig와 두 수신표를 연결했다. 완료 기준: 전투 목록 생성/변경/삭제 반영과 종료 정리.
  - [ ] **EL-9-24 메타 객체·포인터·플레이어 메뉴 입력** (EL-9d3a) [구현] — `ClientMetaObjectInput`·`ClientMetaPointerInput`·`ClientMetaPlayerMenu`·`NativeMetaObjectInput`·`NativeMetaPlayerMenu`와 배정 `RawNsInfoContext.h`(현재 Client/CS/번역/송신 대여·UI/World 교체 수명). 완료 기준: 실제 포인터/객체/플레이어 메뉴 입력 처리.
  - [ ] **EL-9-25 메타 정보창 입력·송신** (옛 EL-9d3a 배정 행, 2026-12-15 분할) [구현] — 배정 `HtmlZsend`(87h 274BYTE·RequestMenu/세 문자열·현재11번 송신)·`NativeNsInfoInput`·`NativePlayerInfoInput`(현재 선택/버튼·상태/옵션 송신·메뉴)·`NativeBattleInfoInput`·`NativeBattleInfoMenus`(실제 입력·5종 메뉴·옵션/제외·재부착/송신, EL-9-23 옵션과 연결). 완료 기준: 각 정보창 입력·메뉴·송신 처리.
  - [ ] **EL-9-26 메타 그림** (EL-9d3b) [구현] — `ClientMetaSprite*`2·`NativeMetaSprite*`2와 배정 `HudPlayerButtonDraw`·`NativeIslandRig` 표시/삭제. 완료 기준: 현재 CS/장면의 그림 생성·갱신·삭제 대조.
  - [ ] **EL-9-27 메타 항해/오류** (EL-9d3c) [구현] — `NativeMetaSail`·`NativeMetaSailError`. 완료 기준: 목적지/항해 결과와 실패 안내의 상태·화면 검사.
  - [ ] **EL-9-28 실제 메타 챌린지 링 우클릭** (EL-CP1456-1b) [검증] — 3.6절 WB/EL-CP1456-1(공유 기본 이름 API, E2011) 후속. 완료 기준: 정상 메뉴·Client 종료0 기록. EV-4.
  - [ ] **EL-9-29 Native 접속 인계**<a id="el-9c3c"></a> (EL-9c3c4c) [검증] — 실제 LAN 시작/메타 caller의 FortDescend/전체 snapshot과 개발/배포 두 앱 접속 인계(메타19는 EL-9-20과 함께 마감). 완료 기준: CPP가 선택하는 저장 경로와 두 앱 인계 관측 기록. EV-4.
  - [ ] **EL-9-30 제품 접속 인계 마감** (EL-9e1c2c4c) [구현·검증] — E1856 `dispatchNativeBattleStart`가 명시 오류로 남긴 실제 State 부모 인계와 메타 진입의 전체 저장. 일반 LAN Start 쪽 전체 저장·두 앱 인계는 E1849, State7 앞단 저장은 E1765 선행이며 FortDescend 입력을 임의 추가하지 않는다. 완료 기준: CPP가 선택하는 실제 저장 경로와 개발/배포 관측 기록. EV-4.
  - <a id="el-9e4"></a>**E. 실제 두 창 잔여·검색(옛 EL-9e4·EL-9c3a, EV-5).** 완료 기준: 개발/배포 두 실행본의 관측·판정 기록(별도 창 실행 확인 규칙, 공격/포획·희생·승리 검사는 사용자 제한을 따른다).
  - [ ] **EL-9-31 주문 자연 획득** (EL-9e4c5h) [검증] — 완료 기준: 두 창 관측 기록(사용자 제한 검사 제외). EV-5.
  - [x] **EL-9-32 다른 LAN PC 이름의 로컬 전용 해석** (EL-9e4c6b1, E2753 완료) [구현] — 비동기 조회 E2734에 이어 Player 동기 조회의 제한된 링크 worker·취소/반납을 연결하고 같은 PC의 실제 모의 응답과 개발/배포 두 창 IPC를 확인했다. E2179 외부 접속 문서도 갱신했다. 실제 다른 PC 확인은 EL-9-33이다. EV-5. [근거](docs/elecpj-sync-lan-name-2753-20261217.md)
  - [ ] **EL-9-33 실제 다른 PC 이름** (EL-9e4c6b2) [장치] — 완료 기준: 같은 LAN의 다른 PC 이름으로 Player 메뉴 입력이 동작한 두 창 관측. UV-5.
  - [ ] **EL-9-34 두 창 Fort 준비 순서 판정** (EL-9e4d) [검증] — 한 프로세스 두 Client에서 단계14/Ready 뒤 Fort 패킷이 도착한 E1916 관측을 배포 기본 구성과 CPP에 대조한다. E2193 실제 C++ 세 창은 로컬 로그인14 뒤 로딩창이 유지되는 초기5066/6760/6760슬롯과 후속 로딩창 소멸·7245슬롯을 보였다. 완료 기준: 양쪽 Fort 적용과 실제 HUD/게임 시작 순서 및 영향·판정 기록. EV-5. [E1916](docs/elecpj-reconnect-fort-settle-1916-20261211.md) · [C++ 관측](docs/elecpj-cpp-three-scene-capture-2193-20261213.md)
  - [ ] **EL-9-35 검색34/35 재송신·만료**<a id="el-9c3a"></a> (EL-9c3a2) [검증] — 같은 Client CRT·현재 NSInfo broadcast port/두 기한·실제 UDP open/broadcast·선택한 실제 서버 존재 조회/팔레트(`ClientChallengeGlobals` 등 실제 선행은 이식 때 세분화). 완료 기준: 실제 Root 찾기·재송신/만료와 실패/수명 경계(임의 존재/성공값 대체 없음). EV-5. [검색](docs/elecpj-local-search-runtime-1725-20261205.md)
  - [ ] **EL-9-36 공통 확정 프레임의 두 창 마감** (EL-9c3a3) [검증] — 다섯144BYTE Request/Poll/Run의 순서와 비동기 부모 재개를 실제 화면/입력에 결합해 정상 앱 검색34/35 재송신·만료·발견/실패·중복 수신·종료/재시도를 개발/배포에서 확인한다(26 이후 메타 본문은 EV-4와 함께 판정). 완료 기준: phase/old·즉시/다음 예약·재진입/종료/재시도 관측. EV-5. [프레임/수신](docs/elecpj-native-frame-receive-1733-20261205.md)
  - <a id="el-9g"></a>**F. 판정·교차 접속·사용자 확인(옛 EL-9f·EL-9g, EV-8·EV-6·UV-2).** 교차 접속은 추가 확인이다(D-EL-6 서버 UDP 첫 bind 공유, CP1446~1447 반영 완료).
  - <a id="el-9f"></a>완료(EL-9-37, E2325): E1511 LAN 10행의 oldBase→base와 현재 제품 caller를 대조해 웹10행·Electron 담당3행 note에 개별 판정을 기록했다. 일반 LAN 반영과 기존 메타/재접속 잔여를 구분했으며 새 누락은 EL-9-42다. [근거](docs/elecpj-lan-delta-audit-2325-20261215.md).
  - [ ] **EL-9-38 CPP 서버 ↔ elecpj Client** (EL-9g2a) [검증] — 현재 CPP 제품 R.exe 선기동/Client 선기동 두 순서의 검색·입장·Start. 완료 기준: 순서별 결과 기록. EV-6. [CPP 수정](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
  - [ ] **EL-9-39 elecpj 내장 서버 ↔ CPP Netstorm.exe** (EL-9g2b) [검증] — 같은 두 순서. 완료 기준: 순서별 결과 기록. EV-6.
  - [ ] **EL-9-40 사용자 확인 절차 준비** (EL-9g1a) [문서] — EV-5 뒤 개발/배포 실행 절차와 확인 항목(입장·Start·전투·재접속)을 단위 문서와 elecpj README에 정리한다. 완료 기준: 사용자가 따라 할 절차 문서. UV-2 선행.
  - [ ] **EL-9-41 두 elecpj 실행본 LAN 전투 확인** (EL-9g1b) [사용자] — 완료 기준: 사용자 확인 결과와 지적 반영 단위 기록. UV-2.
  - [x] **EL-9-42 일반 LAN Players 표시** (E2325 신규, E2751/2752 완료) [검증] — 원문 530관측(E2735), 현재 Client 장치·막대/F9 결선(E2736), 개발판(E2745)과 배포판(E2747) 실제 두 창 표시를 확인했다. 레벨 1/0 차이는 현재 로컬·원격 Core 차이로 설명되며 별도 CPP 세 창에서도 같은 패턴을 보였다. 이 관측은 메타·저장 복구 장부나 동일 입력 전체 재생으로 일반화하지 않는다. EV-5. [개발판](docs/elecpj-players-lan-dev-2745-20261217.md) · [배포판](docs/elecpj-players-lan-packaged-2747-20261217.md) · [Core 판정](docs/elecpj-players-core-comparison-2751-20261217.md)
- [ ] **EL-10 10차 멀티·Edit 관련 버그.** webpj 제외 13건의 elecpj 판정. 완료 기준: 건별 판정·수정 기록.
  - [x] EL-10a Edit·UCM 5건(E2152~E2172) — EL-10a1 NB07 새 맵 이름 중복 안내·기존 맵 미열기(E2152) · EL-10a2 NB08 User Made Campaign 열거/IPC/Tell/제품 목록, 영어·한국어 68개 링크(E2154~E2159) · EL-10a3 NB14 MP fort의 목록 제외·직접 열기 거부(E2163~E2164) · EL-10a4 NB24 긴 제목 표시79바이트·문자 경계(E2162) · EL-10a5 NB33 아이스 타워 섬 정리와 두 기존 맵 삭제·저장/재열기(E2166~E2172). [NB07](docs/elecpj-editor-duplicate-nb07-2152-20261212.md) · [NB08](docs/elecpj-user-campaign-product-2159-20261212.md) · [NB14](docs/elecpj-editor-multiplayer-guard-2164-20261212.md) · [NB24](docs/elecpj-user-campaign-long-title-2162-20261212.md) · [NB33](docs/elecpj-editor-ice-delete-fix-2172-20261212.md)
  - 완료: EL-10b7 NB31 해상도 재시작 뒤 로그인 잔류(E2173; 공식 존 재시작 경로는 해당 없음, 실제 LAN 두 창에서 즉시 해상도 변경 뒤 연결·이동 전달·종료와 포트 반납). 남은 멀티 7건은 EL-9 뒤 EV-7이다. [판정](docs/elecpj-lan-resolution-nb31-2173-20261212.md) · [NB 판정표](docs/webpj-known-bugs-scope-audit-20261127.md)
  - [ ] **EL-10-01 NB09 길드 태그 메뉴**<a id="el-10b"></a> (EL-10b1) [구현·검증] — 완료 기준: 최대 길이를 넘는 태그 우클릭에도 오류 없음 검사. EV-7.
  - [ ] **EL-10-02 NB12 Battlemaster 시작 중 입력** (EL-10b2) [구현·검증] — 완료 기준: 입력 중 시작돼도 게임에서 즉시 나가지 않음 검사. EV-7.
  - [ ] **EL-10-03 NB15 원격 애시드 바리케이드 회전** (EL-10b3) [구현·검증] — 완료 기준: 원격 Client의 회전 반영 검사. EV-7.
  - [ ] **EL-10-04 NB16 원격 벌프 줍기** (EL-10b4) [구현·검증] — 완료 기준: 원격 Client의 줍기 반영 검사. EV-7.
  - [ ] **EL-10-05 NB17 원격 벌프 내려놓기** (EL-10b5) [구현·검증] — 완료 기준: 원격 Client의 내려놓기 반영 검사. EV-7.
  - [ ] **EL-10-06 NB30 호스트 종료 시 fort 보존** (EL-10b6) [구현·검증] — 완료 기준: 모든 fort 적재 전 호스트가 끝나도 fort 자료·통계가 보존되는지 검사. EV-7.
  - [ ] **EL-10-07 NB34 원격 HP 표시** (EL-10b8) [구현·검증] — 완료 기준: 원격 Client의 HP(특히 Whirlibase)가 전체로 되돌아 보이지 않음 검사. EV-7.
- [ ] **EL-11<a id="el-11"></a> 배포 스크립트·패키징.** 완료 기준: 각 ZIP 압축 해제 후 실행(대상 OS·사용자 확인).
  - 완료: EL-11a 패키징 도구·배치(E1523, 고정 도구·`Netstorm.exe` 11.01·원본 PE 아이콘·자산509개·외장 fonts·Windows x64 실제 실행) · EL-11b1 Windows x64 bat(E1525, 입력/취소·한글/공백 경로 ZIP·압축 해제 실제 실행) · EL-11b2 Windows ARM64 bat(E1525, ZIP 생성·PE0xaa64 정적 검사) · EL-11e favicon·창 아이콘(E1524, 응답 바이트 동일·창16/32픽셀 차이0). [a](docs/elecpj-packaging-20261201.md) · [b1·b2](docs/elecpj-windows-distribution-20261201.md) · [e](docs/elecpj-icons-20261201.md)
  - 완료: EL-11c1 리눅스 x64 sh(E2185; `package-linux-x64.sh`·`package-linux-arm64.sh`의 인수·입력·빈 값 취소·기존 파일 보존, x64 압축 해제본의 WSLg 실제 메뉴·1-1·저장·종료0, `--no-sandbox` 미사용)와 사용자 지정 선착수 코드(E2270; 맥 `package-mac-arm64.sh`·`tools/package-mac.sh`, Linux ZIP `run-netstorm.sh` 이름공간 제한 안내, Windows 대역 검사까지). [Linux](docs/elecpj-linux-distribution-2185-20261212.md) · [E2270](docs/elecpj-deploy-scripts-2270-20261214.md)
  - 완료: **EL-11-03·04·05(E2351)** — Debian x64의 새 ZIP 2,663항목·실행 파일/도우미0755, ZIP 검사4/4·실행 도우미3/3, 실제 이름공간 제한에서 실패133·한/영 안내·root/4755 설정 뒤 Wayland 메뉴·1-1·저장·종료0·커널 샌드박스, X11 아이콘 원본32픽셀 차이0과 Wayland 장식 표시를 확인했다. 기본 Wayland 숨겨진 창 대기도 수정했다. setuid 공백 경로 한계는 아래 EL-11-08이다. [근거](docs/elecpj-linux-verification-2351-20261215.md).
  - [ ] **EL-11-01 Windows ARM64 실제 실행** (EL-11b3) [장치] — 완료 기준: ARM64 Windows 장치에서 ZIP 압축 해제 후 메뉴·미션·저장·정상 종료 확인. UV-5.
  - [ ] **EL-11-02 리눅스 ARM64 실제 실행** (EL-11c2) [장치] — E2185에서 ZIP 생성·AArch64 ELF·무결성을 확인했다. 완료 기준: ARM64 장치의 압축 해제 실행 기록과 elecpj README의 Linux ARM64 사용법 보탬. UV-5.
  - [ ] **EL-11-06 맥 패키징/서명** (EL-11d1) [장치] — E2270 스크립트(11.01 표시 버전, 맥 번들의 버전·아이콘·arm64 검증, 대역 검사5/5·합성 번들1/1)를 macOS에서 실행한다. 완료 기준: 매개변수·저장 위치 입력·빈 값 취소·ZIP 생성, ad-hoc 서명과 외장 글꼴/아이콘 경로 확인. UV-5.
  - [ ] **EL-11-07 맥 압축 해제 실행** (EL-11d2) [장치] — 완료 기준: Apple Silicon에서 메뉴·미션·저장·정상 종료, 앱 아이콘 실제 표시 확인. UV-5.
  - [ ] **EL-11-08 setuid 샌드박스의 공백 경로** [구현·검증] — E2351 실제 이름공간 제한에서 root/4755 도우미 경로가 공백에서 잘려 종료133, 공백 없는 동일 ZIP은 정상 실행됨을 확인했다. 현재 사용법은 해당 환경에서 공백 없는 폴더에 압축 해제다. 완료 기준: 샌드박스를 유지하는 안전한 경로 해결과 실제 제한/공백 경로의 메뉴·미션·저장·종료 확인. EV-10. [근거](docs/elecpj-linux-verification-2351-20261215.md).
- [ ] **EL-12 보안·외부 접속.** CSP·창 이동/새 창·권한 검사와 외부 접속 감사의 세부 단위는 완료했다. 남은 기능을 구현할 때마다 보안을 확인하고 마지막에 최종 재감사한다. 모드 호환을 위한 CSP 인라인/eval 허용 제약은 EL-12a 문서에 기록했다.
  - 완료: EL-12a CSP(E2177; 실제 모드 iframe·Worker와 캠페인 실행 중 위반0·HTTP 차단, 인라인/eval 허용 제약 기록) · EL-12b 탐색·권한(E2175·E2178; 외부 이동·새 창 차단, 허용 링크 전달, 네 권한의 요청/조회·하위 프레임 거부) · EL-12c 외부 접속 문서(E2179; 링크·OS resolver·LAN·로컬 MCP·글꼴·구 검증 경로 정적 감사). E2179에서 한때 닫은 상위는 E2180에서 최종 재감사 조건으로 다시 열었다. [CSP](docs/elecpj-content-security-policy-2177-20261212.md) · [권한](docs/elecpj-permission-origin-2175-20261212.md) · [실제 창](docs/elecpj-navigation-permission-2178-20261212.md)
  - [ ] **EL-12-01 최종 재감사**<a id="el-12d"></a> (EL-12d) [판정] — 남은 EL-6·EL-8·EL-9·EL-10·EL-11 기능이 끝난 뒤 CSP·IPC/preload·권한·외부 접속 문서를 다시 감사한다. 완료 기준: 최종 감사 기록. EV-12.
- [x] **EL-13 문서·기술 도움말(E1722·E2182~E2183).** EL-13a 실행 파일·도구 사용법(E2182; Windows x64 배포의 실행 파일은 `Netstorm.exe` 하나이고 로컬 서버는 게임에 내장, 개발·패키징·검사 도구) · EL-13b elecpj README 현행화(E1722; 현재 단계 줄은 README 최신화 때 갱신) · EL-13c TechnicalHelp2의 앱 내부 기술 도움말 대체(E2183; 영어·한국어 메인/미션 메뉴, 대응표 두 행 adapt, 웹 기존 메뉴 불변). 맥 ZIP 사용법은 E2270에서 README에 넣었고(macOS 실행 확인은 EL-11-06·07), Linux ARM64 사용법은 EL-11-02에서 실행 확인과 함께 보탠다. [사용법](docs/elecpj-executables-and-tools-2182-20261212.md) · [기술 도움말](docs/elecpj-technical-help-2183-20261212.md) · [README](elecpj/README.md)
<a id="el-single-play-check"></a>
- [x] **EL-SPV-1 Electron 실제 창 싱글플레이 승리·진행 저장 확인(2026-12-11 사용자 결정 등록, 상위 수에 세지 않음).** 개발 실행(EL-SPV-1a E2132)과 새 Windows x64 ZIP 압축 해제본(EL-SPV-1b E2134)에서 각각 새 격리 데이터의 1-1 아군 AI 자연 승리·`Saves/options.cfg` 완료값·별도 프로세스 재시작·실제 1-2 브리핑을 확인했다. 기본 자금·기술·난이도·규칙을 유지했다(E2131 아군 AI 시작 보존 확인). [개발](docs/elecpj-ally-campaign-victory-2132-20261212.md) · [ZIP](docs/elecpj-packaged-ally-victory-2134-20261212.md)
- **사용자 추가 요구 EL-LPRC-1~2(2026-12-06 등록, 상위 수에 세지 않음, EL-LPRC-1·2a 완료 E1922~E1924, 2b 메타맵(EL-LPRC-2-01)은 메타 입력 EL-9-24 뒤).** 체크와 완료 기준은 [0.10](#long-press-right-click)에 있다. 웹 공유 입력 변환(WB-LPRC-2) 위에서 `options.cfg` 교차 호환과 편집기·메타맵 경로를 확인한다.

<a id="el-decisions"></a>

### 7.5 사용자 결정과 남은 대기

- **2026-12-12 공통 사용자 결정: 생산 덱 유닛24개 초과 최소2열.** 네 판본 공통이며 원본과의 의도적 차이다. 웹·Electron은 [WB-DECKCOL-1·EL-DECKCOL-1](#wb-el-deck-columns)로 E2053~E2062에 완료했다. [공통 규칙](docs/production-deck-columns-20261212.md)
- **2026-12-11 사용자 결정 3건(E1905 뒤 정리 보고에 대한 답).** ① Electron 실제 창 싱글플레이 승리·진행 저장 확인을 [EL-SPV-1](#el-single-play-check)로 등록한다(E2132·E2134 완료). ② EL-8b3a2b2c(저장 있는 Yes 복귀)는 별도 Node 검사 단위 없이 EL-9e3c2 실제 두 창 검사와 함께 닫는다. ③ 길게 눌러 오른쪽 클릭 WB-LPRC-1~3·EL-LPRC-1~2를 바로 다음 작업으로 한다(당시 0.1 다음 작업 1, WB-LPRC-4는 D11 보류 유지; E1906~E1924에서 WB-LPRC-1~3·EL-LPRC-1·2a 완료).
- **D-EL-6 확정: LAN 서버 UDP는 첫 bind부터 공유한다.** Electron E1721 정책을 유지했고 사용자 결정에 따라 CPP도 CP1446~1447에서 같게 고쳤다. 남은 것은 수정된 양쪽 실행본의 교차 실물 검사(EL-9-38·39, EV-6)다. [완료 근거](docs/exe/cpp-lan-udp-reuse-1447-20261205.md)
- **D-EL-7 확정(2026-12-04 사용자 결정): `UberReconnect.inc`를 elecpj 대응표에 추가했다**(`port-map-seed.mjs`의 `WEB_SPLIT_UNITS`, `[web-split]`, mp todo). LAN 재접속 분기는 EL-9의 B 묶음(EL-9-11~16)에서 함수별로 판정한다.
- **EL-10b7 완료 기준 확정(2026-12-04 사용자 확인):** 공식 존 서버 대신 로컬 서버로 재현 경로를 정하고, "해당 없음" 판정 기록도 완료로 인정한다. E2173에서 이 기준으로 완료했다.
- **D-EL-1** elecpj 렌더러 번들의 Git 미추적(E1506 기본값). 추적하려면 `.gitignore`와 신선도 검사를 추가한다.
- **D-EL-2 확정(2026-12-01 사용자 결정): 인트로 영상은 당분간 제외한다.** cpppj에는 있고 webpj는 제외했다(E1202). AGENTS elecpj 항목에도 언급이 없으며, 다시 넣으라는 지시가 있을 때 재검토한다.
- **D-EL-3 확정(E1515, 2026-12-01 사용자 지시).** Electron45에서 WebMCP 미지원이면 [electron-mcp-server](https://github.com/ohah/electron-mcp-server)를 사용한다. 선택 대기를 끝냈으며 구현/검증은 EL-7a~c(E2021~E2028; WebMCP 미지원 판정 뒤 electron-mcp-server)에서 끝났다. [근거](docs/elecpj-webmcp-fallback-20261201.md)
- **D-EL-4 확정: Electron 글꼴은 배포판 `fonts/`만.** AGENTS `309ffd034`와 일치하며 일본어도 로컬 TTF를 사용한다. 웹은 2026-12-02 사용자 결정으로 갈무리11 woff2 직접 제공·일본어 CDN의 현행을 유지한다(3.5절, 결정 대기 아님). 다른 OS 패키지도 같은 외장 글꼴을 동봉한다.
- **D-EL-5 첫 Edit 로딩창 우선 지시 완료(E1604~E1606).** 두 열 목록은 원본 배치다. [근거](#el-edit-first-load)
- **AGENTS 남은 줄 — 해소(2026-12-01 사용자 결정):** `3d4fe4701`로 공통 규칙 대상에 elecpj가 들어갔다. ‘Netstorm.exe 외 실행 파일 사용법’ 대상이 cpppj·dotnetpj뿐인 것은 의도다(로컬 서버를 게임에 내장해 elecpj는 별도 실행 파일을 만들지 않음). `wepbj` 오타 수정(`4b9eb5a34`)·배포 스크립트 규칙 해결 경과는 [E1828 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261208-through-wb04-e1828) 7.5절에 있다.
- **D11(공통, 보류, 2026-12-06): 조각 회전 대체 방안.** 길게 눌러 오른쪽 클릭에서 조각을 든 상태의 회전은 변환하지 않으며, 그 대체 방안은 사용자 지시로 보류한다. 사용자가 나중에 결정해 알려 줄 때까지 고르거나 착수하지 않는다. 후보와 권고는 [공통 계약 5절](docs/long-press-right-click-20261206.md#d11), 결정 기록은 [LEFT_JOBS.md 0.2](LEFT_JOBS.md#decisions)에 있다.

## 8. 정리 기록

**2026-12-16 E2425 뒤 문서 정리.** AGENTS.md 정리 규칙1~3을 적용했다. 정리 전 저장소 원문 223,392바이트·SHA-256 `e5a99ef655452fb2103071edc6bd60e21f9f38a472c8aa67e1c3a18f8eb5c599`을 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425)에 보존했다. 지난 정리 `71d1a6df9` 뒤 `aa8eaa5d2`까지110커밋(WB107: E2321~E2425 각1커밋·E번호 공백 없음, 제목에 E번호 없는 `4a05c8edd` fixture 줄바꿈 규칙 교정·`aa8eaa5d2` 일시 중지 인계; 새 단위 문서60개, 정기 회귀42회 가운데 E2334만 문서가 있고 E2364·E2383·E2388·E2398은 단위 문서 없음; CP2: CP1470·1471; CM1: `958e26864`)이다. AGENTS.md 변경이 없어(마지막 `309ffd034`) 7.1 요약은 현행과 맞다.

- **뺀 것(보관본으로):** 머리 일시 중지 인계13줄과 E2334~E2425 단위 문단93개(→ 머리 요약·[재개 전 확인](#resume-check)·2절 주제별 행·A-1 묶음), 0.1 현재 위치 연쇄 문단과 최신 검증 표의 E2351·E2323 행, #next의 E2365 재개 인계와 회귀 중 초안 문단(아직 쓰이지 않은 초안 위치는 EL-9-04·05로), 끝난 순서7(LAN 10행 판정 E2325), 3.6 CP1467~1471 네 줄(→ 한 줄)과 E2320 재검사 문단, 7.4 EL-9-02~04의 E번호 연쇄 경과, `[x]` EL-6-06 줄(→ EL-6 완료 요약), 8절 E2320 정리 기록. 2절 표 뒤쪽 행과 7.4 상위 ‘완료’ 줄의 근거 링크는 2~3개만 남겼고(나머지 77개는 보관본), 0.6 생산 덱·0.10·0.11 완료 줄과 3.4 CP 소비 줄의 세부 ID 나열을 줄였다.
- **새로 넣은 것(③ 분할):** 일시 중지 직전 작업을 평면 ID EL-9-43~52(A-1 NSInfo 실제 HUD 묶음, 앵커 `el-9-nsinfo`)로 나누고 미커밋 초안 파일 목록·적용 시 할 일·한 줄 완료 기준을 붙였다. elecpj 자율 진행 순서1을 이 묶음으로 두고 17단계로 다시 번호를 매겼다(다른 절의 ‘6번 메타 상태’ 참조도 고침). 2절에 E2321~E2425 주제별 행, [ID 대응표](docs/elecpj-task-id-map-20261215.md) 4절에 새 ID와 E2320 뒤 상태 변화를 넣었다.
- **바로잡은 것:** 3.4 cpppj 제품 번호1470→1471, 0.4 fixture manifest1,349→1,350항목(E2383), EV-1 묶음 범위(E2374·E2396 입력·Gump 보고·EL-9-43~52), 7.3 EL-6·EL-9 행 상태, 남아 있던 옛 ID 참조(3.4 `EL-9g2`→EL-9-38·39, 3.6 `EL-9d/g`·`EL-9f`, 0.1 표 `EL-6b`→EL-6-08·09), 사용자 개입 목록의 ‘E2352에서 재개’ 문구(→ 일시 중지 해제 대기). E2321~E2425의 새 항목 EL-9-42·EL-11-08은 체크 깊이 2단계·평면 ID·묶음(EV-5·EV-10) 규칙을 지켰으나 대응표 2절에 EL-11-08 행이 없어 4절에 넣었다.
- **완료 전환:** 없음. EL-6-06(E2407)·EL-9-01(E2323)·EL-9-37(E2325)·EL-11-03~05(E2351)은 각 단위가 이미 표시했다. EL-9-02~05·42·EL-11-08과 NSInfo 부품(E2421·E2423 모듈은 시험에서만 호출, 초안은 Git 제외 미러)은 완료 기준이 채워지지 않았다.
- **재검사:** 웹 대응표1,160행·오류0·partial/todo0·판정 필요0(① 자동5행)·대응표 밖51파일(`port-map` exit0, CP1470·1471 반영 확인), Electron228행 원천 일치(상태 변동 없음)·경계56파일·28곳/15파일, 웹 번들6,152,291바이트가 마지막 웹 소스 변경 E2424와 같은 커밋, 정기 차수(Electron 0/3·Node26 2/4·Node22 7/8)를 0.5 규칙으로 재계산해 일치. 제품 소스/번들 변경과 게임·창 실행은 없다.

이전 정리(2026-12-15 E2320 뒤 구조 재편)의 기록은 [E2425 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261216-through-wb04-e2425) 8절, 그 앞(E2289 정리 기록)은 [E2320 보관본](LEFT_JOBS.webpj.old.md#archive-webpj-20261215-through-wb04-e2320) 8절과 그 앞 날짜별 보관본을 따른다.

<a id="el-cp1472"></a>

### CP1472 사용자 제보 후속 — Edit 장부 경로 이동

- [x] **EL-CP1472-1 장부 이동 호환(E2510).** 전체 검증 뒤 현재 경로를 원자 갱신하며 수정·삭제·Pending·손상·lease·쓰기 실패를 집중 검사했다. 실제 Windows x64 패키지와 사용자 저장소 이동 뒤 Edit 최초/재진입·재시작도 확인했다. [Electron 검증](docs/elecpj-editor-relocation-2510-20261216.md) · [CP1472](docs/exe/cpp-startup-editor-fixes-1472-20261216.md).
- webpj는 Edit 제외라 장부 수정 대상이 아니다. 시작 화면은 비동기 TITLE 상태의 Canvas 출력이고 향상 모드는 잠겨 있어 CPP 동기식 프레임 보류/GDI 리소스 의존과 같은 결함이 없다. WB/EL 기존 중지·재개 순서는 유지한다.
