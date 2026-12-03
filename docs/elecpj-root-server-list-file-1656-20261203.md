# E1656 — Root 서버 목록 실제 파일

EL-9a3d의 `ServerListFile.cpp`(`3451978bd86a0acff3a17341bb8fb4c456fd3bdd`)를 main 전용 `elecpj/main/root-server-list-file.js`로 적응했다. 실제 파일명 고리의 ../d/rootservers.dat와 SharedFileStorage 계약이 고른 읽기 경로, 사용자 Saves 쓰기를 구별한다. 최종 SharedFileStorage/앱 서버 owner 연결은 후속이며 renderer에 Node를 노출하지 않는다.

읽기는 경로/존재 조회 뒤 표를 비우고 실제 binary BYTE를 읽는다. 첫256BYTE만 저장하되 긴 줄 전체를 소비하며 EOF가 난 마지막 fread의 이전 BYTE 보존으로 개행 없는 마지막 글자가 중복되는 원문도 유지한다.257BYTE 전체 CR/LF 제거·첫NUL·중복/체크섬 순서와 부재/열기/읽기 오류 앞의 효과를 구별한다. 실제 파일은 정상/예외 모두 닫는다.

쓰기는 설치 입력 존재와 무관하게 storage의 사용자 Saves에 w+로 만든다. 현재 비NULL raw 행에 LF가 없을 때만 하나를 붙인다. 원문의 소비하지 않는 fwrite 부분 반환/실패·fclose 반환을 새 재시도/성공 분기로 바꾸지 않는다. 파일 열기 오류는 전달한다.

실제 임시 파일 집중4건, 모델 포함9/9(2.754초), 최종 통합26/26(0.798초)·lint가 통과했다. UTF-8/상위BYTE·내부CR·300BYTE 긴 줄 소비·EOF 중복·사용자 Saves 우선 재읽기와 설치 파일 보존을 확인했다. 명시 fs 계약으로 읽기 오류 앞의 행/체크섬0·쓰기 실패/부분 반환 뒤 다음 쓰기/close도 검사했다. 정리는 mkdtemp 절대 경로의 부모/이름을 확인한 뒤 그 시험 경로만 지운다.

증거는 Git 제외 `elecpj/out/e1655-1656-focused.log`, `e1651-1657-focused-final.log`, `e1651-1657-lint.log`다. 게임/GUI/원격 접속은 하지 않았고 웹 소스/번들은 변경하지 않았다.

최종 Electron 전체558/558(620.345초)이 실패·취소·미실행0으로 통과했다. 같은 E1654~E1657 작업본 전체 수치이며 단위별로 합산하지 않는다. 전체 증거는 Git 제외 `elecpj/out/e1655-1657-electron-full.log`다.
