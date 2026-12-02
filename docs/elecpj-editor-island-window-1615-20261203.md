# 실제 섬 추가 창과 후보 목록(E1615)

EL-8b4c1c의 제품 창을 연결했다. 실제 편집기의 Edit → Add Island에서 지도·안내문·21개 후보를 표시하며 Done으로 닫고 다시 열 수 있다. 같은 Session의 섬 드롭/월드 변경·이동/삭제/저장은 EL-8b4c2c~3의 후속이다.

## 근거와 연결

`RawMenuEditorIsland.inc`·`EditorIslandWindow.h`의 기준은 `1e8ff82539281da0f3373872159c69b2690d22a7`이다. 앞서 대조한 E1610 배치·E1612 그림/Session·E1613 드래그·E1614 판정 부모를 사용한다. 원본 바이너리나 디컴파일 소스를 수정하지 않았다.

- Electron 전용 `ClientEditorIslandWindow`가 원문432×412 장식 부모, 지도 배경/MetaImage, 숨긴 다중 줄, 제목, 4열 MetaImageList, Done 돌 버튼, 실제 PlacingIslands HtmlBody를 같은 Client Gump에 조립한다.
- 최초 부착→가운데 배치→깊이−80→모달 등록과 Idle 갱신을 연결했다. 원본21행 후보는 저장 Territory20행과 독립이며 각 행의 seed→그림→목록 Add 순서를 유지한다.
- 지도는 같은 설치 Session의 독립14×14 미리보기와 crop0 Image, 후보는 실제 SHP/terrain과 crop1 Image를 쓴다. 기존 Client의 글자/버퍼·분류 캐시·현재 GREEN 팔레트를 빌린다. 안내문 색은 원문005b5dc8의 RGB219/213/203이다.
- 기존 입력 큐의 Add Island 누름만 factory를 호출하고 뗌은 소비한다. 편집 메뉴에서 해당 행을 활성화했다. 원래 Gump 모달 분배가 처리하지 않은 명령은 일반 입력으로 계속 보내므로 새로운 섬 창 뒤의 DelStateFile 같은 명령도 유지한다.
- Done·재열기·State 이탈·부분 생성 실패에서 실제 등록/idle/모달/자식과 비소유 Image 참조를 정리한다. 같은 World를 교체하거나 저장 파일을 쓰지 않는다.
- 목록 선택/취소·Motion은 기존 부모와 실제 목록을 쓰지만 실제 World 드롭 장치는 후속이므로 미연결 지점에서 명시 오류를 유지한다. 아직 섬을 추가할 수 있다는 판정이 아니다.

## 검사

집중 검사는 실제 제품 앱/보호 작업 파일의 State1→공통 확정→Poll4를 사용한다. loaded나 완료 상태를 직접 쓰지 않았다.

- Add Island 뗌/누름, 실제 지도224×224, ID0~20의 후보21개·실제 shape, 일곱 자식/소유 관계, ready/dirty, 동일 World/풀/저장 파일, 추가 Idle의 난수 불변, Done 뒤 등록 개수 복귀와 재열기를 확인했다.
- 최초 집중 실패의 release 입력은 `pushCommand`가 뗌 비트를 지우는 시험 구성 오류여서 실제 `push`로 교정했다. 제품 연결에서 누락했던 최초 GREEN 조회도 현재 팔레트 장치로 연결했다.
- 첫 연관 검사는39/40이었다. 새 맵이 예약한 Add Island 뒤의 저장 질문 No/DelStateFile을 범용 입력창 독점 경로가 버리는 회귀를 확인했다. 섬 창에는 원래 Gump 모달 분배를 유지하도록 교정했고 해당 두 제품 검사2/2가 통과했다(`elecpj/out/e1615-corrected.log`, 33.071초).
- 실제 Electron 제품 창에서 TEST01을 목록으로 열고 메뉴→Add Island→Done을 두 번 반복했다. 지도224×224/후보21개·동일 World/파일·State4, 페이지/console 오류0·외부 HTTP(S) 요청0을 확인했다. 최종 결과는 `elecpj/out/e1615-live-final/report.json`, 화면은 같은 폴더의 `Island-0.png`·`Island-1.png`다. 두 화면의 지도·제목·안내문·목록·Done을 육안 확인했다.

Node26.13.0 Electron 전체371/371 통과·실패/취소/미실행0(296.190초, `elecpj/out/e1615-tests-full.log`)이다. 최종 lint와 build(렌더러83.961초·호스트6.005초)도 통과했다. 대응표210행(todo151·partial3)과 경계57파일/직접throw29곳·15파일이 일치한다. 웹 대응표1,160행의 오류0·partial/todo0도 유지한다.

웹 운영 소스/번들은 변경하지 않았다(5,916,017바이트). Electron 번들은6,150,379바이트이며 Git 제외다. 최신 정기 웹 전체는 E1612 Node26의7,135/7,135, 다음 정기는 E1616 Node26→Node22다. 전체 검사는 빌드 뒤 순차 실행했다. 다른 작업의 dotnetpj 변경은 이 단위에서 수정하거나 stage하지 않았다.

## 다음 단위

E1616 EL-8b4c2c에서 RawIslandAdd와 실제 지형 생성·Population·Graph·Territory 저장 및 camera/revision을 연결한다. 합법 위치 추가/충돌 거부를 실제 창에서 확인한 뒤 이동·삭제·저장/교차 열기로 이어 간다. 사용자 허용 밖의 공격·포획·희생·승리 재현과 물리 환경/사람 검수는 수행 완료로 바꾸지 않는다.
