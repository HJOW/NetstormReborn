# 1500 메타 정보창 좌우 태그 연결 교정

`RawMenuControls::NsRead`에서 원본 주소 `0x54278c`를 왼쪽 태그 사건 `0x02000025`, `0x542790`을 오른쪽 태그 사건 `0x02000026`에 연결했다. 수정 전에는 두 반환값이 반대였다. 사건 생성 측 `ScrollingTextGumpWidgets`와 수신 측 `NativeBattleInfoInput`·`NativeNsInfoInput`은 같은 원본 주소를 사용한다.

Release 제품을 빌드했고 `Netstorm.exe` SHA-256은 `66df7b304035206550f0e5533c1fcb6950508ba6edf4f9e0d831b7e8056ba82b`다. 창 없는 공통 메뉴 검사 179개가 통과했다. 새 제품으로 로컬 TCP 봇 두 참가자의 대기실·전투 로그인·동기화·정상 종료를 확인했다(`extracted/cpp-lan-1500-regression/result.json`, 양쪽 종료 0). 이 일반 LAN 시험은 메타 정보창을 거치지 않으므로 태그 동작이나 재부착 경로의 성공으로 간주하지 않는다.

정적 대조에서 전투 패널은 설정/정렬/제외 처리 뒤 자신을 다시 부착한다. 현재 Gump 분배는 자식 처리 뒤 현재 형제 링크를 읽고 중복 방문을 오류로 처리한다. 원본과의 재부착 순서 및 실제 두 메타 창의 좌우 클릭·동기화는 미검증이다. CP-NSINFO-1은 열린 상태로 유지한다.

Electron은 E2779에서 해당 주소를 올바르게 연결하고 재부착 순환도 별도 수정했다. dotnetpj의 `ClientHostGame.RootFactories.cs`는 현재 `0x542790 → 0x0200009b`, `0x54278c → 0x02000026`을 반환하여 원본 값과 다르므로 dotnetpj 인계 문서에 별도 점검을 등록했다.
