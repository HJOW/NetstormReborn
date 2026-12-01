# Electron 편집 파일 IPC와 실제 checkpoint — WB04-E1566

E1526 `EditorFiles.cpp`(`f87106ad1da480f6f3c1d483023d869a60f8b596`)·E1534 `EditorFortFileDevices.cpp`(`ece89fffe518e69e3740fc70fb8a01ef4f41d96d`)의 장치를 실제 main/preload/renderer 경계에 연결했다. 목록과 파일 요청은 한 `EditorCatalogDevice`/workspace/이관 장부/lease를 공유하며, 제품의 ReadFort/CreateNewMap 화면 연결은 후속이다.

preload는 고정 연산만 제공하고 메인은 현재 앱 최상위 창·정확한 필드·4096문자 경로·맵/6개 언어 확장자·16MiB 바이트·원문 chmod0x180을 검사한다. 이후 기존 workspace와 보호 파일 장치가 실제 source/work 경계·링크·경로 이탈을 재검사한다. Node/임의 채널/설치 쓰기는 공개하지 않으며 읽기 응답도 일반 Uint8Array 복사본이다. OS 오류 코드는 Native stat/파일 진단에 필요한 문자열만 전달한다.

- root/resolve는 폴더나 장부를 만들지 않는다. Native FileSpec의 단일 선행 역슬래시 `\D\...`를 게임 root로 해석하고 드라이브/UNC/POSIX 실제 절대 경로와 구분한다.
- prepare/catalogRead는 같은 이관 규칙을 쓰며 완료된 삭제를 원본에서 되살리지 않는다. fort 메타 읽기는 signed 길이의 거대한 할당 전에 기존35섹션 범위 검사를 쓴다. 언어 파일은 평문 그대로 읽는다.
- 일반 읽기/tryRead·존재/rb5/0·readonly·폴더 준비와 권한 요청은 같은 사용자 작업 파일 장치를 사용한다.
- Template 저장은 tail을 보존하고 시나리오 writeAtomic은 전체 교체, prepareBytes는 기존 파일을 보존하는 배타 준비다. 저장/삭제/준비 뒤 메인 목록 캐시도 갱신한다.

`createEditorFiles`는 이 API를 기존 편집 부모가 쓰는 work/source/writer/resolve/prepare/deleted 인터페이스로 연결한다. 독립 파일 장치나 별도 Client 이름을 만들지 않는다. 실제 전체 TEST01 checkpoint가 VM preload의 IPC 복제 경계를 지나 같은 Template/World/저장 장치를 사용하고 원본 복사본은 보존되는 것을 확인했다. 첫 시험에서 존재하지 않는 `SidPool.count()`를 사용한 검사만 실제 섬 장부 조회로 고쳤다.

Node26 관련20/20(13.544초, `elecpj/out/e1566-focused-final.log`)·Node22 새 집중6/6(21.686초, `e1566-node22-focused.log`)·lint와 renderer/host 빌드 통과다. 기존14건의 목록/workspace와 새6건을 합쳐 준비·삭제 표식·tail/전체 교체·같은 캐시·잘못된 요청·보호 범위/오류 코드·실제 checkpoint를 검사했다. 실제 게임 창/프레임·편집 GUI는 실행하지 않았다. 보호 원본/CD·공유 웹 소스는 변경하지 않았다.

Electron 전체209/209(56.388초, 실패/취소/미실행0, `elecpj/out/e1566-electron-tests.log`)도 통과했다. 대응표210행/경계58파일·직접throw29곳은 일치하며 번들은E1565와 같은5,921,708BYTE다. 같은 시기 E1565 새 공유 소스의 웹 Node26 전체7,101/7,101(666.666초)이 완료됐다(`extracted/webpj-e1565-node26-tests.log`). 웹 대응표1160행 검사도 오류0이며 기준선 뒤 추가 파일 목록은 기존3.6/EL-9f 판정 대상으로 보존한다.
