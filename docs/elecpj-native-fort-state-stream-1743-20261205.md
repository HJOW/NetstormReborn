# E1743 — NoWorld 현재 Template stream과 State

EL-9c3c2a2를 구현했다. NativeFortSnapshot.cpp의 MakeNativeTemplateState·GetNativeFortTemplateState와 SnapshotCall의 Manager/Remember/Resolve/CheckManager/Create/Write/Access를 기존 실제 Template9에 연결했다. 새 State 서비스는 같은 헤더·현재 State/이름·현재 links.mission·진단을 빌리는 순수 view다. 새 stream 표는 한 동기 저장 호출 동안 Create/Select 반환값만 보관한다. World/Session·loaded·게임 모드 자격을 추가하지 않는다.

자연 Client와 facade의 `getFortTemplateState(slot)`와 `createFortSnapshotStreams()`가 같은 실제 Template를 사용한다. 반환된 State bytes는 그 Template가 소유하며, stream 표도 실제 manager/섹션/생성 수명을 그대로 가리킨다. 가변 반환 객체를 보관할 때와 resolve할 때는 CPP의 값 반환처럼 사본을 사용한다. 현재 선택이 바뀌어도 원래 반환을 새 current로 교체하지 않는다.

## 현재 조회와 부분 효과

Manager는 선택 위치마다 현재 슬롯 첫 DWORD를 읽고 CheckManager는 고정 슬롯의 현재 별칭만 검사한다. 일반 Write와 인라인 Access는 기존 CampaignTemplateStorage·MemStream 몸체를 사용한다. 다른 섹션 생성 시 원래 꼬리 stream의 압축이 선택되면 보관한 stream의 추가 쓰기도 용량 진단으로 실패할 수 있다. CPP와 같이 그 실패와 앞선 쓰기를 보존한다. 같은 이름 재생성이나 manager 반납 후에는 이전 stream의 생성 수명이 무효다. 빌린 헤더만 반납하면 실제 owner의 stream은 유지한다.

State Get는 현재 헤더/manager·State 선택/pos0·빈 State 초기화·최소28BYTE 확장 순서를 기존 RawPlayerTemplateState와 실제 Template의 InitializeState/EnsureStateSize에 연결한다. 진단의 식/파일/줄을 CPP와 같게 전달하고 정상 복귀 뒤 현재 manager를 다시 사용한다. 기본 할당 입력은 기존 `currentAllocationBytes` 웹 적응이다. 별도 초기값을 만들지 않으며, 검사는 명시0xa5 입력을 사용해 미작성 BYTE와 flags 상위 비트가 유지되는지 확인한다.

CPP의 CurrentAllocationBytes는 실제 malloc의 미정 BYTE를 읽는다. 빈 State 사례에서만 첫28BYTE 중 byte0 상위5비트와 미작성 구간1~3·10~11·18~21·26~27을 관측에서 제외한다. 원문이 쓰는 byte0 하위3비트와4~9·12~17·22~25는 그대로 비교한다. 28 이후와 기존/확장 State의 모든 BYTE는 그대로 비교한다. 미정 바이트를 게임 값0으로 정하는 변경이 아니다.

처음 관측에서는 cursor.end만0으로 쓴 사례도 초기화 대상으로 분류했지만 실제 State 선택이 원래 섹션 end를 복원하므로 제외 범위를 바로잡았다. 최종 v2에서는 `empty`만 미정 BYTE를 제외한다. 최초 v1 관측은 덮어쓰지 않고 Git 제외 `elecpj/out/e1743-observer-v1/`에 보관했다. 명시 할당 시험도 실제 State 섹션을 재생성해 빈 입력을 만들었다.

## CPP 관측

실제 NativeFortSnapshot.cpp를 직접 컴파일하고 기존 라이브러리의 실제 Client·RawSurfaceStorage·CampaignTemplateStorage를 사용했다. 비const Client의 공개 저장소 필드 대여에 독립 입력 저장소를 설치하고 GetNativeFortTemplateState를 호출한다. stream 사례는 같은 실제 Template의 공개 CreateSection/WriteSection/Borrow/Clear를 직접 호출해 관측한다. private SnapshotCall의 토큰 번호를 모방하지 않는다. 게임 Run/창/음향·World·파일 저장은 실행하지 않는다.

18사례/54행은 기존28/40BYTE, 짧은1/27BYTE, 실제 빈 State, 선택 전 cursor.end0, 같은/짧은 manager 빌림, manager0 진단/복구/실패, 슬롯9/-1·없는 Template, 다른 current 생성 후 원래 stream 쓰기의 용량 실패, 같은 이름 재생성, 빌린 헤더/실제 owner 반납을 포함한다. 결과·예외·진단 trace와 두 현재 State의 존재/present/pos/end/전체 BYTE를 대조한다.

```powershell
cmake -S elecpj/tools/native-fort-state-stream-oracle -B elecpj/out/e1743-native-state-stream -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1743-native-state-stream --config Release
node elecpj/tools/native-fort-state-stream-oracle.mjs elecpj/out/e1743-native-state-stream/Release/native-fort-state-stream-oracle.exe 새TSV
```

fixture는 `elecpj/tests/fixtures/native-fort-state-stream-cpp-20261205-v2.tsv`와 `.tsv.json`이다. SHA-256은 `261a9a78a9dea9a12c3e2ff28a16b148e8089fa7c24f02f64c8e8d00d0a43ebb`다. 관측 제외 범위·현재 CPP/라이브러리/EXE/DLL·수집기·독립 입력/빌드 해시를 함께 기록했다. 수집 소스와 checkout의 LF를 고정한다. 원본/CD·CPP 제품·기존 fixture는 수정하지 않았다.

## 자연 Client와 검사

독립 통합 시험은 무효 슬롯/stream과 manager 불일치의 쓰기 전 실패, 반환값 사본의 외부 변경, 다른 current 뒤 일반/인라인 writer, 재생성 뒤 이전 수명 거부, 명시 미정 입력의 보존을 검사한다. 실제 일반 Fort 준비 뒤 World 없는 Client에서도 같은 State의 최소 확장과 원래 반환에 대한 쓰기를 확인했다. State next와 World는 그대로이며 최종 Client 반납 뒤 새 getter/stream 공장을 거부한다.

최종 집중4/4(7.7693557초)를 통과했다. Node22 집중3/3(2.0572099초), lint, Electron renderer/host 빌드50.214/10.976초, 실제 Client/메타·일반 Fort·CS·옵션 창·대응표/경계 관련52/52(41.3939116초), 웹 분리2/2(3.7902378초)도 통과했다. 번들은6,347,606BYTE이며 실패·취소·미실행·todo는0이다. 빌드와 host 번들 소비 검사는 순차로 진행했다. 다음 Electron 전체와 웹 Node26→Node22는 E1744다.

NativeFortSnapshot은 여전히 partial이며 순수 cursor(a3)·기본/Deck/Core·객체/지형·전체 저장/Notify(b~d)는 해당 후속에 남는다. 대응표211행 port98/adapt25/partial5/todo70/skip12/-1과 웹 경계57파일/직접 throw29곳·15파일은 유지한다. 공유 웹 소스/번들은 바꾸지 않았다. 이번 단위는 실제 공격/포획/희생/승리를 실행하지 않는다.

Git 제외 로그는 `elecpj/out/e1743-{cpp-configure,cpp-build,focused,natural-client,node22,lint,build,related,separation}.log`다.
