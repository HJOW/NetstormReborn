using System.Buffers.Binary;
using Netstorm.Core.Original;

// RawCampaignSession.cpp의 현재 총 표적/방향을 같은 실제 Native 장치와 힐의 상태에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>비행/장기 공격도 같은 현재 표적·방향·Player 자료를 사용한다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제188TYPE/해시/SHP와 현재 Player를 빌리는 표적 본체다.</summary>
    private RawGunTarget? _worldGunTarget;
    /// <summary>현재Frame/윈드 아처 역할의 실제 방향 getter다.</summary>
    private RawGunMode? _worldGunMode;
    /// <summary>원문 Session의 같은번호 보충 표이며 현재 값 변경은 표적 본체에 즉시 보인다.</summary>
    private GunTargetType[]? _worldGunTargetTypes;
    /// <summary>현재 표적 본체만 반환하고 조회로 새 모듈을 만들지 않는다.</summary>
    public RawGunTarget WorldGunTarget { get { RequireGunTargetWorld(); return _worldGunTarget!; } }
    /// <summary>같은 실제 보충표를 빌리며 TYPE번호/프레임을 재해석하지 않는다.</summary>
    public IReadOnlyList<GunTargetType> WorldGunTargetTypes { get { RequireGunTargetWorld(); return _worldGunTargetTypes!; } }
    /// <summary>같은 실제방향 본체를 빌리며 반환 후에는 다시 조회할 수 없다.</summary>
    public RawGunMode WorldGunMode { get { RequireGunTargetWorld(); return _worldGunMode!; } }
    /// <summary>현재188TYPE와 실제 최초 정의/물리프레임을 연결하며 게임 상태는 초기화하지 않는다.</summary>
    public void BuildGunTargetWorldDevices(IReadOnlyList<RiftTypeDefinition> definitions)
    {
        RequireWorldEffectLifetime(); ArgumentNullException.ThrowIfNull(definitions); if (_worldGunTarget is not null) throw new InvalidOperationException("실제 총 표적 중복 설치");
        var storage = _surfaceStorage ?? throw new InvalidOperationException("총 표적 실제 Native Surface 미연결"); var types = _terrainPopTypes ?? throw new InvalidOperationException("총 표적 현재TYPE 미연결"); var shapes = _terrainPopShapes ?? throw new InvalidOperationException("총 표적 실제SHP 미연결"); var hash = _terrainHash ?? throw new InvalidOperationException("총 표적 현재해시 미연결");
        if (!storage.UsesNativeTransmissionDevices() || storage.Source() is not IRawSurfaceSpellAssetSource source || !ReferenceEquals(definitions, source.Definitions) || types.Count != 188 || definitions.Count + 70 > types.Count) throw new ArgumentException("총 표적의 같은 실제188TYPE/정의 owner 필요", nameof(definitions));
        var details = new GunTargetType[types.Count];
        // 내장TYPE를 포함한현재테마/사거리를같은번호보충표로만든다.
        for (int type = 0; type < details.Length; type++) details[type] = new() { Theme = types[type].Theme, Range = types[type].Range };
        // 실제자산의높이와L/M/N/O첫번호만보충하고없는Run의−1도보존한다.
        for (int block = 0; block < definitions.Count; block++)
        {
            int type = block + 70; double height = definitions[block].Number("height") ?? 0; if (!double.IsFinite(height) || height < int.MinValue || height >= 2147483648.0) throw new ArgumentOutOfRangeException(nameof(definitions), "총 표적 현재높이 정수 범위"); details[type].HeightExtension = (int)height;
            // 원문의네방향프레임은현재동일물리표에서읽는다.
            for (int direction = 0; direction < 4; direction++) details[type].DirectionFrames[direction] = WorldFrames[type].Run((byte)('L' + direction)).First;
        }
        GunTargetState state = _worldGunTargetState ?? new GunTargetState(); state.FriendlyFire = new(() => GameAux.MissionSettings[3]); state.Checking = new(() => AiChecking.Read()); state.Angles = storage.AngleDiagnostics();
        state.AllyMaskRead = owner => { RequireGunTargetWorld(); return BinaryPrimitives.ReadUInt32LittleEndian(PlayerRecords.AsSpan(checked((int)owner * 180 + 0x54))); };
        state.PlayerFlagsRead = owner => { RequireGunTargetWorld(); return PlayerRecords[checked((int)owner * 180 + 0x50)]; };
        _worldGunTargetTypes = details; _worldGunMode = new(Pool, WorldFrames, GameAux.WindArcherTypeBox); _worldGunTarget = new(Pool, hash, types, details, shapes, state); _worldGunTargetState = state;
    }
    /// <summary>준비 전/실제 Host/Player 반납 뒤 첫표적 조회를 거부한다.</summary>
    private void RequireGunTargetWorld() { RequireWorldEffectLifetime(); if (_worldGunTarget is null || _worldGunMode is null) throw new InvalidOperationException("실제 총 표적 미설치"); }
    /// <summary>현재부모의여덟DWORD 문맥을같은실제중심/방향과표적본체에전달한다.</summary>
    public bool MayTargetWorldGun(int source, int target)
    {
        RequireGunTargetWorld(); ReadOnlySpan<byte> raw = Pool.Slot(source); var center = _worldGunTarget!.Center(source);
        return _worldGunTarget.MayTarget(new() { X = BinaryPrimitives.ReadSingleLittleEndian(raw[14..]), Y = BinaryPrimitives.ReadSingleLittleEndian(raw[18..]), CenterX = center.X, CenterY = center.Y, Type = raw[10], Direction = unchecked((int)_worldGunMode!.Get(checked((ushort)source))), Owner = raw[34], Frame = BinaryPrimitives.ReadInt32LittleEndian(raw[36..]) }, target);
    }
    /// <summary>실제Kernel 자식정리뒤 이Session의 비소유 참조만 반납한다.</summary>
    private void ReleaseGunTargetWorld() { _worldGunTarget = null; _worldGunMode = null; _worldGunTargetTypes = null; }
}
