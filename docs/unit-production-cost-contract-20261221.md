# 유닛 생산 단가 이식 기준

Sun Disc Thrower(`sunArcher`)는 기존 300에서 200 SP로, Stone Tower(`sunBlocker`)는 기존 400에서 300 SP로 바꾼다. 다른 유닛의 비용은 유지한다. **1525 재검토:** cpppj의 `ProductUnitCosts.h`와 시작 시 덮어쓰기는 제거했다. 기존 TYPE 리소스 `assets/game-data/d/sunArcher.type`·`sunBlocker.type`의 `cost`가 단가 원천이며, 기존 VFS의 일반 파일 우선순위로 선택한다. 원본·CD와 최초 클론 아카이브는 보존한다. [근거·관리 방법](testing/cpp-unit-cost-resources-1525-20261221.md).

생산 정보창, 실제 잔액 검사·차감과 공통 타입 비용을 일치시킨다. cpppj에서 정보창 200/300, 실제 생산·배치와 플레이어 자금 부족/일치/초과 경계를 확인했다([1496](exe/cpp-production-costs-1496-20261221.md), [1497](exe/cpp-production-cost-validation-1497-20261221.md)). dotnetpj·webpj·elecpj는 각각 자기 제품 경로와 저장/배포 환경에서 같은 결과를 확인한다. 적 AI의 스톰파워 부족 생산 가능성에 관한 별도 요청은 아직 조사하지 않았다.

CPP1525는 개발 데이터6회와 새 배포 ZIP 압축 해제본6회에서 같은 자금 경계를 재확인했다. DN은 공통 데이터의 일반 TYPE가 빌드/배포에 복사되고 기존 파일 로더에서 먼저 선택되는지 확인한다. WB/EL은 `prepare-assets.js`의 수집 목록과 VFS에 두 일반 TYPE가 반영되도록 처리한 뒤 양쪽 검사/실제 실행을 확인한다. 별도 언어별 가격 문자열이나 새 하드코딩 표를 만들지 않는다. 아직 다른 판본의 실제 생산/배포 완료를 의미하지 않는다.
