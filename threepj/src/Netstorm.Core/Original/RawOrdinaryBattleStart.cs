using System.Buffers.Binary;
using System.Globalization;

// 일반 Login 완료의 Core·미도착 Player·스펠·팀 요청을 현재 실제 저장소에 적용한다.
namespace Netstorm.Core.Original;

/// <summary>원문 고정 Player/옵션 뷰와 현재 bool/owner 참조 및 같은 스펠 출력 주소다.</summary>
public sealed record OrdinaryBattleStartGlobals
{
    /// <summary>같은9×180BYTE이며 생성 뒤 별도 Player 사본으로 바꾸지 않는다.</summary>
    public Memory<byte> Players { get; init; }
    /// <summary>같은87BYTE의 현재 스펠·관전자·팀 옵션이다.</summary>
    public ReadOnlyMemory<byte> Options { get; init; }
    /// <summary>선택 위치마다 현재 서버 전역을 읽는다.</summary>
    public Func<bool>? Server { get; init; }
    /// <summary>스펠 집계가 현재 전투 전역을 읽는다.</summary>
    public Func<bool>? Battle { get; init; }
    /// <summary>Core 쓰기와 Changed가 각각 현재 Template owner를 읽는다.</summary>
    public Func<uint>? TemplateOwner { get; init; }
    /// <summary>상태 안내가 현재 전투 owner를 읽는다.</summary>
    public Func<uint>? BattleOwner { get; init; }
    /// <summary>저장 reader와 공유하는00595090의 실제 스펠 수다.</summary>
    public required UIntBox SpellCount { get; init; }
    /// <summary>005950d0의 별도 게임 시각 예약이며 다른 간헐천 기한과 합치지 않는다.</summary>
    public required DoubleBox SpellDeadline { get; init; }
}

/// <summary>Core getter·Template·메시지·전송·입력·현재 시각의 실제 큰 효과다.</summary>
public sealed record OrdinaryBattleStartHooks
{
    /// <summary>진단/재진입 뒤 반환한 현재 Core 포인터를 각 원문 호출에서 다시 빌린다.</summary>
    public Func<Memory<byte>>? Core { get; init; }
    /// <summary>현재 owner의 실제 Fort CoreData writer다.</summary>
    public Action<uint>? WriteCore { get; init; }
    /// <summary>같은 현재 Template의 Changed 부모다.</summary>
    public Action<uint>? TouchFort { get; init; }
    /// <summary>실제 메시지 보드에 kind/owner/parameter를 전달한다.</summary>
    public Action<uint, uint, uint>? Status { get; init; }
    /// <summary>지운 현재 Player를 실제 활성 참가자에게 송신한다.</summary>
    public Action<uint>? BroadcastPlayer { get; init; }
    /// <summary>packed owner/target을 같은 두 명령 인자로 예약한다.</summary>
    public Action<uint>? QueueAlliance { get; init; }
    /// <summary>벽시각 대신 현재 ProcessState 게임 시각을 읽는다.</summary>
    public Func<double>? GameSeconds { get; init; }
    /// <summary>원문1d 채널과 철자/줄바꿈을 보존하는 실제 로그다.</summary>
    public Action<uint, string>? Log { get; init; }
}

