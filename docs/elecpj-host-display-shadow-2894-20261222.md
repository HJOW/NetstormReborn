# 호스트 화면 그림자 노드로 Gump serial 36 차이 해소(E2894, EL-9-74)

사용자의 답이 없어 EL-9-74의 권장안(그림자 노드 도입, 비교 기준 약화 없음)으로 진행했다. 되돌리려면 이 커밋을 되돌리면 된다. 결정 근거와 CPP 생성 순서 표는 [serial 36 판정](elecpj-lan-serial-origin-2891-20261222.md)에 있다.

## 변경(Electron 전용, 웹 소스·번들 무변경)

- `elecpj/src/platform/host-display-shadow.js`(새): 그리기·입력에 개입하지 않는 기본 Gump 노드를 CPP와 같은 순서·크기로 등록부에 만든다. 메뉴 묶음(부모 명령62 + 돌 버튼 0×0과 배경 73×18 8쌍), 인트로 영상 노드(0×0), 배경 GIF 노드(0×0, 배경 이름이 비면 생략). 실제 Gump 등록부가 없는 시험 대역에서는 아무것도 만들지 않는다.
- `elecpj/src/platform/game-platform.js`: `client.ready`에서 첫 메뉴 묶음(CPP `UberGump` 생성자의 `Compose`, serial 2~18).
- `elecpj/src/editor/netstorm-editor-main-menu.js`: 인트로 `openMovie`에서 영상 노드(CPP `RawMovieControls::Open`, serial 186), State 3 `prefix`의 HUD 설치 뒤 배경 GIF 노드(CPP Uber 루트 `message`, serial 354), `tell`에서 둘째 메뉴 묶음(CPP `Tell→Compose`, serial 355~371).
- 수명은 CPP와 같이 루트 교체가 자식 트리를 반납하게 둔다(별도 반납 코드 없음).

## 효과(E2396 입력의 host 첫 메뉴, 같은 진단 복사본)

| 항목 | CPP | 변경 전 JS | 변경 뒤 JS |
| --- | --- | --- | --- |
| 메뉴 시점 count / serial | 185 / 371 | 167 / 335 | **185 / 371** |
| 첫 살아 있는 HUD(Uber) serial | 187 | 169 | **187** |
| NSInfo 루트 serial | 200 | 182 | **200** |
| 이름 창 count / serial | 221 / 592 | 221 / 556 | **221 / 592** |
| Fort 단계 NSInfo 루트 serial | 385 | 349 | **385** |

기존 E2396 재생은 더 이상 host begin Gump serial(868 대 832)에서 멈추지 않고 이후 단계의 CRT 시계 위치(`CppCrtClockTapeSource.clock`)에서 멈춘다. 그 단계는 EL-9-51에서 이어 조사한다.

## 검사

- 새 `elecpj/tests/host-display-shadow.test.mjs` 4/4(실제 `ClientGumpRoot`로 serial 2~18·크기·재사용·루트 교체 반납·대역 거부).
- Electron 일반 전체 4,045/4,045(기존 4,041 + 새 4), 실패/취소/skip/todo0. LAN 재생 15건은 기존 과거 조기 저장 오라클 차이로 그대로 실패한다(변경 전과 같은 15건, 다른 실패 없음). lint·build·`port-map`(원천 일치)·`boundaries` 통과. 실패 회차이므로 정기 전체 차수에는 합산하지 않는다.
- 원시: `extracted/reg-20261222-e2894b/`(Git 제외).
