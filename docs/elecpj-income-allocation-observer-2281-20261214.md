# E2281 — 원격 수입 최초 할당 관측 장치

선택형 LAN 검사 실행본에 `LAN_SCENE_RECORD_INCOME_ALLOCATION`을 추가했다. 제품 원본 파일은 변경하지 않고 검사 사본의 원격 수입 8바이트 할당 호출만 감싼다. 원래 할당 공급자를 정확히 한 번 호출한 뒤 헤더를 쓰기 전 8바이트와 실제 프레임·관측 단계·시각 호출 위치를 기록한다. 격리 `NETSTORM_USER_DATA` 아래 Diagnostics의 새 TSV만 사용하고 기존 파일은 덮지 않는다. 최초 호출이 없는 실행에는 파일이 생성되지 않는다.

Windows MSVC Release에서 관측 실행본과 게임 창을 열지 않는 `income_allocation_probe`를 각각 빌드했다. 독립 검사에서 잘못된 크기 거부, 반환된 바이트와 TSV의 일치, 프레임 11·단계 2·시각 위치 17, 호출자의 오류 상태 복원, 정상 종료 표지와 기존 파일 보호를 확인했다. 검사 도구는 [income-allocation-probe.cpp](../elecpj/tools/lan-scene-oracle/income-allocation-probe.cpp)다. 실제 수집 시에는 기존 시각·프레임 관측도 켜야 하며, 이 장치만으로 자동 재생되지는 않는다.

이 단계는 관측 경로 준비다. 자연 게임의 실제 원격 수입 호출·입력 수집, 동일 입력의 JS 재생, 별도 Session 사건과 건설 기록의 C++ 대조는 여전히 미완료다. 같은 실행의 다른 필드 및 소켓 관측을 함께 쓰려면 해당 기존 선택 항목도 켜야 한다.
