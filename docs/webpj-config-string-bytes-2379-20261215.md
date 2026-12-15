# 고정 BYTE 설정 문자열 읽기 — WB E2379

E2374 실제 C++ 자료의 `testBattleAddress`는 기본 설정의 `127.0.0.1`을 담지만 JS 장기 배열은 비어 있다. 이를 연결하려면 원본 `ConfigInterface::ReadStringBytes`의 고정 대상 읽기가 필요하다.

`GameData.readStringBytes`는 설정이 없거나 첫 NUL까지 같으면 대상을 유지한다. 다르면 원래 Windows-1252 BYTE를 처음부터 NUL까지 복사하고, 대상이 부족하면 C++처럼 예외 전의 부분 쓰기를 보존한다. 인코딩 오류는 쓰기 전에 보고한다. 이 단위는 설정 읽기 기능만 마련하며 아직 주소 소유자에 연결하지 않는다.

창 없는 독립 C++ ConfigInterface Release 프로브의 누락·동일·교체·Windows-1252·비교 경계·부분 복사 여섯 출력과 JS 전체 결과가 같았다. 원문 SHA-256은 `f57efaf6fce2a240ca7e58653fc0c1017018c6cb87281c61e60b2db6654d8350`이며 소스·라이브러리·실행 파일 해시는 fixture JSON에 있다. `core.autocrlf=true` 임시 체크아웃에서도 두 파일 바이트가 같았다.

웹 Node26·22 설정 집중/관련 각 6/6, Electron 관련 각 3/3, 양쪽 lint/build·대응표·경계·웹 번들 일치가 통과했다. 웹 번들은 6,147,310바이트다. E2374 실제 재생 차이와 주소 연결은 다음 작업으로 남는다.
