# CP1544 — UI 그림·목록·Present 검사 계약

제품1529/11.01 유지. HJOW-Athlon, 마지막 디컴파일 호스트 동일·원문 변경/재디컴파일 없음. 제품 코드 수정 없이 현행 수정 계약을 반영하지 않은 세 검사를 교정했다.

| 사례 | 근거와 교정 | 유지/추가한 독립 대조 |
| --- | --- | --- |
| DialogBodyLayout | [CPP1335](../exe/cpp-japanese-tutorials-1335-20261123.md)의 제품 PATCH 마나 별칭과 CD25프레임 UI 보충을 반영한다. 실제 Tell과 같이 repair=true로 연결한다. | 11그림의 실제 Sprite/선택frame·핫스폿/높이/폭/clip. 보호 CD의25레코드 전체36바이트 추가헤더, 특수분류/원시VFX헤더, 일반 그림 픽셀/투명도. 기존 PATCH 앞8도 일치하며 월드8프레임 유지 |
| HtmlWindowMetadataClient | [NB08](../exe/cpp-known-bugs-status-20261111.md)은 제품에서 전체 링크·끝NUL을 쓰도록 수정됐다. 원문 부분복사를 기대하던 값을 교정한다. | 실제 Config 조회2회·문자열1개/열1·정확한 herf 링크와TAIL/NUL·원래 문자열 바깥 전바이트·cur 제거/c 유지·창 반납 |
| ScreenScroll | [Renderer Present](../exe/cpp-renderer-presentation-20261031.md)가 카메라 표식을 소비한다. Draw 직후는1이다. | Draw 전체16×12·표식1, Present 정확1회 전체16×12·표식0/dirty 반납/PresentCount1 |

최초 추가 대조는 특수 메타 레코드를 그림으로 Decode해1체크가 실패했다. 해당 항목은 원시 헤더로 대조하고 일반 그림은 전체 픽셀/투명도로 비교한다. 인접 필터 이름2개도 처음에는0사례였고, 실제 등록 이름을 확인해 교체했다. 이 실패 원시를 보존하며 성공 수에 포함하지 않았다.

- 최종 CP-REG-7 최초31이름 **전부 통과**. 부분 문자열 필터31개가 실제32실행을 만들며 중복은 결과에 구별했다.
- 인접 **33/33**: 본문7·마나2·HTML파서8·원문 메타1·Client메타11·스크롤4.
- 원문 picture138행·메타128행의 전체 물리 대조 통과, 기존 fixture 불변.
- 보호2,817파일·실제 사용자 폴더·이전 ZIP/대용량6ZIP·제품 EXE 불변.
- 기본 CTest 전체 집계는1545에서 별도 진행한다. 실제 GUI/자연 플레이 확인 추가 없음.

[전후 결과/해시](cpp-ui-contracts-1544-20261221-results.json). 원시는 `extracted/evidence/cpppj/cpp-ui-contracts-1544-20261221-evidence.zip`에만 보존한다. 다음은 전체 회귀와 최종 배포 ZIP이며 보류·사용자 직접 확인 범위는 유지한다.
