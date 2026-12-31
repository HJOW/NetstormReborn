# 커스텀 맵 목록 창의 공통 자료

[공통 계약](../../docs/editor-map-list-contract-20270101.md)의 맵 목록 창을 cpppj·elecpj·dotnetpj가 같게 만들도록 둔 자료다. 게임은 이 파일을 읽지 않고, 세 판본의 시험만 읽는다.

| 파일 | 내용 |
| --- | --- |
| `cases.json` | 화면 높이별 줄 수, 검색과 페이지 계산의 입력과 답. `tools/editor_map_list_cases.py`가 만든다. 직접 고치지 않는다 |
| `texts.json` | 창에 나오는 문구의 여섯 언어 번역. 각 판본의 문구 표가 이것과 같은지 시험한다 |
