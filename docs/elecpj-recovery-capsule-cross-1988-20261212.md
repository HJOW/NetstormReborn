# CPP·Electron 복구 캡슐 교차 벡터 — E1988

CPP `LanRecoveryCapsule_IndependentFourVectorsAndFullDeclarations`가 사용하는 독립 Python `struct`/`hashlib` 벡터 네 개를 Electron의 실제 `encodeLanRecoveryCapsule`·`decodeLanRecoveryCapsule`에도 적용했다. 두 구현은 같은 패키지 정규화 벡터와 CPP 배포 신뢰 API·수학 원문을 사용한다. Electron은 Acorn을 통한 제품 정적 검증기로 패키지를 검증하며 guest 코드는 실행하지 않는다.

빈 구성·유니코드·역순 두 패키지·최대 여덟 패키지 각각에서 Electron 인코딩이 같은 독립 wire 전체와 같고, 독립 wire 해독 뒤 다시 인코딩한 바이트도 같다. CPP 검사도 같은 네 wire에 대해 인코드·해독·재인코드를 통과했다. 이로써 네 고정 입력의 양쪽 바이트가 동일함을 같은 독립 기준을 통해 확인한다. 직접 두 프로세스 사이에 파일을 주고받는 검사는 아니다.

또한 CPP의 동일한 17개 DWORD 변조를 각각 유효 digest로 다시 계산해 Electron이 거절하는지 확인했고, 유니코드 벡터 1,155바이트의 모든 불완전 접두도 거절했다. CPP의 같은 변조·접두 거절 검사가 통과했다. Node26·Node22 새 검사 각 2/2, CPP 캡슐 검사 8/8과 Electron lint가 통과했다. 정기 Electron 전체는 새 벡터 검사 추가 전 3,229/3,229(222,481.5033ms, 실패·취소·skip·todo 0)이다.

`.lan` 기록과 Native 이미지 묶음, Client 읽기 판정의 양쪽 교차 입력·거절은 아직 남는다. 이 단위는 창이나 게임을 실행하지 않는다.
