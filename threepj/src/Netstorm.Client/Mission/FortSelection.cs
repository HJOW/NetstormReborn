using System.Buffers.Binary;
using System.Globalization;
using Netstorm.Client.Input;

// 캠페인 미션을 준비하고 진행하는 네임스페이스다. 이 파일에는 FortSelectionGlobals, FortSelectionHooks, FortSelection 형식이 있다.
namespace Netstorm.Client.Mission;

/// <summary>현재 맵 선택 모드와 같은 State·Player 전역이다.</summary>
public sealed class FortSelectionGlobals
{
    /// <summary>현재 요새 선택 모드 값이다.</summary>
    public uint Mode { get; set; }
    /// <summary>독립/검사용 36 DWORD next다. 실제 Client는 <see cref="ReadNext"/>·<see cref="WriteNext"/>로 같은144BYTE를 빌린다.</summary>
    public uint[] Next => _words ?? throw new InvalidOperationException("실제 next는 DWORD 배열 대신 ReadNext/WriteNext를 사용해야 합니다");
    /// <summary>Client가 이미 소유한 144바이트 다음 State를 그대로 빌린다.</summary>
    public FortSelectionGlobals(uint[]? next = null)
    {
        _words = next ?? new uint[36];
        if (_words.Length != 36) throw new ArgumentException("Fort 선택의 실제 State144BYTE 크기 오류", nameof(next));
    }
    /// <summary>
    /// 실제 Client의 같은 144BYTE 다음 State를 바이트 뷰로 빌린다.
    /// 2026-12-05 1.797에서 Edit 선택이 메뉴 분배기와 같은 State.Next를 쓰도록 추가했다.
    /// </summary>
    /// <param name="next">같은 Client의 next144BYTE다.</param>
    public FortSelectionGlobals(Memory<byte> next)
    {
        if (next.Length != 144) throw new ArgumentException("Fort 선택의 실제 State144BYTE 크기 오류", nameof(next));
        _bytes = next;
    }
    /// <summary>같은 next의 한 DWORD를 원문 little endian으로 읽는다.</summary>
    public uint ReadNext(int index) => _words is not null ? _words[index] : BinaryPrimitives.ReadUInt32LittleEndian(_bytes.Span.Slice(checked(index * 4), 4));
    /// <summary>같은 next의 한 DWORD만 원문 little endian으로 쓴다.</summary>
    public void WriteNext(int index, uint value)
    {
        if (_words is not null) { _words[index] = value; return; }
        BinaryPrimitives.WriteUInt32LittleEndian(_bytes.Span.Slice(checked(index * 4), 4), value);
    }
    /// <summary>독립 검사용 DWORD 배열이다. 실제 Client는 null이고 <see cref="_bytes"/>를 쓴다.</summary>
    private readonly uint[]? _words;
    /// <summary>실제 Client next의 바이트 뷰다. 독립 검사는 비어 있다.</summary>
    private readonly Memory<byte> _bytes;
    public uint InBattle { get; set; }
    public uint CurrentState { get; set; }
    public uint TemplateOwner { get; set; }
    public uint Owner { get; set; }
}

