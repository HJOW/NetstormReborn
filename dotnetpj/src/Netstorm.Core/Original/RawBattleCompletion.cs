using System.Buffers.Binary;

// 일반 전투의 현재 참가자·동맹·사제 상태에서 원문 종료 관문과 프레임 후속을 실행한다.
namespace Netstorm.Core.Original;

/// <summary>실제 9명의 Player·방향별 81동맹·옵션 87BYTE와 현재 전투 전역을 빌린다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 `2bh`의 `PlayerUiBusy` 원문 종료 관문을 연결하려고 cpppj `o/RawBattleCompletion.h`를 이식했다.</remarks>
public sealed record BattleCompletionGlobals
{
    /// <summary>실제 9명의 Player 기록(1620BYTE)이다.</summary>
    public ReadOnlyMemory<byte> Players { get; init; }
    /// <summary>실제 전투 옵션(87BYTE)이다.</summary>
    public ReadOnlyMemory<byte> Options { get; init; }
    /// <summary>실제 방향별 81동맹 표다.</summary>
    public ReadOnlyMemory<uint> Alliances { get; init; }
    /// <summary>00594fbc의 현재 전투 모드 조회다.</summary>
    public required Func<bool> Battle { get; init; }
    /// <summary>00594fa4의 현재 미션 후처리 모드 조회다.</summary>
    public required Func<bool> MissionPost { get; init; }
    /// <summary>00540bc4의 현재 방장 모드 조회다.</summary>
    public required Func<bool> Boss { get; init; }
    /// <summary>00542544의 현재 스크립트 중단 표식 조회다.</summary>
    public required Func<uint> ScriptBreak { get; init; }
    /// <summary>005c85f0의 현재 로그인 종료 벽시각 조회다.</summary>
    public required Func<double> LoginEnd { get; init; }
}

/// <summary>단순 현재 조회·사제 생존 판정을 실제 기존 부모로 연결한다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 cpppj `o/RawBattleCompletion.h`를 이식했다.</remarks>
public sealed record BattleCompletionHooks
{
    /// <summary>004e2b10(9)의 서버 연결 객체 존재 조회이며 open/전송 상태로 대체하지 않는다.</summary>
    public Func<bool>? ServerConnection { get; init; }
    /// <summary>004922e0의 같은 실제 Player/사제 사망 여부 판정이다.</summary>
    public Func<uint, bool>? PriestDead { get; init; }
    /// <summary>실제 Client가 효과 뒤 현재 9명 Player 배열을 다시 빌릴 때 사용한다.</summary>
    public Func<Memory<byte>>? CurrentPlayers { get; init; }
}

/// <summary>0044ac30의 현재 State·기한·별도 BYTE·결과 장기 소유자를 빌린다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 cpppj `o/RawBattleCompletion.h`를 이식했다.</remarks>
public sealed record BattleCompletionFrameGlobals
{
    /// <summary>기존 독립 고정 뷰의 실제 쓰기 가능 fallback이다.</summary>
    public Memory<byte> Players { get; init; }
    /// <summary>00540bc0의 현재 서버 모드 조회다.</summary>
    public required Func<bool> Server { get; init; }
    /// <summary>004b62a0이 확인하는 현재 State.phase 첫 DWORD 조회다.</summary>
    public required Func<uint> Phase { get; init; }
    /// <summary>현재 로컬 소유자 번호 조회다.</summary>
    public required Func<uint> LocalOwner { get; init; }
    /// <summary>005c8618의 포획 종료 벽시각이다.</summary>
    public required DoubleBox CaptureEnd { get; init; }
    /// <summary>00595358의 무승부 마감 시각이다.</summary>
    public required DoubleBox DrawDeadline { get; init; }
    /// <summary>0055a44c의 정산 프레임 카운터(signed BYTE)다.</summary>
    public required UIntBox SettleFrames { get; init; }
    /// <summary>005c85ac의 전투 결과 코드다.</summary>
    public required UIntBox Result { get; init; }
    /// <summary>0055b4d0의 현재 프레임 게임 시각 조회다.</summary>
    public required Func<double> GameSeconds { get; init; }
}

