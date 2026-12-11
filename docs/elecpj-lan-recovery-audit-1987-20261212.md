# LAN 복구 세 파일 쌍 판정과 실패 로그 — E1987

`EL-9f2d`의 CPP 세 쌍과 Electron 대응 모듈을 확인했다. 판정은 아래 모듈·제품 결선 범위이며, 실제 두 창과 서로 다른 제품 간 재접속 성공을 뜻하지 않는다.

| CPP 파일 쌍 | Electron 대응과 판정 |
| --- | --- |
| `client/LanRecoveryCapsule.cpp/.h` | `src/network/mod-lan-recovery-capsule.js`가 NSLCAP01/v1 인코딩·digest·경로/패키지/오류 ID·고정 구성 검증을 담당한다. 빈 구성과 비동기/신뢰 검증 거절도 별도 검사한다. guest·소켓·게임 난수를 실행하지 않는다. |
| `client/LanRecoveryStore.cpp/.h` | `src/network/lan-recovery-store.js`가 NSLREC01/v1, Native 976바이트 묶음, pending→완료, 세대·반납·잠금·단조 오류 갱신·삭제를 담당한다. Win32 mutex/CNG/errno는 Node 파일·OS 난수·명시 반납으로 대체하며 강제 종료 뒤 남은 잠금 파일은 다음 거래를 차단한다. |
| `client/ClientLanRecovery.cpp/.h` | `src/network/client-lan-recovery.js`와 `src/host/lan-recovery-service.js`가 종류별 읽기·현재 전투/경로/seed 검사·신뢰 검증·일회성 안내·진단·반납을 담당한다. 제품 렌더러는 Node 파일을 직접 열지 않고 고정 IPC를 이용한다. |

이전 점검에서 남긴 차이: CPP `ClientLanRecovery::Reject`와 `LanRecoveryStore::Failed`는 오류 로그에 쓰지만, Electron은 사유를 진단에만 담고 예외를 내부 처리해 기존 IPC 예외 로그에 닿지 않았다. 이번 변경으로 선택적 실패 기록 장치를 Client와 Store에 연결하고, 제품 메인은 기존 `ErrorLog`에 각각 `MOD recovery`와 `LAN recovery`로 사유를 기록한다. 정상 완료의 빈 진단은 오류로 기록하지 않는다. 기록 장치 자체가 실패해도 차단·pending·한 번 안내의 원래 결과는 보존한다.

실제 임시 사용자 경로의 손상 복구 기록 읽기와 불완전 Native 저장을 소스 및 빌드된 메인 서비스에서 실행하여 실제 오류 로그 파일의 사유를 확인했다. 로그 장치 예외·정상 저장도 검사했다. Node26·Node22 관련 검사 각 57/57, 최종 빌드 후 실제 복구/재접속 검사 31/31, Electron build·lint·경계·대응표 통과. 별도 CPP 단위 실행은 Capsule 8/8·Store 18/18·Client 11/11이다. 양쪽 시험은 각자의 입력을 실행한 것이며 세 파일의 모든 직렬화 바이트를 양쪽에서 직접 교차 비교한 결과는 아니다. Node22 웹 전체는 Electron 변경 전 7,331/7,331(211,467.7371ms, 실패·취소·skip·todo 0)이다.

같은 입력의 전체 CPP 장면·원격 객체 차이, 메타 UDP 상속 복구, 실제 개발/배포 두 창과 CPP 교차 접속은 `EL-9e3c1i`, `EL-9e3c2`, `EL-9g`에 계속 남는다. 실제 GUI 게임 창은 이번 단위에서 열지 않았다.
