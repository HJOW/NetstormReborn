# C++ 빌드 (`cpppj/`)

> **현재 상태(2026-11-06):** cpppj는 34경로(Early Missions 6·Priest Training 9·캠페인 16·데모 3)를 플레이할 수 있다. 4차(로컬 MCP·16:9 최대 1920×1080)·5차(사용자 홈 저장 경로)·7차(안티앨리어싱·FSR 1.0)를 구현했고 6차(한국어)는 1차 구현까지 마쳤으며, 3차(LAN 멀티플레이)를 사전 구현하는 중이다. 진행 상황과 단위별 근거는 [README](../README.md#현재-개발-진행상황)와 [인수인계](../LEFT_JOBS.md)를 따른다. 이 문서는 빌드·실행·배포 방법(1~3·7절)과 소스 복원 규칙(4~6절)을 다룬다.
>
> 아래의 날짜별 문단과 3절 앞부분의 날짜별 문단은 2026-10-05~10-13의 작업 기록이다. 그 안의 "최신/다음/후속/남았다"와 실행 허용·금지 조건은 당시 기준이며 현재 상태가 아니다.

2026-10-13 기록(`HJOW-Athlon`): [GumpForm SID 부착·소유 UI 알림·반납](exe/cpp-gump-form.md)을 구현했다. 기존 SID 풀/factory·공통 destroy와 같은 메뉴/등록/Gump 수명에 타입3 생성·DWORD 소유 ID/WORD 부모·종속 체인·부모 삭제 알림/가상 +4 Kill·중첩 Form 삭제/지연 UI 큐·실제 Unpop/반납을 연결한다. 패치 부모0 무동작/CD assert 경로 거부를 구분한다. 두 PE 함수 **20/20개** 정적 내보내기, 라이브러리/실행 파일 **Release 최종 경고/오류 0**. **새 테스트 추가/실행·독립 PE/C++ 풀/필드/알림/중첩 삭제 대조·게임/GUI 실행 미수행**이다. 전체 Form 재구성/다른 Form 수명·서버 전송·다른 파생 Gump +4/내부 재분배·실제 Client/월드 연결·동적 메뉴/전역/명령 큐/OS 입력/자동 raw GUI·건설/미션 완주는 후속이다. 관찰 **523,634개**/대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이며 이번 추가 관찰/대조는 0이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-13**다.

2026-10-13 앞 단계(`HJOW-Athlon`): [controlled 메뉴 항목·제목/머리·CD 문맥](exe/cpp-menu-gump-controls.md)을 구현했다. 같은 controlled/등록/항목/제목 저장소에 일반/체크/자식/구분선·조건/비활성/명령/인자·판본별 색/서식/현재 칸 재조회·fancy 실제 파서·메뉴 없음·CD 자식 8DWORD 전달/선택 부분 정리를 연결한다. 두 PE 함수 **10/12개** 정적 내보내기, 라이브러리/실행 파일 **Release 최종 경고/오류 0**. **새 테스트 추가/실행·독립 PE/C++ 항목/픽셀/문맥 대조·게임/GUI 실행 미수행**이다. 전체 Form/동적 자식·현재 전역/명령 큐/변경 영역/allocator·공용 서식기/포인터 alias·OS 입력/자동 raw GUI/건설·미션 완주는 후속이다. 관찰 **523,634개**/대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이며 이번 추가 관찰/대조는 0이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-13**다.

2026-10-13 앞 단계(`HJOW-Athlon`): [메뉴 출력·선택/하위 입력·객체 부착](exe/cpp-menu-gump-interaction.md)을 구현했다. 실제 배경/글리프/StyleText/장식 SHP 캐시에 선택 배경·구분선·체크/하위 표시를 연결하고, 같은 트리/등록/수명에서 선택 변경·명령/음향·재귀 숨김/동적 Kill·가상 자식 요청/열기/확장·부모 통지/팝업 삭제를 처리한다. Form 경계 뒤 객체 부착 필드/가상 Attach를 추가하고 앞 단계 메뉴/장식 식별값 쓰기를 실제 **+20 command**로 수정했다. 두 PE 함수 **12/13개** 정적 내보내기, 라이브러리/실행 파일 **Release 최종 경고/오류 0**. **새 테스트 추가/실행·독립 원본 입력/픽셀 대조·게임/GUI 실행은 미수행**이다. 제목/머리 포맷·controlled 항목 래퍼·전체 Form·실제 전역/명령 큐/변경 영역 공급·OS 입력/자동 raw GUI·건설/미션 완주는 후속이다. 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-13**다.

> [건물·유닛 한국어 명칭 규칙](korean-unit-names.md)을 적용한다(2026-10-13 도입). 사제·신전·다리·발사기·간헐천·제단·거주 구역(Residence)·고갈된(Empty)은 번역할 수 있고, 그 밖의 이름은 영어 발음의 한글 표기를 쓴다(Workshop은 워크샾, Generator는 제네레이터, Whirlibase는 훨리베이스, Whirligig는 훨리기그, Vander Tower는 반더 타워).

2026-10-13 앞 단계(`HJOW-Athlon`): [메뉴 정상 생성·장식/제목·controlled 시작·수명/Attach](exe/cpp-menu-gump-widgets.md)을 구현했다. 원본 부분 초기화/조건부 생성 입력·실제 장식/다중 줄 제목/현재 Reflow·controlled 칸/할당/idle·선택 통지/40개 스타일 역순 소멸·판본별 화면 밖 Attach 보정·실제 SHP 모서리 원색 픽셀/변경 영역을 같은 Gump 계층에 연결한다. 두 PE 함수 **13/18개** 정적 내보내기, 라이브러리/실행 파일 Release 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 동작/픽셀 대조·게임/GUI 실행은 미수행**이다. 메뉴 실제 Draw/입력/AttachObject·제목 포맷·전체 Form·그림 색 표/회전 VFX·OS 입력·자동 raw GUI/건설·미션 완주는 후속이다. 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-13**다.

2026-10-13 앞 단계(`HJOW-Athlon`): [다중 줄 스타일 파서·버퍼 교체·설정](exe/cpp-scrolling-text-gump-markup.md)을 구현했다. 현재 문맥/호출 간 T 태그·구간별 실제 버퍼/dirty/Redraw·공유 짧은 명령·패치 I/S/T/C/B/E와 CD I/W/T·다중 줄 그림 식/원본 SHP 높이 제한·완료 줄만 문자열 교체·소유 버퍼 교체·선택/줄바꿈/slider/scroll 설정을 같은 계층에 연결한다. 두 PE 함수 **10/11개** 정적 내보내기, 라이브러리/실행 파일 Release 최종 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 동작 대조·게임/GUI 실행은 미수행**이다. 원본 그림 색 표/회전 VFX·Form/메뉴·OS 입력·자동 raw GUI/건설·미션 완주는 후속이다. 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-13**다.

2026-10-13 앞 단계(`HJOW-Athlon`): [다중 줄 TextGump 생성·버퍼 소유·부착/입력](exe/cpp-scrolling-text-gump-widgets.md)을 구현했다. 실제 128칸 버퍼/같은 상태·handler/소유 반납·overlay·Slider 생성/숨김/부착·현재 요청/폭 dirty·Slider step/change·태그/커서/캡처·poll 없는 프레임 y 드래그를 기존 Gump 계층에 연결한다. 두 PE 함수 **9/11개** 정적 내보내기, 라이브러리/실행 파일 Release 최종 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 생성/소유/입력/픽셀 대조·게임/GUI 실행은 미수행**이다. 전체 W 파서·전역/할당/커서 공급·생성 EH·메뉴/Form·자동 raw GUI/건설·미션 완주는 후속이다. 원본 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-13**다.

2026-10-13 앞 단계(`HJOW-Athlon`): [Slider·화살표·손잡이 생성/Draw·일반 VFX 선](exe/cpp-scroll-gump-widgets.md)을 구현했다. 전체 정상 생성/현재 세 자식 부착/초기 값·돌 버튼 삼각형/배경 손잡이 출력·빈 부모 Draw/scalar 수명 분배를 기존 계층과 같은 노드에 연결한다. 일반 8비트 단색 선은 실제 0.32 분수/반 픽셀 클립/원래 시작 위상으로 출력한다. 두 PE 함수 **10/11개** 정적 내보내기, 라이브러리/실행 파일 Release 최종 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 생성/수명/픽셀 대조·게임/GUI 실행은 미수행**이다. 생성 EH·다중 줄 전체 생성/소멸·메뉴/Form·자동 raw GUI/건설·미션 완주는 후속이다. 원본 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-13**다.

2026-10-13 앞 단계(`HJOW-Athlon`): [Slider 값·자식 부착·손잡이 입력/드래그](exe/cpp-scroll-gump-state.md)를 구현했다. 원본 범위/페이지/위치·범위 변경의 위치 두 번 적용·가상 Push/Attach·화살표/트랙 크기·손잡이 rect·부모 통지/캡처/세로 드래그를 같은 Gump 저장소에 연결하고 TextGump 네 Slider 경계에 실제 처리기를 공급한다. 두 PE 함수 **11/11개** 정적 내보내기(구현 8/참고 3), 라이브러리/실행 파일 Release 최종 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 동작/픽셀 대조·게임/GUI 실행은 미수행**이다. 전체 Slider/화살표/손잡이 생성/Draw·다중 줄 전체 생성/소멸·메뉴/Form·자동 raw GUI/건설·미션 완주는 후속이다. 원본 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-13**다.

2026-10-13 앞 단계(`HJOW-Athlon`): [TextGump 한 줄 생성·다중 줄 출력/스크롤/선택](exe/cpp-text-gump-display.md)을 구현했다. 같은 Gump/StyleText/버퍼에 한 줄 생성/수명·내부 클립·dirty/크기 맞춤·가시 줄 기준선·조각 선택·스크롤 요청/slider 콜백 재조회를 연결한다. 실제 두 PE 함수 **22/26개** 정적 내보내기, 라이브러리/실행 파일 Release 최종 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 동작/픽셀 대조·게임/GUI 실행은 미수행**이다. 다중 줄 전체 생성/소멸·Slider·가상 Attach/Input·W 파서·메뉴/Form·자동 raw GUI/건설·미션 완주는 후속이다. 원본 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-12**다.

2026-10-12 앞 단계(`HJOW-Athlon`): [StyleText 다중 줄 버퍼·공백 줄바꿈](exe/cpp-style-text-buffer.md)을 구현했다. LF 완료 줄/미완료 끝 칸과 표시 복제를 분리하고, 원본의 엄격한 폭 비교/동률 분할·space/NUL 포함 복사·첫 단어 강제/빈 줄·현재 태그·그림 가상 복제를 같은 StyleText/FontStore/Markup에 연결한다. 두 PE 함수 **14/16개** 정적 내보내기, 라이브러리/실행 파일 Release 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 동작 대조·게임/GUI 실행은 미수행**이다. TextGump 생성/표시/스크롤/W 파서·메뉴/Form 생성/입력·자동 raw GUI/건설·미션 완주는 후속이다. 원본 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-12**다.

2026-10-12 앞 단계(`HJOW-Athlon`): [StyleText 대괄호 그림·태그·색·그림자·소리](exe/cpp-style-text-markup.md)를 구현했다. 원본 제한 정규식의 부분 검색/우선/greedy 캡처·I 그림 선택/65×60 Fit·T 태그 전달·zone 색/그림자/소리를 공통 조각/실제 자산/설정/재생 계층에 연결하고 .type의 미지정 gumpFrame을 원본처럼 -1로 수정했다. 두 PE 함수 **16/10개** 정적 내보내기, 라이브러리/실행 파일 Release 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 동작 대조·게임/GUI 실행은 미수행**이다. 그림 색 표·TextGump 다중 줄/줄바꿈·메뉴/Form 생성/입력·자동 raw GUI/건설·미션 완주는 후속이다. 원본 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-12**다.

2026-10-12 앞 단계(`HJOW-Athlon`): [VFX 그림의 회전 없는 16.16 배율 출력](exe/cpp-vfx-shape-scale.md)을 구현했다. 원본 정수 꼭짓점/기울기·포함 끝점·축 반전·클리핑·비단위 변환의 치환 후 255 투명/배율 1 일반 분기를 같은 Gump 표면/Markup 캐시에 연결한다. 두 PE 함수 **11/11개** 정적 내보내기, 라이브러리/실행 파일 Release 경고/오류 **0**. **새 테스트 추가/실행·독립 원본 픽셀 대조·게임/GUI 실행은 미수행**이다. 회전 VFX·원본 그림 색 표·대괄호 파서·다중 줄·메뉴 생성/입력·자동 raw GUI/건설·미션 완주는 후속이다. 원본 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-12**다.

2026-10-12 앞 단계(`HJOW-Athlon`): [Markup 그림 조각·SHP·StyleText 체인](exe/cpp-markup-picture.md)을 구현했다. 현재 타입/SHP·WORD 기준점 보정·판본별 축소/NaN·측정·일반 원색/색 치환 픽셀·16.16 출력 요청·복제/소멸을 공통 소유 체인에 연결한다. 두 PE 함수 **14/15개** 정적 내보내기, 라이브러리/실행 파일 Release 경고/오류 **0**. **새 테스트 추가/실행·독립 동작 대조·GUI 실행은 미수행**이다. 확대/축소 VFX 픽셀 커널·원본 그림 색 표·대괄호 파서·다중 줄·메뉴 생성/입력·자동 raw GUI/건설·미션 완주는 후속이다. 원본 관찰 **523,634개**/C++ 대조 **523,374개**/CTest **854개 통과**는 앞 단계 기록이다. 마지막 디컴파일 PC는 **HJOW-Athlon, 2026-10-12**다.

2026-10-12 앞 단계(`HJOW-Athlon`): [StyleText 문자열 조각·짧은 명령·측정/출력 연결](exe/cpp-style-text-fragments.md)을 구현했다. NUL 조각 소유/연결/해제·`~` 명령·기준선/두 번 측정·저장 font 유지 출력·실제 FontStore/팔레트와 메뉴 head를 연결한다. 두 PE 함수 **16/16개** 정적 내보내기, 당시 라이브러리/실행 파일 Release 경고/오류 **0**. 새 테스트·독립 동작 대조·GUI 실행은 미수행이었다. 그림 조각은 위 후속에서 구현했다.

2026-10-12 앞 단계(`HJOW-Athlon`): [MenuGump 항목 작성·측정·전체 레이아웃](exe/cpp-menu-gump-layout.md)을 구현했다. 같은 메뉴 저장소에서 구분선/자식·40바이트 라벨·StyleText 경계·가로/세로 크기·offset과 현재 제목/장식 크기를 처리한다. `BindMenuLayoutText`는 기존 FontStore를 공급한다. 두 PE 원본 분석 자료 **260개**, 두 x87 정상 반환 **548회**, 원본 관찰 누적 **523,634개**. 당시 게임 라이브러리/실행 파일 Release 경고/오류 **0**. C++ 전수 대조는 후속이다.

2026-10-12 앞 단계(`HJOW-Athlon`): [MenuGump 크기·확장 idle·controlled 메뉴 스택](exe/cpp-menu-gump-frame.md)을 복원했다. 같은 Gump 배경/생성/수명/프레임 저장소에서 메뉴 크기·장식 재부착·확장 완료·현재 메뉴 제거/객체 부착을 처리한다. 두 PE 독립 원본 **308개**, 두 x87 정상 반환 **696회**, C++ 대조 누적 **523,374개**. 당시 Release 경고/오류 **0**, 새 C++ **5개**·전체 CTest 내부 **854개·실패 0**(130.73초). 항목 작성/레이아웃 구현은 위 후속에서 진행했다.

현재의 게임 실행·별도 창 작업은 [2026-10-12 사용자 확인 조건](execution-confirmation.md)을 따른다. 아래 날짜별 기록의 “현재 PC” 금지는 당시 호스트·작업의 조건이며, 지금은 현재 호스트와 최신 예외 목록·별도 사용자 지시를 확인해 적용한다.

> 2026-10-05 추가·갱신. **메뉴→캠페인→브리핑→지형/객체·선택/이동→복귀를 연결했다.** 건설·경제·전투·AI·승패·소리·MCP는 후속이다. **cpppj는 Windows 전용이다.** [공용 계층](exe/cpp-reconstruction.md), [자산](exe/cpp-assets-reconstruction.md), [설정](exe/cpp-config-reconstruction.md), [요새](exe/cpp-fort-reconstruction.md), [창](exe/cpp-screen-reconstruction.md), [표시 기반](exe/cpp-renderer-reconstruction.md), [메뉴](exe/cpp-menu-reconstruction.md), [월드/조작의 범위와 제한](exe/cpp-world-reconstruction.md).

**작업 순서는 AGENTS.md의 단계(① 10.78 복원 → ② Windows 10/11 → ③ LAN 멀티플레이·Outpust → ④~⑧ 추가 요구)를 따르며, 현재 순서와 잔여는 [인수인계](../LEFT_JOBS.md) 3절에 있다.** [실제 플레이 복원 계획](cpp-playable-plan.md)과 [기존 로드맵](cpp-roadmap.md)은 1차 복원 당시의 계획과 기반 복원 세부 항목이다. 이 문서는 빌드와 소스 복원 규칙을 다룬다.

2026-10-08 기록(`HJOW-Athlon`): **[Damageable 삭제 준비의 효과·소리 접두와 실제 종속 순회](exe/cpp-damageable-predestroy-reconstruction.md)**를 복원했다. ordinary 진입→붕괴/폭발 효과·현재 좌표의 소리→좌표+0.9999/x87 절삭의 spot→contained 사제마다 해방 소리→현재 권한/flags의 해방 요청→같은 flags의 공통 pre 순서다. 공용 contained 커서는 다음 SID를 먼저 저장하며 현재 타입/kind 전역을 다시 읽는다. 실제 사제 보호막/Carrier·회복 form/Kernel·공통 장부/깊이·SID 반납 합성에도 접두를 연결했다. 새 독립 x86 **4,896개**, 누적 **207,577개**, Release 경고/오류 0·CTest 내부 **311개·실패 0**(91.03초), 감사 **41종 모두 통과**. **파편/소리 출력·종속 해방의 생성/배치·Carrier 전역 후처리의 내부는 외부 경계**다. 기계어 대조도 해방 중간 코드 구간을 명시 대체하며 바깥 조건/좌표/순회/반환만 실제 실행한다. 다음은 해방 좌표/타입 조건·생성/배치 요청·보호막 생성/해제·사제 낙하·전체 공간 수명이다. 일반 사제 Pop/비표면 raw GUI·실제 플레이는 후속이다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`HJOW-Athlon`): **[Carrier 삭제 준비와 실제 contained 조회](exe/cpp-carrier-predestroy-reconstruction.md)**를 복원했다. Damageable 호출 뒤 현재 권한→타입 DWORD/두 WORD 조건의 종속 조회 `(1,0,0)`→0이 아닌 SID일 때 인자 없는 전역 후처리 순서를 보존한다. 직접 조회는 대체 없이 실행하고 Carrier에서는 Damageable/전역 후처리만 외부 경계다. 사제 보호막 조회·회복 form/Kernel·공통 장부/깊이·SID 정리의 기존 두 판본 server/client 합성 검사에도 실제 Carrier를 연결했다. 새 독립 x86 **2,880개**, 누적 **202,681개**, Release 경고/오류 0·CTest 내부 **307개·실패 0**(101.70초), 감사 **40종 모두 통과**. **다음은 Damageable pre/post의 파편·소리·공간 효과와 전역 후처리·보호막 생성/해제·사제 낙하·전체 postPop/공간 효과**다. 일반 사제 Pop/비표면 raw GUI·실제 플레이는 후속이다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`HJOW-Athlon`): **[사제 보호막 실제 조회와 삭제 준비 연결](exe/cpp-priest-forcefield-reconstruction.md)**을 완료했다. 원본 좌표 절삭→flags 0의 일반 finder→DWORD 타입/owner BYTE의 첫 일치 SID를 복원했다. 조회에는 외부 대체가 없으며 preDestroy는 보호막 가상 삭제·Carrier 몸체만 경계로 남긴다. 두 판본 server/client 삭제 연결 검사도 수동 SID 반환에서 실제 조회로 바꿔 회복 form/Kernel·공통 장부·SID 정리를 검사했다(공간 등록은 합성 void 입력). 새 독립 x86 **8,928개**, 누적 **199,801개**, Release 경고/오류 0·CTest 내부 **303개·실패 0**(93.06초), 감사 **39종 모두 통과**. **다음은 Carrier/Damageable 삭제 효과·보호막 생성/해제·사제 낙하·전체 postPop/공간 효과**이며 일반 Pop/비표면 raw GUI·보행 진행/종료·실제 플레이는 후속이다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`HJOW-Athlon`): **[사제 삭제 준비와 회복 form 정리](exe/cpp-priest-destroy-reconstruction.md)**를 복원했다. 사제 목록의 모든 중복 제거→보호막 조회/삭제 요청(flags 0)→Carrier 호출 순서를 유지하며 추상/매장·dead/void·비활성 꼬리를 대조했다. 보호막 공간 조회/가상 삭제의 파생 몸체와 Carrier/Damageable 효과는 외부 훅이다. 두 판본 server/client의 실제 사제 생성자·회복 prefix→ProcessForm/Kernel→삭제·장부·SID 반납을 void 자산에서 합성했다. 새 독립 x86 **6,552개**, 누적 **190,873개**, Release 경고/오류 0·CTest 내부 **299개·실패 0**(100.12초), 감사 **38종 모두 통과**. **다음은 보호막 실제 조회·Carrier/Damageable 삭제 효과·사제 보호막/낙하·전체 postPop/공간 효과**이며 일반 Pop/비표면 raw GUI·보행 진행/종료·실제 플레이는 후속이다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`HJOW-Athlon`): **[사제 회복 이벤트 0x25a와 Kernel 연결](exe/cpp-priest-regen-reconstruction.md)**을 완료했다. 실제 HP getter/setter·최대 HP/6·중립 조건·패치 난수/추적 필드 쓰기를 복원했다. 공간/표시·damageable·중립 동작·패치 검증/측정 하위 효과는 외부 훅이다. 새 독립 x86 **4,539개**는 세 PE의 회복 분기 전체 정상 반환/스택과 C++ 반환/사건/추적·난수/raw 슬롯을 대조한다. 두 판본 server/client 생성자→회복 예약→Kernel→HP 80→113→146→179→200·재예약/정리를 검사했다. Release 경고/오류 0·CTest 내부 **294개·실패 0**(90.47초), 감사 **37종 모두 통과**, 누적 독립 x86 **184,321개**다. **다음은 사제 preDestroy·보호막/낙하·전체 postPop/공간 효과**이며 일반 Pop/비표면 raw GUI·보행 진행/종료·실제 플레이 복원은 후속이다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`HJOW-Athlon`): **[사제 HP/지면 상태 조회와 HP setter](exe/cpp-priest-state-reconstruction.md)**를 복원했다. 패치 signed DWORD/CD signed WORD·절반 HP 경계·권한/소유자 허용·Unpop→좌표 보정→Repop 순서를 보존한다. 지면 조회의 **0.9999f**와 HP 전환의 **0.99999f**를 구별한다. 새 독립 x86 **20,256개**는 조회 대체 없이, setter 공간 효과 두 개만 기록 대체하여 전체 몸체 정상 반환과 C++ 반환/사건/raw 슬롯을 대조했다. 최종 Release 경고/오류 0·CTest 내부 **289개·실패 0**(92.95초), 감사 **36종 모두 통과**, 누적 독립 x86 **179,782개**다. **다음은 실제 회복 이벤트 0x25a·사제 공간 효과/보호막/낙하·전체 postPop/preDestroy**이며 비표면 raw GUI·보행 진행/종료와 실제 게임 플레이 복원은 남았다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[Carrier/Damageable→공통 postPop 직접 호출](exe/cpp-carrier-postpop-reconstruction.md)**을 복원했다. 비최초·비권한 가상 +0xcc→로딩 중 지면 소유자 갱신 조건→같은 flags의 공통 장부 순서를 보존한다. 사제 생성자·소유자·회복 prefix/ProcessForm·Kernel과 실제 공통 비용/통계/깊이를 두 판본 server/client에서 합성했다. 새 독립 x86 **7,344개**는 세 PE의 carrier/damageable 전체 몸체 정상 반환/스택을 확인하며 **+0xcc·지면 갱신·공통 후처리 세 호출만 대체**한다. C++ 사건/좌표 비트/외부 효과 뒤 슬롯 전체가 일치한다. 일반 Pop/Activate의 사제 거부와 공통 raw/Graph/AI 보호를 유지했다. Release 경고/오류 0·CTest 내부 **284개·실패 0**(58.19초), 관련 감사 **6종 통과**, 누적 독립 x86 **159,526개**다. **다음은 사제 HP/지면 상태 조회·실제 회복 이벤트·보호막/낙하·preDestroy**이며 가상 +0xcc와 지면 공간 순회·보행 진행/종료·비표면 raw GUI는 남았다. 사용자 지시의 30분 내 범위로 진행했고 장시간 검사는 인계한다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[사제 postPop의 목록·회복 예약 prefix](exe/cpp-priest-postpop-reconstruction.md)**를 복원했다. carrier 호출 전에 중복 없는 사제 목록 등록→기존 회복 Regular(0x25a) 검색→확보 성공 때 최대 HP로 payload 계산/예약→원래·현재 소유자가 같은 1~8의 상태 칸 초기화를 실행한다. 기존 최대 HP 조회와 실제 ProcessHost/ProcessForm·Kernel을 연결했다. 세 PE/두 x87 정밀도의 새 **7,176개** 관찰과 C++ 목록·소유자 칸·사건·payload 비트·raw 슬롯 전체가 일치한다. 독립 원본 실행은 **carrier 진입에서 중단**, Regular 검색/할당/생성만 대체한다. Release 경고/오류 0·CTest 내부 **278개·실패 0**(57.75초), 관련 감사 **5종 통과**, 누적 독립 x86 **152,182개**다. **다음은 carrier/damageable postPop·사제 회복 이벤트 처리·낙하/경로·preDestroy**이며 보행 진행/종료·비표면 raw 월드는 남았다. 전체 사제 postPop·실제 HP 회복·GUI raw 연결은 아직 미완성이다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[사제 소유자 재정의](exe/cpp-priest-owner-reconstruction.md)**를 복원했다. 현재 소유자 BYTE와 원래 소유자 WORD의 low 7비트/로컬 표식을 구별하고 로딩·전투 모드의 요청 처리/알림 순서를 보존한다. 세 PE의 새 제한 x86 **7,416개**는 대체 함수 없이 사제/공통 지정/알림 전체를 실행했으며 C++ 사건/슬롯 전체와 일치한다. 실제 두 판본 사제 생성자·공통 소유자와 순차 모드 전환, 기존 섬/종유석 분배기 합성을 콘솔에서 검사했다. Release 경고/오류 0·CTest 내부 **272개·실패 0**(62.21초), 관련 감사 **4종 통과**, 누적 독립 x86 **145,006개**다. **다음은 사제 postPop/preDestroy·회복 Regular·낙하/경로 처리**이며 보행 진행/종료·비표면 raw 월드는 남았다. 이번 작업은 GUI 연결이나 포획 플레이 완성이 아니다. 원본 게임/복사본·클론 창 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[Squid 방향 조회·PathProcess 도착 프레임 접두](exe/cpp-path-animation-reconstruction.md)**를 복원했다. 원본의 signed side와 방향 계산, **Unpop(0) → 방향별 첫 물리 프레임 +1 쓰기 → Repop(0x40)**를 보존한다. 세 PE의 새 제한 x86 **6,048개**와 C++ 사건/슬롯 전체가 일치하며 누적 **137,590개**다. 실제 두 판본 raw Unpop/Pop·해시 재등록을 콘솔에서 검사하고, GUI 보행 종료 프레임 계산에 연결했다. Release 경고/오류 0·CTest 내부 **266개·실패 0**(60.46초), 관련 감사 **7종**, world/surface 창 회귀가 통과했다. **건물/walker는 기존 어댑터이며 보행 중 12Hz 임시 타이머·경로 종료는 미복원**이다. 다음은 사제 전용 소유자/postPop·PathProcess 프레임 진행·비표면 raw 전환, 이후 낙하·파편/소리·배치·건설·경제·전투·승패다. 원본 게임/복사본 실행·보호 파일 변경·커밋/푸시 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[raw 표면 월드·GUI·게임 시각 연결](exe/cpp-raw-world-integration.md)**을 완료했다. 본섬 지면·noIsland·다리·받침·종유석·연결 조각은 실제 raw SID/Graph 상태에서 표시하고, 미션 내부 Kernel에 클라이언트의 고정 게임 시각/프레임을 공급한다. 건물·walker는 기존 어댑터이며 전역 Kernel 전체 복원은 아니다. Release 경고/오류 0·CTest 내부 **261개·실패 0**, 관련 감사 **15종 통과**. 기존 창 회귀 4종과 새 raw 표면 창 검사도 통과했다. 정지 중 섬 삭제 예약 유지→재개 뒤 끝 칸 교체/연결 정리→실제 픽셀 변화→미션 재진입 초기화를 확인했다. 실제 10.78/CD **5개 미션 raw 로드**를 확인했고 새 독립 x86 입력 없이 누적 **131,542개 유지**다. **다음은 비표면 객체의 raw 전환·애니메이션 프로세스·walker 낙하·파편/소리**이며 배치·건설·경제·전투·승패는 남았다. 클론 창만 실행했고 원본 파일·AGENTS.md·dotnetpj를 변경하거나 커밋/푸시하지 않았다.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[Graph 활성 섬 생성·다리 가상 삭제·끝 칸 재등록](exe/cpp-surface-graph-integration.md)**을 완료했다. `RawSquidDestroyDispatch`로 원본 가상 +0x10의 hard/debugKeep 삭제 거부를 연결하고, Graph 활성 상태에서 받침/종유석 생성→지연 낙하→끝 칸 생성/삭제/Pop→연결/Regular 정리를 실제 SquidFrame/Display·공통 장부·공간과 함께 검사했다. Release 경고/오류 0·CTest 내부 **257개·실패 0**(62.12초), 관련 감사 **10종 모두 통과**. 실제 10.78/CD 타입·SHP를 사용하는 **두 판본 × 네 흐름 = 8개 모두 통과**다. 새 독립 x86 입력은 없고 누적 **131,542개 유지**. **다음은 raw GameWorld/GUI·Kernel 프레임/게임 시각 연결**이다. 실제 애니메이션·낙하/파편/소리·건설/경제/전투/승패는 남았다. 원본 게임/복사본·클론 창 실행·커밋/푸시 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[SquidFrame 표시 갱신·실제 SHP 크기 공급](exe/cpp-frame-display-integration.md)**을 `MakeSquidFrameHooks`로 실제 SquidDisplay/Unpop/Pop·Renderer에 연결했다. Release 경고/오류 0·CTest 내부 **251개·실패 0**(57.52초), 관련 감사 **4종 모두 통과**다. 실제 10.78/CD 자산의 물리 프레임 **6,950개** 메타데이터와 범위 안 크기 공급 **6,946개**를 확인했고 두 판본 모두 부분 Draw/Present가 통과했다. 새 독립 x86 입력은 없고 누적 **131,542개 유지**다. **다음은 Graph 활성 상태의 끝 칸 생성/삭제/Pop·받침 생성 통합**이다. GUI raw GameWorld·Kernel↔게임 루프·애니메이션 프로세스·실제 낙하/파편/소리·건설/경제/전투/승패는 남았다. 원본 게임/복사본·클론 창 실행·커밋/푸시 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[섬 삭제→지연 낙하→끝 칸 변환→연결 객체 정리](exe/cpp-surface-lifecycle-integration.md)**를 `RawSurfaceLifecycle`과 실제 raw 모듈로 연결했다. 10.78/CD에서 정상 교체·고립 삭제·hard 유지·`0x1000` 보존·표면 삭제의 walker 분배를 확인했다. Release 경고/오류 0·CTest 내부 **246개·실패 0**(60.27초), 관련 근거 감사 **7종 모두 통과**다. 새 기계어 관찰은 없고 누적 제한 x86 **131,542개**는 그대로다. **다음은 SquidFrame→SquidDisplay 표시 갱신과 실제 SHP 크기 공급이다.** Graph 활성 통합·GUI raw GameWorld·Kernel↔게임 루프·낙하/파편/소리·건설/경제/전투/승패는 남았다. 이번 단계 원본 게임/복사본·클론 창 실행·커밋/푸시 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): **[noIsland 최초 등록·3×3 받침 소유자 전파](exe/cpp-islandpostpop-reconstruction.md)**를 복원해 `SquidPostPop`에 연결했다. F 칸에서 받침·종유석을 만들고 H 칸에서 9칸/받침/종유석의 소유자를 맞추는 실제 raw 모듈 통합이 두 판본에서 통과한다. 새 제한 x86 **1,656개**·Release 경고/오류 0·CTest 내부 **240개·실패 0**(100.04초), 누적 **131,542개**·감사 **31개 모두 통과**다. `regiongraph`는 재생성 후 기존 1,536개 fixture가 바이트 단위로 같고 감사도 통과한다. 클론 창 회귀 4종도 통과했다. **GUI raw GameWorld·Graph 활성 통합·Kernel↔게임 루프·낙하/파편/소리·건설/경제/전투/승패는 남았다.** 원본 게임/복사본 실행 없음.

