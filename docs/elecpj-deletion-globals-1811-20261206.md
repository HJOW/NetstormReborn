# E1811 공통 삭제의 현재 공유 전역과 최초 비용 view

2026-12-06. EL-9e1c3b3b2b1b3c2c2d1b 완료. 같은 공통 Root가 현재 loading/fort/silent/surface 전역과 억제·최초 비용을 실제 소비 위치에서 읽도록 이었다. Native 목록과 실제 장기 공통 부모 소비는 후속이다.

## 구현

SquidDeletionState의 여섯 공유 box와 getter는 loading DWORD 비영·fort bool·네 TYPE DWORD를 현재 조회한다. LostNotice는 실제 환불/지갑/SP 갱신 뒤 전역을 읽고, 소리 효과 뒤 현재 좌표를 기록한다. 공통 Pre의 통계 관문은 장부의 readSuppressed를 사용한다. 독립 typed의 선행 ValidatePre는 CPP처럼 기존 suppressed 필드를 읽는다. 높은 TYPE를 BYTE로 줄이지 않으며 Graph H 프레임이 선택한 대체 TYPE만 실제 지점에서 BYTE 범위를 요구한다.

Native 비용은 현재 RawSquidDestroy 진단에 결합된 최초 로딩 비용 view를 사용한다. 빈 view는 생성 시 타입 사본으로 복귀하고 물리가 짧거나 비유한/인코딩 범위 밖 비용은 실제 post에서 거부한다. 진단 함수/span 묶음은 CPP처럼 값 소유하고 실제 레코드는 빌린다. 외부 묶음 변경과 실제 레코드 변경·공통 Pre 뒤 새 진단 재결합을 구분한다. Native 공개 validatePre/Post도 CPP처럼 SID·비용·Graph를 앞당겨 읽지 않는다.

## CPP 관측

- 기준 CPP 제품1448 `36f16c42a`, 라이브러리 SHA `7318d345de0a22a5d21b3124b79b3a29bb5843aca461420bcc43628773d00052`.
- `deletion-globals-probe.cpp`·`deletion-globals-oracle.mjs`·CMake·독립 `deletion-globals.test.mjs`와 새 TSV/JSON을 추가했다. 최종74행/27,580바이트, SHA `f0c42f882828090e6e20fb3a726fbe564697a02e8dbc44db0433944c416625d3`, 최종 출처19개다.
- 전역36행(Native/typed×18)은 실제 ScrambledSpStore/GameRandom·SquidReward 환불과 공통 Root/Pool/Unpop을 사용한다. 실제 SP·난수·지갑/refresh/소리 순서·현재 owner·4통계·손실 좌표·비용·전체 슬롯·깊이/반납을 대조한다. 환불 뒤 loading/fort/silent/TYPE·억제·owner/비용 레코드 변경, 지갑/refresh 첫 예외도 포함한다.
- 비용18행은 빈/짧은 view·NaN/무한/범위/음수·외부 진단 묶음 변경과 실제 공통 Pre 뒤 재결합을 비교한다. 공유 상태4행은 0·1·80000000·ffffffff, 명시 검증8행은 Native/typed×pre/post×예약/물리 밖 SID다.
- 실제 같은 해시/spot/Pool의 Graph8행은 정상 H 치환·대체256 오류·H 아닌 프레임·상위 비트가 있는 대상 TYPE다. 정상 H가 정수 좌표 검사와 실제 반납까지 도달하고 범위 예외도 해당 H 분기에서 발생했음을 fixture 조건으로 확인한다. Graph 255행·원시 슬롯과 부분 상태도 비교한다.
- SP/난수/Root/Graph의 성공값을 합성하지 않았다. 경제를 선택하지 않는 비용/Graph 사례에는 실제 NO_REFUND/CLIENT flags를 주며 선택되지 않는 외곽 장치는 오류로 관찰한다. 기존 커밋된 fixture는 수정하지 않았다. 초기 logger/기본 group10·분수 Graph 좌표 입력의 선행 관문을 보완한 초안들은 out에 보존하며 최종 관측으로 합산하지 않는다.

## 검증

반영 전 독립 대조의 공유 getter·최초 비용·명시 Native 검증·Graph 대체 범위 실패를 확인했다. 최종 CPP74행 집중5/5, 0.2513392초·Node22 v22.23.5 집중5/5, 1.8046503초·제품 관련26/26, 4.977387초가 통과했다. 웹 관련 첫 검사는127/128, 25.9210074초였다. 기존 진단 복귀 검사의 임시 장부에 현재 조회 메서드가 없어 실패했으므로 실제 SquidPostPopState를 사용해 기존 TYPE/진단/반납 조건을 유지했다. 최종 같은 웹 관련128/128, 26.232554초와 수정한 입력 lint가 통과했다.

양쪽 lint와 대응표/경계15/15, 15.6544275초가 통과했다. 양쪽 빌드와 번들 신선도1/1, 73.570304초가 통과했다. 웹5,952,764바이트·Electron6,881,729바이트다. 최종 출처19개 SHA와 fixture SHA가 일치했다. 정기 전체는 다음 Electron E1813·웹 Node26 E1812/Node22 E1816이다.

## 남은 경계

SquidDestroyLifecycle 분할 행은 Native signed 목록과 실제 장기 CommonDeletion 소비가 남아 partial을 유지한다. 대응표226행(port113·adapt25·partial15·todo60·skip12·-1), root57(port45·adapt12), 공유 표시57파일·직접 throw29곳/15파일이다. 현재 전역/Graph TYPE·대체 범위 부분은 이 단위에서 대조했고 d1c는 현재 목록/물리/꼬리 차이를 이어간다.

실제 PostPop/삭제 장치·현재 serialization owner와 장기 CommonDeletion, 약한 부모/pin·기본 자산 효과·ProcessFormDispatch·장기 Form getter/통지와 Regular/현재 World·private writer·Client3장치/Session·Native 최초 설치/두 Ready는 남는다. 원본/CD·다른 채팅 변경과 실제 공격/포획·희생·승리 제한을 보존하며 push하지 않는다.
