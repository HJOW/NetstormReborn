# 같은 Session의 실제 섬 드롭(E1616)

EL-8b4c2c에서 실제 섬 창의 배치 판정·Drop과 같은 설치 Session의 지형·Population·Graph·Territory 저장을 연결했다. 섬 이동/삭제·Save as 재열기/교차 열기는 EL-8b4c3의 다음 단위다.

## 원문과 접합

- `RawIslandAdd.cpp/.h` 기준 `afe4ce5b45b8c786adba014946185cfec5799ae7`: 원문 CanPlace → record flags&fd → 기본 청크 bounds(1,1,15,15)/owner1 → 현재 섬 count → 실제 Place → 정상 지형 생성 → Population → Graph(false) → 현재 owner Territory 저장 순서를 유지했다. CanPlace의 preview bounds(0,0,14,14)와 실제 World의 기본 bounds를 합치지 않았다.
- `RawCampaignEditorIsland.inc` 기준 `a526af5e42bf5ab7d68099f057139f4800125a2c`: 같은 정상 설치·Editor/Fort·비Battle Session과 독립14×14 지도 관문을 공유한다. `session-editor-islands.js`의 canPlace/drop이 현재 TYPE/frames·같은 World/풀·공유 난수·현재 Template에 연결된다.
- 이미 검증한 Session 설치 부모의 `withPopulation`을 사용해 단일 랜덤 배치/MayPlace·HP·소유권·Pop·생산 통지를 빌린다. 미리보기 사본을 실제 World로 대체하거나 성공값을 합성하지 않는다.
- 같은 앱의 Add Island factory가 실제 Drop, 카메라 중심112/112, 같은 mapRevision DWORD의 원문 증가를 제공한다. 실제 드래그 부모가 목록 이미지 반납·선택 해제·dirty를 처리하고 다음 Idle이 같은 Session 지도를 다시 그린다.
- `mapRevision`은 지속 증가하는 통계값이 아니라 미니맵의 fullRefresh와 같은 저장소다. 실제 렌더러가 소비한 뒤 0으로 쓰므로 제품 화면 검사에서 `이전+1`이 유지될 것을 기다리지 않는다(`raw-minimap-controls.js`의 setRefresh).

## 집중 검사

Node26.13.0 실제 checkpoint/State 공통 확정→같은 Session을 사용한3/3 통과(49.144초, `elecpj/out/e1616-drop-focused.log`):

1. 점유한 독립 preview의 충돌 false에서 record/월드 풀/섬 목록/청크/난수/작업 파일 보존, 실제 World를 preview로 전달하거나 Session 반납 뒤 호출하는 오류.
2. 실제21개 후보에서 CanPlace로 선택한 합법 위치의 섬 count+1, 지형·TYPE89 거주 구역·TYPE158 사제의 새 섬 내 위치, record bit8과 실제 Template의120BYTE Territory 일치, 외곽 파일/loaded 유지.
3. 외부 Graph 장치의 늦은 실패에서 앞선 실제 Place·지형·Population/record를 보존하고 Territory 저장을 실행하지 않는 부분 실패 계약.

첫 검사에서 C++ helper의 `.Section()`을 JS Template의 메서드로 잘못 가정한 시험을 실제 Runtime의 readTerritory로 교정했다. C++ 비Native helper의 unitLost1회와 Native Fort의 소리 억제0회(E1216)를 구별했다. 실제 Native 억제 전역을 바꾸거나 출력만 맞추지 않았다.

## 제품·회귀 검사

최종 실제 Electron 창에서 TEST01 목록→Edit/Add Island→실제 후보 클릭→Motion의 거부/합법 위치→실제 클릭→Done을 확인했다(`elecpj/out/e1616-live-drop-final/report.json`). 거부는 섬4/드래그 유지, 성공은 섬5/드래그0·목록21개 재생성, 같은 World/원래 파일/loaded 유지·페이지/console 오류0·외부 HTTP(S) 요청0이다. 실제 거부/완료 화면 `Island-Rejected.png`·`Island-Dropped.png`도 확인했다.

최초 제품 시험은 합법 위치를 찾자마자 탐색을 끝내 거부 위치를 수집하지 못한 시험 구성 오류였다. 다음 두 시험은 새 섬 생성·카메라/미리보기 갱신을 마쳤으나 fullRefresh가 이전+1로 유지되기를 기다려 시간 초과했다. 관측 보고서의 섬5/드래그0/ready1/dirty0/revision0과 실제 미니맵 소비 경로를 확인해 관측 조건만 교정했으며 최종 실제 창은 통과했다.

Node26.13.0 Electron 전체374/374 통과·실패/취소/미실행0(494.344초, `elecpj/out/e1616-tests-full.log`)이다. lint와 최종 build(렌더러65.020초·호스트15.894초), 대응표210행(todo149·port36·partial3)과 경계57파일/직접throw29곳·15파일도 일치했다. Electron 번들은6,152,176바이트(Git 제외)다. 웹 운영 소스는 변하지 않았다.

**정기 웹 회귀 진행 중:** E1616 주기의 Node26→Node22 전체를 한 작업에서 순차 실행한다(두 웹 전체를 동시에 실행하지 않음). 로그는 `elecpj/out/e1616-web-tests-full-node26.log`·`e1616-web-tests-full-node22.log`다. E1617 진행 중 Node26은7,135/7,135 통과·실패/취소/미실행0(1,434.161초)로 완료했고 Node22를 실행 중이다. Node22는 아직 완료로 세지 않는다. Electron 편집 기능의 집중/제품/전체 결과와 별개인 정기 관문으로 추적하며 완료 뒤 현행 인계를 보완한다.

웹 운영 소스/번들·원본/CD·AGENTS.md·README 개요는 수정하지 않았다. 다른 작업의 dotnetpj 변경도 이 단위에서 수정하거나 stage하지 않는다. 사용자가 제외한 스테이지의 공격·포획·희생·승리를 재현하지 않았다.

## E1618 정기 회귀 후속

E1616에서 시작한 순차 웹 전체 검사는 Node26.13.0의7,135/7,135(1,434.161초)에 이어 Node22.23.5도7,135/7,135(1,642.571초) 통과했다. 두 검사 모두 실패·취소·미실행0이다. 진행 중 표기는 이 후속 기록으로 갱신한다.