2026-10-08 앞 단계(`VM-W11-CODEX`): [다리/섬 연결·연결 객체 생성·소유자 전파](exe/cpp-bridgeconnect-reconstruction.md), [Squid 프레임 지정](exe/cpp-setframe-reconstruction.md), [섬 받침 preDestroy·noIsland postDestroy](exe/cpp-islandlifecycle-reconstruction.md)를 복원했다. 새 제한 x86 **18,132개**·Release 경고/오류 0·CTest 내부 **234개·실패 0**, 누적 **129,886개**·감사 30개 중 29개 통과다. 클론 창 회귀 4종(window·renderer·menu·world)도 이 PC에서 통과했다. 테스트 매크로 `CHECK`를 함수 호출로 바꿔 전체 재컴파일 때 보이던 C4127 경고 4건을 없앴다. **noIsland postPop·GUI raw GameWorld·Kernel↔게임 루프·Graph 활성 통합·낙하/파편/소리·건설/경제/전투/승패는 남았다.** 원본 게임/복사본 실행 없음.

2026-10-08 후속: [flag 0 첫 연결 이웃·다리 postPop 접두·끝 칸 raw 통합](exe/cpp-neighbor-reconstruction.md)을 완료했다. 새 제한 x86 **1,968개**(이웃/이벤트 1,728 + 접두 240)·Release 경고/오류 0·CTest 내부 **218개·실패 0**(CTest 전체 86.80초), 누적 **111,754개**·감사 **27개 모두 통과**다. 실제 생성/소유자/삭제/Pop과 실행 중 Regular 정리를 콘솔에서 연결했다. **다리 연결 객체/소유자 전파 함수는 콜백 경계이며 GUI raw GameWorld·Kernel↔게임 루프·Graph 활성 통합·실제 낙하/파편/소리·건설/경제/전투/승패는 남았다.** 게임/복사본·클론 창 실행 없음.

