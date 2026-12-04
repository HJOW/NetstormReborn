# E1727 내장 Root의 실제 존재 IPC

EL-9c3a2 서버 존재 조회의 선행 단위다. 내장 서버를 외부 cpppj Root 창으로 간주하지 않고, 실제 `RootWorkerController`가 최종 exit 전까지 worker를 소유하는지를 다른 조회 owner가 로컬 IPC로 확인한다. Windows는 named pipe와 빈 등록 파일, Linux/macOS는 Unix domain socket을 사용한다. 모든 파일은 사용자 데이터 루트의 `Server/Presence` 아래에 두며 렌더러 주소·파일 경로·PID·TCP 포트 점유로 존재를 합성하지 않는다. 별도 서버 실행 파일이나 외부 접속은 추가하지 않았다.

각 서버 수명은 난수 128비트 이름 하나를 소유한다. 제한된 고정 요청에 현재 worker 존재 불리언만 응답하며, 등록만 있고 실제 endpoint가 죽었으면 부재다. 권한·응답 형식·시간 초과·경로 이탈·조회 장치 오류는 부재로 바꾸지 않는다. 다른 실행본과 오래된 등록은 삭제하지 않는다. 실제 worker exit 뒤 자기 연결과 endpoint만 닫으며 Windows의 자기 등록은 파일 정체성과 빈 내용을 확인해 제거한다. 두 실행본의 독립 수명과 listen 준비 중 종료도 검사했다.

검증: 실제 내장 서버의 시작/reset/정상 종료, 사용자 변경 파일 보존, bind 실패, 자체 exit 뒤 재실행을 포함한 집중·관련 검사 **43/43**, Electron lint·운영 빌드, 대응표 211행 원천 일치·경계 검사·`git diff --check` 통과. 빌드가 host 번들을 교체하는 중 검사를 겹쳐 5건이 번들 누락으로 실패했으며, 빌드 완료 후 순차 재검사로 모두 통과했다. 기존 시험의 `Server` 첫 항목 가정은 실제 `session-` 디렉터리 선택으로 고쳤다.

현재 Windows에서 실제 named pipe와 worker를 검증했다. Unix 구현의 대상 OS 실행 결과는 아직 없다. 보호 IPC/preload와 검색35의 제공자 연결, Windows cpppj 창 조회의 결합, 검색 재송신/만료 및 두 실제 앱 창 검증은 다음 단위다. LAN 메뉴·공통 State 확정·로비 전체를 완료로 판정하지 않는다. Electron 전체 회귀는 정기 E1729, 웹 Node26/22는 E1728에 수행한다.
