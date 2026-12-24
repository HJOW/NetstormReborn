// Login/연결 활동의 고정 F를 짧은 Login 객체와 분리한다.
#pragma once
#include "o/RawPacketDispatch.h"
namespace netstorm::client { // 장기 Client의 현재 저장소와 실제 호출 시점의 Runtime을 사용한다.
class ClientChallengeGlobals; // 실제 CS 물리를 소유하는 장기 참가자/전투 표다.
bool PauseNativeMetaLoginFrame(const ClientChallengeGlobals& state,std::uint32_t owner,std::uint32_t sender,std::span<const std::uint8_t> frame); // 모드 관문 뒤 현재 준비 master와 인증된 상대 좌석·27h 경계를 읽기 전용 검사한다.
class Client; // 같은 앱 전역과 현재 장치를 소유한다.
bool PauseNativeMetaLoginRequest(Client& client,const o::PacketConnection& connection,std::span<const std::uint8_t> frame); // 이미 메타7ch로 배정된 상대27h만 실제 master의 State7 설치까지 기다린다. 무효/다른 모드·패킷은 기존 분배에 맡긴다.
void ReceiveNativeLoginRequest(Client& client,std::uint32_t sender,o::PacketConnection* connection,std::span<const std::uint8_t> packet); //004a7800은 비서버 연결 종료를 Session/Login 조회보다 먼저 실행한다. 실제 서버 분기만 현재 Login을 요구한다.
void InstallNativeLoginPacketReceivers(Client& client,o::RawPacketDispatch& dispatch); //현재 Session을 조회하지 않고 검토한 기본 F/metadata를 설치하며 기존67h는 보존한다.
void BindNativeLoginPacketReceiver(o::RawPacketDispatch& dispatch,std::uint32_t type); //기존 caller 위치에서 같은 F/metadata를 검증하고 이번 lease만 붙인다.
}