**1차 판본은 10.78(2026-10-07 사용자 결정)**이다. 당시 최신: [소유자 지정(vtable +0x74)](exe/cpp-owner-reconstruction.md)을 새 x86 **3,000개**(대체 함수 없음)로 대조하고 다리 이벤트 처리기를 Regular 프로세스에 가상 표 기준으로 연결했다. Release 경고/오류 0·CTest 내부 **211개·실패 0**(103.26초), 누적 제한 입력 **109,786개**다. 기계어 대조 입력을 어느 PC에서나 다시 만들 수 있도록 [Ghidra 내보내기 절차](exe/ghidra-exports.md)를 정리했고 감사 25개가 모두 통과한다. 그 앞서 [다리 이벤트 처리기와 끝 칸 변환](exe/cpp-bridgeevent-reconstruction.md)을 새 x86 **4,653개**로 대조했다. 다리 이벤트 `0x2691`/`0x2692`, 끝 칸 L·M·N·O 변환, 글자별 프레임 구간 표를 복원했고 외부 효과(이웃 탐색·표면 알림·생성·destroy·소유자·Pop)는 훅으로 남겼다. 그 앞서 [객체 부착 프로세스(ProcessForm)·Kernel·Regular 지연/주기 이벤트](exe/cpp-process-reconstruction.md)를 새 x86 **시나리오 360개·연산 5,893개(보강 재생성)**로 대조했다. 프로세스의 Kernel 슬롯과 부모 안의 form SID·종속 체인·form destroy·부모 삭제 때의 정리·Regular 이벤트의 실행/재예약/종료·이벤트 조회를 복원하고 다리 지연 낙하 예약/조회를 올렸다. 보강한 대조 입력 재생성과 [변이 확인](../tools/cpp_mutation_check.py)은 다른 PC로 넘겼다. 다리 이벤트 처리기 몸체·다른 파생 프로세스·AI 부착 통지·raw GameWorld는 남았다. **이번 호스트 `DESKTOP-HJOW`에서는 원본/복사본 게임·업데이터/설치 도구·클론 창을 실행하지 않았다.**

