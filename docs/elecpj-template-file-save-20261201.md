# Electron Template 일반 파일 저장 — WB04-E1535

EL-8b2b2의 Client 등록 저장에 필요한 일반 파일 저장 선행 장치(EL-8c1)를 구현했다. 실제 편집 월드 snapshot·메뉴 Save와 Client 등록 ID의 호출 연결은 후속이다.

`RawDataManagerFileSave.cpp`의 기준은 `10c78952c549e0cc637b01238aeac8f7b543f960`, 실제 Template 저장 접합부 `CampaignTemplateStorage.cpp`는 `be567d46b5eca30d2a1421af78d49125add1ff6a`다. Electron의 `raw-data-manager-file-save.js`·`template-file-save.js`와 보호 EditorFiles writer가 맡는다. 공유 웹에는 OS/파일 없이 고정 manager의 기존35섹션 직렬화만 제공하는 `saveManagerImage(token,hooks)`를 추가했다. 웹 기본 import/호스트 경계와 기존 호출 동작은 유지한다.

원문처럼 MarkStream20의 첫 네 DWORD0/마지막 mark=-1로 시작해 이미지를 먼저 만든다. 이미지 복귀 뒤 포인터를 고정하고 현재 readOnlyForts·현재 owner의 숨김 BYTE를 읽는다. 저장하면 첫 현재 이름/권한0x180, 그 뒤 현재 길이와 두 번째 현재 이름을 읽어 보관한 포인터/길이로 쓴다. 두 번째 이름 조회가 이미지 길이를 바꿔도 앞선 길이 인자를 유지한다. 정상/생성/파일/반납 실패 모두 선택된 이미지 포인터를 한 번만 반납한다.

실제 저장 접합부는 진입 manager를 고정해 직렬화 callback이 slot 빌림을 바꿔도 같은 Image를 사용한다. EditorFiles의 권한 장치는 보호 경계를 먼저 검사하고 원문 chmod의 OS 실패 반환은 뒤 쓰기를 막지 않는다. Windows의 실제 읽기 전용 작업 파일을 쓰기 가능으로 바꾸는 것도 확인했다. Template 쓰기는 기존 r+b의 꼬리를 보존하는 보호된 원자 저장을 사용한다. Node 파일/문자열/UTF-8과 명시 오류로 적응하며 원본 CRT 파일명 고리·원시 주소 ABI는 복제하지 않는다. 이로써 EditorFiles는 partial에서 adapt로 올렸다. 제품 IPC/Session은 별도 미완료 범위다.

## 검증

- 독립 원본 `datamanager-file-save-x86.tsv` **144행 전부**의 manager64BYTE·MarkStream20BYTE·현재 전역/숨김9BYTE·포인터/길이/이름·전체 trace 일치. 기대는 원본 출력 열에서만 읽었다.
- 실제 원본 TEST01의 검사 사본을 같은 Template에 읽어 State를 변경하고 한글 경로에 저장·재읽기했다. 기존 파일 꼬리와 보호 source를 보존했다. 저장 억제/숨김도 이미지·서명/current 효과를 실행하며 파일 장치를 선택하지 않는다. callback 중 빌림 변경, 실제 readonly 변경, chmod 실패 후 쓰기, 파일 오류 후 다음 저장도 통과했다.
- Electron 전체121/121, 실패/취소/미실행0,28.466초. `elecpj/out/e1535-electron-tests-final.log`. 최종 저장 집중6/6은0.572초(`e1535-save-focused-final.log`), Node22.23.5 집중6/6은0.663초(`e1535-node22-save-focused-final.log`).
- 공유 Template 기존 검사36/36,1.958초(`e1535-web-focused.log`), Chromium Tutorial1의 cpppj 시작 상태 L2 대조1/1,18.4초(`e1535-chromium.log`).
- 두 프로젝트 lint·운영 빌드 통과. 웹 번들5,899,478바이트·Electron5,919,654바이트. 호스트 경계59파일/직접throw29곳은 동일하다.

E1535 완료 뒤 정기 전체 주기는 v26=1/4(다음E1538),v22=7/8(다음E1536)이다. 최신 전체는 E1534 Node26·E1528 Node22 각7,092/7,092이며 다음 단위에서 Node22를 수행한다.
