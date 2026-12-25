using System.Buffers.Binary;
using System.Text;

// 원문 TCP 프레임(접속 통지 1번) 앞에서 양쪽의 모드 구성·전투 식별자·난수 초깃값을 맞추는 입장 합의다.
// 근거: cpppj src/client/ModLanAdmission.h·cpp, 공통 계약 shared/modding/lan-v1/contract.json 이다.
// 2026-12-23 DN 2.399(DN-MP-02-02)에서 주최 쪽·빈 구성만으로 시작했고, 2026-12-25 DN 2.457(MOD-5b2)에서 참가 쪽과 모드 구성 비교까지 넓혔다.
namespace Netstorm.Net;

/// <summary>한 전투에 고정한 선언이다.</summary>
/// <param name="Config">활성 모드 구성이다.</param>
/// <param name="BattleId">같은 전투·복구의 식별자다.</param>
/// <param name="Seed">모드 난수에 넘길 최초 전투 난수 상태의 사본이다.</param>
public sealed record ModLanOffer(ModLanConfig Config, uint BattleId, uint Seed);

/// <summary>입장에서 무엇까지 견줄지 정한다.</summary>
/// <param name="VerifyBattle">알고 있는 전투 식별자와 정확히 같아야 하는지다.</param>
/// <param name="VerifySeed">보존한 난수 초깃값까지 같아야 하는지다. 복구에서 쓴다.</param>
/// <param name="SendEmptyProfile">참가 쪽이 빈 구성도 먼저 선언하는지다. 대기실에서 쓴다.</param>
public readonly record struct ModLanAdmissionRules(bool VerifyBattle, bool VerifySeed, bool SendEmptyProfile);

/// <summary>전송이 새 연결마다 따르는 입장 정책이다. 소켓을 열기 전에 한 번 지정한다.</summary>
public sealed class ModLanAdmissionPolicy
{
    /// <summary>수락한 연결인지(참)·접속한 연결인지(거짓)를 받아 자기 선언을 준다. 아직 준비되지 않았으면 null이며 다음 Poll에 다시 묻는다.</summary>
    public required Func<bool, ModLanOffer?> Offer { get; init; }

    /// <summary>같은 역할의 비교 조건을 준다.</summary>
    public required Func<bool, ModLanAdmissionRules> Rules { get; init; }

    /// <summary>합의한 상대 선언을 받는다. 없어도 된다.</summary>
    public Action<bool, ModLanOffer>? Accepted { get; init; }

    /// <summary>거부 원인을 받는다. 없어도 된다.</summary>
    public Action<bool, ModLanMismatch>? Rejected { get; init; }
}

/// <summary>요청 → 수락 → 확인의 부분 송수신을 진행한다. 소켓은 직접 부르지 않는다.</summary>
/// <remarks>
/// 사용법은 전송 계층이 연결마다 하나를 만들고, <see cref="Outgoing"/>이 있으면 보내 <see cref="Sent"/>로 알리고,
/// 없으면 <see cref="Wanted"/>만큼까지 읽어 <see cref="Received"/>에 넘긴다. <see cref="Ready"/> 뒤에
/// <see cref="TakeNativePrefix"/>를 원문 수신 버퍼 앞에 붙이고 원래 처리를 잇는다. <see cref="Failed"/>면 연결을 닫는다.
/// </remarks>
public sealed class ModLanAdmission
{
    /// <summary>합의 전체의 실제 대기 상한(ms)이다. 게임 정지와 무관하다.</summary>
    public const long TimeoutMilliseconds = 15000;

    /// <summary>제어 프레임 머리 길이(표식 8 + 종류 4 + 길이 4)다.</summary>
    private const int HeaderSize = 16;

    /// <summary>제어 본문 상한이다. 구성 상한에 제안 정수 12바이트를 더한 값이다.</summary>
    private const int MaxPayload = ModLanConfig.MaxBytes + 12;

    /// <summary>제어 종류: 참가자의 구성 제안, 주최자의 수락, 참가자의 확인, 주최자의 거부다.</summary>
    private const uint KindHello = 1, KindWelcome = 2, KindConfirm = 3, KindReject = 4;

    /// <summary>제어 프레임 표식이다. 원문 프레임의 종류 BYTE 0xfe는 원본 최대를 넘어 겹치지 않는다.</summary>
    private static ReadOnlySpan<byte> Magic => [0xff, 0xfe, (byte)'N', (byte)'S', (byte)'M', (byte)'L', 1, 0];

