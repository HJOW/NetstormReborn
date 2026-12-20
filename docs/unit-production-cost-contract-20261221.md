# 유닛 생산 단가 이식 기준

Sun Disc Thrower(`sunArcher`)는 기존 300에서 200 SP로, Stone Tower(`sunBlocker`)는 기존 400에서 300 SP로 바꾼다. 다른 유닛의 비용은 유지한다. cpppj는 10.78 제품의 타입 로딩 시 두 단가를 대체하며 원본 자료와 독립 원본 분석 경로는 보존한다.

생산 정보창, 실제 잔액 검사·차감과 공통 타입 비용을 일치시킨다. cpppj에서 정보창 200/300, 실제 생산·배치와 플레이어 자금 부족/일치/초과 경계를 확인했다([1496](exe/cpp-production-costs-1496-20261221.md), [1497](exe/cpp-production-cost-validation-1497-20261221.md)). dotnetpj·webpj·elecpj는 각각 자기 제품 경로와 저장/배포 환경에서 같은 결과를 확인한다. 적 AI의 스톰파워 부족 생산 가능성에 관한 별도 요청은 아직 조사하지 않았다.