그 앞 기록: [삭제 보상(SP)·SP 저장소·샘 풀](exe/cpp-reward-reconstruction.md)을 새 x86 **7,200개**로 대조했고 Release 경고/오류 0·CTest 내부 **191개·실패 0**(61.41초), 누적 제한 입력 **96,240개**다. 삭제 flags의 수신자에게 비용×비율을 지급하고 해체는 남은 HP 비례로 환불하며 지급하지 않은 가치를 샘 풀에 쌓는 계산과 패치판의 흩뿌린 SP 저장소(SP가 바뀔 때마다 전역 난수 160회 소비)를 복원해 삭제 장부에 연결했다. 그 앞서 [공통 삭제 Graph 분할/Free·주변 표면 Add](exe/cpp-destroygraph-reconstruction.md)(x86 1,728개·CTest 182개)도 연결했다. AI 부착 통지·종속 파생 메서드·파편/소리/낙하·이벤트·raw GameWorld는 남았다. **이번 호스트 `DESKTOP-HJOW`에서는 원본/복사본 게임·업데이터/설치 도구·클론 창을 실행하지 않았다.**

이전 기록: [공통 pre/postDestroy 장부](exe/cpp-destroylifecycle-reconstruction.md)를 새 x86 **1,728개**로 대조했고 Release 경고/오류 0·CTest 내부 **175개·실패 0**(60.85초), 누적 제한 입력 **87,312개**다. 선택/abstract 배치 복구·공급/워크샾/소유자 목록 제거·현재 타입 수 감소·누적 생산 수 유지·unitLost 사건/좌표·판본별 비용 차감을 공통 destroy의 실제 Unpop/SID 반납에 연결했다. 공통 Graph 분할/Free·주변 표면 Add, 실제 보상/SP·AI 통지·종속 파생 메서드·파편/소리/낙하·이벤트·raw GameWorld 연결은 남았다. [공통 삭제 순서](exe/cpp-destroy-reconstruction.md), [일반 탐색](exe/cpp-rawfinder-reconstruction.md), [삭제 훅/낙하 좌표](exe/cpp-bridgeeffects-reconstruction.md), [판본/DevLog 비교](exe/cpp-reference-versions.md)는 앞선 기록이다. **이번 호스트 `DESKTOP-HJOW`에서는 원본/복사본 게임·업데이터/설치 도구·클론 창을 실행하지 않았다.** 이전 클론 창 허용은 해당 작업에만 적용된 이력이다. 창 검증은 다른 허용 PC에 인계한다.

## 1. 두 빌드의 관계

저장소에는 데스크톱 게임 빌드가 둘 있다. 서로의 코드를 참조하지 않지만, dotnetpj는 cpppj 소스를 이식 근거로 삼고 cpppj 실행 파일을 같은 입력의 비교 기준(오라클)으로 쓴다. 웹 클론 `webpj/`(HTML + JavaScript)도 같은 방식으로 cpppj를 기준으로 삼는다([webpj 인계](../LEFT_JOBS.webpj.md)).

| | C# + MonoGame 빌드 | C++ 빌드 |
|---|---|---|
| 폴더 | [`dotnetpj/`](../dotnetpj/) | [`cpppj/`](../cpppj/) |
| 만드는 방법 | 원본을 분석해 만든 기존 클론(동결)을 cpppj 구조를 직역한 새 `Netstorm.Client` 경로로 교체하는 중이다(2026-10-28 계획) | **기존 게임을 디컴파일한 소스를 토대로 C++ 소스를 다시 만든다** |
| 빌드 도구 | .NET 10 SDK (`dotnetpj/Netstorm.sln`) | CMake 4.2 이상 + Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 C++ 도구, **Windows 전용** |
| 플랫폼 | MonoGame (Windows·Linux) | **Win32 API 를 원본처럼 직접 호출**. Windows 구성요소 밖의 외부 라이브러리는 없으며, FSR 1.0 헤더와 SMK 디코더 소스, 14차 QuickJS-ng 엔진 소스는 `cpppj/third_party/`에 동봉한다 |
| 실행 파일 | `Netstorm.exe`(Windows)·`Netstorm`(Linux) | `Netstorm.exe` (CMake 대상 `NetstormCpp`) |
| 상태(2026-11-06) | 기존 경로에서 캠페인 1-1·1-2 근사 플레이. 새 경로는 메뉴 일부와 Fort 적재 부품까지 | 34경로(Early 6·Training 9·캠페인 16·데모 3) 플레이 가능. 4·5·7차 구현, 6차 1차 구현, 3차 LAN 사전 구현 중 |

두 빌드가 함께 쓰는 것은 저장소 루트에 그대로 있다.

* `assets/game-data/` — 클론 게임 데이터 ([클론 게임 데이터](../assets/README.md))
* `fonts/` — 한국어 글꼴 D2Coding
* `docs/` — 분석 문서. 원본 동작에 대한 사실은 두 빌드가 같은 문서를 근거로 삼는다.
* `tools/` — Python 추출·검증 도구, Ghidra 스크립트
* `analyzeManager/` — 원본 게임 자동 탐험 프로그램. C# 으로 쓴 **분석 도구**라서 `dotnetpj/` 로 옮기지 않았다. `dotnetpj/src/Netstorm.Assets` 를 참조하고, 공통 빌드 설정은 `analyzeManager/Directory.Build.props` 가 `dotnetpj/` 의 것을 가져온다.

