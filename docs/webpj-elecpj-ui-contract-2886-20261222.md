# CPP1544 UI 그림·목록·Present 검사 대조(E2886)

제품 변경 없이 `WB/EL-CP1544-1`을 마감했다. 세 계약은 기존 제품에서 충족하며 검사를 보강했다. CPP1335 마나·NB08 목록·Renderer Present를 신규 게임 규칙으로 중복 이식하지 않았다.

| 계약 | 공유 웹/제품 결선과 검증 |
| --- | --- |
| 마나25/별칭 | 기존 별칭8→4/9→5/10→6/11→7/17→9와 월드8프레임을 유지했다. 새 검사는 보호 `originalCD/D/_shapes.shp`를 독립적으로 읽어 UI 보충25개 전체36BYTE 추가 헤더·특수 분류/원시 VFX24BYTE·일반 그림 치수/픽셀/투명도를 대조한다. 앞8 기존 월드 그림도 같다. |
| NB08 전체 목록 | 실제 HtmlWindowMetadata 부모·수정 모드에서 긴 prefix·정확한 herf 링크·TAIL·끝NUL·원래 문자열 바깥 BYTE·열1과 하위 호출 인자를 단언했다. 원문128행 fixture는 유지했다. 실제 Electron 사용자 파일 목록→공유 createTellWindow에서는 정렬된 두 완전한 링크·제목·긴 prefix/TAIL·cur/param 반납·파일 Config 잔류·창 닫기를 검사했다. |
| 카메라 Present | 기존 실제 ClientCameraGlobals→commitCameraTarget→Renderer 연결은 충족했다. Draw 전체16×12·표식1, Present 전체16×12 정확1회·PresentCount1·표식0/dirty 반납으로 단언을 보강하고 CPP의 옛 실패를 설명하던 주석을 최신 계약으로 고쳤다. |

웹의 실제 Tell은 UTF-16 문자열 파이프라인이므로 CPP mutable BYTE 버퍼·끝NUL은 독립 raw 모듈에서 검증하고 제품은 실제 파일 목록/파서/Config 수명으로 대조한다. CPP 전용 VFS 조회 횟수를 다른 구조에 그대로 강제하지 않았다. 첫 통합31중30통과·1실패는 평문 LF가 첫 HTML 변환에서 공백으로 접혀 지시문 삭제가 TAIL까지 소비한 검사 입력 문제였다. 실제 HTML의 br 경계와 최종 LF 계약으로 준비를 고친 뒤31/31이다. 제품은 바꾸지 않았고 실패 원시도 보존했다.

최종 관련 **웹 Node26/22 각51/51·Electron 각14/14**, 양쪽 lint·웹 대응표/분리9/9를 통과했다. E2884 번들 일치 이후 제품/번들 바이트가 그대로임을 확인했다. 보호 CD·기존 HTML fixture·번들은 Git HEAD와 바이트가 같고 웹 대응표는3행 note만 추가했다. [집계/해시](webpj-elecpj-ui-contract-2886-20261222.json), 원시는 `extracted/ui-2886-*.log`다. 실제 창/자연 플레이 확인 추가는 없다.

차수 Electron10/3·Node26 2/4·Node22 1/8을 유지한다. 다음 전체 예상은 웹7,511·Electron4,055다. E2882 LAN CRT15실패·상위 CPP 나머지 계약/메타/LAN 잔여는 미완료다.