    /// <summary>거부에 쓸 수 있는 원인 코드다. 상대가 보낸 임의 문장은 받지 않는다.</summary>
    private static readonly HashSet<string> Codes = new(StringComparer.Ordinal)
    {
        "modListMismatch", "modVersionMismatch", "modContentMismatch", "modRuntimeMismatch", "modBattleMismatch",
        "modSeedMismatch", "modProtocolRequired", "modInvalidAdmission", "modAdmissionTimeout",
    };

    /// <summary>합의의 현재 단계다.</summary>
    private enum Phase { Probe, Hello, SendHello, Welcome, SendWelcome, Confirm, SendConfirm, Rejecting, Ready, Failed }

    /// <summary>수락한 연결인지다. 접속한 쪽이 먼저 제안한다.</summary>
    private readonly bool _incoming;

    /// <summary>자기 선언이다.</summary>
    private readonly ModLanOffer _local;

    /// <summary>합의 내내 쓰는 비교 조건이다.</summary>
    private readonly ModLanAdmissionRules _rules;

    /// <summary>연결 시작 시각(ms)이다.</summary>
    private readonly long _started;

    /// <summary>조립 중인 제어 수신 바이트다.</summary>
    private readonly List<byte> _input = [];

    /// <summary>보낼 제어 프레임이다.</summary>
    private byte[] _output = [];

    /// <summary>OS가 받아 간 송신 앞부분 길이다.</summary>
    private int _sent;

    /// <summary>모드 합의를 모르는 상대에게서 미리 읽은 원문 바이트다.</summary>
    private byte[] _native = [];

    /// <summary>합의한 선언이다.</summary>
    private ModLanOffer _accepted;

    /// <summary>현재 단계다.</summary>
    private Phase _phase;

    /// <summary>연결 하나의 합의를 시작한다.</summary>
    /// <param name="incoming">수락한 연결이면 참이다.</param>
    /// <param name="local">자기 선언이다.</param>
    /// <param name="rules">비교 조건이다.</param>
    /// <param name="started">연결 시작 시각(ms)이다.</param>
    public ModLanAdmission(bool incoming, ModLanOffer local, ModLanAdmissionRules rules, long started)
    {
        ArgumentNullException.ThrowIfNull(local);
        _incoming = incoming;
        _local = _accepted = local;
        _rules = rules;
        _started = started;
        _phase = Phase.Probe;
        if (incoming) return;
        if (local.Config.Packages.Count == 0 && !rules.SendEmptyProfile)
        {
            _phase = Phase.Ready;
            return;
        }

        Queue(KindHello, OfferBytes(local, (rules.VerifySeed ? 1u : 0u) | (rules.VerifyBattle ? 2u : 0u)), Phase.SendHello);
    }

    /// <summary>합의가 끝나 원문 처리를 이어 가도 되는지다.</summary>
    public bool Ready => _phase == Phase.Ready;

    /// <summary>거부·형식 오류·시간 초과로 연결을 닫아야 하는지다. 거부 응답을 다 보낸 뒤에만 참이다.</summary>
    public bool Failed => _phase == Phase.Failed;

    /// <summary>실패 원인이다. 성공 중에는 빈 코드다.</summary>
    public ModLanMismatch Failure { get; private set; } = new("", "");

    /// <summary>합의한 상대 선언이다. <see cref="Ready"/> 뒤에만 읽는다.</summary>
    public ModLanOffer Accepted => Ready ? _accepted : throw new InvalidOperationException("MOD 입장 합의 전이다");

    /// <summary>아직 OS가 받지 않은 제어 송신 바이트다.</summary>
    public ReadOnlySpan<byte> Outgoing => _output.AsSpan(_sent);

    /// <summary>다음 판정까지 더 읽어야 하는 바이트 수다. 송신 중이거나 끝났으면 0이다.</summary>
    public int Wanted
    {
        get
        {
            if (Outgoing.Length != 0 || Ready || Failed) return 0;
            if (_phase == Phase.Probe) return 2 - _input.Count;
            if (_input.Count < HeaderSize) return HeaderSize - _input.Count;
            return HeaderSize + (int)Get(12) - _input.Count;
        }
    }

