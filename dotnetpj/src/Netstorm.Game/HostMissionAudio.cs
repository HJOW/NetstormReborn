using Netstorm.Client.Audio;
using Netstorm.Client.Mission;
using Netstorm.Core.Original;

// 미션 소리의 장기 장치/이름 표와 같은 Host의 실제 Sound47을 연결한다.
namespace Netstorm.Client.Host;

/// <summary>Windows 실제 소리 장치를 미션보다 오래 소유한다. 음소거는 원문 재생 관문으로 처리한다.</summary>
public sealed partial class HostMissionAudio : IDisposable
{
    /// <summary>클라이언트 수명 동안 이름/복제 항목을 보존하는 실제 표다.</summary>
    private readonly SoundList _list = new(OriginalEdition.Patch1078);
    /// <summary>실제 장치 준비·소리 옵션·음량을 같은 재생기가 읽는다.</summary>
    private readonly SoundState _state = new();
    /// <summary>실제 파일·DirectSound 경계다. 최초에는 sound와 무관하게 열고 음소거는 같은 공통 음량 보류로 적용한다.</summary>
    private readonly IMissionSoundDevice _device;
    /// <summary>같은 이름/전역/실제 장치를 사용하는 재생 몸체다.</summary>
    private readonly SoundPlayer _player;
    /// <summary>소리 프로세스의 원문 벽시계 공급이다.</summary>
    private readonly Func<double> _wallSeconds;
    /// <summary>같은 Client의 장기 장부를 빌리며 마지막 미션 연결만 현재 프레임을 갱신한다.</summary>
    private RawSoundProcessState? _processState;
    /// <summary>현재 미션의 보호막과 건설이 공유하는 실제 소리 프로세스 생성기다.</summary>
    private SoundProcessSystem? _soundProcesses;
    /// <summary>다른 세션의 소리 프로세스를 빌리지 않도록 현재 실제 미션을 식별한다.</summary>
    private HostSession? _soundSession;
    /// <summary>Dais 지연 소리 사슬의 실제 Sound47 예약 상태다.</summary>
    /// <remarks>2026-12-17 2.219에서 R4-4 남음 2b 지연 소리 종단용으로 추가했다. 예약은 한 번의 부착까지 유지한다.</remarks>
    private bool _daisSoundReserved;

    /// <summary>장치보다오래사는실제장면음악상태다. State의songEnd쓰기와동일8BYTE를사용한다.</summary>
    public SceneMusicState Scene { get; }

    /// <summary>생존하는 실제 HWND로 최초 장치·worker를 열고 별도 음소거는 같은 공통 음량 보류로 적용한다.</summary>
    public HostMissionAudio(HostStartupScene startup, nint window, bool muted, Func<double> wallSeconds, SceneMusicState? scene = null)
        : this(startup, wallSeconds, scene)
    {
        InitializeStartup(window, muted);
    }

