using Netstorm.Assets;

// 대본 DestroyAt의 위치 문자열 해석과 점 검색 삭제 부모를 이식한다(cpppj o/RawDestroyAt.cpp).
namespace Netstorm.Core.Original;

/// <summary>위치 문자열 <c>(XxY)타입/반경#소유자</c>를 해석한 다섯 값이다(원문 0044c540).</summary>
/// <param name="X">가로 좌표다.</param>
/// <param name="Y">세로 좌표다.</param>
/// <param name="Type">타입 번호다. 0은 전체 타입이다.</param>
/// <param name="Radius">'/' 뒤의 값이다. DestroyAt은 쓰지 않고 CreateAt은 방향 프레임에 쓴다.</param>
/// <param name="Owner">'#' 뒤의 소유자다. 0은 전체 소유자(CreateAt은 지면 소유자)다.</param>
/// <remarks>2026-12-25 DN 2.462에서 사용자 제작 미션의 DestroyAt·CreateAt용으로 추가했다.</remarks>
public readonly record struct DestroyAtLocation(int X, int Y, uint Type, int Radius, uint Owner);

/// <summary>DestroyAt 부모가 빌리는 현재 권한·검색·삭제 장치다.</summary>
/// <remarks>사용법은 세션이 실제 장치를 채워 <see cref="RawDestroyAt.DestroyObjectsAt"/>에 넘긴다. 도달한 장치만 요구한다. 2026-12-25 DN 2.462에서 추가했다.</remarks>
public sealed class DestroyAtHooks
{
    /// <summary>현재 권한(00540bc4)이다.</summary>
    public Func<bool>? Boss { get; set; }

    /// <summary>권한이 없을 때의 Damageable.cpp 진단이며 돌아온 뒤 권한을 다시 읽는다.</summary>
    public Action<uint>? Assertion { get; set; }

    /// <summary>위치 문자열 해석이다.</summary>
    public Func<string, DestroyAtLocation>? Parse { get; set; }

    /// <summary>한 점 검색의 첫 객체다(왼쪽·위·오른쪽·아래).</summary>
    public Func<int, int, int, int, uint>? Begin { get; set; }

    /// <summary>삭제 뒤에 읽는 다음 객체다.</summary>
    public Func<uint>? Next { get; set; }

    /// <summary>매 반복에서 읽는 현재 풀 크기다.</summary>
    public Func<uint>? Capacity { get; set; }

    /// <summary>현재 슬롯의 타입(+10)과 소유자(+34)를 읽는다.</summary>
    public Func<uint, int, byte>? SlotByte { get; set; }

    /// <summary>현재 타입의 분류 비트(flags2)다.</summary>
    public Func<uint, uint>? Genus { get; set; }

    /// <summary>실제 파생 삭제다(SID, 플래그).</summary>
    public Action<uint, uint>? Destroy { get; set; }
}

/// <summary>DestroyAt의 문자열 해석과 삭제 반복이다(원문 0044c540·0044c790).</summary>
/// <remarks>2026-12-25 DN 2.462에서 추가했다. 근거: cpppj/src/o/RawDestroyAt.cpp.</remarks>
public static class RawDestroyAt
{
    /// <summary>삭제할 수 있는 분류 비트다.</summary>
    private const uint DestroyGenus = 0x7c77ef00u;

    /// <summary>가상 삭제에 넘기는 플래그다.</summary>
    private const uint DestroyFlags = 0x400000u;

    /// <summary>권한 진단의 원문 줄 번호다.</summary>
    private const uint BossAssertion = 839;

    /// <summary>도달한 장치만 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("DestroyAt의 실제 장치 미연결");

    /// <summary>원문의 정수→float→정수 저장 두 번을 거친 좌표다.</summary>
    private static int PointCoordinate(int value)
    {
        // 두 번의 float 저장 사이에 32비트 값을 보존한다.
        for (int pass = 0; pass < 2; pass++) value = unchecked((int)(long)(float)value);
        return value;
    }

    /// <summary>위치 문자열을 다섯 값으로 읽는다. 괄호는 첫 글자일 때만 건너뛴다.</summary>
    /// <param name="source">대본의 원문 인자다.</param>
    /// <param name="lookup">타입 이름 조회다. 빈 이름도 그대로 넘긴다.</param>
    /// <returns>해석한 위치다.</returns>
    public static DestroyAtLocation ParseLocation(string source, Func<string, int>? lookup)
    {
        ArgumentNullException.ThrowIfNull(source);
        int nul = source.IndexOf('\0');
        if (nul >= 0) source = source[..nul];
        RawTextTokenResult x = RawTextToken.Read(source, source.StartsWith('(') ? 1 : 0, "x");
        RawTextTokenResult y = RawTextToken.Read(source, x.Next, ")");
        RawTextTokenResult tail = RawTextToken.Read(source, y.Next, "#");
        RawTextTokenResult type = RawTextToken.Read(tail.Text, 0, "/");
        RawTextTokenResult owner = RawTextToken.Read(source, tail.Next, "\n");
        return new(ConfigNumbers.ParseLong(x.Text), ConfigNumbers.ParseLong(y.Text), unchecked((uint)Need(lookup)(type.Text)),
            ConfigNumbers.ParseLong(tail.Text[Math.Min(type.Next, tail.Text.Length)..]), unchecked((uint)ConfigNumbers.ParseLong(owner.Text)));
    }

    /// <summary>한 점에 걸친 객체 가운데 타입·분류·소유자가 맞는 것을 모두 지운다. 반경은 원문처럼 쓰지 않는다.</summary>
    /// <param name="source">대본의 원문 인자다.</param>
    /// <param name="hooks">실제 장치다.</param>
    public static void DestroyObjectsAt(string source, DestroyAtHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(hooks);
        if (!Need(hooks.Boss)())
        {
            Need(hooks.Assertion)(BossAssertion);
            if (!Need(hooks.Boss)()) return;
        }

        DestroyAtLocation location = Need(hooks.Parse)(source);
        int x = PointCoordinate(location.X), y = PointCoordinate(location.Y);
        uint sid = Need(hooks.Begin)(x, y, x, y);
        // 삭제가 끝난 뒤 다음 객체를 읽는다. 필터 순서(타입→분류→소유자)는 원문과 같다.
        while (sid != 0 && sid < Need(hooks.Capacity)())
        {
            if ((location.Type == 0 || Need(hooks.SlotByte)(sid, 10) == location.Type) && (Need(hooks.Genus)(sid) & DestroyGenus) != 0
                && (location.Owner == 0 || Need(hooks.SlotByte)(sid, 34) == location.Owner)) Need(hooks.Destroy)(sid, DestroyFlags);
            sid = Need(hooks.Next)();
        }
    }
}
