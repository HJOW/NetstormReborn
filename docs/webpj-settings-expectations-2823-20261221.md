# 설정 기본값 전체 기대 교정(E2823)

E2822 전체 회귀의 실패를 `popup.test.mjs`에서 교정했다. 두 난이도 해금 기본값0을 전체 snapshot 기대에 명시하고 키 개수 기대를34→36으로 올렸다. 기존 설정 값·정규화·통지 단언과 비교 강도는 그대로 유지했다. 제품 소스/자산/번들은 바꾸지 않았다.

웹 관련28/28(`popup`·해금·설정 전송·길게 누르기), Electron native 파일7/7, 웹 lint가 통과했다. 로그는 `extracted/webpj-difficulty-2823-focus.log`·`extracted/elecpj-difficulty-2823-focus.log`다. 다음 Node26 전체 재실행이 통과해야 WB-DIFF-03을 닫는다.

이 검사 소스 교정은 비회귀1단위로 센다. 현재 차수는 Electron3/3·웹 Node26 5/4·Node22 6/8이다. Node26 재실행 후 Electron 전체를 순차 수행하고 소스/빌드·실제 창을 겹치지 않는다.
