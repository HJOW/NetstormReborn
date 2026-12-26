# CP1582 — 모드 튜토리얼 예제의 실제 실행

2026-12-26, 작업·마지막 디컴파일 PC HJOW-Athlon. 제품 CP1579 / ZIP1580의 압축 해제본을 사용했다. 새 빌드·디컴파일·제품 수정은 없다.

`tools/cpp_moddev_examples.py`로 `moddev/examples/`의 세 패키지를 실제 WB/Acorn 검증기로 정규화하고, 각각 새 `extracted/` 사용자 루트의 Mods·Saves/mods.json을 준비했다. 제품은 파일·패키지 원문·AST를 다시 검증하여 설치/활성 상태를 읽었다. 이는 OS 파일 선택기를 통한 가져오기를 다시 검사한 것은 아니다.

각 예제를 실제 Tutorial2에서 실행하고 표시된 브리핑만 정상 MCP 입력으로 닫았다. 전투·포획·희생·승리 재현은 하지 않았다.

| 예제 | 실제 결과 |
| --- | --- |
| 01-observer | guest 생성/등록/시작 각1, 활성1, start와 tick, 실제 시각 차4.196초, 종료0 |
| 02-modules | 두 파일을 실제 모듈 로더로 적재, guest 각1, start·tick·난수 표본, 종료0 |
| 03-selection | p 입력 request·queued 결과·실제 자기 사제(TYPE158) 선택, guest 각1, 종료0 |

최초 실행은 사제 TYPE을 1로 잘못 단언해 마지막 예제만 실패로 기록됐다. 실제 관측은 이미 TYPE158·소유자1·HP100이었다. `RawCarrierArrival.h`·`RawConstructionNotice.h`의 패치판 사제 번호158과 대조해 검사기를 교정하고 마지막 예제만 다시 실행하여 통과했다. 최초 실패와 재검사는 [결과 JSON](cpp-moddev-examples-1582-20261226.json)에 모두 보존했다. 전체 예제를 재실행했다고 세지 않는다.

AGENTS.md·originals·originalCD·설치본 총3,956파일의 목록과 SHA256은 두 실행 전후 모두 같다. 실제 사용자 저장소는 사용하지 않았고 자기 자식만 종료했다. 화면·원시 MCP·로그는 `extracted/cpp-moddev-1582/`·`extracted/cpp-moddev-1582-selection/`에 보존한다. 선택 예제의 실제 캡처도 확인했다.

CM-DOC-1을 완료하고 DN-MODDEV-1·EL-MODDEV-1에 공통 문서 준비 완료를 전달했다. 다른 판본의 예제 실행·배포 검증으로 확대하지 않는다. 다음은 CM-DOC-2 게임 도움말이다.