/// <summary>실제 맵 파일·목록·State 및 선택 장치다.</summary>
public sealed class FortSelectionHooks
{
    /// <summary>문자열 토큰을 실제 문자열로 바꾸는 장치다.</summary>
    public Func<uint, string>? ResolveString { get; init; }
    /// <summary>마지막으로 편집한 경로를 돌려주는 장치다.</summary>
    public Func<string>? LastEditPath { get; init; }
    /// <summary>나중에 처리할 작업을 예약하는 장치다.</summary>
    public Action<string>? Pending { get; init; }
    /// <summary>맵 파일 목록을 다시 읽는 장치다.</summary>
    public Action<int>? Refresh { get; init; }
    /// <summary>지정한 이름의 안내를 화면에 띄우는 장치다.</summary>
    public Action<string>? Tell { get; init; }
    /// <summary>현재 요새 파일 경로를 돌려주는 장치다.</summary>
    public Func<string>? CurrentFortPath { get; init; }
    /// <summary>슬롯 번호에 지정한 요새를 읽는 장치다.</summary>
    public Action<uint, string>? LoadFort { get; init; }
    /// <summary>슬롯의 Core 바이트를 돌려주는 장치다.</summary>
    public Func<uint, Memory<byte>>? Core { get; init; }
    /// <summary>게임 시각(초)을 돌려주는 장치다.</summary>
    public Func<double>? GameSeconds { get; init; }
    /// <summary>슬롯이 소유한 섬 수를 돌려주는 장치다.</summary>
    public Func<uint, int>? OwnedIslands { get; init; }
    /// <summary>슬롯의 변화를 알리는 장치다.</summary>
    public Action<uint>? Notify { get; init; }
    /// <summary>맵 목록의 이전·다음 창 이동 행이다. 인자는 이동할 행 수의 10진 문자열이다.</summary>
    public Action<int>? ScrollMapList { get; init; }
}

/// <summary>편집 선택의 현재 입력과 지연 State 예약이다. 근거: cpppj FortSelection.cpp.</summary>
public static class FortSelection
{
    /// <summary>요새 편집 확인과 요새 읽기 명령의 코드다.</summary>
    public const uint AskEditFort = 0x020000c9, ReadFort = 0x020000ca;
    /// <summary>5차 새 명령: 맵 목록 메뉴의 이전·다음 창 이동 행이다. 인자는 이동할 행 수의 10진 문자열이며 원본에는 없다.</summary>
    /// <remarks>2026-11-11 0.363에서 cpppj FortSelection.h의 5차 상수를 반영했다.</remarks>
    public const uint ScrollMapList = 0x02000134U;
    /// <summary>장치 대리자가 없으면 예외를 던지고, 있으면 그대로 돌려준다.</summary>
    private static T Need<T>(T? effect) where T : Delegate => effect ?? throw new InvalidOperationException("Fort 선택의 실제 효과 미연결");
    /// <summary>슬롯의 Core 바이트를 가져오며 16바이트보다 짧으면 예외다.</summary>
    private static Memory<byte> Core(FortSelectionHooks hooks, uint slot) { Memory<byte> bytes = Need(hooks.Core)(slot); return bytes.Length >= 16 ? bytes : throw new ArgumentOutOfRangeException(nameof(slot)); }
    /// <summary>초 값을 32비트 정수로 버리되 유한하지 않거나 범위를 넘으면 0이다.</summary>
    private static uint TimeInteger(double value) => !double.IsFinite(value) || value >= 9223372036854775808.0 || value < -9223372036854775808.0 ? 0u : unchecked((uint)(long)value);

    /// <summary>첫 NUL 앞의 점을 진단하고 복귀하면 현재 이름을 반환한다.</summary>
    public static string PendingName(string name, Action? assertion = null)
    {
        int nul = name.IndexOf('\0'); if (nul >= 0) name = name[..nul];
        if (name.Contains('.')) Need(assertion)(); return name;
    }