/// <summary>선택된 원문 외부 효과만 기존 부모에 연결한다.</summary>
/// <remarks>2026-12-06 1.808 H-1f3a3b3d1에서 cpppj `o/RawBattleCompletion.h`를 이식했다.</remarks>
public sealed record BattleCompletionFrameHooks
{
    /// <summary>captureEnd 만료에서만 현재 00460d70 벽시각을 조회한다.</summary>
    public Func<double>? WallSeconds { get; init; }
    /// <summary>00565dd4의 실제 모달 대화상자 수 조회다.</summary>
    public Func<uint>? CurrentDialog { get; init; }
    /// <summary>진단 정상 복귀 뒤 부분 효과·후속 순서를 유지한다.</summary>
    public Action<string, string, uint>? Assertion { get; init; }
    /// <summary>004b5880 저장 복구 파일 삭제 장치다.</summary>
    public Action? DeleteSavedState { get; init; }
    /// <summary>6fh 거절 처리·방송 장치다.</summary>
    public Action? RejectDraw { get; init; }
    /// <summary>결과 기록 뒤 메인 메뉴(State3) 복귀 예약 장치다.</summary>
    public Action? QueueMainMenu { get; init; }
}

/// <summary>cpppj `o/RawBattleCompletion`의 일반 전투 종료 관문과 프레임 판정을 실행한다.</summary>
/// <remarks>
/// 사용법은 현재 Player/동맹/옵션·세션 조회기를 넘겨 <see cref="Finished"/> 등으로 종료 여부를 읽는다.
/// 2026-12-06 1.808 H-1f3a3b3d1에서 `2bh` `PlayerUiBusy` 원문 결선을 위해 추가했다.
/// </remarks>
public sealed class RawBattleCompletion
{
    /// <summary>한 Player 기록의 바이트 폭이다.</summary>
    private const int PlayerStride = 180;
    /// <summary>Dais.cpp 0x69e..0x6a1의 네 SID/디버그 SID 대조 식이다.</summary>
    private static readonly string[] DaisDebugExpressions =
    [
        "p->firstTempleSid == p->debugFirstTempleSid",
        "p->inProcessTempleSid == p->debugInProcessTempleSid",
        "p->firstAltarSid == p->debugFirstAltarSid",
        "p->inProcessAltarSid == p->debugInProcessAltarSid",
    ];

    /// <summary>현재 물리 저장소와 전역 조회기를 보관한다.</summary>
    private readonly BattleCompletionGlobals _globals;
    /// <summary>선택된 외부 조회/사제 판정 훅을 보관한다.</summary>
    private readonly BattleCompletionHooks _hooks;

    /// <summary>9명 Player·81동맹·87옵션 크기를 검증하고 저장소와 훅을 빌린다.</summary>
    public RawBattleCompletion(BattleCompletionGlobals globals, BattleCompletionHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(globals);
        ArgumentNullException.ThrowIfNull(hooks);
        if (globals.Players.Length != 9 * PlayerStride || globals.Options.Length != 87 || globals.Alliances.Length != 81)
        {
            throw new ArgumentException("일반 전투 종료의 실제 9 Player/동맹/옵션 누락", nameof(globals));
        }
        _globals = globals;
        _hooks = hooks;
    }

    /// <summary>선택된 외부 대리자가 없으면 명시 예외를 던진다.</summary>
    private static T Need<T>(T? hook) where T : Delegate =>
        hook ?? throw new InvalidOperationException("일반 전투 종료의 실제 조회 미연결");

    /// <summary>현재 행의 정렬되지 않은 DWORD를 읽는다.</summary>
    private uint Read(uint owner, int offset)
    {
        ReadOnlySpan<byte> players = _hooks.CurrentPlayers is { } current ? current().Span : _globals.Players.Span;
        if (owner >= 9 || players.Length != 9 * PlayerStride || (uint)offset > 176u)
        {
            throw new ArgumentOutOfRangeException(nameof(owner), "전투 종료의 현재 Player DWORD 물리 범위");
        }
        return BinaryPrimitives.ReadUInt32LittleEndian(players.Slice(checked((int)owner * PlayerStride + offset), 4));
    }

    /// <summary>두 방향 DWORD가 모두 비영인지 현재 동맹 표에서 확인한다.</summary>
    private bool Allies(uint first, uint second)
    {
        ReadOnlySpan<uint> alliances = _globals.Alliances.Span;
        return alliances[checked((int)(second * 9 + first))] != 0
            && alliances[checked((int)(first * 9 + second))] != 0;
    }

