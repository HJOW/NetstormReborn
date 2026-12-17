# E2749 Players 랭크 진단 순서

`RawCampaignSession::BindGameMenus`의 C++ 랭크 아이콘 장치는 잘못된 작은 아이콘 개수를 진단 로그에 남긴 뒤 원문 나눗셈을 계속한다. E2736의 Electron 연결은 이 진단에서 예외를 던져 앞서 중단했다.

진단을 기록 후 복귀하도록 맞췄다. 음수 개수는 진단 뒤 아이콘을 만들고, 0은 진단 뒤 실제 나눗셈 오류로 끝나는 두 경계를 검사했다. Node26·22 Players와 Editor 관련 각 8/8, Electron lint·빌드·대응표·경계 통과. 이 단위에서 실제 게임 창을 열지 않았다.
