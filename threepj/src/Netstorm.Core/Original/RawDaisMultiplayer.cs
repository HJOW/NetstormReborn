// 10.78 LAN 희생의 사망 안내 Tell과 noIsland 랭크 상승(원문 0044fa00)을 현재 장치에 연결한다.
// 근거: cpppj o/RawDaisMultiplayer.cpp(CP1564~1565). 미션·스커미시(missionPost)에서는 Dais가 이 경로를 부르지 않는다.
// 2026-12-24 DN 2.444(DN-CP1564-1)에서 추가했다.
namespace Netstorm.Core.Original;

/// <summary>
/// 원문 0044fa00의 각 효과 위치에서 현재 실제 데이터를 읽는 장치다. 선택된 분기에서만 요구한다.
/// </summary>
/// <remarks>근거: cpppj o/RawDaisMultiplayer.h LocalRankAdvanceHooks. 2026-12-24 DN 2.444에서 추가했다.</remarks>
public sealed class LocalRankAdvanceHooks
{
    /// <summary>0048f0d0의 현재 쓰기 가능한 Core다. rank BYTE는 +4다.</summary>
    public Func<Memory<byte>>? Core { get; init; }
    /// <summary>004c6c20의 현재 icon B/C 프레임 개수 곱-1이다.</summary>
    public Func<int>? MaximumRank { get; init; }
    /// <summary>0042f540의 Chat 랭크 접두 갱신이다.</summary>
    public Action? RefreshRank { get; init; }
    /// <summary>현재 기술 부모의 flags 4/10 내용물 삭제다.</summary>
    public Action? ClearTechnology { get; init; }
    /// <summary>기본 TYPE 세 개(index 0..2)의 004923a0이다.</summary>
    public Action<uint>? EnsureBaseTechnology { get; init; }
    /// <summary>00540c74의 현재 subscriber DWORD다.</summary>
    public Func<uint>? Subscriber { get; init; }
    /// <summary>subscriber%3 테마 TYPE의 004923a0이다.</summary>
    public Action<uint>? EnsureThemeTechnology { get; init; }
    /// <summary>004cf960의 NewRank(rank+1) 안내다.</summary>
    public Action<string>? Tell { get; init; }
    /// <summary>004bfac0의 Battle/Fort snapshot이다.</summary>
    public Action? Snapshot { get; init; }
    /// <summary>004b54e0의 기존 복구 저장이다.</summary>
    public Action? SaveReconnect { get; init; }
}

/// <summary>LAN 희생 후반의 문자열과 효과 순서를 공유한다.</summary>
/// <remarks>근거: cpppj o/RawDaisMultiplayer.cpp(CP1564). 2026-12-24 DN 2.444에서 추가했다.</remarks>
public static class RawDaisMultiplayer
{
    /// <summary>원문 004cef50의 owner0 기본과 1..8 색 코드다.</summary>
    private static readonly string[] Colors = ["~q", "~l", "~r", "~w", "~u", "~s", "~y", "~d", "~a"];

    /// <summary>도달한 위치에서만 장치를 요구한다.</summary>
    private static T Need<T>(T? value) where T : class => value ?? throw new InvalidOperationException("멀티 희생 후반의 선택 장치 미연결");

    /// <summary>9 Player 표(각 180BYTE)의 +12부터 32BYTE NUL 이름을 표시 문자로 읽는다.</summary>
    private static string Name(ReadOnlySpan<byte> players, uint owner)
    {
        if (owner > 8 || players.Length != 9 * 180) throw new ArgumentOutOfRangeException(nameof(owner), "희생 안내의 실제 9 Player 범위");
        ReadOnlySpan<byte> bytes = players.Slice((int)owner * 180 + 12, 32);
        int end = bytes.IndexOf((byte)0);
        if (end < 0) throw new InvalidDataException("희생 안내 Player 이름의 NUL 누락");
        return ExtendedText.DecodeDisplayText(bytes[..end]);
    }

    /// <summary>
    /// Dais 알림을 원문 Tell 이름으로 만든다. Stormpower/Upgrade는 고정 섹션, LocalPriestDead는 MultiplayerPriestDead(현재 색, 현재 이름, TeamFinished),
    /// OtherPriestDead는 MultiplayerOtherPriestDead(원래 색, 원래 이름, 현재 색, 현재 이름)이다.
    /// </summary>
    /// <param name="notice">Dais 알림이다.</param>
    /// <param name="players">현재 9 Player 표다.</param>
    /// <returns>Tell 섹션 이름(매개변수 포함)이다.</returns>
    public static string SacrificeTell(DaisChat notice, ReadOnlySpan<byte> players)
    {
        ArgumentNullException.ThrowIfNull(notice);
        if (notice.Kind == DaisChatKind.Stormpower) return "SacrificeForStormpower";
        if (notice.Kind == DaisChatKind.Upgrade) return "AltarUpgrade";
        string killer = Name(players, notice.CurrentOwner);
        string text = notice.Kind switch
        {
            DaisChatKind.LocalPriestDead => $"MultiplayerPriestDead({Colors[notice.CurrentOwner]},{killer},{unchecked((int)notice.Status)})",
            DaisChatKind.OtherPriestDead => $"MultiplayerOtherPriestDead({Colors[notice.OriginalOwner]},{Name(players, notice.OriginalOwner)},{Colors[notice.CurrentOwner]},{killer})",
            _ => throw new ArgumentException("희생 안내의 알려지지 않은 요청", nameof(notice)),
        };
        if (ExtendedText.EncodeDisplayText(text).Length >= 256) throw new InvalidDataException("희생 안내 원문 256BYTE 초과");
        return text;
    }

    /// <summary>
    /// 원문 0044fa00이다. Core+4 rank를 최대값으로 제한해 1 올리고 접두를 갱신한다. 인수가 0이 아니면 여기서 끝난다.
    /// 인수 0이면 기술 내용물 삭제 → 기본 기술 3개 → 테마 기술(subscriber%3) → NewRank(rank+1) → snapshot → 복구 저장 순서다.
    /// </summary>
    /// <param name="argument">원문 인수다. noIsland 획득은 0이다.</param>
    /// <param name="hooks">각 효과 위치의 실제 장치다.</param>
    public static void AdvanceLocalRank(uint argument, LocalRankAdvanceHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        // 랭크를 담은 Core 바이트를 가져오며 5바이트보다 짧으면 예외다.
        Span<byte> Core() { Memory<byte> bytes = Need(hooks.Core)(); if (bytes.Length < 5) throw new InvalidDataException("랭크 상승의 실제 Core BYTE 부족"); return bytes.Span; }
        byte before = Core()[4]; int maximum = Need(hooks.MaximumRank)();
        Core()[4] = maximum < before + 1 ? unchecked((byte)Need(hooks.MaximumRank)()) : unchecked((byte)(Core()[4] + 1));
        Need(hooks.RefreshRank)();
        if (argument != 0) return;
        Need(hooks.ClearTechnology)();
        // templeProduct·Archer·기본 TYPE 세 개의 원래 호출 순서다.
        for (uint index = 0; index < 3; index++) Need(hooks.EnsureBaseTechnology)(index);
        Need(hooks.EnsureThemeTechnology)(Need(hooks.Subscriber)() % 3);
        Need(hooks.Tell)("NewRank(" + (Core()[4] + 1u).ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
        Need(hooks.Snapshot)(); Need(hooks.SaveReconnect)();
    }
}
