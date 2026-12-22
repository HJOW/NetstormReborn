using System.Buffers.Binary;
using System.Security.Cryptography;

// cpppj/src/client/ModLanAdmission.cpp 의 수락(incoming) 쪽을 "활성 MOD 없음" 구성으로만 이식한다.
// cpppj 참가자의 LAN 로비는 빈 목록도 NSML Hello 로 먼저 선언하고 Welcome 을 기다리므로, 응답이 없으면 DN 주최 전투에 들어오지 못한다.
// 2026-12-23 DN 2.399(DN-MP-02-02)에서 추가됐다.
namespace Netstorm.Net;

/// <summary>
/// 원문 TCP 프레임 앞에서 MOD 입장 합의를 받아 주는 주최자 쪽 장치다. DN 은 MOD 를 싣지 않으므로 빈 구성만 수락한다.
/// </summary>
/// <remarks>
/// 사용법은 전송 계층이 수락한 연결마다 하나를 만들고, <see cref="Outgoing"/> 이 있으면 보내 <see cref="Sent"/> 로 알리고,
/// 없으면 <see cref="Wanted"/> 만큼까지 읽어 <see cref="Received"/> 에 넘긴다. <see cref="Ready"/> 뒤에
/// <see cref="TakeNativePrefix"/> 를 원문 수신 버퍼 앞에 붙이고 원래 처리를 계속한다. <see cref="Failed"/> 면 연결을 닫는다.
/// 첫 두 바이트가 NSML 표식이 아니면 기존(DN) 참가자로 보고 바로 통과시킨다. 2026-12-23 DN 2.399에서 추가됐다.
/// </remarks>
public sealed class LanModAdmissionHost
{
    /// <summary>합의 전체의 실제 대기 상한(ms)이다. cpppj kModAdmissionTimeout 과 같다.</summary>
    public const long TimeoutMilliseconds = 15000;

    /// <summary>제어 프레임 머리 길이(표식 8 + 종류 4 + 길이 4)다.</summary>
    private const int HeaderSize = 16;

    /// <summary>제어 payload 상한이다. 구성 상한 4096 에 제안 정수 12 를 더한 값이다.</summary>
    private const int MaxPayload = 4096 + 12;

    /// <summary>제어 종류: 참가자의 구성 제안이다.</summary>
    private const uint Hello = 1;

    /// <summary>제어 종류: 주최자의 수락과 구성이다.</summary>
    private const uint Welcome = 2;

    /// <summary>제어 종류: 참가자의 확인이다.</summary>
    private const uint Confirm = 3;

    /// <summary>제어 종류: 주최자의 거부다.</summary>
    private const uint Reject = 4;

    /// <summary>제어 프레임 표식이다. 원문 프레임의 종류 BYTE 0xfe 는 원본 최대를 넘어 겹치지 않는다.</summary>
    private static ReadOnlySpan<byte> Magic => [0xff, 0xfe, (byte)'N', (byte)'S', (byte)'M', (byte)'L', 1, 0];

    /// <summary>합의의 현재 단계다.</summary>
    private enum Phase { Probe, Hello, SendWelcome, Confirm, Rejecting, Ready, Failed }

    /// <summary>Welcome 에 실을 주최자의 전투 식별자 조회다.</summary>
    private readonly Func<uint> _battleId;

    /// <summary>수락 시각(ms)이다.</summary>
    private readonly long _started;

    /// <summary>조립 중인 제어 수신 바이트다.</summary>
    private readonly List<byte> _input = [];

    /// <summary>보낼 제어 프레임이다.</summary>
    private byte[] _output = [];

    /// <summary>OS 가 받아 간 송신 앞부분 길이다.</summary>
    private int _sent;

    /// <summary>기존 참가자에게서 미리 읽은 원문 바이트다.</summary>
    private byte[] _native = [];

    /// <summary>Welcome 에서 알린 전투 식별자다.</summary>
    private uint _offeredBattle;

    /// <summary>참가자 구성의 SHA-256 32바이트다. 확인 프레임과 대조한다.</summary>
    private byte[] _digest = [];

    /// <summary>현재 단계다.</summary>
    private Phase _phase = Phase.Probe;

    /// <summary>수락한 연결의 합의를 시작한다.</summary>
    /// <param name="battleId">현재 전투 식별자 조회다.</param>
    /// <param name="started">수락 시각(ms)이다.</param>
    public LanModAdmissionHost(Func<uint> battleId, long started)
    {
        _battleId = battleId ?? throw new ArgumentNullException(nameof(battleId));
        _started = started;
    }

    /// <summary>합의가 끝나 원문 처리를 이어 가도 되는지다.</summary>
    public bool Ready => _phase == Phase.Ready;

