# CP1567 현행 기본 CTest 전체 회귀

제품1566/11.01의 기본 전체 검사는 **등록5,531·완료5,531·실패 체크0·CTest 종료0**이다. 실제 실행 시간365.55초이며 사용자 경로는 `extracted/cpp-regression-1567-retry/user-data`로 격리했다. 보호 원본 두 폴더·기존 fixture·AGENTS 불변을 확인했다.

```powershell
ctest --test-dir cpppj/build -C Release -R '^netstorm_tests$' --output-on-failure -V
```

첫 전체 실행은5,531건을 모두 실행했지만 `ModLanLobby_MatchingSourcesAndBattleSurviveTakeBattle`에서 Winsock10013 한 체크가 실패했다. OS TCP 예약 구간49252~49451과 겹칠 수 있는 검사의 연속100포트 재시도를, 최대3회 재시도에서251포트씩 건너뛰도록 고쳤다. 게임/서버의 포트 정책은 변경하지 않았다. 해당 대기실 집중10/10 통과 뒤 전체를 다시 실행해 위 결과를 확인했다. 최초 결과/로그는 `extracted/cpp-regression-1567/`, 최종 결과/로그/등록 목록은 `extracted/cpp-regression-1567-retry/`에 보존한다.

이번 변경은 검사 장치뿐이며 Netstorm.exe/R.exe는1566 빌드와 같다. 현재/마지막 디컴파일 PC는 HJOW-Athlon이고 원문 변경·재디컴파일은 없다. 병행 DN/WB 커밋의 저장소 HEAD와 CPP 제품 소스 커밋은 구별한다. [결과·실행 파일 해시](cpp-regression-1567-20261224-results.json).

기본 전체 판정이며 모든 집중 대상/물리 GUI/자연 완주의 새 전수 시험은 아니다. 다음1568은 최신 ZIP 실행과3차 최종 감사다.
