using System.Buffers.Binary;
using Netstorm.Client.Input;
using Netstorm.Core.Original;

// 선택된 마나 표시를 같은 세션의 실제 월드·프로세스·게임 시계에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 Session의 Native 커서 마나 표시 결선이다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 세션의 실제 마나 표시 논리다. 프로세스보다 오래 살아야 한다.</summary>
    private RawCursorMana? _worldCursorMana;

    /// <summary>현재 세션이 준비한 마나 표시 논리를 빌린다.</summary>
    public RawCursorMana WorldCursorMana { get { RequireWorldEffectLifetime(); return _worldCursorMana ?? throw new InvalidOperationException("실제 커서 마나 미설치"); } }

    /// <summary>같은 실제 풀·TYPE·게임 시계·커서·월드에 마나 표시 논리를 설치한다.</summary>
    /// <remarks>원문 `RawCampaignSession`의 마나 몸체 조립(`RawCursorMana` 생성자·`BindCursorManaWorld` 187행)에 대응한다. 생성 hook은 같은 Native 저장소의 실제 자산 생성을, 중심 hook은 같은 총 표적의 실제 중심을, 표시 hook은 같은 세션 월드의 실제 Pop/Unpop/Repop/삭제를 빌린다. 호출자는 `PrepareNativeCarrierDropWorld`처럼 실제 선택 전에 한 번 부른다. 2026-12-02 H-1f1b21c2에서 추가됐다.</remarks>
    public void BuildCursorManaWorldDevices()
    {
        RequireWorldEffectLifetime();
        if (_worldCursorMana is not null) throw new InvalidOperationException("실제 커서 마나 중복 설치");
        RawSurfaceStorage storage = _surfaceStorage ?? throw new InvalidOperationException("마나 표시의 실제 Native Surface 미연결");
        IReadOnlyList<OriginalTypeRecord> types = FixedPacketNeed(_terrainPopTypes);
        var clock = new SquidProcessState { SharedNow = ProcessTime };
        var globals = new CursorManaGlobals { MapLimit = () => Gameplay.WorldCells.Value, RadiusLimit = () => Gameplay.ManaRadius };
        _worldCursorMana = new RawCursorMana(Pool, types, clock, globals, Gameplay.Cursor, new CursorManaHooks
        {
            Create = (type, flags) => { RequireCursorManaWorld(); return storage.CreateAsset(type, flags); },
            SetWord = (sid, word) =>
            {
                // 같은 실제 풀의 QA WORD를 쓰고 받침이면 실제 표면에 알린다.
                RequireCursorManaWorld();
                Span<byte> bytes = Pool.AllocatedBytes(sid);
                BinaryPrimitives.WriteUInt16LittleEndian(bytes.Slice(12, 2), unchecked((ushort)word));
                if (bytes[10] == BridgeState.BridgeType) (_fortBuilding ?? throw new InvalidOperationException("마나 표시의 실제 표면 owner 미연결")).NotifySurface(sid);
            },
            ThemeFrame = RawCursorMana.CursorManaThemeFrame,
            Center = sid => { RequireCursorManaWorld(); return WorldGunTarget.Center(sid); },
            Detach = (sid, flags) => { RequireCursorManaWorld(); UnpopWorldObject(sid, flags); },
            Unpop = (sid, flags) => { RequireCursorManaWorld(); RepopWorldObject(sid, flags); },
            Position = (sid, x, y, flags) => { RequireCursorManaWorld(); PopWorldObject(sid, x, y, flags); },
            Destroy = (sid, flags) => { RequireCursorManaWorld(); DestroyWorldObject(sid, flags); },
        });
    }

    /// <summary>실제 마나 표시 프로세스를 같은 Host에 만들어 붙이고 돌려준다.</summary>
    /// <param name="parent">표시를 붙일 부모 SID다.</param>
    /// <param name="form">고를 Form SID다. 0이면 새로 만든다.</param>
    /// <returns>붙은 실제 프로세스다.</returns>
    /// <remarks>원문 `CreateCursorManaProcess`의 실제 new/Attach를 같은 세션 Host에 연결한다. Form WORD 범위를 벗어나면 원문과 같이 거부한다. 2026-12-02 H-1f1b21c2에서 추가됐다.</remarks>
    public CursorManaProcess ShowCursorMana(int parent, uint form)
    {
        RequireWorldEffectLifetime();
        if (form > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(form), "선택 마나 Form WORD 오류");
        RawCursorMana logic = _worldCursorMana ?? throw new InvalidOperationException("실제 커서 마나 미설치");
        return CursorManaFactory.CreateCursorManaProcess(PlayerProcesses, logic, parent, unchecked((int)form));
    }

    /// <summary>같은 세션의 마나 표시 논리를 지운다. 프로세스는 Kernel 반납이 정리한다.</summary>
    /// <remarks>사용법은 Player 프로세스 반납 때 호출한다. 조회로 새로 만들지 않는다. 2026-12-02 H-1f1b21c2에서 추가됐다.</remarks>
    private void ReleaseCursorManaWorld() => _worldCursorMana = null;

    /// <summary>준비 전이나 반납 뒤 현재 세션을 빌리지 못하게 한다.</summary>
    private void RequireCursorManaWorld() { RequireWorldEffectLifetime(); if (_worldCursorMana is null) throw new InvalidOperationException("실제 커서 마나 미설치"); }
}