    /// <summary>거부·형식 오류·시간 초과로 연결을 닫아야 하는지다.</summary>
    public bool Failed => _phase == Phase.Failed;

    /// <summary>실패했을 때의 진단 코드다. 성공 중에는 빈 문자열이다.</summary>
    public string Failure { get; private set; } = "";

    /// <summary>아직 OS 가 받지 않은 제어 송신 바이트다.</summary>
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
    /// <param name="count">OS 가 받은 바이트 수다.</param>
    public void Sent(int count)
    {
        if (count <= 0 || count > Outgoing.Length) throw new ArgumentOutOfRangeException(nameof(count));
        _sent += count;
        if (_sent != _output.Length) return;
        _output = [];
        _sent = 0;
        _phase = _phase switch
        {
            Phase.SendWelcome => Phase.Confirm,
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
                // NSML 을 모르는 기존 참가자다. 읽은 두 바이트를 원문 수신에 돌려준다.
                _native = [.. _input];
                _input.Clear();
                _phase = Phase.Ready;
                return;
            }

            _phase = Phase.Hello;
        }

        if (_input.Count < HeaderSize) return;
        // 표식과 길이 상한을 payload 할당 전에 확인한다.
        for (int index = 0; index < Magic.Length; index++)
        {
            if (_input[index] != Magic[index]) { Fail("modInvalidAdmission"); return; }
        }

