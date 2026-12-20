# 두 유닛 생산 가격 검증 1497

[1496](cpp-production-costs-1496-20261221.md)의 제품에서 실제 튜토리얼 5 생산 정보창에 스톤 타워 `Cost: 300`, 썬 디스크 발사기 `Cost: 200`이 표시되는 것을 확인했다(`extracted/cpp-cost-menus-1497/`). 원본 TYPE 비용과 나머지 TYPE 비용을 보존하면서 사용자 생산 시 표시·차감이 일치한다.

격리된 실제 창 여섯 경로를 재실행할 수 있도록 [검사 도구](../../tools/cpp_unit_cost_runtime_smoke.py)를 추가했다. 스톤 타워의 299/300/301 SP에서는 각각 차감 0/300/300, 썬 디스크 발사기의 199/200/201 SP에서는 0/200/200이다. 부족할 때는 부족 안내가 나타나고 커서에 유닛을 집지 않으며 잔액도 보존됐다. 여섯 프로세스 종료 0과 보호 자료 불변을 확인했다(`extracted/cpp-unit-cost-smoke-1497-check/`). 실행 예:

```powershell
python -X utf8 tools/cpp_unit_cost_runtime_smoke.py --out extracted/cpp-unit-cost-smoke-new
```

최초 스톤 299 SP 검사는 부족하여 배치 커서가 없는데도 필수 `click`을 시도해 UI 입력 오류로 종료했다. 같은 입력을 `click-if`로 바꾼 재검사에서 부족 안내와 잔액 유지를 확인했다. 최초 실패는 `extracted/cpp-cost-boundary-1497/299/`, 성공은 `extracted/cpp-cost-boundary-1497-retry/`에 남겼다.

과거 [튜토리얼 5 검사](../../tools/cpp_tutorial_five_production_smoke.py)의 기존 원본 관측과 해시 검증은 당시 가격 400 SP를 보존하는 이력이다. 해당 도구의 옛 `--output` 기대값은 최신 제품 가격과 다르므로 최신 가격 경계 검사는 새 도구를 사용한다. 적 AI의 자금 부족 생산 가능성은 사용자 요청에 따라 아직 문서에만 등록했으며 이 검사로 판정하지 않는다.
