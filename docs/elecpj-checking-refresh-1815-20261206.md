# E1815 기존 Graph의 checking 진단 재결합

2026-12-06. E1813 getter/기본 연결 검토에서 발견한 별도 RefreshChecking 경계를 수정했다. 관련 검사와 빌드 결과를 마쳐 해당 체크를 완료했다. 다른 미구성 장기 실행기의 진단/최초 부모 소비는 각 단위에 남는다.

## 구현

RawSurfaceStorage.bindChecking은 현재 checking 함수를 결합한 뒤 이미 존재하는 graphRuntime에 저장소의 실제 기본 Client 진단 묶음을 다시 설치한다. Graph를 조기 생성하거나 진단 콜백을 실행하지 않는다. 기존 Graph 객체/255행·스택·Pool/Hash를 교체하거나 초기화하지 않는다.

기존 기본 closure가 현재 checking을 읽는 보통 사용은 이미 동작했다. 그러나 공개 Graph.bindDiagnostics로 외부 진단을 교체한 뒤 storage.bindChecking을 호출하면 외부 장치가 계속 남아 CPP RefreshChecking과 달랐다. 실제 CPP는 기존 Graph에 현재 checking/AssertDisplay를 다시 결합한다. 이 차이를 같은 공개 API로 재현하고 수정했다.

## CPP 관측

- CPP 제품1448 `36f16c42a`, 라이브러리 SHA `7318d345de0a22a5d21b3124b79b3a29bb5843aca461420bcc43628773d00052`.
- 실제 Source/World 없는 RawSurfaceStorage·Graph 공개 getter/BindDiagnostics/BindChecking/Free를 사용했다. private 메서드를 공개하거나 복제하지 않았다. sentinel이 잘못된 실제 Graph 물리에 진단을 정상 복귀/첫 예외로 관찰한다.
- 새 `checking-refresh-probe.cpp`·collector/CMake·독립 입력과 TSV/JSON, 24행/5,051바이트. SHA `c061b40bb562e94265d89c759f18ef522eaf9fdaa5f662be9f95a22ce341abab`, 최종 출처14개다.
- 네 전체 checking DWORD(0·1·80000000·ffffffff)×정상/외부 교체/재결합/기본 첫 예외/결합 뒤0/결합 뒤 상위 비트 변경을 비교한다. 실제 현재 flag view를 쓰고, 기본/외부 진단 식·파일·줄 전체 순서·첫 오류와 Free의 앞 두 WORD/reserved·실행기 동일성을 대조한다.
- fixture 자체에서도 외부 장치 도달/정상 Free와 실제 기본 첫 예외가 쓰기 전에 발생했음을 확인한다. Graph/진단 성공값을 합성하지 않았고 다른 게임 전역·SP/Frame/소켓을 만들지 않았다. 기존 fixture는 바꾸지 않았다.

## 검증

반영 전 실제 제품 입력의 rebind/0에서 외부 진단이 계속 호출되어 독립 대조가 실패했다. 수정 뒤 CPP24행 집중1/1, 0.3217821초·Node22 v22.23.5 집중1/1, 0.6992377초가 통과했다. 관련86/86, 10.516124초·양쪽 lint·대응표/경계15/15, 15.3830835초·양쪽 빌드(웹5,954,929바이트·Electron6,883,894바이트)·번들 신선도1/1, 59.6926809초가 통과했다. 최종 출처14개 SHA와 fixture SHA도 일치했다. 정기 전체 다음 차수는 Electron·웹 Node26/Node22 모두 E1816이다.

## 남은 작업

Storage 분할은 실제 PostPop/삭제 장치·삭제 전역 재연결과 CommonDeletion/약한 forward·pin, 기본 자산/Form/Regular·현재 World·private writer/Client3장치/Session·최초 제품 설치/두 Ready가 남아 partial을 유지한다. 다른 장기 실행기의 진단 재결합은 실제 해당 getter 이식 때 CPP RefreshChecking을 함께 따른다.

대응표226행(port114·adapt25·partial14·todo60·skip12·-1), root57(port45·adapt12), 공유 표시57파일·직접 throw29곳/15파일이다. 원본/CD·다른 채팅 변경과 실제 공격/포획·희생·승리 제한을 보존하며 push하지 않는다.