    /// <summary>실제로 보낸 바이트 수를 소비하고 프레임이 끝나면 다음 단계로 간다.</summary>
    /// <param name="count">OS가 받은 바이트 수다.</param>
    public void Sent(int count)
    {
        if (count <= 0 || count > Outgoing.Length) throw new ArgumentOutOfRangeException(nameof(count));
        _sent += count;
        if (_sent != _output.Length) return;
        _output = [];
        _sent = 0;
        _phase = _phase switch
        {
            Phase.SendHello => Phase.Welcome,
            Phase.SendWelcome => Phase.Confirm,
            Phase.SendConfirm => Phase.Ready,
            Phase.Rejecting => Phase.Failed,
            _ => throw new InvalidOperationException("MOD 입장 송신 단계 오류"),
        };
    }

    /// <summary>실제로 읽은 바이트를 처리한다. <see cref="Wanted"/> 이하만 넘긴다.</summary>
    /// <param name="bytes">이번에 읽은 바이트다.</param>
    public void Received(ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty || bytes.Length > Wanted) throw new ArgumentOutOfRangeException(nameof(bytes));
        // 이번 조각을 조립 버퍼에 잇는다.
        foreach (byte value in bytes) _input.Add(value);
        if (_phase == Phase.Probe)
        {
            if (_input.Count < 2) return;
            if (_input[0] != Magic[0] || _input[1] != Magic[1])
            {
                // 합의를 모르는 상대다. 자기 모드가 없을 때만 읽은 두 바이트를 원문 수신에 돌려준다.
                if (_local.Config.Packages.Count != 0) { Refuse("modProtocolRequired"); return; }
                _native = [.. _input];
                _input.Clear();
                _phase = Phase.Ready;
                return;
            }

            _phase = Phase.Hello;
        }

        if (_input.Count < HeaderSize) return;
        // 표식과 길이 상한을 본문 할당 전에 확인한다.
        for (int index = 0; index < Magic.Length; index++)
        {
            if (_input[index] != Magic[index]) { Refuse("modInvalidAdmission"); return; }
        }

