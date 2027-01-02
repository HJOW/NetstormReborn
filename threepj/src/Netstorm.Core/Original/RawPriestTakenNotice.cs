using System.Globalization;
using Netstorm.Core.Simulation;

// 전투 내용물 부착 뒤 사제 참여 갱신과 포획 안내를 원래 순서로 처리한다.
namespace Netstorm.Core.Original;

/// <summary>사제 포획 안내가 선택한 위치에서 빌리는 실제 참여·시계·이름·음향·Tell 장치다.</summary>
public sealed class PriestTakenNoticeHooks
{
    /// <summary>이전 소유자의 현재 사제 참여 상태를 갱신한다.</summary>
    public Action<uint>? Refresh { get; set; }
    /// <summary>게임 정지와 무관한 현재 벽시각을 초 단위로 읽는다.</summary>
    public Func<double>? WallSeconds { get; set; }
    /// <summary>현재 소유자의 원본 바이트 문자열을 Latin-1 사상으로 읽는다.</summary>
    public Func<uint, string>? Name { get; set; }
    /// <summary>선택한 파일의 원본 전역 음향을 재생한다.</summary>
    public Action<string>? Sound { get; set; }
    /// <summary>인자가 포함된 원본 경고 섹션을 실제 Tell에 전달한다.</summary>
    public Action<string>? Tell { get; set; }
    /// <summary>호출 중 외부 묶음 교체가 현재 본체에 영향을 주지 않도록 장치를 복사한다.</summary>
    internal PriestTakenNoticeHooks Copy() => (PriestTakenNoticeHooks)MemberwiseClone();
}

/// <summary>10.78 사제 포획 안내의 참여 갱신·음향·20초 제한 Tell 본체다.</summary>
public sealed class RawPriestTakenNotice
{
    /// <summary>원문 고정 색 문자열이며 현재 사용자 색 설정과 구별한다.</summary>
    private static readonly string[] OwnerColors = ["~q", "~l", "~r", "~w", "~u", "~s", "~y", "~d", "~a"];
    /// <summary>현재 부모의 소유자를 읽는 동일한 풀이다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>현재 로컬 소유자를 선택 위치마다 다시 읽는다.</summary>
    private readonly Func<uint> _localOwner;
    /// <summary>세션 교체에도 보존할 Client 소유자의 아홉 기한이다.</summary>
    private readonly double[] _deadlines;
    /// <summary>생성 때 복사한 선택 장치다.</summary>
    private readonly PriestTakenNoticeHooks _hooks;

    /// <summary>같은 PATCH 풀과 Client의 현재 로컬 소유자·아홉 기한을 빌린다.</summary>
    public RawPriestTakenNotice(RawSidPool pool, Func<uint> localOwner, double[] deadlines, PriestTakenNoticeHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(localOwner);
        ArgumentNullException.ThrowIfNull(deadlines);
        ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078 || deadlines.Length != OwnerColors.Length)
            throw new ArgumentException("사제 포획 안내의 PATCH 풀 또는 아홉 기한 필요");
        _pool = pool;
        _localOwner = localOwner;
        _deadlines = deadlines;
        _hooks = hooks.Copy();
    }

    /// <summary>선택된 하위 장치가 없으면 선행 효과를 보존하며 명시적으로 실패한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate =>
        hook ?? throw new InvalidOperationException("사제 포획 안내의 실제 하위 미연결");

    /// <summary>원본 C 문자열처럼 첫 NUL까지만 사용하고 8비트 바이트 외 문자는 거부한다.</summary>
    private static string ByteString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        int end = value.IndexOf('\0');
        string result = end < 0 ? value : value[..end];
        // 원본 char 배열의 한 바이트에 들어가지 않는 문자는 대체 문자로 바꾸지 않는다.
        foreach (char character in result)
            if (character > byte.MaxValue) throw new ArgumentException("사제 포획 안내의 원본 바이트 문자열 범위");
        return result;
    }

    /// <summary>참여 갱신 뒤 현재 owner를 판정하고 음향·기한별 Tell·새 기한을 순서대로 실행한다.</summary>
    /// <param name="parent">내용물을 소유한 현재 운반체 SID다.</param>
    /// <param name="previousOwner">사제 내용물에 저장된 원래 소유자다.</param>
    public void Notify(int parent, uint previousOwner)
    {
        Need(_hooks.Refresh)(previousOwner);
        uint owner = _pool.Slot(parent)[34];
        if (owner == _localOwner()) return;
        if (previousOwner >= _deadlines.Length) throw new ArgumentOutOfRangeException(nameof(previousOwner), "사제 포획 안내의 이전 소유자 범위");
        string color = OwnerColors[owner < OwnerColors.Length ? owner : 0];
        string previousColor = OwnerColors[previousOwner];
        string key;
        if (previousOwner == _localOwner())
        {
            key = "WarnYourPriestTaken";
            Need(_hooks.Sound)("ourPriestCaptured.wav");
        }
        else if (previousOwner == 0) key = "WarnNeutralPriestTaken";
        else
        {
            key = "WarnPriestTaken";
            Need(_hooks.Sound)("enemyPriestCaptured.wav");
        }

        double now = Need(_hooks.WallSeconds)();
        if (_deadlines[previousOwner] <= now)
        {
            uint currentOwner = _pool.Slot(parent)[34];
            string previousName = ByteString(Need(_hooks.Name)(previousOwner));
            string currentName = ByteString(Need(_hooks.Name)(currentOwner));
            string text = string.Concat(key, "(", previousOwner.ToString(CultureInfo.InvariantCulture), ",",
                currentName, ",", previousName, ",", color, ",", previousColor, ")");
            if (text.Length >= 256) throw new ArgumentOutOfRangeException(nameof(parent), "사제 포획 안내의 원본 256BYTE 서식 범위");
            Need(_hooks.Tell)(text);
        }
        _deadlines[previousOwner] = Need(_hooks.WallSeconds)() + 20.0;
    }
}
