# 다른 PC의 글꼴 허가문 바이트 차이로 패키징 실패 (E2437, 2026-12-16)

사용자 제보: `elecpj/package-windows-x64.bat`가 `배포 자산 바이트가 다릅니다: fonts/Galmuri11-LICENSE.txt`로 실패한다. 기존 구현은 웹 공개 매니페스트를 검사하면서 실제 글꼴은 별도 최상위 `fonts`에서 복사했다. 두 체크아웃의 바이트가 다르면 실패하며, 기존 CRLF 파일이 남은 경우를 독립 임시 폴더에서 재현했다. `.gitattributes`에는 이미 -text가 있으나 기존 작업 폴더가 자동 재작성되는 것은 아니다. 제보 PC의 파일 자체는 수집하지 않았고 현재 PC의 두 파일은 원래부터 같았다.

`copyPackageFonts`는 매니페스트에 등록된 글꼴과 허가문을 `webpj/www/data/fonts`의 검증된 바이트로 동봉한다. 추가 TTF·허가문 등은 기존처럼 최상위 fonts에서 복사한다. 원본 체크아웃은 수정하지 않으며 공개 파일의 크기·SHA-256 검사와 최종 배포 검사를 모두 유지한다. 공개 파일이 손상되거나 일반 파일이 아니면 거부한다. Windows x64/ARM64·Linux·macOS의 공통 패키징 경로에 적용된다.

검증: CRLF 원본→LF 공개 자산 배포·원본 보존·추가 바이너리 보존·기존 출력 덮어쓰기 거부, 같은 크기 손상과 크기 변경 거부를 확인했다. 관련 패키징 검사4/4, Electron lint·대응표228행·경계56파일 통과. 실제 `cmd.exe /c elecpj\package-windows-x64.bat H:\Workspace\git\NetstormReborn\extracted\e2437-windows-x64.zip` 실행으로 양쪽 운영 빌드와 Windows x64 패키징·ZIP 게시까지 종료0이다. ZIP은 2,249항목·314,913,067바이트이며 내부 매니페스트510개 자산을 다시 읽어 크기·SHA를 전부 확인했다. 라이선스는4,360바이트·SHA-256 `86a3ee9495f942f0243f18c103da9faca27adb88142613edb8bb852e56c892c1`이다. 게임 창은 실행하지 않았다. 로그와 ZIP은 extracted/e2437-*에 있으며 Git 제외다.

일반 목표는 일시 중지 상태를 유지하며 이번 사용자 제보만 처리했다. E2436 Electron 전체 회귀 중단은 그대로 미완료이고, 이후 비회귀 단위는 이번1회다(Electron4/3·Node26 1/4·Node22 6/8). 다른 작업의 CPP·DN 및 인계 문서 하단 CP1472 후속 변경은 보존한다.