공통 목표(AGENTS.md)는 영어·한국어, 풀스크린과 16:9·16:10·4:3, 원본 수준의 프레임을 먼저 맞추고 이후 60·120프레임이다.

**cpppj의 방향(AGENTS.md).** 목표 순서는 **1차 10.78 디컴파일 코드를 C++로 최대한 똑같이 복원(멀티플레이·Outpust 제외) → 2차 Windows 10/11에서 오류 없이 실행(전체화면 DirectDraw 오류와 전체화면 종료 후 재실행 오류 수정 포함) → 3차 TCP/IP 로컬 네트워크 멀티플레이(Outpust 포함, 공식 서버 제외) → 4차 로컬 MCP·16:9 최대 1920×1080 → 5차 설정·진행·자동 생성 파일의 `%USERPROFILE%\Saved Games\Netstorm\` 이관과 Edit 맵 목록 무제한·스크롤 → 6차 한국어 → 7차 안티앨리어싱·FSR 1.0 → 8차 Edit 시나리오 편집 UI**다. dotnetpj와 webpj는 cpppj를 분석해 개발하며, 먼저 기존 게임과 완전히 같게 동작하도록 만든 뒤 요구사항을 반영한다. cpppj는 기존 게임 원본을 되살리는 것이 목적이다. 기능 변경을 최소로 하고 **원본과 같은 방식**으로 만든다. 그래서 창·화면·입력은 원본처럼 Win32 API를 직접 부르고, 원본과 다른 호환 처리는 그 이유를 한국어 주석에 적는다. 4차 MCP는 dotnetpj 개발을 위한 게임 분석에 쓴다. **cpppj는 Windows 전용**이고(다른 OS에서는 CMake 구성이 멈춘다) x86-64를 대상으로 하되 Windows 11 ARM도 고려한다. Linux 지원은 C# 빌드의 후순위 목표다. (2026-10-05~10-16에는 3차가 한국어, 4차가 멀티플레이, 5차가 요구사항·MCP였다. 지금 순서는 그 뒤의 AGENTS.md 변경을 따른다.)

## 2. 폴더 구조

원본 exe 의 assert 문자열에는 원본 소스 경로가 남아 있다. 폴더는 그 원본 소스 트리를 따른다.

```text
cpppj/
  CMakeLists.txt          최상위 빌드 정의 (C++20, 테스트 옵션)
  CMakePresets.json       구성 프리셋: vs2026, ninja(컴파일러가 PATH 에 있는 Windows 환경)
  cmake/
    CompilerOptions.cmake 공통 컴파일 옵션 (UTF-8, 경고 수준)
  SOURCE_MAP.md           원본 소스 파일 → cpppj 경로 표 (자동 생성)
  src/
    o/                    원본 \Ns\O\      공용 모듈 (게임 규칙·데이터·프로세스 커널)
    client/               원본 .\          클라이언트 모듈 (화면·입력·소리·메인 루프)
    zacket/               원본 \Ns\Zacket\ 네트워크 패킷
    platform/             새로 쓰는 코드   원본에 없는 보조 기능 (콘솔 출력·BMP/PNG 저장·파일 쓰기·사용자 홈 저장 경로·휴대 배포 시작·녹화)
    app/                  새로 쓰는 코드   실행 파일 진입점 (main.cpp), 로컬 MCP 서버 (McpServer), 임시 검사용 화면 (InspectView)
  third_party/
    fsr1/                 AMD FidelityFX FSR 1 공식 헤더 (MIT, 수정 없음, 7차)
    libsmacker/           인트로 SMK 디코더 libsmacker (LGPL 2.1). NetstormSmacker.dll 을 만든다
    quickjs-ng/           QuickJS-ng JavaScript 엔진 v0.18.0 (MIT, 수정 없음, 14차). 정적 라이브러리 NetstormQuickJs
  tests/                  단위 테스트 (ctest). tests/fixtures 에 원본 x86 대조 자료
```

| 원본 폴더 (assert 문자열) | 파일 수 | cpppj | 내용 |
|---|---|---|---|
| `\Ns\O\`, `c:\ns\o\`, `..\o\` | 75 | `src/o/` | Squid·Template·Player·Kernel·Bridge·RiftType·Config·Xlat·Ai 등. 클라이언트가 `..\o\squid.h` 로 포함하므로 클라이언트 폴더의 형제 폴더다 |
| `.\` (패치판), 폴더 없음 (CD판) | 60 | `src/client/` | ClientMain·UserInput·Gump 계열·Screen·Renderer·Sound·State·Mission 등 |
| `\Ns\Zacket\` | 1 | `src/zacket/` | Zacket.cpp |

파일 수는 두 판본의 assert 문자열에 이름이 남은 것만 센 값이다. assert 가 없는 소스 파일은 알 수 없다. 전체 목록은 [SOURCE_MAP.md](../cpppj/SOURCE_MAP.md)에 있으며 `python tools/cpp_source_map.py` 로 다시 만든다(원본 exe 를 읽기만 한다).

* **파일 이름**: 패치판(10.78)의 문자열은 `Clientmain.cpp` 처럼 첫 글자만 대문자로 바뀌어 있고, CD판(10.72)에는 `ClientMain.cpp`·`RiftType.cpp` 같은 원래 표기가 남아 있다. cpppj 는 **CD판 표기의 첫 글자를 대문자로 한 이름**을 쓴다(CD판에 없으면 패치판 표기). 헤더는 짝이 되는 `.cpp` 의 대소문자를 따른다(`RiftType.h`).
* **한 판본에만 있는 파일**: CD판에만 `Cloud.cpp`·`CloudSystem.cpp`·`Fountain.cpp`·`Look.cpp`·`Markup.cpp`·`Piecegump.cpp`·`Splash.cpp`·`TextGump.cpp`·`Connection.cpp`·`Terr.cpp`, 패치판에만 `Dissolve.cpp`·`Factory.cpp`·`Fierytail.cpp`·`Priest.cpp`·`Fence.cpp`·`Periodicharmer.cpp`·`Totalmade.cpp`·`rifttype.h` 가 나온다. assert 문자열이 있고 없고의 차이일 수 있어서, 그 판본에 그 소스가 없었다는 뜻은 아니다.
* **`_p_*.cpp`**: `_p_gunprocessdata.cpp`·`_p_packets.cpp` 등 10개. 이름으로 보아 자동 생성된 직렬화 코드로 추정한다(확인하지 않았다).
* **포함 경로**의 기준은 `cpppj/src/` 다. 예: `#include "client/ClientMain.h"`, `#include "o/Squid.h"`.
* 지금은 정적 라이브러리 하나(`netstorm`)로 묶는다. `o/` 는 `client/`·`platform/` 을 포함하지 않는 것이 규칙이지만 빌드가 강제하지는 않는다. 라이브러리는 `user32`·`gdi32`·`winmm`·`dwmapi`(창·화면·소리), `shell32`·`ole32`·`mmdevapi`(셸 실행·소리 장치와 녹화), `ws2_32`(3차 LAN TCP), `d3d11`·`dxgi`·`d3dcompiler`(7차 후처리 출력)에 연결된다. 모두 Windows 구성요소이며 `client/` 가 원본처럼 Win32 를 직접 부른다.

## 3. 빌드와 테스트

AI가 게임 또는 클론/도구의 별도 창을 실행할 때는 [실행 전 사용자 확인 조건](execution-confirmation.md)을 따른다(2026-10-12). 지정된 세 시스템에서는 **기존 게임 실행과 별도 창 작업 모두 확인 없이 가능**하다. 게임/창 없는 빌드·정적 분석·단위 테스트는 확인 대상이 아니다.

**2026-10-07 삭제 준비/일반 Unpop 후속:** [일반 다리/섬 해제와 Graph 분할](exe/cpp-graphremove-reconstruction.md)의 새 x86 **1,158회**, x64 Release 경고/오류 0·CTest 내부 **137개·실패 0**을 확인했다. 누적 제한 입력은 **60,258개**다. 새 10.37 전체 3,711개 함수와 삭제 helper를 다시 디컴파일하고 새 독립 SHA 기록으로 검사했다. 전역 소진 복구·건물 부착·파생 삭제/참조 수명·raw GameWorld는 남았다. **최신 사용자 지시로 이번 PC에서는 원본/복사본 실행과 모든 창 검사를 금지한다. GUI 명령은 다른 PC 인수인계용이다.**

**2026-10-07 영역/10.37 후속:** [영역 그래프·일반 다리/섬 비전투 Pop](exe/cpp-regiongraph-reconstruction.md)의 새 x86 1,536회·최종 x64 Release 경고/오류 0·CTest 내부 **134개·실패 0**을 확인했다. 제한 입력 누적은 59,100개다. [새 10.37의 3,711개 함수와 CD 비교](exe/original1037-comparison.md)를 기록하고 세 PE의 실제 함수로 대조했다. CD/10.37은 같은 그래프 배치이며 안내창 분기 한 바이트만 다르다. 일반 다리/섬 Unpop·삭제 분할은 위 후속에서 추가했고 건물 부착·전역 소진 복구·raw GameWorld는 후속이다.

**2026-10-06 raw Graph 후속:** [실제 SID·프레임·해시·spot과 공통 postPop 연결](exe/cpp-rawgraph-reconstruction.md)을 추가했다. Pop의 최종 상태를 쓰기 전에 시험하고 raw graph byte를 갱신한다. x64 Release 경고/오류 0·CTest 내부 132개·새 x86 1,536회가 통과했다. 누적 제한 입력은 57,564개다. 정상 다리/섬의 영역·부착 효과·그래프 삭제 분할/소진 복구·raw GameWorld 연결은 남았다. 이번 단계는 새 GUI 실행 없이 raw 계산/후처리를 검사했다.

**2026-10-06 Graph 계산:** [정수 표면 연결·flood·병합/표 관리](exe/cpp-graph-reconstruction.md)를 추가했다. 당시 Release·CTest 내부 128개·새 x86 2,560회가 통과했다. raw Pop/postPop 연결은 위 후속에서 추가했다.

**2026-10-06 공통 postPop 후속:** [비용 집계·목록·통계와 noGraph 리셋](exe/cpp-postpop-reconstruction.md)을 raw Pop에 선택 연결했다. x64 Release 경고/오류 0·CTest 내부 124개 검사·새 x86 984회와 기존 world 창 회귀가 통과했다. 최신 누적 제한 입력은 53,468개다. 표면 그래프/영역 통지·AI/배치 선택·생산 계산/SP 차감·raw GameWorld 연결은 남았다.

