# E2596 메타 카메라 공장 C++ 직접 대조

- 실제 cpppj 제품 라이브러리의 공장과 독립 Pool·ProcessHost·Kernel을 사용해 생성, 기존 부모의 Rig 재사용, 두 번째 부모 조회 시 소멸, 최종 반납을 관측했다. JavaScript 공장의 같은 입력에서 부모 조회 횟수·활성 개수·Kernel 객체·목표·반납 결과가 네 행 모두 일치한다.
- 관측 원문 `elecpj/tests/fixtures/meta-camera-factory-cpp-20261217.tsv`는 57바이트이며 SHA-256은 `ebca9d3a587268e3b270591a79aac4f5ce274ee0771ed26fb759d6c066bac79c`다. Node26·22 관련 각 3/3과 Electron lint·대응표·경계 통과. 처음 관측기 빌드는 판본의 이름공간 오류로 실패했고 수정 뒤 성공했다.
- 위 세 정상·조기 반환 사례만 직접 대조했다. 예외·할당 실패의 완전한 C++ 비교 및 실제 Client 바인더와 메타 장면 호출은 EL-9-20에 남는다.
