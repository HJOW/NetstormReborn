// 저장한 LAN 전투의 식별자·참가자 포트·모드 원문을 !state.dat.lan 기록 안에 담는 고정 바이트다.
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Netstorm.Net;

// 실제 게임 창과 세션을 잇는 클라이언트의 네임스페이스다. 이 파일에는 LanRecoveryCapsule 형식이 있다.
namespace Netstorm.Client.Host.Modding;

/// <summary>한 LAN 전투로 다시 들어오는 데 필요한 값이다. 지금 설치된 모드 목록과는 상관없다.</summary>
/// <param name="Routes">참가자별 게임 포트다.</param><param name="Mods">대기실에서 고정한 모드다. 없으면 빈 구성이다.</param>
/// <param name="BattleId">전투 식별자다. 0일 수 없다.</param><param name="Seed">모드 난수 초깃값이다. 모드가 없으면 0이다.</param><param name="Faulted">오류로 꺼진 모드 id다.</param>
/// <remarks>
/// <see cref="Encode"/>한 바이트를 저장소에 맡기고, 읽을 때 <see cref="Decode"/>로 현재 신뢰 원문에 맞춰 모두 다시 검사한다. 모드 코드는 실행하지 않는다.
/// 근거는 cpppj <c>client/LanRecoveryCapsule</c>(NSLCAP01/v1)이며 바이트가 같다. 2026-12-25 DN 2.458(MOD-5b4)에서 추가했다.
/// </remarks>
public sealed record LanRecoveryCapsule(LanBattleRoutes Routes, ModLanSnapshot Mods, uint BattleId, uint Seed, IReadOnlyCollection<string> Faulted)
{
    /// <summary>모드가 있는 전투인지다.</summary>
    public bool HasMods => Mods.Packages.Count != 0;
    /// <summary>저장소에 맡길 자료를 만든다.</summary>
    public LanRecoveryPayload Payload() => new(Encode(), (this with { Faulted = [] }).Encode(), Faulted, HasMods);

    /// <summary>고정 바이트로 만든다. 값이 어긋나면 <see cref="ArgumentException"/>이다.</summary>
    public byte[] Encode()
    {
        if (BattleId == 0 || Routes.Entries.Count == 0) throw new ArgumentException("LAN 복구의 전투 식별자·경로 없음");
        if (!HasMods && Seed != 0) throw new ArgumentException("모드 없는 LAN 복구에 난수 초깃값이 있음");
        CheckFaults(Mods.Config, Faulted);
        var bytes = new List<byte>("NSLCAP01"u8.ToArray());
        Number(bytes, 1); Number(bytes, BattleId); Number(bytes, HasMods ? 1u : 0u); Number(bytes, Seed);
        Number(bytes, (uint)Routes.Entries.Count);
        // 경로 목록은 이미 구독자 번호 순서다.
        foreach (LanBattleRoute route in Routes.Entries) { Number(bytes, route.Subscriber); Number(bytes, route.Port); }
        byte[] wire = Mods.Config.Encode();
        Number(bytes, (uint)wire.Length); bytes.AddRange(wire);
        Number(bytes, (uint)Mods.Packages.Count);
        // 입장 선언과 같은 id 순서로 정규화 원문을 담는다.
        foreach (ModPackageResult package in Mods.Packages.OrderBy(package => package.Id, StringComparer.Ordinal)) Text(bytes, package.Normalized);
        Number(bytes, (uint)Faulted.Count);
        // 오류가 난 모드 식별자를 정렬해 자료에 이어 붙인다.
        foreach (string id in Faulted.Order(StringComparer.Ordinal)) Text(bytes, id);
        bytes.AddRange(SHA256.HashData(bytes.ToArray()));
        if (bytes.Count > LanRecoveryStore.MaxCapsuleBytes) throw new ArgumentException("LAN 복구 자료의 크기 초과");
        return [.. bytes];
    }

