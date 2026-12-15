# E2323 — Native 내용물 수입과 공통 삭제의 장기 소유자

EL-9-01의 E2303 입력을 peer3543 뒤 두 번째·세 번째 다리와 골렘 이동, 자연 자원 반납, 세 Client의 안정화 관측까지 확장했다. 선택한 끝은 remote6440이며 실제 캡처 순서의 20,384작업이다. 공격·포획·희생·승리 입력이나 결과 주입은 없다.

첫 재생은 host7288에서 원격 5Ah 수입 알림 미연결 오류로 끝났다. 제품의 장기 `remoteNotice`와 최초 수입 할당 장치는 이미 있었지만, `RawCampaignSessionContents`와 `RawCampaignLifetimeBindings`가 별도 Content 정렬·상태·수명 본문을 등록해 장기 송신 장치를 사용하지 않았다. Native Session의 HP/보상도 별도 객체였다. C++ `RawCampaignSession.cpp`와 `RawCampaignLifetimeBindings.cpp`의 Native 분기를 대조해 Storage의 정렬·상태·수명·HP/보상을 빌리도록 수정했다. Native 정렬에는 Session의 Pop/Unpop/재부착 콜백을 설치하지 않는다. JS의 World별 Form 분배기에는 같은 장기 수명 본문을 등록하며, Storage의 기존 등록·장치를 교체하지 않는다. 독립 typed 경로는 기존 지역 본문을 유지한다.

그 뒤 호스트 안정화 Session·전역은 차이0이었고, peer 안정화 Session에는 `totalmade`의 로컬 통계 TYPE82·105·134·155 네 행만 달랐다. 슬롯·난수·SP·소켓 경계는 같았다. Native World의 지역 공통 삭제 본문이 장부의 초기 로컬 소유자1을 읽어 참가자2의 삭제 통계를 줄이지 않은 것이 원인이다. C++ `RawSurfaceWorld::BindDeletion`처럼 Storage의 삭제 상태·공통 본문을 빌리고 같은 장기 보상을 검증한다. 파생 forward만 World에 대여하며 전체 Runtime pin 전파와 명시 release를 추가했다. 누락 수입이나 음수 DWORD 통계를 임의 보정하지 않는다.

장기 소유자 집중 검사는 수정 전 참조 불일치로 실패했다. 수정 후 정렬·상태·수명·HP/보상·공통 삭제의 같은 객체를 검증한다. 관련 Native/typed 검사 Node26 합계163/163, Node22 163/163 통과다. 원문은 `extracted/e2323-native-content-before.log`, `e2323-native-content-after4.log`(78건), `e2323-world-related.log`(85건), `e2323-related22-final.log`다. 최초 입력 재생 실패는 `e2323-income-settled26-first.log`, World별 분배기 등록 누락을 교정한 재시험은 `e2323-income-settled26-after.log`, 네 통계 차이는 `e2323-income-settled26-after2.log`에 보존한다.

공통 삭제 수정 뒤 `e2323-income-settled26-after3.log`는 시작/안정화 Session 여섯 개와 전역·할당 소비까지 통과했으나, 자연 소멸한 첫 다리를 마지막 시점에도 요구하던 접두 전용 단언이 실패했다. 첫 다리는 peer2130 생성 경계에서 검사하도록 옮겼고, 마지막에는 세 Client의 SP1300을 명시 검증한다. 최종 전체 입력 재생은 Node26.13.0 1/1(219,327.5982ms)·Node22.23.5 1/1(276,100.2331ms) 통과했다. `e2323-income-settled26-final.log`·`e2323-income-settled22-final.log`에 여섯 Session/전역 차이0·호스트 최초 수입 할당1회·세 Client SP1300·정상 정리가 있다. Electron renderer/host 빌드도 통과했다. EL-9-01은 완료이며 다음은 EL-9-02~05의 미관측 전역이다. 웹/전자 lint·웹 번들 6,144,705바이트 빌드·신선도/대응표/분리10건·Electron 대응표228행/경계56파일 검사는 통과했다. 게임 창은 열지 않았다. 기존 C++ 실행 fixture와 원본/CD는 수정하지 않는다.