    /// <summary>00448f50: subscriber 2명 이상·비관전자 2명 이상이며 모두 양방향 동맹인지 판정한다.</summary>
    public bool AllAllied()
    {
        uint subscribers = 0, watchingExcluded = 0, representative = 0;
        ReadOnlySpan<byte> options = _globals.Options.Span;
        // subscriber가 있는 현재 기록만 세고 관전자는 동맹 대표/수에서 제외한다.
        for (uint owner = 1; owner < 9; owner++)
        {
            if (Read(owner, 0x2c) == 0) continue;
            subscribers++;
            if (options[0x3e + (int)owner] != 0) continue;
            watchingExcluded++;
            if (representative == 0) representative = owner;
            else if (!Allies(owner, representative)) return false;
        }
        return subscribers >= 2 && watchingExcluded > 1;
    }

    /// <summary>00448fd0: 실제 전투·연결 관문 뒤 동맹 또는 살아 있는 비관전자 팀 수로 판정한다.</summary>
    public bool TeamFinished()
    {
        if (!_globals.Battle() || _globals.MissionPost() || _globals.ScriptBreak() != 0 || !Need(_hooks.ServerConnection)())
        {
            return false;
        }
        if (AllAllied()) return true;
        uint subscribers = 0, representative = 0, enemy = 0;
        Func<uint, bool> priestDead = Need(_hooks.PriestDead);
        ReadOnlySpan<byte> options = _globals.Options.Span;
        // 사제 판정은 watcher BYTE보다 먼저 호출하며 살아 있는 적을 마지막 별도 번호로 보존한다.
        for (uint owner = 1; owner < 9; owner++)
        {
            if (Read(owner, 0x2c) == 0) continue;
            subscribers++;
            if (!priestDead(owner) && options[0x3e + (int)owner] == 0)
            {
                if (representative == 0) representative = owner;
                else if (!Allies(owner, representative)) enemy = owner;
            }
        }
        return subscribers > 1 && (representative == 0 || enemy == 0);
    }

    /// <summary>004490d0: 로그인 종료 뒤 실제 flags 1/80·사제·boss/인자로 판정한다.</summary>
    public bool FlagFinished(int mode)
    {
        if (!_globals.Battle() || _globals.MissionPost() || _globals.ScriptBreak() != 0
            || !Need(_hooks.ServerConnection)() || _globals.LoginEnd() != 0.0)
        {
            return false;
        }
        bool all = true, flagged = false;
        uint logged = 0;
        Func<uint, bool> priestDead = Need(_hooks.PriestDead);
        // subscriber/flags1인 기록마다 사제 효과 뒤 같은 flags BYTE를 다시 읽는다.
        for (uint owner = 1; owner < 9; owner++)
        {
            if (Read(owner, 0x2c) == 0 || (Read(owner, 0x50) & 1u) == 0) continue;
            logged++;
            if (!priestDead(owner))
            {
                if ((Read(owner, 0x50) & 0x80u) != 0) flagged = true;
                else all = false;
            }
        }
        bool boss = _globals.Boss();
        if (boss && mode == 0 && all) return true;
        if (flagged && all && logged > 0)
        {
            return boss && mode != 0 ? logged == 1 : logged > 1;
        }
        return false;
    }

    /// <summary>00449200: TeamFinished가 참이면 두 번째 판정을 생략하고 아니면 FlagFinished(1)을 반환한다.</summary>
    public bool Finished() => TeamFinished() || FlagFinished(1);

    /// <summary>0044ab20: 현재 서버 객체→현재 로컬 사제 사망→현재 boss 뒤에만 실제 subscriber 행을 순회한다.</summary>
    public bool UnloggedFinished(uint localOwner)
    {
        if (!Need(_hooks.ServerConnection)()) return false;
        Func<uint, bool> priestDead = Need(_hooks.PriestDead);
        if (!priestDead(localOwner) || !_globals.Boss()) return false;
        uint subscribers = 0, alive = 0, offlineFlagged = 0, offlineTeam = 0, nonWatching = 0, offlineNonWatching = 0;
        ReadOnlySpan<byte> options = _globals.Options.Span;
        // 모든 하위 사제/팀 판정 효과 뒤 다음 현재 행을 다시 읽는다.
        for (uint owner = 1; owner < 9; owner++)
        {
            if (Read(owner, 0x2c) == 0) continue;
            subscribers++;
            if (options[62 + (int)owner] == 0) nonWatching++;
            if ((Read(owner, 0x50) & 1u) == 0 && options[62 + (int)owner] == 0) offlineNonWatching++;
            if (!priestDead(owner))
            {
                alive++;
                uint flags = Read(owner, 0x50);
                if ((flags & 1u) == 0 && (flags & 0x80u) != 0) offlineFlagged++;
            }
            if (TeamFinished() && (Read(owner, 0x50) & 1u) == 0) offlineTeam++;
        }
        return subscribers > 1 && (offlineFlagged == alive || nonWatching == offlineNonWatching || offlineTeam == subscribers - 1u);
    }