**2026-10-06 표시 활성 후속:** [공통 표시 갱신](exe/cpp-display-reconstruction.md)을 raw Pop/Unpop과 실제 Renderer 변경 표에 연결했다. Release·CTest 내부 120개 검사, 새 x86 1,728회와 두 판본 SHP 헤더 6,950개 읽기를 통과했다. renderer/world 창 회귀도 다시 실행했다. 공통 postPop 영역/소유자/생산 효과와 raw GameWorld 연결은 남았다.

**2026-10-06 당시 실행 기록:** 당시 PC에서는 창이 뜨는 검사를 허용했다. Release 빌드·CTest와 클론 window/renderer/menu/world GUI 스모크를 실행했다. 원본/복사본 게임 프로세스는 실행하지 않았다. 이 허용은 현재 PC의 2026-10-07 창 금지 지시로 대체한다. [raw Pop 후속·실행 검증의 범위](exe/cpp-pop-reconstruction.md).

**2026-10 당시 기록:** 후속 [기본 생성/Take·가상 초기화](exe/cpp-creation-reconstruction.md)는 SID raw 풀과 타입 표에 연결했다. 자산 파생 생성자는 후속 연결했으며 form/process·실제 월드 연결은 남았다. 생성자 표 359행은 964회 새 기계어 호출과 별도로 센다. [자산 파생 생성자 후속](exe/cpp-derived-reconstruction.md)에서 153개 생성자·179개 타입 연결을 추가했다(6,028회). 이어 [raw 일반 공간 해제·non-void Take·firstPop 플래그](exe/cpp-unpop-reconstruction.md)를 표시 비활성 경로에서 연결했다(3,618회, vtable 메타데이터 151행 별도). 섬·다리·건물 부착/파생 효과·표시 활성·실제 Pop/삭제·월드 연결은 남았다. raw +8 word는 섬 번호로 정정했다.

저장소 루트에서 실행한다. Windows 10/11, CMake 4.2 이상, Visual Studio 2026(Insiders 포함) 또는 Build Tools 2026의 C++ 도구가 필요하다. 이전 판의 컴파일러는 구성 단계에서 거절한다(2027-01-02). 외부 라이브러리가 없어 인터넷 연결이 필요 없다.

```powershell
# 생략하면 게임/통합 테스트/전체 선택 메뉴, 빈 입력은 취소
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1
# 메뉴 없이 선택
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1 -Mode Game
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1 -Mode Tests
powershell -NoProfile -ExecutionPolicy Bypass -File .\cpppj\build-cpppj.ps1 -Mode All
```

게임은 테스트 구성을 OFF로 바꾸고 `NetstormCpp`만, 통합 테스트는 ON으로 바꾸고 `netstorm_tests`와 공용 코드/도우미만 컴파일한다. 전체는 ON으로 구성한 뒤 대상을 생략하여 기존 게임/모든 테스트 빌드를 유지한다. 통합 테스트 모드는 별도 집중 실행 파일들의 중복 컴파일을 피한다. 집중 대상만 필요하면 `-Mode Tests -TestTarget netstorm_editor_file_ring_tests`처럼 지정한다. 컴파일과 테스트 실행은 분리되어 있으며 자동으로 게임/검사를 실행하지 않는다.