    /// <summary>실제 소리 프로세스를 같은 미션 Host에 붙이고 보호막/낙하에 같은 이름·재생기를 제공한다.</summary>
    public RawPriestWorldEffects BindPriest(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session); _ = session.BuildPlayerWorldHooks();
        _processState = session.WorldSoundState;
        // 같은 실제 이름표와 단발 위치음만 장기 Wind에 빌리며 토큰/stamp를 초기화하지 않는다.
        _ = session.BindWorldAttackSound(_list, (x, y, token) => _player.PlayOnceAt(x, y, token, 0, 0));
        var system = new SoundProcessSystem(session.PlayerProcesses, _processState,
            SoundProcessSystem.MakeSoundProcessHooks(_player, _wallSeconds));
        _soundProcesses = system; _soundSession = session; _daisSoundReserved = false;
        var shield = new PriestShieldHooks
        {
            // cpppj 조립과 같이 실제 Add에서 관리 객체를 할당하며 선행 예약은 성공 관문이다.
            ReserveSound = static () => true, LoadSound = _list.Lookup,
            AttachSound = (parent, sound, alternate, flags) =>
            {
                if (system.Add(parent, sound, alternate, flags) is null)
                    throw new InvalidOperationException("실제 보호막 Sound47 부착 실패");
            },
        };
        shield = SoundProcessSystem.MakePriestShieldNoticeHooks(_player, shield);
        return new RawPriestWorldEffects { Shield = shield, FallSound = SoundProcessSystem.MakePriestFallSound(_player) };
    }

    /// <summary>같은 현재 미션의 실제 프로세스 처리기 반납 뒤에만 음향의 세션 참조를 끊는다. 다른 미션이나 늦은 이전 반납은 현재 연결을 보존하고 false다.</summary>
    public bool UnbindMissionForState(HostSession expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        if (!ReferenceEquals(expected, _soundSession)) return false;
        expected.EnsureStateRuntimeIdle();
        if (!expected.ProcessBindingsReturned()) throw new InvalidOperationException("음향 미션 반납 전 실제 단일 Kernel Clear 처리기 반납 필요");
        _soundSession = null;
        _soundProcesses = null;
        _processState = null;
        _daisSoundReserved = false;
        return true;
    }

    /// <summary>State7/8 조립 중 실패로 중단된 현재 미션의 음향 연결만 안전하게 끊는다.</summary>
    /// <param name="expected">중단된 같은 현재 세션이다.</param>
    internal void UnbindAbortedMission(HostSession expected)
    {
        ArgumentNullException.ThrowIfNull(expected);
        if (!ReferenceEquals(expected, _soundSession)) return;
        _soundSession = null;
        _soundProcesses = null;
        _processState = null;
        _daisSoundReserved = false;
    }

    /// <summary>위치 음향이 사용할 현재 카메라와 지도 영역을 같은 재생 상태에 저장한다.</summary>
    /// <param name="view">실제 카메라 원점과 지도 영역이다.</param>
    public void SetView(SoundView view) { EnsureAudioAlive(); _state.View = view; }

    /// <summary>위치 소리를 계산할 때마다 현재 카메라와 지도 영역을 직접 읽게 한다.</summary>
    /// <param name="reader">호출 순간의 카메라 원점과 지도 영역을 돌려주는 읽기다.</param>
    /// <remarks>사용법은 음향 장치를 만든 직후 한 번 부른다. 근거: cpppj ClientMain.cpp의 BindCurrentView와 CurrentSoundView다.
    /// 메타 화면에서 옛 카메라 기준으로 소리가 나던 것을 고치려고 2026-12-27 2.485 DN-EXP-S-06에서 추가했다.</remarks>
    public void BindCurrentView(Func<SoundView> reader) { ArgumentNullException.ThrowIfNull(reader); EnsureAudioAlive(); _state.CurrentView = reader; }

    /// <summary>같은 Client 프레임 카운터를 연결된 소리 상태에 반영한다.</summary>
    public void SetFrame(uint frame) { if (_processState is not null) _processState.Frame = frame; }

    /// <summary>같은 현재 음향 Session/이름표와 실제 정지 판정을 비행 Frame에 빌린다.</summary>
    public void BindFlyerWorld(HostSession session, Func<bool> paused)
    {
        if (!ReferenceEquals(session, _soundSession) || _soundProcesses is null) throw new InvalidOperationException("비행 소리의 같은 실제 미션 필요");
        session.BuildFlyerWorldDevices(_list, (x, y, token) => _player.PlayOnceAt(x, y, token, 0, 0), paused);
        session.BuildFlyerPostPopWorldDevices(_list, _soundProcesses);
    }
    /// <summary>같은 현재 음향 이름표·위치 재생기를 제품 전투 애니메이션·미사일에 결선한다.</summary>
    /// <param name="session">같은 실제 미션 Session이다.</param>
    /// <param name="definitions">현재 미션의 실제 자산 정의다.</param>
    /// <remarks>2026-12-18 2.271에서 R4-2b 전투 총 소리·투사체 발사/충돌/아이스 음향 훅을 연결하려고 추가했다.</remarks>
    public void BindArcherCombatWorld(HostSession session, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(definitions);
        if (!ReferenceEquals(session, _soundSession) || _soundProcesses is null)
            throw new InvalidOperationException("전투 소리의 같은 실제 미션 필요");
        session.BuildArcherCombatWorldDevices(definitions, _list.Lookup,
            (x, y, token) => _player.PlayOnceAt(x, y, token, 0, 0),
            (x, y, name) => _player.PlayOnceAt(x, y, _list.Lookup(name), 0, 0));
    }

    /// <summary>같은 현재 벽시계를 실제 주문 소환의 사용하지 않는 지역 seed 계산에 빌린다.</summary>
    public void BindBombSummons(HostSession session)
    {
        if (!ReferenceEquals(session, _soundSession)) throw new InvalidOperationException("주문 소환의 같은 실제 음향 Session 필요"); session.BuildBombSummonsWorldDevices(_wallSeconds);
    }

    /// <summary>주문 장치 설치 전에 같은 음향 이름표로 효과 TYPE의 소리 토큰을 준비한다.</summary>
    public void PrepareBombEffectTypes(HostSession session, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        if (!ReferenceEquals(session, _soundSession)) throw new InvalidOperationException("주문 효과의 같은 실제 음향 Session 필요");
        session.PrepareBombEffectTypes(definitions, _list.Lookup);
    }

    /// <summary>같은 실제 미션의 Meltdown에 현재 이름표/전역 재생 장치를 빌린다.</summary>
    public void BindMeltdownWorld(HostSession session)
    {
        if (!ReferenceEquals(session, _soundSession)) throw new InvalidOperationException("Meltdown의 같은 실제 음향 Session 필요"); session.BuildMeltdownWorldDevices(PlayGlobal);
    }

    /// <summary>같은 실제 미션의 효과음 토큰과 원문 여섯 인수를 현재 전역 재생기에 연결한다.</summary>
    public void BindBombEffectWorld(HostSession session, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        if (!ReferenceEquals(session, _soundSession)) throw new InvalidOperationException("주문 효과의 같은 실제 음향 Session 필요");
        session.BuildBombEffectWorldDevices(definitions, _list.Lookup, (sound, loop, volume, pan, priority, limit) => { _ = _player.Play(sound, loop, unchecked((int)volume), unchecked((int)pan), priority, unchecked((int)limit)); });
    }

    /// <summary>같은 실제 미션의 Dais 지연 소리 Sound47 예약을 빌린다.</summary>
    /// <param name="session">같은 장기 음향이 결합된 실제 미션 Session이다.</param>
    /// <returns>예약에 성공하면 참이다.</returns>
    /// <remarks>2026-12-17 2.219에서 R4-4 남음 2b의 Dais 지연 소리 예약 종단용으로 추가했다. 원문처럼 이미 예약이 남아 있으면 중첩을 명시 거부한다.</remarks>
    public bool ReserveDaisSound(HostSession session)
    {
        EnsureDaisSoundSession(session);
        if (_daisSoundReserved) throw new InvalidOperationException("Dais 지연 소리 예약 중첩");
        _daisSoundReserved = true;
        return true;
    }

    /// <summary>Dais 지연 소리의 실제 사운드 이름을 조회한다.</summary>
    /// <param name="session">같은 장기 음향이 결합된 실제 미션 Session이다.</param>
    /// <param name="name">조회할 실제 사운드 이름이다.</param>
    /// <param name="alternate">함께 전달된 대체 사운드 값이며 원문은 0만 허용한다.</param>
    /// <param name="flags">함께 전달된 사운드 플래그이며 원문은 0xc만 허용한다.</param>
    /// <returns>실제 사운드 목록의 번호다.</returns>
    /// <remarks>2026-12-17 2.219에서 Dais 지연 소리 조회 종단용으로 추가했다. 원문의 대체/플래그 관문을 그대로 적용한다.</remarks>
    public uint LoadDaisSound(HostSession session, string name, uint alternate, uint flags)
    {
        EnsureDaisSoundSession(session);
        ArgumentNullException.ThrowIfNull(name);
        if (alternate != 0 || flags != 0xc) throw new InvalidOperationException("Dais 지연 소리 대체/플래그 오류");
        return _list.Lookup(name);
    }

    /// <summary>예약한 Dais 지연 소리 Sound47을 실제 부모 Form에 부착한다.</summary>
    /// <param name="session">같은 장기 음향이 결합된 실제 미션 Session이다.</param>
    /// <param name="dais">소리를 붙일 실제 부모 SID다.</param>
    /// <param name="sound">조회한 실제 사운드 번호다.</param>
    /// <param name="alternate">대체 사운드 번호다.</param>
    /// <param name="flags">Sound47 재생 플래그다.</param>
    /// <returns>부착한 실제 프로세스 Form 번호이며 생성 실패 시 0이다.</returns>
    /// <remarks>2026-12-17 2.219에서 Dais 지연 소리 부착 종단용으로 추가했다. 원문처럼 예약이 없으면 명시 거부하고 부착 성공 뒤 예약을 소비한다.</remarks>
    public ulong AttachDaisSound(HostSession session, int dais, uint sound, uint alternate, uint flags)
    {
        EnsureDaisSoundSession(session);
        if (!_daisSoundReserved) throw new InvalidOperationException("Dais 지연 소리 예약 누락");
        _daisSoundReserved = false;
        SoundProcess? process = _soundProcesses!.Add(dais, sound, alternate, flags);
        return process is null ? 0UL : (ulong)process.Form();
    }

    /// <summary>부착한 Dais 지연 소리의 실제 시작 시각을 설정한다.</summary>
    /// <param name="session">같은 장기 음향이 결합된 실제 미션 Session이다.</param>
    /// <param name="process">부착한 Sound47 프로세스 Form 번호다.</param>
    /// <param name="time">실제 벽시계 기준 시작 시각이다.</param>
    /// <remarks>2026-12-17 2.219에서 Dais 지연 소리 시작 시각 종단용으로 추가했다. 원문처럼 Form 범위와 실제 Sound47 수명을 확인한다.</remarks>
    public void SetDaisSoundStart(HostSession session, ulong process, double time)
    {
        EnsureDaisSoundSession(session);
        if (process > 65535) throw new ArgumentOutOfRangeException(nameof(process), "Dais 지연 소리 Form 번호 범위");
        if (session.PlayerProcesses.FromForm((int)process) is not SoundProcess sound)
            throw new InvalidOperationException("Dais 지연 소리 Sound47 프로세스 누락");
        sound.SetStartTime(time);
    }

    /// <summary>같은 실제 미션의 Dais 지연 소리 벽시계를 읽는다.</summary>
    /// <param name="session">같은 장기 음향이 결합된 실제 미션 Session이다.</param>
    /// <returns>현재 실제 벽시계 초값이다.</returns>
    /// <remarks>2026-12-17 2.219에서 Dais 지연 소리 시작 시각 계산 종단용으로 추가했다. 별도 시계를 만들지 않는다.</remarks>
    public double DaisWallSeconds(HostSession session)
    {
        EnsureDaisSoundSession(session);
        return _wallSeconds();
    }

    /// <summary>Dais 지연 소리 콜백이 같은 실제 미션 세션의 음향 소유자를 빌리는지 확인한다.</summary>
    /// <param name="session">호출한 실제 미션 Session이다.</param>
    /// <remarks>2026-12-17 2.219에서 Dais 지연 소리 종단 공통 관문으로 추가했다. 다른 세션/반납 뒤 호출은 명시 거부한다.</remarks>
    private void EnsureDaisSoundSession(HostSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!ReferenceEquals(session, _soundSession) || _soundProcesses is null)
            throw new InvalidOperationException("Dais 지연 소리의 같은 실제 미션 Session/음향 소유자 필요");
    }

    /// <summary>실제 연소가 소유한 비영 소리만 같은 원문 재생기로 정지한다.</summary>
    public void StopEffect(uint sound) { if (sound != 0) _player.Stop(sound); }

    /// <summary>장기 이름표와 같은 실제 재생기에서 반복 중인 버퍼만 정지한다. 음향 장치와 미션 연결 수명은 유지한다.</summary>
    public void StopLoops() => _player.StopLoops();

    /// <summary>장치에서 실제로 재생 중인 효과음 수를 다시 센다. 프레임마다 메뉴 Tick 뒤, 패킷 처리 전에 한 번 부른다.</summary>
    /// <remarks>이 호출이 없으면 재생 수가 늘기만 해 동시 재생 상한에 닿은 뒤 우선순위 0 소리가 모두 사라진다.
    /// 근거: cpppj ClientMain.cpp의 audio_->CountPlaying(FUN_004a8e60). 2026-12-27 DN 2.482(DN-EXP-S-01)에서 추가했다.</remarks>
    public void CountPlaying() { EnsureAudioAlive(); _ = _player.Recount(); }

    /// <summary>저HP 벌프의 실제 파일명/현재좌표를 같은 이름표·위치 재생기로 보낸다.</summary>
    public void BulfHurt(int sid, float x, float y) => _player.PlayOnceAt(x, y, _list.Lookup("bulfHurt.wav"), 0, 0);

    /// <summary>플레어/건설의현재위치·실제이름·flags를같은원본재생기로전달한다. 음소거도원문관문을사용한다.</summary>
    public void PlayEffectAt(float x, float y, string name, uint flags) => _player.PlayOnceAt(x, y, _list.Lookup(name), flags, 0);

    /// <summary>현재 TYPE의 원문 fireSound 또는 impactSound를 같은 음향 목록에서 조회한다.</summary>
    public uint EvilRaySoundId(HostSession session, IReadOnlyList<RiftTypeDefinition> definitions, int sid, bool end)
    {
        if (!ReferenceEquals(session, _soundSession)) throw new InvalidOperationException("EvilRay 소리의 같은 실제 미션 필요");
        int type = session.Pool.Slot(sid)[10]; if (type < 70) return 0; if (type - 70 >= definitions.Count) throw new ArgumentOutOfRangeException(nameof(sid), "EvilRay 현재 음향 TYPE 범위");
        string? name = definitions[type - 70].String(end ? "impactSound" : "fireSound"); return string.IsNullOrEmpty(name) ? 0u : _list.Lookup(name);
    }
    /// <summary>신전이 놓일 때 나는 타입별 소리를 같은 이름표와 전역 재생기에 잇는다.</summary>
    /// <param name="session">지역 소유권 장치를 만든 미션 또는 편집 Session이다.</param>
    /// <param name="definitions">70번부터 이어지는 현재 자산 정의다.</param>
    /// <remarks>사용법은 월드를 적재하기 전에 한 번 부른다. 원본 자료에서는 천둥 신전(tVortexReady.wav)만 소리가 있다.
    /// 2026-12-27 2.485 DN-EXP-S-07에서 추가했다.</remarks>
    public void BindTempleImpact(HostSession session, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(definitions);
        session.TempleImpactSound = type =>
        {
            string? name = type >= 70 && type - 70 < definitions.Count ? definitions[(int)type - 70].String("impactSound") : null;
            return string.IsNullOrEmpty(name) ? 0u : _list.Lookup(name);
        };
        session.PlayTempleImpactSound = sound => _player.Play(sound, 0, 0, 0, 0, 0);
    }

    /// <summary>같은 실제 위치 재생기에 이미 선택한 음향 번호를 전달한다.</summary>
    public void PlayEffectTokenAt(float x, float y, uint token) => _player.PlayOnceAt(x, y, token, 0, 0);

    /// <summary>Chat 등 위치 없는 전역 요청을 같은 장기 이름표/원문 재생기에 우선순위0으로 전달한다.</summary>
    /// <remarks>메뉴·단추·대본의 전역 효과음도 이 한 재생기를 쓴다. 2026-12-27 DN 2.482에서 별도 단추 재생기를 없앴다.</remarks>
    public void PlayGlobal(string name) => _player.Play(_list.Lookup(name), 0, 0, 0, 0, 0);

    /// <summary>피해 삭제의 사제 해방은 전역 우선순위1, 붕괴/폭발은 원문 위치 단발 재생으로 보낸다.</summary>
    public void PlayDamageableSound(DamageableSoundEvent sound)
    {
        if (sound.Sound == DamageableSound.PriestFree) { _player.Play(_list.Lookup("priestFree.wav"), 0, 0, 0, 1, 0); return; }
        PlayEffectAt(sound.X, sound.Y, sound.Sound == DamageableSound.Collapse ? "collapse.wav" : "explosion.wav", 0);
    }

    /// <summary>주변음의 이름·반복·음량·좌우·우선순위·한도를 같은 장기 재생기에 전달한다. 음소거·장치 없음이면 0이다.</summary>
    /// <param name="name">재생할 소리 이름이다.</param>
    /// <param name="loop">반복 재생이면 0이 아니다.</param>
    /// <param name="volume">음량이다.</param>
    /// <param name="pan">좌우다.</param>
    /// <param name="priority">우선순위다.</param>
    /// <param name="limit">동시 한도다.</param>
    /// <returns>재생 항목이며 재생하지 않으면 0이다.</returns>
    /// <remarks>2026-11-26 1.056에서 SL-3c 주변음용으로 추가했다. 근거: cpppj 주변음 004180f0의 Sound 호출이다. 메뉴에서는 미션 음향이 없어 조용하며 R6에서 메뉴 수명으로 잇는다.</remarks>
    public uint PlayAmbient(string name, uint loop, int volume, int pan, uint priority, int limit) => _player.Play(_list.Lookup(name), loop, volume, pan, priority, limit);

    /// <summary>같은 실제47번 프로세스·이름표·위치/전역 재생기를 건설 진행에 빌린다.</summary>
    public ConstructionProcessHooks ConstructionHooks(HostSession session, IReadOnlyList<RiftTypeDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(session); ArgumentNullException.ThrowIfNull(definitions);
        if (!ReferenceEquals(session, _soundSession) || _soundProcesses is null)
            throw new InvalidOperationException("건설 소리는 같은 미션의 소리 프로세스 연결이 필요합니다");
        SoundProcessSystem sounds = _soundProcesses;
        return new()
        {
            LoadSound = _list.Lookup, ReserveSound = static () => true,
            AttachSound = (parent, sound, alternate, flags) =>
            {
                if (sounds.Add(parent, sound, alternate, flags) is null) throw new InvalidOperationException("건설 실제 진행음 부착 실패");
            },
            PlayAt = PlayEffectAt,
            ReadySound = type =>
            {
                if (type < 70 || type - 70 >= definitions.Count) throw new ArgumentOutOfRangeException(nameof(type), "건설 준비 소리 TYPE 오류");
                string? name = definitions[(int)type - 70].String("buildDoneSound");
                return string.IsNullOrEmpty(name) ? 0 : _list.Lookup(name);
            },
            Play = sound => _player.Play(sound, 0, 0, 0, 0, 0),
        };
    }

    /// <summary>같은 이름표/실제재생기로 업그레이드 위치음과priority1 전역완료음을 연결한다.</summary>
    public FactoryUpgradeHooks FactoryUpgradeHooks(Action<uint, string> log)
    {
        ArgumentNullException.ThrowIfNull(log);
        return new()
        {
            SoundAt = (x, y, name) => PlayEffectAt(x, y, name, 0),
            Sound = name => _player.Play(_list.Lookup(name), 0, 0, 0, 1, 0), Log = log,
        };
    }

    /// <summary>모든 미션 프로세스 반납 뒤 실제 worker 완전 합류→장치 종료→파일 저장소 폐기 순서로 반납한다.</summary>
    public void Dispose() => DisposeAudioOwners();
}
