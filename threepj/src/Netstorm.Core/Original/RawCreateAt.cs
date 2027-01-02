// 대본 CreateAt의 생성 부모를 이식한다(cpppj o/RawCreateAt.cpp).
namespace Netstorm.Core.Original;

/// <summary>CreateAt 부모가 빌리는 현재 권한·생성·소유자·HP·배치 장치다.</summary>
/// <remarks>사용법은 세션이 실제 장치를 채워 <see cref="RawCreateAt.CreateObjectAt"/>에 넘긴다. 도달한 장치만 요구한다. 2026-12-25 DN 2.462에서 추가했다.</remarks>
public sealed class CreateAtHooks
{
    /// <summary>현재 권한이다. 진단에서 돌아온 뒤 다시 읽는다.</summary>
    public Func<bool>? Boss { get; set; }

    /// <summary>권한이 없을 때의 Damageable.cpp 803행 진단이다.</summary>
    public Action<uint>? Assertion { get; set; }

    /// <summary>DestroyAt과 같은 위치 문자열 해석이다.</summary>
    public Func<string, DestroyAtLocation>? Parse { get; set; }

    /// <summary>현재 공장의 객체 생성이다(타입, 플래그). 0은 생성 실패다.</summary>
    public Func<uint, uint, uint>? Create { get; set; }

    /// <summary>소유자가 0일 때만 읽는 지면 객체다.</summary>
    public Func<int, int, uint>? Surface { get; set; }

    /// <summary>지면 객체의 소유자 바이트다.</summary>
    public Func<uint, byte>? SurfaceOwner { get; set; }

    /// <summary>실제 가상 소유자 변경이다.</summary>
    public Action<uint, uint>? Owner { get; set; }

    /// <summary>HP가 있는 객체인지다.</summary>
    public Func<uint, bool>? HasHitPoints { get; set; }

    /// <summary>현재 최대 HP다.</summary>
    public Func<uint, int>? MaximumHitPoints { get; set; }

    /// <summary>HP 직접 쓰기다.</summary>
    public Action<uint, int>? HitPoints { get; set; }

    /// <summary>방향 프레임을 쓰는 네 전투 타입인지다.</summary>
    public Func<uint, bool>? Directional { get; set; }

    /// <summary>현재 타입 표의 필드(SID, 오프셋)다.</summary>
    public Func<uint, uint, uint>? FrameField { get; set; }

    /// <summary>프레임 DWORD 직접 쓰기다.</summary>
    public Action<uint, uint>? Frame { get; set; }

    /// <summary>실제 공간 등록이다(SID, x, y, 플래그).</summary>
    public Action<uint, float, float, uint>? Pop { get; set; }
}

/// <summary>CreateAt의 생성 순서와 방향 프레임 필드 조회다(원문 0044c660).</summary>
/// <remarks>2026-12-25 DN 2.462에서 추가했다. 근거: cpppj/src/o/RawCreateAt.cpp. 뒤 단계가 실패해도 앞선 생성·소유자·HP는 되돌리지 않는다.</remarks>
public static class RawCreateAt
{
    /// <summary>권한 진단의 원문 줄 번호다.</summary>
    private const uint BossAssertion = 803;

    /// <summary>원문 지역 버퍼의 글자 한도다.</summary>
    private const int TextLimit = 256;

    /// <summary>도달한 장치만 요구한다.</summary>
    private static T Need<T>(T? hook) where T : Delegate => hook ?? throw new InvalidOperationException("CreateAt의 실제 현재 부모 미연결");

    /// <summary>위치 문자열의 객체 하나를 만들어 소유자·최대 HP·방향 프레임을 정하고 배치한다.</summary>
    /// <param name="source">대본의 원문 인자다.</param>
    /// <param name="hooks">실제 장치다.</param>
    /// <exception cref="OutOfMemoryException">생성이 0을 돌려주었다. 원문은 여기서 빈 객체를 쓴다.</exception>
    public static void CreateObjectAt(string source, CreateAtHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(source); ArgumentNullException.ThrowIfNull(hooks);
        if (!Need(hooks.Boss)())
        {
            Need(hooks.Assertion)(BossAssertion);
            if (!Need(hooks.Boss)()) return;
        }

        int nul = source.IndexOf('\0');
        string text = nul >= 0 ? source[..nul] : source;
        if (text.Length >= TextLimit) throw new ArgumentException("CreateAt 위치 문자열의 원문 256바이트 범위", nameof(source));
        DestroyAtLocation location = Need(hooks.Parse)(text);
        if (location.X <= 0 || location.Y <= 0 || unchecked((int)location.Type) <= 0) return;
        uint created = Need(hooks.Create)(location.Type, 0), owner = location.Owner;
        if (owner == 0)
        {
            uint terrain = Need(hooks.Surface)(location.X, location.Y);
            if (terrain != 0) owner = Need(hooks.SurfaceOwner)(terrain);
        }

        if (created == 0) throw new OutOfMemoryException("CreateAt의 객체 생성 실패");
        Need(hooks.Owner)(created, owner);
        if (Need(hooks.HasHitPoints)(created)) Need(hooks.HitPoints)(created, Need(hooks.MaximumHitPoints)(created));
        if (Need(hooks.Directional)(location.Type))
        {
            // 원문의 0 방향 나눗셈 뒤 DWORD 감김 주소다.
            uint offset = unchecked(0x15cu + (uint)(location.Radius / 2) * 4u);
            Need(hooks.Frame)(created, Need(hooks.FrameField)(created, offset));
        }

        Need(hooks.Pop)(created, location.X, location.Y, 0);
    }

    /// <summary>타입 표 오프셋의 문자 종류 수·첫 프레임·개수를 읽는다.</summary>
    /// <param name="frames">현재 타입의 프레임 표다.</param>
    /// <param name="offset">원문 타입 레코드 안의 바이트 오프셋이다.</param>
    /// <returns>해당 DWORD다.</returns>
    /// <exception cref="ArgumentOutOfRangeException">복원하지 않은 이웃 필드다.</exception>
    public static uint FrameField(RiftTypeFrames frames, uint offset)
    {
        ArgumentNullException.ThrowIfNull(frames);
        if (offset == 0x12c) return unchecked((uint)frames.LetterKinds());
        if (offset is >= 0x130 and < 0x170 && (offset & 3) == 0) return unchecked((uint)frames.Run((byte)('A' + (offset - 0x130) / 4)).First);
        if (offset is >= 0x170 and < 0x1b0 && (offset & 3) == 0) return unchecked((uint)frames.Run((byte)('A' + (offset - 0x170) / 4)).Count);
        throw new ArgumentOutOfRangeException(nameof(offset), "CreateAt 프레임이 가리킨 타입 표의 이웃 필드 미복원");
    }
}