    /// <summary>
    /// 현재 NUL·점 검사 뒤 같은 주소에서 전방 한 바이트씩 복사한다(cpppj의 물리 <c>SetPendingFortName</c>). 목적과 원본의 겹침도 별도 문자열로 바꾸지 않으며
    /// 진단이 원본 바이트를 바꾸면 진단 뒤의 현재 원본을 다시 읽는다. 첫 점이나 NUL까지만 검사하고 NUL 뒤는 이름에 넣지 않는다.
    /// 목적 버퍼가 짧거나 원본에 NUL이 없으면 앞서 쓴 바이트를 남긴 채 예외로 멈춘다.
    /// </summary>
    /// <param name="destination">실제 256바이트 목적 버퍼(대기 이름).</param>
    /// <param name="source">NUL을 포함한 원본 바이트. 진단이 같은 메모리를 바꿀 수 있다.</param>
    /// <param name="assertion">점이 있을 때의 진단. 복귀하면 그대로 복사한다. 점을 만나는데 연결되지 않았으면 명시 오류다.</param>
    /// <exception cref="ArgumentOutOfRangeException">원본의 NUL 앞 검사나 복사가 두 버퍼의 물리 범위를 넘었다.</exception>
    /// <remarks>2026-11-02 TS6에서 추가했다. 문자열 판(<see cref="PendingName"/>)은 호스트 이름 큐가 쓰던 기존 모양을 보존한다.</remarks>
    public static void SetPendingFortName(Span<byte> destination, ReadOnlySpan<byte> source, Action? assertion = null)
    {
        // 원문 strchr처럼 첫 점 또는 NUL까지만 읽는다
        for (int end = 0; ; end++)
        {
            if (end >= source.Length) throw new ArgumentOutOfRangeException(null, "Fort pending 이름 검사 NUL 범위");
            if (source[end] == 0) break;
            if (source[end] == (byte)'.') { Need(assertion)(); break; }
        }
        // 진단이 바꾼 현재 원본에서 한 바이트씩 읽고 같은 목적 버퍼에 쓴다
        for (int index = 0; ; index++)
        {
            if (index >= source.Length || index >= destination.Length) throw new ArgumentOutOfRangeException(null, "Fort pending 이름 복사 물리 범위");
            byte value = source[index]; destination[index] = value;
            if (value == 0) return;
        }
    }

    /// <summary>일반 맵 읽기 State6을 같은 다음 블록에 예약한다.</summary>
    public static void RequestRead(FortSelectionGlobals state) => state.WriteNext(0, 6);

    /// <summary>Editor State1을 예약하고 전투 복귀일 때 현재 파일과 State를 원본 순서로 갱신한다.</summary>
    public static void RequestEdit(FortSelectionGlobals state, FortSelectionHooks hooks)
    {
        state.WriteNext(0, 1);
        if (state.InBattle == 0 || state.CurrentState != 14) return;
        string path = Need(hooks.CurrentFortPath)(); Need(hooks.LoadFort)(state.TemplateOwner, path);
        Core(hooks, state.TemplateOwner).Span[0] &= 0xfd;
        uint stamp = TimeInteger(Need(hooks.GameSeconds)()); BinaryPrimitives.WriteUInt32LittleEndian(Core(hooks, state.TemplateOwner).Span[12..], stamp);
        if (Need(hooks.OwnedIslands)(state.Owner) < 1) { Core(hooks, state.TemplateOwner).Span[0] &= 0xfb; Need(hooks.Notify)(state.TemplateOwner); }
    }

    /// <summary>AskEditFort·ReadFort·ScrollMapList를 현재 전역과 실제 선택 장치에 분배한다.</summary>
    public static bool Dispatch(InputEvent input, FortSelectionGlobals state, FortSelectionHooks hooks)
    {
        if ((input.Code & InputCode.Release) != 0) return false;
        switch (input.Code & 0x03ffffff)
        {
            case AskEditFort:
                state.Mode = 2; string path = Need(hooks.LastEditPath)(); Need(hooks.Pending)(path); Need(hooks.Refresh)(2); Need(hooks.Tell)("LoadEditable"); return true;
            case ReadFort:
                Need(hooks.Pending)(Need(hooks.ResolveString)(unchecked((uint)input.Y)));
                if (state.Mode == 0) RequestRead(state); else RequestEdit(state, hooks); return true;
            case ScrollMapList:
                // 5차: 이동 행의 10진 인자를 목록 창에 더하고 같은 캐시로 다시 표시한다. 원본에는 없는 명령이다.
                // 근거: TellMapMenus.Append의 AppendScroll 행(이전·다음)과 SoloMapListState.WindowFirst·KeepCache다.
                if (!int.TryParse(Need(hooks.ResolveString)(unchecked((uint)input.Y)), NumberStyles.Integer, CultureInfo.InvariantCulture, out int delta)) return false;
                Need(hooks.ScrollMapList)(delta); return true;
            default: return false;
        }
    }
}
