# CP1556 기본 CTest 전체 회귀

제품1555/11.01의 기본 CTest 전체가 **5,503/5,503 통과·실패 체크0·종료0**이다. 실행 시간은670.39초, CTest 총시간은670.69초다. 등록 목록도5,503개이며 마지막의 새 도움말 정책 검사까지 실행했다.

```powershell
ctest --test-dir cpppj/build -C Release -R '^netstorm_tests$' --output-on-failure -V
```

사용자 경로는 `extracted/cpp-regression-1556/user-data`로 격리했다. 현재/마지막 디컴파일 PC는 HJOW-Athlon이며 원문 변경은 없다. 제품1555의 빌드 뒤 제품 소스를 수정하지 않았고, 보호 원본·기존 fixture·AGENTS 불변도 확인했다.

1545의5,494건에서 새 제보 수정/검사가 더해진 현재 전체 판정이다. CTest의 stdout/stderr 중간 삽입이 있으므로 이 결과를 개별 이름의 순서 전수 대조로 확대하지 않는다. 집중131개 전체·GUI전체·자연 플레이/원본 동일성의 새 전수 검증도 아니다. 병행 세션과 배포본 확인도 실행 중이었으며 실행 시간 차이의 원인은 따로 판정하지 않았다.

[결과 JSON·실행 파일 해시](cpp-regression-1556-20261224-results.json). 원시 로그/등록 목록은 Git 제외 `extracted/cpp-regression-1556/`에 보존한다. 다음1557은 최종 ZIP의 실제 실행 결과와 설치 파일 불변을 기록한다. 보류·사용자 직접 확인은 유지한다.
