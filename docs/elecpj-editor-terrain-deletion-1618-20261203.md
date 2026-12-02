# 편집 지형 삭제 연결과 저장 범위(E1618)

## 원문 입력과 범위

cpppj `UserInput.cpp`의 편집 F8 모드는 `Pick(point,0)`을 사용한다. TYPE97 일반 지형은 UNSELECTABLE이므로 일반 선택/F8 대상이 아니다. 편집 Ctrl 우클릭은 `Pick(point,1)`로 이 제한을 건너뛰어 실제 객체 메뉴를 연다. 메뉴의 Destroy는 현재 클릭한 SID를 보관한다. 실제 TEST01에서 일반 선택0·강제 선택 SID26693·TYPE97·owner1·좌표(172,176)를 관측했다.

`UtilityCommandInput::MoveIsland`의 모드6은 LAN 메타의 `ChalSailPos`이며 편집 섬 전체 이동이 아니다. 원문의 섬 창은 후보를 추가하는 드래그만 제공한다. 동봉된 사용자 제작 편집 안내 `originals/d/Lg.english`의 Using the Editor 절도 배치한 섬을 제거할 수 없다고 설명한다. 이는 보조 자료이며 실제 입력 코드와 구별한다. 2026-12-03 사용자가 “원본 동작 범위로 마무리”를 선택했다. 원본에 없는 전체 섬 이동/삭제 신규 기능은 요구하지 않는다. 일반 객체 F8 이동(E1609)·개별 지형 삭제/재생성(E1618)·추가 섬 저장 교차(E1617)를 합쳐 EL-8b4c3를 마감한다.

## 실제 오류와 수정

수정 전 실제 Ctrl 우클릭 → Destroy가 `캠페인 다른 실제 자산 가상 삭제 미연결 TYPE97 SID26693` 오류를 냈다. TYPE97의 실제 생성자 VT는 `0x501dd0`이며 공통 Pre/Post를 사용하지만 캠페인 Session의 제한된 삭제 분배에 포함되지 않았다.

Electron 전용 `session-editor-terrain-deletion.js`를 첫 Runtime 결선 전 편집 서비스에 연결했다. cpppj `AssetDeletionVtables.inc`와 `RawSurfaceAssetDeletion.cpp`의 기본 자산·섬 받침·종유석·noIsland 네 VT만 같은 Core의 기존 virtualDestroy/SurfaceLifecycle에 전달한다. 다른 파생 삭제와 선택 장치는 기존 다음 처리기로 넘긴다. 새로운 World·Pool·지형 삭제 알고리즘을 만들지 않았다. 공유 웹 소스는 바꾸지 않았다.

## 삭제와 저장

수정 후 실제 마우스 삭제는 같은 World의 TYPE97을4,710→4,709개로 줄이고 대상 좌표를 제거했다. 섬 배치 기록은4개로 유지됐다. 실제 Save as → 메인 메뉴 No → 목록 재열기에서는 TYPE97이4,710개로 돌아오고 대상 지형도 재생성됐다. Fort의 Territory 기반 일반 지형 생성과 개별 객체 저장은 별개이며, 현재 형식에 영구 지형 삭제나 섬 전체 삭제를 임의 추가하지 않았다.

검사 도구 `smoke-editor-menus.mjs --terrain-delete`는 실제 강제 선택/메뉴/삭제/Save as/재열기를 수행하고 이 범위를 명시 검증한다. 읽기 전용 지형 탐색만 하는 `--terrain-discover`도 제공한다. 결과는 `elecpj/out/e1618-terrain-delete-final/`에 둔다.

## 검사

실제 보호 TEST01 checkpoint 집중 검사1/1은 현재 가상 표·슬롯 반납·객체 수 감소·원본 파일 보존을 확인했다. Electron 최종 전체375/375(364.635초)·실패/취소/미실행0, lint·대응표210행(todo149/port36/partial3)·경계57파일/직접throw29곳·15파일이 통과했다. Electron 제품/호스트 빌드도 통과했다(52.582초/5.931초). 실제 창 최종 보고서의 페이지/console 오류0·HTTP(S) 요청0이며 삭제/재열기 화면을 확인했다.

cpppj 실제 창은 Electron 삭제 저장본을 읽고 Save/재열기까지 정상 종료했다(24.273초). 두 설치 모두 TYPE97이4,710개로 재생성됐고 전체7,270자산/897다리였다. 이어 실제 Electron 창에서 입력본과 cpppj 저장본을 각각 열어 전체7,270자산 TYPE/owner/F32 위치와897다리 프레임이 모두 일치했다. 근거는 `elecpj/out/e1618-cpp-cross-final/report.json`과 `e1618-electron-cross/report.json`이다. 첫 cpp 검사에서는 예전 기본 다리896 가정 때문에 실패했으며, 실제 Electron의 삭제 전/직후/재열기897 관측에 맞춰 `--expected-bridges 897`로 재검사했다. 제품에 다리를 추가해 맞춘 것이 아니다.

| 자료 | SHA-256 |
| --- | --- |
| cpppj 실행 파일 | `edc80e754f770ec34f066cb3edc9c4a06593ca008efa20b05acc2f8ed0b0baf1` |
| Electron 삭제 저장본 | `8f9c4649744a95df9de1d1e6874a5a0ef4e069813410e4797674bf681169107e` |
| cpppj 저장본 | `3274c8bd3b1cbc8584d1ef7df64a7ab5fe2b1c545c45033cfffaaee7b3599a53` |

cpp 검사 전후 원본 디렉토리 전체 해시와 입력 파일은 불변이다. 완료 범위는 EL-8b4c3b1 원문 지형 삭제 결선/저장 범위이다. 전체 섬 이동/삭제 신규 확장은 사용자 확인으로 범위 밖이며, 다음 단위는 EL-8d1 Test Battle 진입이다.

E1616 정기 웹 전체는 Node26.13.0의7,135/7,135(1,434.161초)에 이어 Node22.23.5도7,135/7,135(1,642.571초) 통과했다. 순차 실행했으며 두 경우 실패·취소·미실행0이다. 해당 로그는 `elecpj/out/e1616-web-tests-full-node26.log`와 `e1616-web-tests-full-node22.log`다.

원본/CD·AGENTS.md·README 개요는 수정하지 않았고 다른 작업의 dotnetpj 변경도 stage하지 않는다.
