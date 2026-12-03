using System.Buffers.Binary;
using Netstorm.Client.Display;

// 같은 Client의 현재 객체와 장기 카메라 장치를 Rig 공장에 연결한다.
namespace Netstorm.Client;

/// <summary>현재 카메라 부모와 실제 Pool·Kernel·Renderer 선택 장치다.</summary>
public sealed class ClientMetaCameraRigDevices
{
    /// <summary>같은 실제 Pool·시계·게임 전역이다.</summary>
    private readonly ClientSurfaceGlobals _surface;
    /// <summary>현재 참가자와 장기 투영 카메라다.</summary>
    private readonly ClientChallengeGlobals _challenge;
    /// <summary>같은 실제 메타 갱신 예약이다.</summary>
    private readonly ClientLocalStateGlobals _local;
    /// <summary>효과를 선택할 때 현재 Renderer 배경 소유자를 읽는다.</summary>
    private readonly Func<ClientKencloudGlobals> _cloud;

    /// <summary>실제 Client의 장기 owner와 현재 배경 조회자를 보관한다.</summary>
    public ClientMetaCameraRigDevices(ClientSurfaceGlobals surface, ClientChallengeGlobals challenge, ClientLocalStateGlobals local, Func<ClientKencloudGlobals> cloud)
    {
        _surface = surface ?? throw new ArgumentNullException(nameof(surface)); _challenge = challenge ?? throw new ArgumentNullException(nameof(challenge));
        _local = local ?? throw new ArgumentNullException(nameof(local)); _cloud = cloud ?? throw new ArgumentNullException(nameof(cloud));
        if (!ReferenceEquals(local, surface.Clock.LocalState) || !ReferenceEquals(local.Gameplay, surface.Gameplay))
            throw new ArgumentException("메타 카메라의 실제 Client 소유자 불일치", nameof(local));
    }

    /// <summary>원본의 현재 PlayerKnown 관문 뒤 자기 참가자 또는 실제 기술 부모를 읽는다.</summary>
    public uint CurrentObject()
    {
        var game = _surface.Gameplay; if (game.Player.PlayerKnown == 0) return 0;
        if (_surface.Storage.OwnerMode.Challenge)
        {
            if (game.Player.PlayerKnown == 0) return 0;
            return BinaryPrimitives.ReadUInt32LittleEndian(_challenge.Participant(game.Player.BattleOwner).Span.Slice(0xb8, 4));
        }
        return game.RequireSession().PlayerWorld.CurrentTechnology();
    }

    /// <summary>전체 DWORD SID 범위를 검사한 뒤 실제 같은 Pool 물리를 빌린다.</summary>
    private ReadOnlyMemory<byte> Raw(uint sid)
    {
        var pool = _surface.Storage.Pool;
        if (sid > ushort.MaxValue || sid >= pool.Capacity) throw new ArgumentOutOfRangeException(nameof(sid), "CameraRig 실제 DWORD SID 물리 범위");
        _ = pool.Slot((int)sid);
        return pool.PhysicalMemory.Slice(checked((int)sid * pool.SlotStride), pool.SlotStride);
    }

    /// <summary>현재 객체의 기존 카메라 Rig를 갱신하거나 실제 프로세스로 부착한다.</summary>
    public void Animate(float initial, float target)
    {
        var game = _surface.Gameplay;
        NativeCameraRigFactory.Retarget(initial, target, new()
        {
            Camera = _challenge.Projection.Camera, Now = () => _surface.Clock.GameTime.Value,
            Fast = () => game.Player.Special, Refresh = _local.MetaRefresh, Rebuild = _local.MetaRebuild,
        }, new()
        {
            Denominator = value => game.Camera.SelectDenominator(value, _cloud().WorldRedrawBox),
            Assertion = _surface.Storage.AssertDisplay,
        }, new()
        {
            CurrentObject = CurrentObject, Raw = Raw, Kernel = () => _surface.Kernel, Host = () => _surface.Processes.Host(),
            Type = () => _challenge.CameraAnimatorType, Assertion = _surface.Storage.AssertDisplay,
        });
    }

    /// <summary>자기 참가자 생성의 원본 인트로 높이 목표를 적용한다.</summary>
    public void StartIntro() => Animate(-12f, 0f);
}