    /// <summary>해시·순서·모드 원문·구성을 모두 다시 확인해 읽는다. 하나라도 어긋나면 <see cref="ArgumentException"/>이다.</summary>
    /// <param name="bytes">저장된 자료다.</param><param name="sources">현재 신뢰 원문을 주는 장치다. 모드가 있을 때만 부른다.</param>
    public static LanRecoveryCapsule Decode(ReadOnlySpan<byte> bytes, Func<ModTrustedSources> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        if (bytes.Length is < 32 or > LanRecoveryStore.MaxCapsuleBytes) throw new ArgumentException("LAN 복구 자료의 길이 오류");
        ReadOnlySpan<byte> body = bytes[..^32];
        if (!SHA256.HashData(body).AsSpan().SequenceEqual(bytes[^32..])) throw new ArgumentException("LAN 복구 자료의 해시가 다름");
        int at = 0;
        if (!Take(body, ref at, 8).SequenceEqual("NSLCAP01"u8) || Number(body, ref at) != 1) throw new ArgumentException("지원하지 않는 LAN 복구 자료");
        uint battle = Number(body, ref at);
        bool mods = Count(body, ref at, 1) != 0;
        uint seed = Number(body, ref at);
        var routes = new (uint Subscriber, uint Port)[Count(body, ref at, 8)];
        // 구독자 번호가 커지는 순서인지 확인하며 읽는다. 포트 범위는 목록 생성자가 본다.
        for (int index = 0; index < routes.Length; index++)
        {
            routes[index] = (Number(body, ref at), Number(body, ref at));
            if (index > 0 && routes[index].Subscriber <= routes[index - 1].Subscriber) throw new ArgumentException("LAN 복구 경로의 순서 오류");
        }
        ReadOnlySpan<byte> wire = Take(body, ref at, Count(body, ref at, ModLanConfig.MaxBytes));
        ModLanConfig declared = ModLanConfig.Decode(wire);
        int count = Count(body, ref at, ModLanConfig.MaxPackages);
        if (battle == 0 || routes.Length == 0 || count != declared.Packages.Count || mods != (count != 0) || (!mods && seed != 0)) throw new ArgumentException("LAN 복구 자료의 선언이 서로 다름");
        ModTrustedSources? trusted = mods ? sources() : null;
        var validator = trusted is null ? null : new ModPackageValidator(trusted);
        var packages = new ModPackageResult[count];
        // 저장된 원문을 현재 검증기로 다시 검사한다.
        for (int index = 0; index < count; index++)
        {
            string normalized = String(body, ref at, ModContract.MaxPackageBytes);
            ModPackageResult package = validator!.Validate(normalized);
            if (!package.Succeeded || package.Normalized != normalized || package.Id != declared.Packages[index].Id) throw new ArgumentException("LAN 복구 자료의 모드 원문 오류");
            packages[index] = package;
        }
        var faults = new string[Count(body, ref at, ModLanConfig.MaxPackages)];
        // 오류 목록도 정렬된 중복 없는 순서여야 한다.
        for (int index = 0; index < faults.Length; index++)
        {
            faults[index] = String(body, ref at, 64);
            if (index > 0 && string.CompareOrdinal(faults[index], faults[index - 1]) <= 0) throw new ArgumentException("LAN 복구 오류 목록의 순서 오류");
        }
        CheckFaults(declared, faults);
        ModLanSnapshot frozen = ModLanSnapshot.Freeze(packages, trusted);
        if (at != body.Length || !frozen.Config.Encode().AsSpan().SequenceEqual(wire)) throw new ArgumentException("LAN 복구의 모드·실행 자료가 지금과 다름");
        return new(new LanBattleRoutes(routes), frozen, battle, seed, faults);
    }

    /// <summary>오류로 꺼진 id는 모두 이 전투의 모드여야 한다.</summary>
    private static void CheckFaults(ModLanConfig config, IReadOnlyCollection<string> faults)
    {
        // 오류 목록의 모드가 모두 전투의 모드 구성에 있는지 확인한다.
        foreach (string id in faults) if (!config.Packages.Any(package => package.Id == id)) throw new ArgumentException("LAN 복구 오류 목록에 없는 모드: " + id);
    }
    /// <summary>작은 끝 정수를 잇는다.</summary>
    private static void Number(List<byte> bytes, uint value)
    {
        Span<byte> part = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(part, value);
        bytes.AddRange(part);
    }
    /// <summary>UTF-8 바이트 수를 앞에 붙인 문자열을 잇는다.</summary>
    private static void Text(List<byte> bytes, string value)
    {
        byte[] text = Encoding.UTF8.GetBytes(value);
        Number(bytes, (uint)text.Length);
        bytes.AddRange(text);
    }
    /// <summary>남은 범위 안에서만 꺼낸다.</summary>
    private static ReadOnlySpan<byte> Take(ReadOnlySpan<byte> bytes, ref int at, int count)
    {
        if (count > bytes.Length - at) throw new ArgumentException("잘린 LAN 복구 자료");
        ReadOnlySpan<byte> part = bytes.Slice(at, count);
        at += count;
        return part;
    }
    /// <summary>작은 끝 정수를 꺼낸다.</summary>
    private static uint Number(ReadOnlySpan<byte> bytes, ref int at) => BinaryPrimitives.ReadUInt32LittleEndian(Take(bytes, ref at, 4));
    /// <summary>상한을 확인한 개수를 꺼낸다.</summary>
    private static int Count(ReadOnlySpan<byte> bytes, ref int at, int limit)
    {
        uint count = Number(bytes, ref at);
        return count <= limit ? (int)count : throw new ArgumentException("LAN 복구 자료의 개수·길이 초과");
    }
    /// <summary>상한을 확인한 UTF-8 문자열을 꺼낸다. 잘못된 UTF-8도 거부한다.</summary>
    private static string String(ReadOnlySpan<byte> bytes, ref int at, int limit)
        => ModText.DecodeStrict(Take(bytes, ref at, Count(bytes, ref at, limit))) ?? throw new ArgumentException("LAN 복구 자료의 UTF-8 오류");
}
