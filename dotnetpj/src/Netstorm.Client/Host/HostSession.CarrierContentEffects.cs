using Netstorm.Client.Audio;
using Netstorm.Core.Original;

// 같은 Native 내용물 통지에 실제 중심·검색·번개와 Sound47 예약/수명을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>현재 세션의 포획/해방과 주문 획득 효과를 기존 게임 장치에 연결한다.</summary>
public sealed partial class HostSession
{
    /// <summary>같은 실제 Host/장기 소리 상태를 빌리는 이번 세션의 음향 생성기다.</summary>
    private SoundProcessSystem? _worldCarrierContentSounds;
    /// <summary>원문 new40 성공부터 생성까지 유지하는 같은 미부착 Sound47 객체다.</summary>
    private SoundProcess? _reservedCarrierContentSound;
    /// <summary>실제 내용물 효과의 준비 여부만 반환하며 상태나 프로세스를 생성하지 않는다.</summary>
    public bool WorldCarrierContentEffectsReady { get { RequireWorldEffectLifetime(); return _worldCarrierContentSounds is not null; } }
    /// <summary>현재 Native/같은 Host·소리 상태를 확인하고 내용물 통지의 실제 효과 묶음을 준비한다.</summary>
    public CarrierContentNoticeHooks BuildCarrierContentWorldDevices(SoundProcessSystem sounds, SoundList names,
        Action<uint> sound, Action<float, float, string> soundAt, Action<string> freeSound)
    {
        ArgumentNullException.ThrowIfNull(sounds); ArgumentNullException.ThrowIfNull(names); ArgumentNullException.ThrowIfNull(sound); ArgumentNullException.ThrowIfNull(soundAt); ArgumentNullException.ThrowIfNull(freeSound); RequireWorldEffectLifetime();
        var storage = _surfaceStorage ?? throw new InvalidOperationException("내용물 효과의 실제 Native Surface 미연결");
        if (!storage.UsesNativeTransmissionDevices() || !ReferenceEquals(sounds.Host, PlayerProcesses) || !ReferenceEquals(sounds.State, WorldSoundState)) throw new ArgumentException("내용물 효과의 같은 Native Host/소리 상태 필요", nameof(sounds));
        if (_worldCarrierContentSounds is not null) throw new InvalidOperationException("실제 내용물 효과 중복 설치");
        var hooks = new CarrierContentNoticeHooks
        {
            Center = sid => { RequireCarrierContentEffectsWorld(); return WorldGunTarget.Center(sid); },
            Bolt = (parent, first, last, life) => { RequireCarrierContentEffectsWorld(); _ = AddWorldScreenBolt(checked((ushort)parent), first, last, life); },
            SoundAt = (x, y, name) => { RequireCarrierContentEffectsWorld(); soundAt(x, y, name); },
            TypeWord = (type, offset) =>
            {
                RequireCarrierContentEffectsWorld(); if (offset is not (0x6c or 0x7c)) throw new ArgumentOutOfRangeException(nameof(offset), "내용물 현재 TYPE 음향 필드 오류");
                var source = storage.Source() as IRawSurfaceSpellAssetSource ?? throw new InvalidOperationException("내용물 현재 TYPE 정의 미연결");
                if (type < 70 || type - 70 >= source.Definitions.Count) throw new ArgumentOutOfRangeException(nameof(type), "내용물 현재 TYPE 음향 범위 오류");
                string? name = source.Definitions[(int)type - 70].String(offset == 0x6c ? "activeSound" : "pickupSound"); return string.IsNullOrEmpty(name) ? 0 : names.Lookup(name);
            },
            Allocate = ReserveCarrierContentSound, Create = ConstructCarrierContentSound,
            Duration = (token, seconds) =>
            {
                RequireCarrierContentEffectsWorld(); if (token > ushort.MaxValue) throw new ArgumentOutOfRangeException(nameof(token), "내용물 Sound47 Form 범위 오류");
                var process = PlayerProcesses.FromForm((int)token) as SoundProcess ?? throw new InvalidOperationException("내용물 현재 Sound47 객체 미연결"); process.Delay(seconds);
            },
            Sound = token => { RequireCarrierContentEffectsWorld(); sound(token); },
            // 원문 00426080은 부모 위에 새 내용물을 0.2초 뒤 띄우는 정기 0x491의 예약이다. 지면 확인(00427720)이 아니다.
            // 앞서는 지면 확인에 이어져 있어, 수송 유닛이 결정이나 사제를 집어도 내용물 표시가 뜨지 않았다. 2026-12-25 2.469에서 고쳤다.
            // 근거: cpppj RawCampaignSession.cpp 3189행의 carrierEffects.checkCarrier.
            CheckCarrier = parent =>
            {
                RequireCarrierContentEffectsWorld();
                RawSquidSelection.StartContentPreview(Pool, parent, _islandLoadingDepth.Value,
                    (sid, ev, payload) => { _ = PlayerProcesses.AddRegular(sid, ev, payload); },
                    () => throw new InvalidOperationException("내용물 통지 미리보기의 실제 Form 진단"));
            },
            GenusAt = (x, y, genus) => { RequireCarrierContentEffectsWorld(); return storage.DamageablePost().GenusAt(x, y, genus); },
            TypeAt = (x, y, type) => { RequireCarrierContentEffectsWorld(); return FindWorldTypeAt(x, y, type); },
            FreeSound = name => { RequireCarrierContentEffectsWorld(); freeSound(name); },
        };
        _worldCarrierContentSounds = sounds; return hooks;
    }
    /// <summary>원문40 요청만 받아 실제 객체를 독립 확보하고 실패를0으로 반환한다.</summary>
    private uint ReserveCarrierContentSound(uint amount)
    {
        RequireCarrierContentEffectsWorld(); if (amount != 40 || _reservedCarrierContentSound is not null) throw new InvalidOperationException("내용물 Sound47 예약 크기/중첩 오류");
        try { _reservedCarrierContentSound = new(_worldCarrierContentSounds!); return 1; } catch (OutOfMemoryException) { return 0; }
    }
    /// <summary>확보한 같은 객체를 초기화해 현재 전체 소리 역할/flags10으로 Host에 부착한다.</summary>
    private uint ConstructCarrierContentSound(uint reservation, int parent, uint sound, uint alternate, uint flags)
    {
        RequireCarrierContentEffectsWorld(); if (reservation != 1 || _reservedCarrierContentSound is not { } process) throw new InvalidOperationException("내용물 같은 Sound47 예약 누락");
        _reservedCarrierContentSound = null; process.InitializeReserved(sound, alternate, flags);
        var attached = PlayerProcesses.Attach(process, _worldCarrierContentSounds!.State.CurrentProcessType(), parent, 0x10); return attached is null ? 0 : checked((uint)attached.Form());
    }
    /// <summary>세션 반납 뒤 보관한 효과 묶음으로 장치를 재사용하지 못하도록 검사한다.</summary>
    private void RequireCarrierContentEffectsWorld()
    {
        RequireWorldEffectLifetime(); if (_worldCarrierContentSounds is null) throw new InvalidOperationException("실제 내용물 효과 미설치");
    }
    /// <summary>Host 자식 정리 뒤 미사용 예약과 이번 세션의 음향 참조를 반납한다.</summary>
    private void ReleaseCarrierContentEffectsWorld() { _reservedCarrierContentSound = null; _worldCarrierContentSounds = null; }
}
