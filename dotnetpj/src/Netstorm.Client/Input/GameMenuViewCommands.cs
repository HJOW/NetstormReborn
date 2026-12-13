using System.Buffers.Binary;

namespace Netstorm.Client.Input; // 게임 메뉴의 고향·사제 카메라 선택이다.

/// <summary>보기 명령이 현재 호출 시점에 읽는 플레이어와 실제 카메라 장치다.</summary>
public sealed class GameMenuViewHooks
{
    /// <summary>현재 플레이어를 알고 있는지 조회한다.</summary>
    public Func<uint>? PlayerKnown { get; set; }
    /// <summary>현재 메타맵 모드다.</summary>
    public Func<uint>? Challenge { get; set; }
    /// <summary>현재 로컬 소유자 번호다.</summary>
    public Func<uint>? LocalOwner { get; set; }
    /// <summary>현재 소유자의 실제 Player 기록이다.</summary>
    public Func<uint, ReadOnlyMemory<byte>>? Player { get; set; }
    /// <summary>현재 객체를 카메라 목표의 중심으로 삼는다.</summary>
    public Action<uint>? CenterObject { get; set; }
    /// <summary>선택된 현재 소유자의 사제를 카메라로 본다.</summary>
    public Action<uint>? ViewPriest { get; set; }
    /// <summary>원본 소유자 진단을 전달한다.</summary>
    public Action<uint>? Assertion { get; set; }
}

/// <summary>cpppj GameMenuActions의 ViewHome·ViewYourPriest 분기다.</summary>
public static class GameMenuViewCommands
{
    /// <summary>선택된 실제 장치가 없으면 명시 실패한다.</summary>
    private static T Need<T>(T? value) where T : Delegate => value ?? throw new InvalidOperationException("게임 보기 명령의 실제 장치 미연결");

    /// <summary>현재 Player의 비정렬 DWORD를 원본 little-endian으로 읽는다.</summary>
    private static uint Read(ReadOnlySpan<byte> player, int offset)
    {
        if (offset < 0 || offset > player.Length - 4) throw new ArgumentOutOfRangeException(nameof(offset), "게임 보기 Player 범위 오류");
        return BinaryPrimitives.ReadUInt32LittleEndian(player.Slice(offset, 4));
    }

    /// <summary>고향 또는 사제 보기 명령의 누름을 현재 카메라 장치에 전달한다.</summary>
    /// <param name="input">현재 일반 입력 사건이다.</param>
    /// <param name="hooks">같은 현재 Player·진단·카메라 장치다.</param>
    /// <returns>대상 명령을 소비했으면 참이다.</returns>
    public static bool Dispatch(InputEvent input, GameMenuViewHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        uint code = input.Code & 0x03ffffffu;
        if (code is not (0x020000aeu or 0x020000b8u)) return false;
        if ((input.Code & InputCode.Release) != 0) return true;
        if (code == 0x020000b8u) { Need(hooks.ViewPriest)(unchecked((uint)input.Y)); return true; }
        if (Need(hooks.PlayerKnown)() == 0 || Need(hooks.Challenge)() != 0) return true;
        if (Need(hooks.LocalOwner)() == 0) Need(hooks.Assertion)(1895);
        ReadOnlySpan<byte> player = Need(hooks.Player)(Need(hooks.LocalOwner)()).Span;
        if (player.IsEmpty) return true;
        uint sid = Read(player, 0x7c); if (sid == 0) sid = Read(player, 0x84);
        if (sid != 0) Need(hooks.CenterObject)(sid);
        return true;
    }
}
