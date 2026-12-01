# Windows 배포 ZIP — WB04-E1525

EL-11b의 x64·ARM64 bat와 공통 PowerShell 배포기를 구현했다. 선행은 E1523 패키지 도구(`ea7c11f04`), E1524 원본 창 아이콘(`bf4e6a6eb`)이다. 실제 ARM64 실행은 ARM64 Windows 장치 확인으로 남긴다.

## 사용과 실패 처리

```powershell
elecpj\package-windows-x64.bat "H:\배포\Netstorm-x64.zip"
elecpj\package-windows-arm64.bat "H:\배포\Netstorm-arm64.zip"
```

파일명 인수가 없으면 저장 경로를 입력받는다. 빈 입력은 취소·종료코드0이다. 인수가 있으면 해당 파일명을 사용한다. 기존 파일은 덮어쓰지 않고 종료코드1로 거부한다. 한글·공백 경로를 지원하며 경로를 명령 문자열로 조립하지 않는다.

공통 `tools/package-windows.ps1`은 웹 운영 빌드→Electron 운영/host 빌드→고정 런타임 패키징→ZIP 순서다. 각 외부 명령의 실패를 확인한다. ZIP은 같은 출력 폴더의 고유 임시 파일에 완성한 뒤 기존 파일을 덮지 않는 `File.Move`로 게시한다. 실패 시 자신이 만든 임시 파일만 지우며 기존 ZIP·사용자 저장·원본은 보존한다. 스크립트는 Windows PowerShell5.1의 한글 해석을 위해 UTF-8 BOM으로 저장했다.

패키지 검증에는 PE Machine 비교도 추가했다. x64는0x8664, ARM64는0xaa64여야 한다. 파일명만 바꾼 다른 아키텍처 실행 파일은 거부한다. 원본 ICO 두 프레임·자산509개·외장 글꼴·고지 검사는 E1523과 같다.

## 실제 검증

HJOW-Athlon에서 두 bat를 실행했다. 한글·공백 경로 `elecpj/out/E1525 배포/`를 사용했다. 배포물은 Git 제외다.

- 인수 없는 두 bat에 빈 줄 입력: 각각 정상 취소코드0, 결과 `e1525-cancel.json`.
- x64 bat: 두 운영 빌드 성공, ZIP **310,274,251바이트**. SHA-256 `d5fea0b9d612a311dd77b55101ccde518e5f85da41d0dd4d0e9c6baac98a8c24`.
- 같은 ZIP 경로를 다시 지정: 종료코드1, 전후 해시 동일(`e1525-existing.json`). 오류 원인은 한 줄로 알린다. 고유 임시 ZIP은 성공 후 남지 않았다.
- x64 ZIP을 `elecpj/out/e1525-unzip-x64` 새 폴더에 압축 해제한 뒤 전체 패키지 검사 성공. 같은 실행 파일을 ARM64로 검증하면 명시 거부한다.
- 압축 해제한 **Netstorm.exe** 실제 실행: 클릭→타이틀→메뉴→1-1 브리핑/전투 진입·설정 저장·정상 종료코드0. favicon 원본 응답·실제 창16/32픽셀 차이0, renderer 오류0·관측 HTTP 자료 요청0, Node 비노출. `e1525-unzip-smoke/report.json`에 보존한다. 포획·희생·공격·승리 시험은 하지 않았다.
- Electron Node **60/60**, lint 성공. 웹 번들은 기존 **5,898,268바이트**와 같고 Git 차이가 없다. Node26 전체는 E1522의7,092/7,092를 유지하고 다음 정기 검사는E1526이다.

- ARM64 bat: 두 운영 빌드 성공, ZIP **307,909,656바이트**, SHA-256 `79268aa3f653e735a696f0a6e5a2cbe010e5efa5b7e9f6d42ea1e33dfa555b6a`. `elecpj/out/e1525-unzip-arm64` 새 폴더에 압축 해제하고 PE0xaa64·버전11.01·원본 아이콘·자산509개·글꼴·개발 코드 비포함 검사를 통과했다. 결과 `e1525-arm64-unzip.json`, 빌드 원문 `e1525-{x64,arm64}-build.log`.

**남은 확인:** EL-11b1(x64 ZIP/실행)·b2(ARM64 ZIP/정적 검사)는 완료다. b3의 ARM64 실제 실행, Linux·macOS 배포 확인, 다중 모니터 물리 확인은 위 x64 결과로 대신하지 않는다.