/// <summary>004b4a20/004b6250/00485f50과004b67c0의 일반 초기화 하위 부모다.</summary>
public sealed class RawOrdinaryBattleStart
{
    /// <summary>현재 Player 기록 하나의 물리 폭이다.</summary>
    private const int Stride = 180;
    /// <summary>고정 Player 표의 기록 개수다.</summary>
    private const uint PlayerCount = 9;
    /// <summary>unsigned Core WORD 증가의 원문 상한32700이다.</summary>
    private const uint CoreLimit = 0x7fbc;
    /// <summary>같은 물리 뷰와 현재 참조의 함수 값 복사다.</summary>
    private readonly OrdinaryBattleStartGlobals _globals;
    /// <summary>선택된 실제 큰 효과만 실행하는 함수 값이다.</summary>
    private readonly OrdinaryBattleStartHooks _hooks;
    /// <summary>같은 원시 표 폭만 확인하며 Core 선택·전역 쓰기·장치 조회를 수행하지 않는다.</summary>
    public RawOrdinaryBattleStart(OrdinaryBattleStartGlobals globals, OrdinaryBattleStartHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals); ArgumentNullException.ThrowIfNull(hooks);
        if (globals.Players.Length != Stride * PlayerCount || globals.Options.Length != 87)
            throw new ArgumentException("일반 시작의 실제 Player9/옵션87BYTE 필요");
        _globals = globals with { }; _hooks = hooks with { };
    }
    /// <summary>선택된 실제 장치만 요구하며 누락을 빈 성공으로 바꾸지 않는다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("일반 시작의 실제 하위 장치 미연결");
    /// <summary>현재 Player의 지정 비정렬 DWORD 하나만 읽는다.</summary>
    private uint Read(uint owner, int offset)
    {
        if (owner >= PlayerCount || offset < 0 || offset > Stride - 4) throw new ArgumentOutOfRangeException(nameof(owner), "일반 시작 Player 읽기 범위");
        return BinaryPrimitives.ReadUInt32LittleEndian(_globals.Players.Span.Slice((int)owner * Stride + offset, 4));
    }
    /// <summary>지정 DWORD만 쓰고 주변 필드와 padding은 보존한다.</summary>
    private void Put(uint owner, int offset, uint value)
    {
        if (owner >= PlayerCount || offset < 0 || offset > Stride - 4) throw new ArgumentOutOfRangeException(nameof(owner), "일반 시작 Player 쓰기 범위");
        BinaryPrimitives.WriteUInt32LittleEndian(_globals.Players.Span.Slice((int)owner * Stride + offset, 4), value);
    }
    /// <summary>매번 실제 getter 효과 뒤 반환된 같은 주소에서 첫 WORD를 읽는다.</summary>
    private uint CoreWord()
    {
        Memory<byte> core = Need(_hooks.Core)();
        if (core.Length < 2) throw new ArgumentOutOfRangeException(nameof(core), "일반 시작 Core WORD 누락");
        return BinaryPrimitives.ReadUInt16LittleEndian(core.Span);
    }
    /// <summary>반복 getter와 상한·Core 쓰기·현재 owner Changed·종류9 안내 순서를 유지한다.</summary>
    private void StartPlayer()
    {
        if (CoreWord() + 1 <= CoreLimit) _ = CoreWord() + 1;
        uint third = CoreWord() + 1, value = third > CoreLimit ? CoreLimit : CoreWord() + 1;
        Memory<byte> core = Need(_hooks.Core)();
        if (core.Length < 2) throw new ArgumentOutOfRangeException(nameof(core), "일반 시작 Core 쓰기 WORD 누락");
        BinaryPrimitives.WriteUInt16LittleEndian(core.Span, unchecked((ushort)value));
        Need(_hooks.WriteCore)(Need(_globals.TemplateOwner)()); Need(_hooks.TouchFort)(Need(_globals.TemplateOwner)());
        Need(_hooks.Status)(9, Need(_globals.BattleOwner)(), 0);
    }
    /// <summary>현재 subscriber가 있고 +60 예측카운터가0인 Player만 지운 뒤 즉시 실제 방송한다.</summary>
    private void RemoveMissingPlayers()
    {
        // 참여 flags의 추가 관문 없이 각 방송 뒤 다음 현재 기록을 읽는다.
        for (uint owner = 1; owner < PlayerCount; owner++)
            if (Read(owner, 0x2c) != 0 && Read(owner, 0x60) == 0) { Put(owner, 0x2c, 0); Put(owner, 0x50, 0); Need(_hooks.BroadcastPlayer)(owner); }
    }
    /// <summary>현재 비관전자 subscriber 수+3을 로그한 뒤 같은 수·현재 게임 시각180초 예약을 쓴다.</summary>
    private void ScheduleSpells()
    {
        uint count = 0;
        if (Need(_globals.Battle)())
            // 현재 여덟 기록의 subscriber DWORD와 관전자 BYTE만 센다.
            for (uint owner = 1; owner < PlayerCount; owner++)
                if (Read(owner, 0x2c) != 0 && _globals.Options.Span[0x3e + (int)owner] == 0) count++;
        count += 3; Need(_hooks.Log)(0x1d, "MAKEING " + count.ToString(CultureInfo.InvariantCulture) + " Spells\n");
        _globals.SpellCount.Value = count; _globals.SpellDeadline.Value = Need(_hooks.GameSeconds)() + 180;
    }
    /// <summary>64DWORD 지역 중복표와 현재 단방향 동맹/팀/관전자/활성 조건으로 일반 명령만 예약한다.</summary>
    private void QueueTeams()
    {
        uint[] emitted = new uint[64];
        // 원문 행→열 순서에서 각 효과 뒤 같은 Player/옵션을 다시 읽는다.
        for (int row = 0; row < 8; row++)
        {
            // 반대 방향의 이미 예약한 쌍도 지역 표에서 제외한다.
            for (int column = 0; column < 8; column++)
            {
                uint owner = (uint)row + 1, target = (uint)column + 1;
                if ((Read(owner, 0x54) & (1u << (int)target)) != 0 || _globals.Options.Span[0x46 + (int)owner] != _globals.Options.Span[0x46 + (int)target]
                    || _globals.Options.Span[0x3e + (int)owner] != 0 || _globals.Options.Span[0x3e + (int)target] != 0
                    || emitted[column * 8 + row] != 0 || emitted[row * 8 + column] != 0 || (Read(owner, 0x50) & 1) == 0 || (Read(target, 0x50) & 1) == 0) continue;
                Need(_hooks.QueueAlliance)((owner << 16) | target); emitted[row * 8 + column] = 1; emitted[column * 8 + row] = 1;
            }
        }
    }
    /// <summary>Core→현재 서버 미도착 정리→현재 옵션 스펠→다시 현재 서버 팀 예약을 실행한다.</summary>
    public void Run()
    {
        StartPlayer(); if (Need(_globals.Server)()) RemoveMissingPlayers();
        if (_globals.Options.Span[8] != 0) ScheduleSpells(); if (Need(_globals.Server)()) QueueTeams();
    }
}