    /// <summary>0044ac30의 모든 자연 관문·진단·현재 기한을 같은 원문 순서로 소비하고 상태 전환을 예약한다.</summary>
    public void Frame(BattleCompletionFrameGlobals frameGlobals, BattleCompletionFrameHooks frameHooks)
    {
        ArgumentNullException.ThrowIfNull(frameGlobals);
        ArgumentNullException.ThrowIfNull(frameHooks);
        // 메뉴/미션에서도 원문 진단을 먼저 실행하며 별도 World를 생성하지 않는다.
        for (uint owner = 1; owner < 9; owner++)
        {
            // 앞 진단 복귀 뒤 다음 쌍은 현재 필드를 다시 읽는다.
            for (int pair = 0; pair < DaisDebugExpressions.Length; pair++)
            {
                if (Read(owner, 0x7c + pair * 8) != Read(owner, 0x80 + pair * 8))
                {
                    Need(frameHooks.Assertion)(DaisDebugExpressions[pair], @".\Dais.cpp", 0x69eu + (uint)pair);
                }
            }
        }
        if (!_globals.Battle() || _globals.MissionPost() || !Need(_hooks.ServerConnection)() || frameGlobals.Phase() != 14)
        {
            return;
        }
        if (frameGlobals.CaptureEnd.Value != 0.0)
        {
            double wall = Need(frameHooks.WallSeconds)();
            if (wall >= frameGlobals.CaptureEnd.Value) frameGlobals.CaptureEnd.Value = 0.0;
        }
        sbyte settled = unchecked((sbyte)(byte)frameGlobals.SettleFrames.Value);
        if (settled < 5)
        {
            frameGlobals.SettleFrames.Value = (byte)(settled + 1);
            return;
        }
        bool finished;
        if (!TeamFinished())
        {
            finished = FlagFinished(1);
        }
        else
        {
            finished = true;
            if (frameGlobals.Server())
            {
                uint logged = 0;
                // 팀 판정 참에서만 서버의 현재 접속자 수를 추가 확인한다.
                for (uint owner = 1; owner < 9; owner++)
                {
                    if (Read(owner, 0x2c) != 0 && (Read(owner, 0x50) & 1u) != 0) logged++;
                }
                if (logged > 1) finished = false;
            }
        }
        uint localOwner = frameGlobals.LocalOwner();
        if (_globals.Boss() && !finished) finished = UnloggedFinished(localOwner);
        if (!finished)
        {
            if (frameGlobals.DrawDeadline.Value == 0.0 || !(frameGlobals.GameSeconds() >= frameGlobals.DrawDeadline.Value)) return;
            if (FlagFinished(0)) return;
            frameGlobals.DrawDeadline.Value = 0.0;
            if (!_globals.Boss()) Need(frameHooks.Assertion)("boss", @".\Dais.cpp", 0x70e);
            Need(frameHooks.RejectDraw)();
            return;
        }
        if (Need(frameHooks.CurrentDialog)() != 0) return;
        if (TeamFinished())
        {
            // 각 현재 행의 flag 0x80만 지우며 안내/수신 후 다른 flag를 보존한다.
            for (uint owner = 1; owner < 9; owner++)
            {
                Memory<byte> players = _hooks.CurrentPlayers is { } current ? current() : frameGlobals.Players;
                if (players.Length != 9 * PlayerStride)
                {
                    throw new ArgumentOutOfRangeException(nameof(frameGlobals), "Draw 해제의 현재 Player 9 물리 범위");
                }
                Span<byte> target = players.Span.Slice(checked((int)owner * PlayerStride + 0x50), 4);
                uint flags = BinaryPrimitives.ReadUInt32LittleEndian(target) & ~0x80u;
                BinaryPrimitives.WriteUInt32LittleEndian(target, flags);
            }
        }
        Need(frameHooks.DeleteSavedState)();
        frameGlobals.SettleFrames.Value = 0;
        if (!Need(_hooks.PriestDead)(localOwner))
        {
            frameGlobals.Result.Value = FlagFinished(1) ? 5u : 1u;
        }
        else
        {
            if (localOwner >= 9) throw new ArgumentOutOfRangeException(nameof(frameGlobals), "전투 결과의 현재 관전자 BYTE 물리 범위");
            frameGlobals.Result.Value = _globals.Options.Span[62 + (int)localOwner] != 0 ? 6u : 2u;
        }
        Need(frameHooks.QueueMainMenu)();
    }
}
