using System.Buffers.Binary;

// 다이스에 포획된 사제의 해방 순서를 실제 풀과 선택된 장치에 위임한다.
namespace Netstorm.Core.Original;

/// <summary>사제 해방이 사용하는 현재 조회와 생성·공간·음향 장치다.</summary>
public sealed class AltarPriestReleaseHooks
{
    /// <summary>다이스의 현재 제단을 찾는다.</summary>
    public Func<int, int>? FindAltar { get; set; }
    /// <summary>현재 제단 프레임의 방향을 읽는다.</summary>
    public Func<int, int>? Direction { get; set; }
    /// <summary>패치판 진단을 호출하며 복귀를 허용한다.</summary>
    public Action<string, string, uint>? Assertion { get; set; }
    /// <summary>효과 뒤 현재 권한을 읽는다.</summary>
    public Func<bool>? Boss { get; set; }
    /// <summary>다이스의 현재 포획 사제를 찾는다.</summary>
    public Func<int, int>? CapturedPriest { get; set; }
    /// <summary>현재 사제 타입이다.</summary>
    public Func<uint>? PriestType { get; set; }
    /// <summary>현재 다리 타입이며 공통 WORD setter에서 읽는다.</summary>
    public Func<uint>? BridgeType { get; set; }
    /// <summary>공통 WORD setter가 선택하는 다리 표면 통지다.</summary>
    public Action<int>? NotifySurface { get; set; }
    /// <summary>새 사제를 생성한다.</summary>
    public Func<uint, uint, int>? Create { get; set; }
    /// <summary>새 사제의 소유자를 설정한다.</summary>
    public Action<int, uint>? SetOwner { get; set; }
    /// <summary>호출 시점의 다이스 발자국 중심을 읽는다.</summary>
    public Func<int, float[]>? Center { get; set; }
    /// <summary>새 사제를 월드에 배치한다.</summary>
    public Action<int, float, float, uint>? Pop { get; set; }
    /// <summary>새 사제에 원본 탈출 효과를 적용한다.</summary>
    public Action<int, float, uint>? EscapeEffect { get; set; }
    /// <summary>기존 포획 사제를 가상 삭제한다.</summary>
    public Action<int, uint>? Destroy { get; set; }
    /// <summary>원본 여섯 인자의 전역 음향이다.</summary>
    public Action<string, uint, uint, uint, uint, uint>? PlayGlobal { get; set; }
    /// <summary>CD 추가 음향이 읽는 현재 로컬 소유자다.</summary>
    public Func<uint>? LocalOwner { get; set; }
    /// <summary>현재 다이스의 강한 아군 사제를 찾는다.</summary>
    public Func<int, int>? FindStrongOwnedPriest { get; set; }
    /// <summary>선택된 사제의 기존 의식 정기를 중단한다.</summary>
    public Action<int>? StopPriestRitual { get; set; }
}

/// <summary>두 판본의 다이스 사제 해방 본체이며 외부 장치는 선택 시에만 요구한다.</summary>
public static class RawAltarPriestRelease
{
    /// <summary>선택된 장치가 없으면 앞선 효과를 유지하며 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate
        => hook ?? throw new InvalidOperationException("다이스 사제 해방의 선택된 실제 장치 미연결");
    /// <summary>원본 유효 판정은 할당·사망 여부가 아니라 물리 SID 범위만 검사한다.</summary>
    private static bool Valid(RawSidPool pool, int sid) => sid > 0 && sid < pool.Capacity;
    /// <summary>패치 진단이 정상 복귀하면 원본과 같이 다음 효과를 계속한다.</summary>
    private static void Assert(AltarPriestReleaseHooks hooks, string expression, uint line)
        => Need(hooks.Assertion)(expression, @".\Dais.cpp", line);

    /// <summary>현재 제단·권한을 검사하고 포획 WORD 복사, 생성·배치·삭제·음향을 순서대로 수행한다.</summary>
    public static void Run(RawSidPool pool, int dais, RawCheckingFlag checking, AltarPriestReleaseHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(checking); ArgumentNullException.ThrowIfNull(hooks);
        bool patch = pool.Edition == OriginalEdition.Patch1078;
        int altar = Need(hooks.FindAltar)(dais);
        if (!Valid(pool, altar))
        {
            if (patch) Assert(hooks, "altar.isValid()", 0x3cb);
            else throw new InvalidOperationException("다이스 해방 altar.isValid 진단");
        }
        if (patch && checking.IsEnabled && (Need(hooks.Direction)(altar) == 12 || Need(hooks.Direction)(altar) == 11))
            Assert(hooks, "!altar.isInvisibleFrame() && !altar.isSacrifice()", 0x3cc);
        if (!Need(hooks.Boss)())
        {
            if (patch) Assert(hooks, "boss", 0x3cd);
            else throw new InvalidOperationException("다이스 해방 boss 진단");
        }
        int captured = Need(hooks.CapturedPriest)(dais);
        if (captured != 0)
        {
            int created = Need(hooks.Create)(Need(hooks.PriestType)(), 0);
            ushort word = BinaryPrimitives.ReadUInt16LittleEndian(pool.Slot(captured)[12..]);
            RawSquidWord.Set(pool, created, word, Need(hooks.BridgeType), hooks.NotifySurface);
            Need(hooks.SetOwner)(created, 0);
            float y = Need(hooks.Center)(dais)[1];
            float x = Need(hooks.Center)(dais)[0];
            Need(hooks.Pop)(created, (float)((double)x + 0.5), y, 0);
            Need(hooks.EscapeEffect)(created, 5.0f, 0);
            Need(hooks.Destroy)(captured, 0);
        }
        Need(hooks.PlayGlobal)("priestFree.wav", 0, 0, 0, 1, 0);
        if (!patch && pool.Slot(dais)[32] == Need(hooks.LocalOwner)())
            Need(hooks.PlayGlobal)("enemyPriestEsacping.wav", 0, 0, 0, 1, 0);
        int priest = Need(hooks.FindStrongOwnedPriest)(dais);
        if (Valid(pool, priest)) Need(hooks.StopPriestRitual)(priest);
    }
}
