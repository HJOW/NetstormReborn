# Electron Subscriber 스트림 부모 — WB04-E1533

EL-8b2b1에서 원본 Subscriber 읽기·등록 마감·쓰기·변경을 `src/editor/raw-fort-subscriber.js`로 옮겼다. 실제 Client의 등록 ID 동기화/일반 파일 저장 연결은 b2b2, 파일 namespace 장치는 b2c에 남는다. 이 순수 부모 단위가 실제 편집 Session 진입을 완료한 것은 아니다.

| 원천 | 대조 커밋 |
| --- | --- |
| `o/RawFortSubscriberLoad.cpp` | `a9af29da799a51ce936892efba004b978b2c71ee` |
| `o/RawFortSubscriberWrite.cpp` | `c4b75d7aa941ee533279874ae486a8f43fa71992` |
| `o/RawFortSubscriberChange.cpp` | `e003de1a6853f98b49f2d7f2a6b3c418babd0e6b` |

읽기는 진단 전후 현재 manager 재조회, 고정 Select 반환 stream의 동기 빌림, 파일 ID 즉시 쓰기, 현재 pos 공개 뒤 signed end 진단, signedWORD 길이의 DWORD/잔여BYTE 전방 복사, 현재 pos 진단 뒤 NUL 쓰기, 빌림 반납 뒤 등록 마감 순서다. 논리 end와 물리 할당을 구분하고 물리 실패 이전의 복사 prefix를 보존한다.

등록은 현재 ID가 -1일 때만 `ReadInt`의 실제 변경 여부를 사용한다. 변경이 없으면 같은 ID 생성 장치를 호출하고 원본 오탈자 `registerdSubId`의 unsigned 십진 설정식을 보존한다. hook의 `readRegistered(key, globals)`는 같은 subscriber getter/setter를 변경한다.

쓰기는 부모가 캡처한 ID를 유지하고 등록 helper 뒤 현재 manager에서 생성한 같은 stream을 사용한다. 이름은 같은 물리 뷰를 ID 쓰기 뒤 처음 읽는다. 길이WORD와 전체 본문은 기존 공유 `saveFortMissionName`·`writeMemStream`을 사용한다. 변경은 manager/fort 관문 뒤 이름·설정·제목·My·Subscriber 쓰기·현재 owner 통지를 수행하며 큰 callback 뒤 현재 handle/owner를 재조회한다.

## 검증

- 원본 읽기/등록694행: 정상/장치 중단/물리 실패, 현재 ID·두 stream8DWORD·출력512BYTE·모든 trace 일치.
- 원본 쓰기90행: 캡처 ID·지연 이름 읽기·등록/manager 변경·두 stream8DWORD·두 전체 물리 출력 FNV1a64·64BYTE prefix·trace 일치. 길이255/256/65,536과WORD 감김을 포함한다.
- 원본 변경54행: 관문·현재 ID/owner/handle64BYTE·설정/제목/저장/통지 trace 일치. 합계 **838행 전부** 기존 fixture 출력 열과 직접 대조했다.
- 실제 공통 Template의 두 manager/빌림을 등록 중과 ID 쓰기 중 변경해도 선택된 같은 stream에 현재 이름이 저장됐다. 미선택 장치, 설정/writer 실패 뒤 부분 효과, 짧은 버퍼의64BYTE prefix와 strcpy 부분 효과도 확인했다.
- Electron 전체105/105, 실패/취소/미실행0,23.720초. `elecpj/out/e1533-electron-tests.log`.
- Node22.23.5 집중6/6, 실패0,2.936초. `elecpj/out/e1533-node22-focused.log`. Electron lint 통과.

공유 웹 소스·운영 번들·제품 import 그래프는 변경하지 않았다. 실제 게임 실행은 후속 장치/Session 연결 단위에서 수행한다. E1533 완료 뒤 정기 전체 주기는 v26=3/4(다음E1534),v22=5/8(다음E1536)이다.