        if (Get(12) > MaxPayload) { Fail("modInvalidAdmission"); return; }
        if (_input.Count == HeaderSize + (int)Get(12)) Process();
    }

    /// <summary>실제 대기 상한을 넘었으면 실패로 닫는다.</summary>
    /// <param name="now">현재 시각(ms)이다.</param>
    public void Tick(long now)
    {
        if (!Ready && !Failed && now - _started >= TimeoutMilliseconds) Fail("modAdmissionTimeout");
    }

    /// <summary>기존 참가자에게서 미리 읽은 원문 바이트를 한 번 돌려준다.</summary>
    /// <returns>원문 수신 버퍼 앞에 붙일 바이트다.</returns>
    public byte[] TakeNativePrefix()
    {
        if (!Ready) throw new InvalidOperationException("MOD 입장 합의 전이다");
        byte[] result = _native;
        _native = [];
        return result;
    }

    /// <summary>완성한 제어 프레임 하나를 검증하고 다음 단계를 정한다.</summary>
    private void Process()
    {
        uint kind = Get(8);
        byte[] payload = _input.GetRange(HeaderSize, _input.Count - HeaderSize).ToArray();
        _input.Clear();
        if (_phase == Phase.Hello && kind == Hello)
        {
            Offer(payload);
            return;
        }

        if (_phase == Phase.Confirm && kind == Confirm)
        {
            // 확인은 구성 digest·전투 식별자·seed(0)를 그대로 되돌려준다.
            Span<byte> expected = stackalloc byte[40];
            _digest.CopyTo(expected);
            BinaryPrimitives.WriteUInt32LittleEndian(expected[32..], _offeredBattle);
            BinaryPrimitives.WriteUInt32LittleEndian(expected[36..], 0);
            if (!expected.SequenceEqual(payload)) { Fail("modInvalidAdmission"); return; }
            _phase = Phase.Ready;
            return;
        }

        Fail("modInvalidAdmission");
    }

    /// <summary>참가자의 제안(전투 4·seed 4·flags 4·구성)을 검사하고 수락 또는 거부 응답을 만든다.</summary>
    /// <param name="payload">Hello 본문이다.</param>
    private void Offer(byte[] payload)
    {
        if (payload.Length < 12) { Fail("modInvalidAdmission"); return; }
        uint flags = BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(8));
        ReadOnlySpan<byte> config = payload.AsSpan(12);
        if ((flags & ~3u) != 0 || !ReadConfig(config, out int packages, out string firstId, out bool emptyRuntime))
        {
            Fail("modInvalidAdmission");
            return;
        }

        // DN 주최에는 MOD 가 없으므로 선언한 MOD 가 있으면 목록 차이로 거부한다.
        if (packages != 0) { SendReject("modListMismatch", firstId); return; }
        if (!emptyRuntime) { SendReject("modRuntimeMismatch", ""); return; }
        // 로비의 새 입장은 seed 를 대조하지 않는다. 상대가 요구하면(복구) 0 만 맞는다.
        if ((flags & 2) != 0 && BinaryPrimitives.ReadUInt32LittleEndian(payload) != _battleId()) { SendReject("modBattleMismatch", ""); return; }
        if ((flags & 1) != 0 && BinaryPrimitives.ReadUInt32LittleEndian(payload.AsSpan(4)) != 0) { SendReject("modSeedMismatch", ""); return; }

        _offeredBattle = _battleId();
        _digest = config[^32..].ToArray();
        // 빈 구성은 양쪽이 같으므로 참가자가 보낸 검증한 바이트를 그대로 돌려준다.
        var reply = new byte[12 + config.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(reply, _offeredBattle);
        config.CopyTo(reply.AsSpan(12));
        Queue(Welcome, reply, Phase.SendWelcome);
    }

    /// <summary>구성 바이트의 표식·버전·본문 해시와 선언 목록 수를 읽는다.</summary>
    /// <param name="bytes">NSML 구성 바이트다.</param>
    /// <param name="packages">선언한 MOD 수다.</param>
    /// <param name="firstId">첫 MOD id(안전한 글자만)다.</param>
    /// <param name="emptyRuntime">실행 자료 해시가 빈 목록의 값(0)인지다.</param>
    /// <returns>형식이 맞으면 참이다.</returns>
    private static bool ReadConfig(ReadOnlySpan<byte> bytes, out int packages, out string firstId, out bool emptyRuntime)
    {
        packages = 0;
        firstId = "";
        emptyRuntime = false;
        if (bytes.Length < 8 + 32 || !bytes[..4].SequenceEqual("NSML"u8) || BinaryPrimitives.ReadUInt32LittleEndian(bytes[4..]) != 1) return false;
        ReadOnlySpan<byte> body = bytes[..^32];
        if (!SHA256.HashData(body).AsSpan().SequenceEqual(bytes[^32..])) return false;
        int at = 8;
        // API 버전·수학 프로필·실행 의미 문자열 세 개를 건너뛴다.
        for (int index = 0; index < 3; index++)
        {
            if (!SkipText(body, ref at, 64, out _)) return false;
        }

        if (body.Length - at < 36) return false;
        emptyRuntime = body.Slice(at, 32).IndexOfAnyExcept((byte)0) < 0;
        at += 32;
        uint count = BinaryPrimitives.ReadUInt32LittleEndian(body[at..]);
        at += 4;
        if (count > 8) return false;
        packages = (int)count;
        if (count == 0) return at == body.Length;
        if (!SkipText(body, ref at, 64, out string id)) return false;
        // 거부 응답에 실을 수 있는 글자만 남긴다.
        firstId = id.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '.' or '-') ? id : "";
        return true;
    }

    /// <summary>길이 접두 문자열 하나를 읽고 다음 위치로 옮긴다.</summary>
    private static bool SkipText(ReadOnlySpan<byte> body, ref int at, int limit, out string text)
    {
        text = "";
        if (body.Length - at < 4) return false;
        uint length = BinaryPrimitives.ReadUInt32LittleEndian(body[at..]);
        at += 4;
        if (length > limit || length > body.Length - at) return false;
        text = System.Text.Encoding.ASCII.GetString(body.Slice(at, (int)length));
        at += (int)length;
        return true;
    }

    /// <summary>거부 사유를 보내고 송신이 끝나면 실패 상태가 되게 한다.</summary>
    private void SendReject(string code, string id)
    {
        Failure = id.Length == 0 ? code : code + ":" + id;
        var payload = new byte[8 + code.Length + id.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(payload, (uint)code.Length);
        System.Text.Encoding.ASCII.GetBytes(code, payload.AsSpan(4));
        BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(4 + code.Length), (uint)id.Length);
        System.Text.Encoding.ASCII.GetBytes(id, payload.AsSpan(8 + code.Length));
        Queue(Reject, payload, Phase.Rejecting);
    }

    /// <summary>제어 머리와 본문을 송신 대기에 둔다.</summary>
    private void Queue(uint kind, ReadOnlySpan<byte> payload, Phase sending)
    {
        var frame = new byte[HeaderSize + payload.Length];
        Magic.CopyTo(frame);
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(8), kind);
        BinaryPrimitives.WriteUInt32LittleEndian(frame.AsSpan(12), (uint)payload.Length);
        payload.CopyTo(frame.AsSpan(HeaderSize));
        _output = frame;
        _sent = 0;
        _phase = sending;
    }

    /// <summary>응답 없이 실패로 닫는다.</summary>
    private void Fail(string code)
    {
        Failure = code;
        _input.Clear();
        _output = [];
        _sent = 0;
        _phase = Phase.Failed;
    }

    /// <summary>조립 버퍼의 지정 위치에서 작은 끝 정수를 읽는다.</summary>
    private uint Get(int at) =>
        (uint)(_input[at] | _input[at + 1] << 8 | _input[at + 2] << 16 | _input[at + 3] << 24);
}