직접 CMake를 쓰려면 게임은 `cmake -S cpppj -B cpppj/build -DNETSTORM_BUILD_TESTS=OFF` 후 `cmake --build cpppj/build --config Release --target NetstormCpp --parallel 4`, 통합 테스트는 `-DNETSTORM_BUILD_TESTS=ON` 구성 후 `--target netstorm_tests`, 기존 전체는 ON 구성 후 `--target` 없이 빌드한다. 새 빌드 폴더의 기본값은 OFF지만 기존 캐시는 보존된다. 통합 테스트를 컴파일한 뒤 필요할 때 `ctest --test-dir cpppj/build --build-config Release --output-on-failure`로 실행한다. 선택별 명령 전체는 [README](../README.md#c-복원판-빌드와-실행-cpppj-주력)를 참고한다.

스크립트는 기본 Release/병렬4이며 `-Configuration`, `-Jobs`, `-BuildDirectory`, `-Generator`, `-CMakePath`를 지원한다. 상대 빌드 경로는 저장소 루트 기준이다. `-DryRun`은 명령만 표시하고, `-ConfigureOnly`는 구성까지만 한다. `-TestTarget`은 쉼표로 여러 개를 줄 수 있다. CMake는 빌드 폴더를 구성한 것, PATH, Visual Studio에 든 것 순으로 찾아 4.2 이상인 것을 쓴다. 빌드 폴더가 Visual Studio 2022로 구성됐거나 지워진 Visual Studio를 가리키면 캐시를 버리고 새로 구성하며, `package-cpppj.ps1`도 같다(2027-01-02). Windows PowerShell5.1과 PowerShell7에서 쓸 수 있다.

* Windows 에서는 CMake 가 설치된 Visual Studio 를 찾아 쓴다(개발자 명령 프롬프트가 아니어도 된다). 정식판과 Insiders가 함께 있으면 CMake가 그중 하나를 고른다. 직접 정하려면 새 빌드 폴더를 처음 구성할 때 `cmake`에 `-DCMAKE_GENERATOR_INSTANCE="<설치 폴더>"`를 준다. 실행 파일은 `cpppj/build/bin/Release/Netstorm.exe` 에 생긴다.
* **Windows 가 아니면 구성 단계에서 멈춘다**(`cpppj builds on Windows only`). 2026-10-05 이전에는 공용 코드를 Linux 에서도 컴파일해 보았지만, 클라이언트 코드가 Win32 를 직접 부르게 되면서 그만두었다.
* `vs2026`/`ninja` 프리셋은 테스트 ON을 명시해 전체 빌드/CTest 동작을 유지한다. `cpppj/`에서 `cmake --preset vs2026`, `cmake --build --preset vs2026`, 필요하면 `ctest --preset vs2026`를 차례로 실행한다.
* 필요한 도구는 `PREPARE.ps1` 의 "VS Build Tools 2026 (C++)"와 "CMake" 항목으로 설치한다.
* CI(`.github/workflows/ci.yml`)의 `cpp-build-test`는 테스트 ON을 명시하고 기존 전체 빌드/CTest를 유지한다. 빌드는 코어 수만큼 병렬로 하고, 시험이 실패하면 `tools/ci_cpp_test_failures.py`가 실패한 시험만 모아 마지막 단계와 실행 요약에 보여 준다(2027-01-02).

인자 없이 실행하면 실행 파일 옆의 `game\` 또는 실행 파일 폴더에서 `netstorm.tarc`를 찾아 GUI 메인 메뉴를 연다(배포판 배치). 자료가 없으면 안내 창을 띄우고 끝나므로 빌드 폴더에서는 `--run <게임 폴더>`를 쓴다. `--help`는 빌드 정보와 검사 명령 목록을, `--version`은 제품 표시 버전(`NetStorm 11.01`)을 출력한다. 어느 경우에도 원본 게임을 실행하지 않고 복원한 모듈을 사용한다.

```text
  --run: --test-bridge-patterns 3,0,25 (test-only repeating sequence; off restores normal supply)
NetStorm 11.01
  reconstructed from: NetStorm 10.78 (decompiled)
  default maxFPS: 75 (frame interval 0.013333 s, 1ms clock: 14 ms)
  ... (검사 명령 목록)
```

단위 테스트는 외부 프레임워크 없이 `cpppj/tests/TestSupport.h` 의 `TEST_CASE`·`CHECK`·`CHECK_NEAR` 만 쓴다. 테스트 파일을 만들어 `cpppj/tests/CMakeLists.txt` 의 목록에 더하면 된다.

```powershell
cpppj/build/bin/Release/Netstorm.exe --inspect-data originals
cpppj/build/bin/Release/Netstorm.exe --inspect-data originalCD
python tools/cpp_recovery_smoke.py
cpppj/build/bin/Release/Netstorm.exe --inspect-assets originals
cpppj/build/bin/Release/Netstorm.exe --inspect-assets originalCD --cd
python tools/cpp_assets_smoke.py
cpppj/build/bin/Release/Netstorm.exe --config-spec originals missionSpec TEST01
python tools/cpp_config_smoke.py
cpppj/build/bin/Release/Netstorm.exe --inspect-mission originals TEST01
python tools/cpp_fort_smoke.py
cpppj/build/bin/Release/Netstorm.exe --dump-territories originals
cpppj/build/bin/Release/Netstorm.exe --run originals --view TEST01
python tools/cpp_window_smoke.py
python tools/cpp_renderer_smoke.py
cpppj/build/bin/Release/Netstorm.exe --run originals --window
python tools/cpp_menu_smoke.py
python tools/cpp_audio_smoke.py
```

`--run <게임 폴더>`는 클론 창을 띄운다(원본 게임을 실행하지 않는다). `--view`가 없으면 **원본 메인 메뉴**를 표시한다. `--view types|fonts|<미션>`은 기존 독립 검사 장면이다. [메뉴·브리핑의 범위/검사](exe/cpp-menu-reconstruction.md). `--mission <미션 키>`는 메뉴를 거치지 않고 해당 미션 브리핑으로 들어가고, `--set "k=v;k=v"`는 설정을 덮어쓴다(예: `currentLanguage=korean`). `--ui-script steps.tsv --ui-report report.tsv`는 정해진 프레임에 입력을 넣고 `snapshot`(논리 8비트 화면 BMP)·`report`(관측 보고서)를 남기는 검사 스크립트이며 dotnetpj·webpj의 비교 기준으로도 쓴다. 같은 스크립트의 `session-dump` 단계는 그 프레임의 실제 Session/World 상태를 TSV로 쓰고, `--fixed-frame-ms N`은 프레임마다 N ms만 흐르는 가상 시계로 같은 단계표의 두 실행을 같게 만든다(2026-11-09, [형식·결정론](exe/cpp-session-state-dump-20261109.md)). `--mcp`는 게임을 stdio 로컬 MCP 서버로 실행한다(4차, [MCP 기록](exe/cpp-mcp-server-20261106.md)). 창을 띄우는 이 명령들도 [실행 확인 조건](execution-confirmation.md)을 따른다.

**2026-10 당시 기록:** 기존 기반에 `Gump`·`State`·`UberGump`·`GifImage`·`DialogScript`, `TerrainBuilder`·`Player`·`Squid` 일부와 새 `GameWorld`/부분 `UserInput`을 연결했다. 이어 CanonDecoder 다리 모양/추첨과 Bridge 열린 방향·수명 접두 구간을 복원했다. `SurfaceFinder`와 Bridge 확장은 정수 발자국의 flag 8 이웃·양쪽 타입/프레임 연결·붕괴 방문 목록을 계산한다. [표면/재귀의 근거·한계](exe/cpp-surface-reconstruction.md). 당시 CTest는 x86 기대값 **46,156개 입력 사례**(기존 5,365＋다리 18,053＋표면/재귀 3,450＋해시/점유 4,632＋공간 등록 878＋SID 3,168＋base 생성/Take 964＋자산 파생 생성/Take 6,028＋raw 일반 공간 해제/수명 3,618)를 포함한 **112개 내부 검사**다. 공간 등록은 가상/영역 효과의 계약 대체 조건, 새 raw 해제는 표시 비활성·합성 기존 배치 상태이며 대체 함수가 없다. 수명 480개는 접두 구간, 해시 초기화 4개는 할당 없는 경로이며 전체 열린 끝은 패치판만 검증했다. 실제 표면/SID·spot, 배치 UI·전체 붕괴는 아직 월드에 연결하지 않았다. 메뉴/월드는 독립 자료 대조와 클론 창 조작 기록이며 원본 기계어 전체 대조는 아니다. `--mission TEST01`로 같은 브리핑/월드를 검사한다. 원본 모듈 파일이 생긴 것을 모듈 전체 복원 완료로 세지 않는다.

**2026-10 당시 기록:** `SquidHash`의 네 단계 배열/버킷 주소·객체 단계와 `Squid::EffectiveGenus`의 발자국/지붕 보정을 추가했다. [x87 실행 상태·검사·표면 배열의 관계](exe/cpp-hash-reconstruction.md)를 확인한다. 이어 `SquidSpatial`의 next 체인·등록/해제·spot OR/AND·비전투 상태와 등록 지도→정수 SurfaceFinder 전달을 복원했다. [CD 충돌 차이·조건부 기계어 검증·재현](exe/cpp-spatial-reconstruction.md). SID 풀은 후속 복원했다. [판본 경계·FIFO/예측 할당·반납·검증 제한](exe/cpp-sid-reconstruction.md). form/process 생성자·다른 가상/영역 효과·GameWorld 연결은 남았다.

## 4. 디컴파일한 소스에서 C++ 소스를 만드는 절차

재료는 [정밀 디컴파일](exe/decompile-reliability.md)의 결과(`extracted/refined/`, Git 에 없으므로 `tools\ghidra\refine_all.ps1` 로 만든다)와 [모듈 맵](exe/modules.md)이다.

1. **옮길 소스 파일을 고른다.** [SOURCE_MAP.md](../cpppj/SOURCE_MAP.md)에서 cpppj 경로를, [모듈 맵](exe/modules.md)에서 그 파일에 속한 함수 주소를 찾는다. assert 가 없는 함수는 모듈 맵에 없으므로, 주소가 그 파일의 함수들 사이에 있는 이웃 함수도 같이 본다(한 소스 파일의 함수는 exe 안에서 대체로 이어져 있다).
2. **두 판본을 나란히 읽는다.** `python tools/decomp_refine.py --show <주소>` 가 패치판 함수와 CD판의 짝을 함께 보여 준다. 컴파일러가 달라 한쪽이 모호하면 다른 쪽이 답을 주는 경우가 많다. 기준은 **패치판(10.78)** 이다. 두 판본의 동작이 다르면 패치판을 따르고 차이를 주석에 적는다.
3. **신뢰도 등급을 본다.** 머리말의 `[신뢰도 A~D]` 는 "그 주소에 진짜 함수가 있고 경계가 맞는가"에 대한 것이다. D 등급과 `미추정 레지스터` 표시가 있는 함수는 역어셈블(`tools\ghidra\decompile_at.ps1`)로 확인한 뒤 옮긴다.
4. **C++ 로 다시 쓴다.** 디컴파일 출력을 그대로 붙여 넣지 않는다. 뜻이 드러나는 이름과 형식으로 고쳐 쓰고 5절의 규칙을 따른다. 이미 분석 문서(`docs/exe/`, `docs/formats/`, `docs/gameplay/`)가 있는 부분은 그 문서의 이름과 해석을 쓴다.
5. **테스트를 붙인다.** 순수 계산(좌표·추첨·타이머·파서)은 `cpppj/tests/` 에 테스트를 만든다. 원본 데이터 파일을 읽는 코드는 `assets/game-data/` 로 검증한다.
6. `cpppj/src/<폴더>/CMakeLists.txt` 의 목록에 파일을 더하고, `python tools/cpp_source_map.py` 로 표의 상태를 갱신한다.

메인 루프의 뼈대는 [main-loop.md](exe/main-loop.md)에 정리되어 있다: `WinMain`(`FUN_00438dc0`) → 시각 고정(`FUN_00460e90`) → 입력·명령(`FUN_004d62b0`, UserInput.cpp) → 프로세스 커널(`FUN_00471a30`, Kernel.cpp) → 그리기(`FUN_00436450`).

## 5. 다시 만든 코드의 규칙

AGENTS.md 의 규칙(한국어 주석, UTF-8)에 더해 다음을 지킨다.

**주석을 다는 대상과 순서(AGENTS.md 2026-10-10 변경, cpppj·dotnetpj 공통).** 새로 만드는 코드의 **상수·함수·클래스(구조체)·멤버함수·반복문**에 모두 한국어 주석을 단다. 한 주석 안의 순서는 다음과 같다.

1. **설명과 사용법(주 내용)** — 무엇을 하는지, 인자·반환값·호출 조건, 소유권과 수명, 호출자가 지켜야 할 것.
2. **원본 근거** — 아래 "출처 주석"의 원본/소속/범위.
3. **추가·수정 이력** — 언제, 왜 추가하거나 고쳤는지. 항상 맨 뒤에 둔다.

```cpp
// maxFPS 설정값을 프레임 간격(초)으로 바꾼다. 0 이하이면 0.0(대기 없음)을 돌려준다.
// 사용: 설정을 읽은 뒤 한 번 계산해 두고, 프레임 함수의 바쁜 대기(벽시계 − 직전 그리기 시각 < 간격)에서 비교한다.
// 원본: FUN_00435220 @ 00435220 (패치판 10.78) [신뢰도 A] ↔ CD판 FUN_00484ac0 @ 00484ac0 (string/strong)
// 범위: 설정을 읽는 함수 가운데 maxFPS 부분만 옮겼다.
// 이력: (날짜) 추가 — (이유). 고쳤으면 (날짜) 수정 — (이유)를 이어 적는다.
double FrameIntervalSeconds(int maxFps);
```

위는 순서를 보이는 형식 예시다. 2026-10-10 이전에 쓴 코드에는 클래스·멤버함수 주석이 없거나 출처가 설명보다 앞에 오는 곳이 있다(`ClientMain.cpp` 의 같은 함수도 출처가 먼저다). 기존 주석은 **그 주석이 설명하는 대상(상수·함수·클래스·멤버함수·반복문)을 수정할 때** 위 규칙으로 고친다(2026-10-10 사용자 결정). 고치지 않는 대상의 주석을 일괄 소급 정비하지는 않는다.

**출처 주석.** 원본에서 옮긴 함수와 상수에는 근거를 적는다. 설명·사용법 뒤에 둔다. 견본은 `cpppj/src/client/ClientMain.cpp` 다.

```cpp
// 원본: FUN_00435220 @ 00435220 (패치판 10.78) [신뢰도 A] ↔ CD판 FUN_00484ac0 @ 00484ac0 (string/strong)
// 소속: 주소가 Clientdebug.cpp(00434a00)와 Clientmain.cpp(00435e40) 사이여서 ClientMain.cpp 로 추정한다.
// 범위: 설정을 읽는 함수 가운데 maxFPS 부분만 옮겼다.
```

* **원본**: 패치판 함수 주소, 신뢰도 등급, CD판의 짝(있으면 방법/수준).
* **소속**: 소스 파일이 assert 문자열로 확인된 것이 아니면 "추정"이라고 쓰고 근거를 적는다.
* **범위**: 함수의 일부만 옮겼으면 어디까지인지 적는다.
* 전역 변수·상수는 원본 주소(`DAT_005318d8`)를 적는다. 확인하지 못한 해석에는 "(추정)"을 붙인다.
* 원본에 없는 코드(`platform/`, `app/`, 와이드 화면·60/120프레임·한국어 지원)는 파일 머리에 "새로 쓰는 코드"라고 적는다.

**32비트 코드를 64비트로 옮길 때.** 원본은 32비트 x86 실행 파일이고 cpppj 는 64비트로 빌드한다.

* 디컴파일 출력의 `*(int *)(param_1 + 0x1c)` 같은 **구조체 오프셋을 코드에 그대로 쓰지 않는다.** 이름 있는 멤버를 가진 구조체·클래스로 옮기고, 원본 오프셋은 멤버 주석에 적는다. 메모리 배치를 원본과 같게 맞출 필요는 없다.
* 포인터를 `int` 에 넣거나 포인터 크기가 4바이트라고 가정한 코드는 고쳐 쓴다.
* **파일·네트워크 형식**(`.fort`, TAFF, `.shp`, 패킷)은 배치가 바뀌면 안 된다. 구조체를 통째로 읽지 말고 고정 폭 형식(`std::uint32_t` 등)으로 필드마다 리틀 엔디언으로 읽고 쓴다.
* 정수 오버플로·부호·자리 옮김은 원본과 같은 폭과 부호로 계산한다(`int` 32비트, `short` 16비트, `char` 의 부호는 MSVC 처럼 `signed`).
* 원본은 시각을 `double`(초)로 다룬다. 원본과 같은 순서로 계산한다.

**OS 호출(2026-10-05 변경).** 원본과 같은 방식으로 만든다는 원칙에 따라, **원본 모듈을 옮긴 `client/` 의 코드는 원본이 부른 Win32 함수를 그 자리에서 직접 부른다**(`ClientMain.cpp`·`Screen.cpp` 가 견본이다). 헤더에는 `<windows.h>` 를 넣지 않고 핸들을 `NativeHandle`(`void*`)로 넘긴다. `o/`(공용 모듈)는 OS 호출 없이 둔다. `platform/` 은 원본에 없는 보조 기능(콘솔 출력·BMP 저장·파일 쓰기)만 담는다. 원본의 호출 가운데 아직 옮기지 않은 것은 그 자리에 `[원본]` 주석으로 남긴다.

**이름.** 원본 exe 에는 기호가 없다. 형식·함수 이름은 문자열(설정 키, assert 조건식, `.type` 파일의 키)과 분석 문서에서 가져오고, 근거가 없으면 뜻을 설명하는 영어 이름을 새로 짓는다. 네임스페이스는 `netstorm::o`, `netstorm::client`, `netstorm::zacket`, `netstorm::platform` 을 쓴다.

## 6. 정하지 않은 것

* ~~플랫폼 계층의 라이브러리~~ → **정함(2026-10-05): Win32 직접 호출, 외부 라이브러리 없음.** 소리·글꼴·영상·전체화면(DirectDraw)의 방식은 해당 모듈을 옮길 때 원본 방식을 기본으로 정한다 — [창·화면 장치 복원](exe/cpp-screen-reconstruction.md) 1·8절. 그 뒤 인트로 SMK는 원본 32비트 `Smackw32.dll` 대신 동봉한 libsmacker로 만든 `NetstormSmacker.dll`로 재생하고, 7차 후처리는 Windows 구성요소인 Direct3D 11과 동봉한 FSR 1 헤더로 구현했다([AA/FSR 기록](exe/cpp-aa-fsr-20261106.md)).
* ~~설정 저장 위치~~ → **구현 완료(2026-10-05): `options.cfg`는 원본 게임과 같은 시점(시작·변경 저장)과 형식(Windows-1252·XOR)으로 쓴다.** 시작 표시의 조회·생성·메인 버튼 사건의 삭제도 연결했다. [옵션 저장 복원](exe/cpp-options-reconstruction.md). 스모크는 허용한 두 파일을 보관하고 복구한다. **2026-11-05 5차 변경:** 저장 위치를 `<게임 폴더>/d/options.cfg`에서 `%USERPROFILE%\Saved Games\Netstorm\Saves\`로 옮겼다. `!state.dat`·전체화면 표식, 캡처·진단, Editor 작업본·장부, 글꼴 캐시 등 자동 생성 파일도 같은 루트 아래(`Saves`·`CustomMaps`·`Editor`·`Captures`·`Diagnostics`)에 쓴다. 사용자 파일을 설치 폴더 파일보다 먼저 읽고 설치 폴더의 파일은 바꾸지 않으며, 검사·휴대 실행은 환경 변수 `NETSTORM_USER_DATA`로 루트를 바꿀 수 있다([5차 기록](exe/cpp-user-data-root-20261105.md)).
* ~~한국어 글꼴~~ → **구현(2026-11-06, 6차 1차):** D2Coding을 GDI로 한 글자씩 그려 원본 글꼴과 같은 256색 글리프로 캐시한다. 한글은 표시 전용 4바이트 확장 시퀀스로 8비트 글꼴 경로에 싣고, 원문용 부호화(Windows-1252 밖 문자 거부)는 바꾸지 않았다. 번역표 `xlat.korean`(502항목), Options의 Language 메뉴, `.korean` 파일이 없을 때 `.english`로 대체하는 파일 조회를 더했다([한국어 기록](exe/cpp-korean-language-20261106.md)). 미션·팁·도움말의 `.korean` 본문과 한글 메인 버튼 그림은 남았다.
* **원본에 없는 기능과 호환성 수정의 단계.** DirectDraw 오류와 전체화면 종료 뒤 재실행 오류는 2차 목표로 고쳤고, 저장된 전체화면 상태에서 다시 실행해 메인 메뉴까지 정상 진입함을 확인했다(단위563·588). Windows 10에서 확인되면 Windows 11 실기 검증 없이 다음 단계로 넘어간다(2026-10-31 사용자 결정). 와이드 화면은 4차에서 16:9 1600×900·1920×1080 해상도 지원으로 구현했으며 그래픽 크기 스케일은 바꾸지 않는다([해상도 기록](exe/cpp-wide-resolution-20261106.md)). 60·120프레임은 별도 후순위다. 원본과 다른 호환 처리는 그 이유를 한국어 코드 주석에 적는다.
* **옮기는 순서.** 현재 순서와 잔여는 [인수인계](../LEFT_JOBS.md) 3절을 따른다. 아래는 1차 복원 초기에 [후속 복원 계획](cpp-roadmap.md)의 단계별 완료 기준을 따르던 당시 기록이다.
  - 2026-10-05: 파일 읽기·원시 설정·번역, 타입 자산·SHP·프레임 코드/검색, 커널 실행 인터페이스·시계, 팔레트·기본 8비트 합성 일부를 복원했다. 다음은 **Config 치환→`.fort`·타입 연결→TEST01 정적 창→실제 프로세스·입력→캠페인 1-1 플레이**다. 전체 모듈 이식 완료로 보지 않는다.
  - 2026-10-05(이어서): 설정·타입·요새 파일·영역 배치·Win32 창·창 모드 화면·입력 큐·메인 루프 뼈대와 **Renderer·원본 글꼴·커서 표시 기반**을 옮겼다. 다음은 [현재 계획](cpp-playable-plan.md)의 **메인 메뉴/브리핑→실제 월드/조작→1-1 완주**다.
* **다른 클론과 결과를 비교하는 방법.** dotnetpj와 webpj는 cpppj를 같은 입력의 비교 기준(오라클)으로 쓴다. `--run … --ui-script`의 `snapshot` 논리 캡처는 `dotnetpj/tools/cpp_frame_compare.py`로 같은 형식의 캡처와 비교한다([dotnetpj 인계](../LEFT_JOBS.dotnetpj.md) 0.3절 결정 4, [webpj 인계](../LEFT_JOBS.webpj.md)). 실제 Session 상태 전체(SID·TYPE·HP·소유자·Graph·Player·SP·난수)를 내보내는 명령은 아직 없다. `--dump-world`는 저장된 Tutorial 미션의 옛 `GameWorld` 보고서라 이 용도에 쓰지 않는다.

## 7. 배포판 압축파일 만들기

[`cpppj/package-cpppj.ps1`](../cpppj/package-cpppj.ps1)(2026-10-23 신규)이 클론 실행 파일, Visual C++ 런타임 DLL, 원본 10.78 게임 데이터, 한국어 글꼴·번역표, 서드파티 헤더·라이선스를 하나의 zip으로 묶는다(AGENTS.md의 배포판 압축 스크립트 요구사항). 받는 사람은 압축을 풀고 `Netstorm.exe`를 실행하면 된다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File cpppj\package-cpppj.ps1 D:\dist\NetstormReborn-cpppj.zip
```

* **저장 위치.** 첫 매개변수다. 생략하면 실행 중에 입력받고, 빈 값을 입력하면 취소한다(종료 코드 0). 폴더만 주면 `NetstormReborn-cpppj-YYYYMMDD.zip` 으로 만들고, 확장자를 생략하면 `.zip` 을 붙인다.
* **빌드.** 기본 실행은 `NetstormCpp` 대상을 Release 증분 빌드해 모든 CMake 입력을 확인하며 `cpppj/build/bin/Release/Netstorm.exe`를 만든다. `-NoBuild` 로 끄고, `-ExePath` 로 미리 만든 실행 파일을 지정하며, `-DryRun` 은 압축 없이 계획만 보여 준다.
* **구성.** 최상위에 `Netstorm.exe`, 실행 파일이 가져오는 `msvcp140.dll` 등 런타임 DLL과 인트로 디코더 DLL, `Netstorm.bat`(창 모드로 강제)·`Netstorm-SavedMode.bat`(저장된 화면 모드), `README.txt`(한국어·영어 안내), `BUILD_INFO.txt`, `LICENSE.txt`가 들어간다. `fonts\`에는 최신 D2Coding `.ttc`와 라이선스, `lang\`에는 한국어 번역표 `xlat.korean`(6차), `third-party\fsr1\`에는 AMD FidelityFX FSR 1 헤더·MIT 라이선스·출처 설명(7차), `third-party\libsmacker\`에는 SMK 디코더의 라이선스와 대응 소스, `third-party\quickjs-ng\`에는 실행 파일에 정적으로 들어간 QuickJS-ng 엔진의 MIT 라이선스·출처(`provenance.json`)·설명(14차)이 들어간다. `game\`에는 `netstorm.tarc`·`Netstorm.exe`·`d\`·`sound\`·`music\`과, 영상 원천이 있으면 원본 CD 인트로 SMK를 담은 `MOVIE\`가 들어간다. 데이터는 `originals/`에서 읽기만 한다(`-GameSource`로 바꿀 수 있고, 영상 원천은 `-MovieSource`로 지정한다).
* **원본 `Netstorm.exe` 를 넣는 이유.** 클라이언트가 아이콘·커서·로딩 그림 리소스를 이 파일에서 읽는다(`ClientMain.cpp`, `LOAD_LIBRARY_AS_DATAFILE`). 실행하지 않으며 없으면 기본 아이콘과 화살표 커서로 대체된다. `assets/game-data` 에는 이 파일이 없어 데이터 원천은 `originals/` 이다.
* **제외.** 사용자별 상태 파일인 `d\options.cfg`와 `fullscreenStateFile.dat`(남아 있으면 창 모드로 강제된다), 내려받은 지도 묶음의 잔재인 `d\request*.php`는 넣지 않는다. 클론이 읽지 않는 `help\`·`movie\`·`w\`와 원본 DLL·도구도 넣지 않는다.
* **설정·저장 위치(쓰기 권한).** 5차(2026-11-05)부터 설정·진행·캡처·진단·편집 작업본은 설치 폴더가 아니라 `%USERPROFILE%\Saved Games\Netstorm\`에 저장된다. 따라서 압축을 푼 폴더가 읽기 전용이거나 관리자 권한이 있어야 쓸 수 있는 위치여도 실행된다. 설정을 초기화하려면 `%USERPROFILE%\Saved Games\Netstorm\Saves\`의 `options.cfg`와 `fullscreenStateFile.dat`를 지운다. (2026-10-23~11-04 제품은 `game\d\options.cfg`를 썼으므로 압축을 푸는 폴더가 쓰기 가능해야 했다.)
* **런타임 DLL.** UCRT 는 Windows 10/11 에 기본 포함되어 넣지 않는다. 실행 파일에서 발견한 `MSVCP140`·`VCRUNTIME140` 계열만 `VCToolsRedistDir` → Visual Studio 재배포 폴더 → System32 순으로 찾아 동봉한다. 필요한 DLL 을 못 찾으면 오류로 멈춘다(`-NoRuntime` 으로 생략 가능).
* **확인.** [단위580](exe/cpp-executable-name-20261030.md)에서 기본 증분 빌드·새 이름의 ZIP/두 런처·압축 해제본의 새 설치 안내→메인 메뉴 진입을 확인했다. 단위645에서는 제품644 배포본(1,376항목)을 한글·이모지가 들어간 경로에 풀어 실행했고, 단위932~934에서 읽기 전용 설치 실행([5차 기록](exe/cpp-user-data-root-20261105.md)), 단위938에서 한국어 글꼴·번역표를 넣은 배포본(1,379항목)의 압축 해제와 한국어 옵션 메뉴([한국어 기록](exe/cpp-korean-language-20261106.md))를 확인했다. 단위939의 `third-party\fsr1\` 동봉은 DryRun으로만 확인했다. 그 뒤 제품의 배포본, 런타임이 없는 깨끗한 Windows, Windows 11 실기 검증은 남아 있다.
