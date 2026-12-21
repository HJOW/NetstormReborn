# Electron 새 ZIP 생산 비용 확인(E2829)

EL-COST-1을 완료했다. 소스 `2d010e835`에서 Windows x64 ZIP을 새로 만들고 압축 해제한 실제 `Netstorm.exe`를 여섯 번 독립 실행했다. 공통 TYPE 두 파일은 ZIP의 `resources/data/d`에 원천과 같은 바이트로 포함된다. 기존 패키지 검증기의 아이콘·버전·글꼴·manifest 전 자산 해시 검증도 통과했다.

- ZIP: `extracted/elecpj-cost-2829/Netstorm-11.01-win-x64-2829.zip`,315,150,760바이트·2,254항목.
- ZIP SHA-256: `d6ab039b8626b9dff9e68f2fc167f98aa2413ff87d22f28ba978d3cf4aa222ad`.
- EXE SHA-256: `9c3f651dd0d5d4de21583b8a9fcc3e75e0936b6f9b4a2efbf8e4c106649ecf39`.

각 사례는 새 사용자 폴더의 native options.cfg를 사용했다. 일반 배포 렌더러에 `fixed=25&aspect=4:3&lang=english`로 진입해 [공유 UI 검사](../tools/testing/unit-cost-ui.mjs)를 실행했다. Tutorial5의 실제 공장 우클릭·지식 등록·생산 재고 취득·지도 클릭을 사용하고, 성공은 실제 소유 유닛의 건설 중 비트 해제까지 확인했다. 미션 선택과 시작 SP만 검사 입력으로 지정했다. 별도 디버그 번들/패킷·승패·HP 주입은 사용하지 않았다.

| TYPE | 시작 SP | 종료 SP | 완성 유닛 |
| --- | ---: | ---: | ---: |
| sunArcher | 199 | 199 | 0 |
| sunArcher | 200 | 0 | 1 |
| sunArcher | 201 | 1 | 1 |
| sunBlocker | 299 | 299 | 0 |
| sunBlocker | 300 | 0 | 1 |
| sunBlocker | 301 | 1 | 1 |

정보창 가격은200/300이며 해당 PNG와 실제 완공 PNG를 열어 확인했다. pageerror·console error·관측 중 외부 HTTP 요청0, 독립 게임6회 모두 정상 종료0이다. 공격·포획·희생·승리는 수행하지 않았다. [결과 JSON](elecpj-unit-production-cost-2829-20261221.json)

[재현 도구](../elecpj/tools/smoke-unit-cost-packaged.mjs)는 명시한 압축 해제본과 새 출력 폴더를 받는다. 원시 로그는 `extracted/elecpj-cost-2829-package.log`·`elecpj-cost-2829-runtime.log`, PNG/사례별 사용자 자료는 `extracted/elecpj-cost-2829/runtime/`에 있다. 기존 사용자 저장 경로를 사용하지 않았다.

새 검사 도구의 Electron lint, 패키지 스크립트의 양쪽 production 빌드를 통과했다. 공유 제품 소스/번들은 E2827과 같으며 웹 Node22 전체도 E2828에서7,437/7,437 통과했다. 이 비회귀1단위 뒤 차수는 Electron3/3·Node26 3/4·Node22 1/8이고 다음은 Electron 전체 회귀다. 다른 CPP 변경/언어 실제 관측·다른 OS/장치·AI 부족 자금 조사는 각각의 잔여를 유지한다.