        if (Get(12) > MaxPayload) { Refuse("modInvalidAdmission"); return; }
        if (_input.Count != HeaderSize + (int)Get(12)) return;
        try { Process(); }
        catch (ArgumentException) { Refuse("modInvalidAdmission"); }
    }

    /// <summary>실제 대기 상한을 넘었으면 실패로 닫는다.</summary>
    /// <param name="now">현재 시각(ms)이다.</param>
    public void Tick(long now)
    {
        if (!Ready && !Failed && now - _started >= TimeoutMilliseconds) Fail(new("modAdmissionTimeout", ""));
    }

    /// <summary>합의를 모르는 상대에게서 미리 읽은 원문 바이트를 한 번 돌려준다.</summary>
    public byte[] TakeNativePrefix()
    {
        if (!Ready) throw new InvalidOperationException("MOD 입장 합의 전이다");
        byte[] result = _native;
        _native = [];
        return result;
    }

    /// <summary>완성한 제어 프레임 하나를 검증하고 다음 단계를 정한다. 형식 오류는 <see cref="ArgumentException"/>이다.</summary>
    private void Process()
    {
        uint kind = Get(8);
        byte[] payload = [.. _input.Skip(HeaderSize)];
        _input.Clear();
        switch (_phase, kind)
        {
            case (Phase.Welcome, KindReject):
                ReadRefusal(payload);
                return;
            case (Phase.Hello, KindHello):
            {
                ModLanOffer remote = ReadOffer(payload, out uint flags);
                if ((flags & ~3u) != 0) throw new ArgumentException("Invalid MOD offer flags");
                if (Differs(remote, _rules.VerifyBattle || (flags & 2) != 0, _rules.VerifySeed || (flags & 1) != 0)) return;
                _accepted = _local;
                Queue(KindWelcome, OfferBytes(_accepted, 0), Phase.SendWelcome);
                return;
            }
            case (Phase.Welcome, KindWelcome):
            {
                ModLanOffer remote = ReadOffer(payload, out uint flags);
                if (flags != 0) throw new ArgumentException("Invalid MOD welcome flags");
                if (Differs(remote, _rules.VerifyBattle, _rules.VerifySeed)) return;
                _accepted = remote;
                Queue(KindConfirm, Confirmation(_accepted), Phase.SendConfirm);
                return;
            }
            case (Phase.Confirm, KindConfirm):
                if (!Confirmation(_accepted).AsSpan().SequenceEqual(payload)) throw new ArgumentException("Invalid MOD confirmation");
                _phase = Phase.Ready;
                return;
            default:
                throw new ArgumentException("Unexpected MOD admission frame");
        }
    }

    /// <summary>상대 선언이 자기와 다르면 원인을 확정한다.</summary>
    /// <returns>다르면 참이다.</returns>
    private bool Differs(ModLanOffer remote, bool battle, bool seed)
    {
        ModLanMismatch mismatch = ModLanConfig.Compare(_local.Config, remote.Config);
        if (mismatch.Code.Length != 0) { Refuse(mismatch.Code, mismatch.Id); return true; }
        if (battle && remote.BattleId != _local.BattleId) { Refuse("modBattleMismatch"); return true; }
        if (seed && remote.Seed != _local.Seed) { Refuse("modSeedMismatch"); return true; }
        return false;
    }

    /// <summary>주최자의 거부 본문에서 원인만 꺼낸다.</summary>
    private void ReadRefusal(byte[] payload)
    {
        int at = 0;
        string code = ReadText(payload, ref at, 32);
        string id = ReadText(payload, ref at, 64);
        if (at != payload.Length || !Codes.Contains(code) || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-')) throw new ArgumentException("Unknown MOD refusal");
        Fail(new(code, id));
    }

    /// <summary>길이를 확인한 문자열 하나를 꺼낸다.</summary>
    private static string ReadText(byte[] payload, ref int at, int limit)
    {
        if (payload.Length - at < 4) throw new ArgumentException("Truncated MOD refusal");
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(at));
        at += 4;
        if (count > limit || count > payload.Length - at) throw new ArgumentException("Invalid MOD refusal");
        string text = Encoding.Latin1.GetString(payload, at, (int)count);
        at += (int)count;
        return text;
    }

    /// <summary>제안 본문(전투 4·난수 4·조건 4·구성)을 만든다.</summary>
    private static byte[] OfferBytes(ModLanOffer offer, uint flags)
    {
        byte[] config = offer.Config.Encode();
        var bytes = new byte[12 + config.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, offer.BattleId);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), offer.Seed);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(8), flags);
        config.CopyTo(bytes, 12);
        return bytes;
    }

    /// <summary>제안 본문을 읽는다.</summary>
    private static ModLanOffer ReadOffer(byte[] payload, out uint flags)
    {
        if (payload.Length < 12) throw new ArgumentException("Truncated MOD offer");
        flags = BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(8));
        return new(ModLanConfig.Decode(payload.AsSpan(12)), BinaryPrimitives.ReadUInt32LittleEndian(payload), BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(4)));
    }

    /// <summary>구성 해시와 합의한 전투·난수를 되돌려주는 확인 본문이다.</summary>
    private static byte[] Confirmation(ModLanOffer offer)
    {
        var bytes = new byte[40];
        Convert.FromHexString(offer.Config.Sha256).CopyTo(bytes, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(32), offer.BattleId);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(36), offer.Seed);
        return bytes;
    }

    /// <summary>수락한 쪽은 거부 응답을 보낸 뒤 실패하고, 접속한 쪽은 바로 실패한다.</summary>
    private void Refuse(string code, string id = "")
    {
        if (!_incoming) { Fail(new(code, id)); return; }
        Failure = new(code, id);
        var payload = new byte[8 + code.Length + id.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(payload, (uint)code.Length);
        Encoding.ASCII.GetBytes(code, payload.AsSpan(4));
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(4 + code.Length), (uint)id.Length);
        Encoding.ASCII.GetBytes(id, payload.AsSpan(8 + code.Length));
        Queue(KindReject, payload, Phase.Rejecting);
    }

    /// <summary>제어 머리와 본문을 송신 대기에 둔다.</summary>
    private void Queue(uint kind, ReadOnlySpan<byte> payload, Phase sending)
    {
        var frame = new byte[HeaderSize + payload.Length];
        Magic.CopyTo(frame);
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(8), kind);
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(12), (uint)payload.Length);
        payload.CopyTo(frame.AsSpan(HeaderSize));
        _input.Clear();
        _output = frame;
        _sent = 0;
        _phase = sending;
    }

    /// <summary>응답 없이 실패로 닫는다.</summary>
    private void Fail(ModLanMismatch failure)
    {
        Failure = failure;
        _input.Clear();
        _output = [];
        _sent = 0;
        _phase = Phase.Failed;
    }

    /// <summary>조립 버퍼의 지정 위치에서 작은 끝 정수를 읽는다.</summary>
    private uint Get(int at) =>
        (uint)(_input[at] | _input[at + 1] << 8 | _input[at + 2] << 16 | _input[at + 3] << 24);
}
