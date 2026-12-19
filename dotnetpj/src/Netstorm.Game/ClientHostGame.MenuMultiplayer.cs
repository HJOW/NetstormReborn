using System.Buffers.Binary;

// 메뉴 입력에서 메타 접속·로컬 검색 State를 시작하는 실제 Game 부모다.
namespace Netstorm.Client.Host;

/// <summary>메인 메뉴 멀티플레이어 입력의 실제 다음 State 예약이다.</summary>
/// <remarks>
/// 사용법: 메인 메뉴 Multiplayer 버튼의 상위 명령이 실제 메뉴 입력 Tick에서 이 부모로 전달되면,
/// 원본 로컬 서버 선택 예약(next19·현재+0x40 0·현재+0x44 0xffffffff)만 다음 State 블록에 쓰고 프레임 Poll이 실제 분배로 소비한다.
/// 근거: cpppj app/main.cpp의 test-local-server-search(UI script local 인자)가 같은 예약을 수행하고,
/// State19 본체(ClientNativeMetaState)가 현재+0x40·+0x44로 25(메타)·34(현지 검색)·21(메타 접속)을 가른다.
/// 10.78의 포트(Fort) 우선 멀티플레이어 흐름 대신 11.01 TCP/IP 로컬 전용 방향으로 메뉴에서 직접 검색을 시작한다.
/// 전투 예약(1a next7·1b current7)과 실행 중 월드를 덮어쓰지 않으며, R11 별도 PC 통신과 서버 발견(36) 이후는 후속이다.
/// 2026-12-07 1.813에서 H-1f3a3b5(b5)용으로 추가했다.
/// </remarks>
public sealed partial class ClientHostGame
{
    /// <summary>원본 로컬 서버 선택 예약을 실제 다음 State 블록에 쓴다.</summary>
    /// <remarks>
    /// 다음 예약이 남아 있으면(전투 시작 등) 덮어쓰지 않고 명시 실패한다.
    /// 실행 중인 월드가 있으면 메뉴 맥락이 아니므로 명시 실패한다.
    /// 게임 내 메뉴 UI가 생기면 그 경로에서 다시 허용할 수 있다.
    /// </remarks>
    public void RequestNativeLocalServerSelection()
    {
        if (_missionSession is not null)
            throw new InvalidOperationException("로컬 검색 시작의 실제 메뉴 맥락 없음");
        var next = _localState.State.Next.Span;
        if (BinaryPrimitives.ReadUInt32LittleEndian(next) != 0)
            throw new InvalidOperationException("로컬 검색 예약 앞의 실제 다음 State 잔존");
        BinaryPrimitives.WriteUInt32LittleEndian(next, 19);
        BinaryPrimitives.WriteUInt32LittleEndian(next[0x40..], 0);
        BinaryPrimitives.WriteUInt32LittleEndian(next[0x44..], uint.MaxValue);
    }

    /// <summary>실제 게임에서 메타 화면이 읽을 현재 Fort가 없는지 판정한다.</summary>
    /// <returns>현재 Fort 이름이 비었거나 그 파일이 없으면 참이다. 파일 장치가 없는 부분 조립에서는 판정하지 않고 거짓이다.</returns>
    /// <remarks>
    /// 사용법: 메인 메뉴 Multiplayer를 처리하기 직전에 부른다. 이름이 비면 경로를 만들지 않아 원문 진단을 남기지 않는다.
    /// 2026-12-19 2.313에서 추가했다.
    /// </remarks>
    private bool LacksNativeMultiplayerFort()
    {
        if (_startup is null || _editor is null) return false;
        if (_stateResources.FortNames.Current().Length == 0) return true;
        return NativeMetaFortFiles().Exists(PrepareNativeMetaFortPath()) == 0;
    }

    /// <summary>상위 메뉴 명령을 실제 Game 동작에 연결한다.</summary>
    /// <param name="action">현재 메뉴·HTML에서 선택한 실제 원본 명령과 인자다.</param>
    /// <remarks>
    /// 사용법: HostMenuInput의 처리되지 않은 상위 명령(_unhandled) 자리에 연결한다.
    /// Tell·Menu·팝업·편집 등 기존 분기는 먼저 소비되므로 여기에는 Multiplayer 같은 상위 명령만 도달한다.
    /// 원본 10.78 메인 버튼은 일반 Connect(0x020000c4) y0의 포트 우선 경로를 쓰지만,
    /// 11.01은 공식 서버가 없어 메뉴에서 로컬 검색을 직접 시작한다.
    /// 모르는 명령은 기존처럼 명시 실패한다.
    /// 2026-12-07 1.813에서 H-1f3a3b5(b5)용으로 추가했다.
    /// </remarks>
    public void DispatchNativeMainMenuCommand(MainMenuAction action)
    {
        // 원본 메뉴 이름은 대소문자를 구분하지 않으며 현재 미션·메타 세션을 빌린다.
        if (string.Equals(action.Command, "Menu", StringComparison.OrdinalIgnoreCase)
            && string.Equals(action.Argument, "game", StringComparison.OrdinalIgnoreCase)
            && _missionSession is not null)
        {
            _ = OpenNativeGameMenu();
            return;
        }

        if (string.Equals(action.Command, "Multiplayer", StringComparison.OrdinalIgnoreCase))
        {
            // 읽을 Fort가 없으면 메타 화면이 파일 읽기에서 종료한다. 원본 이름 입력·멀티플레이 옵션 창(R11)을 옮길 때까지
            // 안내 창만 연다. 2026-12-19 2.313에서 Multiplayer 버튼의 치명 종료를 막으려고 추가했다.
            if (LacksNativeMultiplayerFort())
            {
                (_menuInput ?? throw new InvalidOperationException("멀티플레이 안내의 실제 메뉴 입력 없음")).ShowTell(ProductVersion.CreditsObject + ".MultiplayerUnavailable");
                return;
            }

            RequestNativeLocalServerSelection();
            return;
        }

        // 아직 소비자가 없는 원본 입력 명령은 플레이 중 게임을 종료하지 않고 로그에 남긴 뒤 지나간다. 이름이 있는 메뉴 행동은 계속 명시 실패한다.
        // 2026-12-19 2.288에서 사용자 플레이 확인 중 종료를 막으려고 추가했다.
        if (action.Command == "Command")
        {
            ErrorLog.Note("미연결 입력 명령 무시: 0x" + action.Argument);
            return;
        }

        throw new InvalidOperationException("메뉴 상위 명령 미연결: " + action);
    }
}
