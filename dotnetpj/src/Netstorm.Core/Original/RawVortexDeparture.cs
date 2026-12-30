// 신전 51h 수신과 섬 상승 완료의 Territory/표면/객체 정리를 원문 순서로 실행한다.
using System.Buffers.Binary;
using System.Text;

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 VortexDepartureHooks, RawVortexDeparture 형식이 있다.
namespace Netstorm.Core.Original;

// 신전 섬 상승 모듈을 담는 네임스페이스다. 2026-12-02 H-1f1b21b2에서 추가됐다.

// 선택된 효과만 소비하며 누락을 정상 완료로 대신하지 않는다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class VortexDepartureHooks
{
    /// <summary>Vortex/Chunkmap의 실제 단언이며 정상 복귀 뒤 계속한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<string, string, uint>? Assertion { get; set; }
    /// <summary>004ac220의 상태 WORD/특정 TYPE 표면 통지를 실행한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, ushort>? State { get; set; }
    /// <summary>004bd660은 부모가 0으로 비운 120바이트를 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<uint, byte[]>? ReadTerritory { get; set; }
    /// <summary>004bd600의 같은 슬롯/manager 저장이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<uint, byte[]>? WriteTerritory { get; set; }
    /// <summary>004324e0이 현재 같은 섬 기록을 바꾼 뒤 호출한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action? RefreshProduction { get; set; }
    /// <summary>004bfac0의 두 독립 현재 모드/현재 owner 저장이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action? Snapshot { get; set; }
    /// <summary>현재 신전의 가상 +74를 owner 0으로 호출한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, uint>? Owner { get; set; }
    /// <summary>현재 파생 가상 +10의 실제 삭제다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid, uint>? Destroy { get; set; }
    /// <summary>0046f530의 현재 hash0/표면 지역 WORD다. 직접 청크 조회와 구별한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<float, float, int>? IslandNumber { get; set; }
    /// <summary>0046f430의 현재 owner 섬 수다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Func<uint, uint>? OwnedIslands { get; set; }
    /// <summary>마지막 자기 섬이 사라지면 004b3560 전체 부모를 호출한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action? RequestEdit { get; set; }
    /// <summary>29번 원문 로그의 실제 출력이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<string>? Log { get; set; }
    /// <summary>서버가 시작 패킷을 최초 송신자 외의 연결로 중계한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<int, byte[]>? SendExcept { get; set; }
    /// <summary>실제 새 Regular event3/count0을 같은 Kernel에 붙인다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<Sid>? Regular { get; set; }
    /// <summary>00484480→global.subject→WarnAscend를 실행한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<uint>? WarnAscend { get; set; }
    /// <summary>원문 전역 음향의 여섯 인자를 실제 장치에 전달한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public Action<string>? Sound { get; set; }
    /// <summary>상승 후보 판정이다. 원문 RawVortexAscend.Candidate를 대신하며 같은 섬·허용 genus·owner를 확인한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    /// <remarks>DN은 같은 후보 계약을 후크로 받는다.</remarks>
    public Func<Sid, int, uint, bool>? Candidate { get; set; }
}

// PATCH 004dc050/004dbce0와 두 표면 정리/추가 후보 판정을 함께 복원한다. 2026-12-02 H-1f1b21b2에서 추가됐다.
public sealed class RawVortexDeparture
{
    /// <summary>같은 실제 슬롯과 0단계 표면/일반 finder 지도다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly RawSidPool _pool;
    /// <summary>같은 실제 해시다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly RawSquidHash _hash;
    /// <summary>재평가마다 현재 TYPE를 읽는 고정 물리다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly IReadOnlyList<OriginalTypeRecord> _types;
    /// <summary>같은 현재 섬/풀/지도다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly ChunkMap _chunks;
    /// <summary>같은 현재 섬 목록이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly RawIslandRuntime _islands;
    /// <summary>효과 뒤 재조회하는 실제 원문 전역이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly Func<uint> _localOwner;
    /// <summary>효과 뒤 재조회하는 실제 원문 전역이다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly Func<bool> _server;
    /// <summary>같은 실제 리비전 상자다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly UIntBox _revision;
    /// <summary>동기 원문 하위 장치를 소유하며 등록표나 Session을 별도로 소유하지 않는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private readonly VortexDepartureHooks _hooks;

    /// <summary>모든 현재 입력은 같은 World 수명이다.</summary>
    public RawVortexDeparture(RawSidPool pool, RawSquidHash hash, IReadOnlyList<OriginalTypeRecord> types, ChunkMap chunks, RawIslandRuntime islands, Func<uint> localOwner, Func<bool> server, UIntBox revision, VortexDepartureHooks hooks)
    {
        ArgumentNullException.ThrowIfNull(pool); ArgumentNullException.ThrowIfNull(hash); ArgumentNullException.ThrowIfNull(types); ArgumentNullException.ThrowIfNull(chunks); ArgumentNullException.ThrowIfNull(islands); ArgumentNullException.ThrowIfNull(localOwner); ArgumentNullException.ThrowIfNull(server); ArgumentNullException.ThrowIfNull(revision); ArgumentNullException.ThrowIfNull(hooks);
        if (pool.Edition != OriginalEdition.Patch1078)
            throw new ArgumentException("신전 섬 상승의 같은 PATCH World 필요", nameof(pool));
        _pool = pool; _hash = hash; _types = types; _chunks = chunks; _islands = islands; _localOwner = localOwner; _server = server; _revision = revision; _hooks = hooks;
    }

    /// <summary>매 소비 위치의 현재 TYPE.flags2를 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private uint Genus(Sid sid)
    {
        byte type = _pool.Slot(sid.Value)[10];
        if (type >= _types.Count) throw new ArgumentOutOfRangeException(nameof(sid), "신전 상승의 현재 TYPE 범위");
        return _types[type].Flags2;
    }

    /// <summary>같은 부모의 비정렬 float 두 개를 값으로 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private float[] Position(Sid sid)
    {
        ReadOnlySpan<byte> raw = _pool.Slot(sid.Value);
        return [BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(14, 4))), BitConverter.UInt32BitsToSingle(BinaryPrimitives.ReadUInt32LittleEndian(raw.Slice(18, 4)))];
    }

    /// <summary>원문 _ftol/16의 signed 청크 번호로 현재 지도를 읽는다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private static int Cell(float value)
    {
        double wide = value;
        if (!(wide >= -9223372036854775808.0 && wide < 9223372036854775808.0)) throw new ArgumentOutOfRangeException(nameof(value), "신전 상승 좌표의 CRT 변환 범위");
        return unchecked((int)(long)wide);
    }

    /// <summary>현재 좌표의 실제 섬 번호다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private int IslandAt(float x, float y)
    {
        int cx = Cell(x) / 16, cy = Cell(y) / 16;
        if (cx < 0 || cx >= _chunks.XLength() || cy < 0 || cy >= _chunks.YLength()) return ChunkMapShape.NoIsland;
        return unchecked((sbyte)_chunks.At(cx, cy).Island);
    }

    /// <summary>0046f650/0046f5a0의 float 절삭→Fort/표면/존재 진단→signed 지역 바이트다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public int FortTerritoryAt(float x, float y, bool fort, int noIsland)
    {
        int cx = Cell(x), cy = Cell(y);
        if (!fort) Need(_hooks.Assertion)("inFortMode", "\\Ns\\O\\Islandlist.cpp", 0x344);
        Sid surface = default;
        if (cx >= 0 && cx <= 255 && cy >= 0 && cy <= 255)
        {
            ushort entry = _hash.Entries(0)[cy * 256 + cx];
            surface = new Sid(entry);
        }
        int island;
        if (surface.Value == 0) island = noIsland;
        else
        {
            uint genus = Genus(surface);
            if ((genus & 0x1000006u) == 0) { Need(_hooks.Assertion)("genus & (gISLAND|gBRIDGE|gISLAND3x3)", "\\Ns\\O\\Squid.cpp", 0x4cf); island = noIsland; }
            else island = (genus & 4u) != 0 ? noIsland : unchecked((sbyte)_pool.Slot(surface.Value)[8]);
        }
        if (island < 0 || island >= (int)_islands.Count() || _islands.Exists(island) == 0) Need(_hooks.Assertion)("exists(islandId)", "\\Ns\\O\\Islandlist.cpp", 0x348);
        if (island < 0 || island >= 100) throw new ArgumentOutOfRangeException(nameof(island), "Descend 지역 바이트의 실제 섬 100개 물리 범위");
        byte[] bytes = _islands.Bytes().ToArray();
        return unchecked((sbyte)bytes[4 + island * 32 + 12]);
    }

    /// <summary>원문의 DWORD/WORD 값 전달을 첫 진단 전 고정한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public void UpdateIslandRecord(int island, ReadOnlySpan<byte> record)
    {
        if (record.Length < 6) throw new ArgumentOutOfRangeException(nameof(record), "신전 상승 섬 기록 6바이트 부족");
        if (_islands.Exists(island) == 0) Need(_hooks.Assertion)("islandList.exists(islandId)", "\\Ns\\O\\Chunkmap.cpp", 0x139);
        // 모든 청크를 훑어 지정한 섬에 속한 것을 찾는다.
        for (int cy = 0; cy < _chunks.YLength(); ++cy)
            // 한 행의 청크를 돌며 섬 번호가 같은지 확인한다.
            for (int cx = 0; cx < _chunks.XLength(); ++cx)
            {
                ref ChunkEntry entry = ref _chunks.At(cx, cy);
                if (unchecked((sbyte)entry.Island) == island)
                {
                    if (entry.Record is null || entry.Record.Length < 6) entry.Record = new byte[6];
                    // 6바이트 섬 기록을 청크 항목에 복사한다.
                    for (int i = 0; i < 6; ++i) entry.Record[i] = record[i];
                }
            }
        Need(_hooks.RefreshProduction)();
    }

    /// <summary>y-4/현재 원점/보호 genus 분기다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private bool AdditionalCandidate(Sid sid, int island)
    {
        uint genus = Genus(sid);
        if ((genus & 0x1000u) != 0)
        {
            float[] point = Position(sid);
            return IslandAt(point[0], point[1] - 4.0f) == island;
        }
        if ((genus & 0x28a300u) == 0) return false;
        float[] at = Position(sid);
        bool found = Need(_hooks.IslandNumber)(at[0], at[1]) == island;
        if ((genus & 0x80000u) != 0) found = IslandAt(at[0], at[1]) == island;
        return (genus & 0x1000000u) == 0 && found;
    }

    /// <summary>현재 표면을 찾고 네 이웃 또는 받침 자체를 원문처럼 삭제한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private void Surfaces(int island, bool neighbors)
    {
        ushort[] surface = _hash.Entries(0).ToArray();
        int x = 0, y = 0;
        // 지도 범위 안의 표면 SID를 돌려주며 밖이면 빈 SID다.
        Sid At(int px, int py)
        {
            if (px < 0 || px > 255 || py < 0 || py > 255) return default;
            return new Sid(surface[py * 256 + px]);
        }
        // 섬에 속한 다음 표면 객체를 찾아 돌려준다.
        Sid Next()
        {
            Sid current = default;
            // 지도 칸을 이어서 훑어 섬에 속한 객체가 나올 때까지 진행한다.
            do
            {
                if (y >= 256) break;
                int cx = x / 16, cy = y / 16;
                bool same = cx >= 0 && cx < _chunks.XLength() && cy >= 0 && cy < _chunks.YLength() && unchecked((sbyte)_chunks.At(cx, cy).Island) == island;
                if (same) { current = At(x, y); ++x; }
                else x += 16;
                if (x > 255) { x = 0; ++y; }
            } while (current.Value == 0 && y < 256);
            return current;
        }
        // 섬의 표면 객체를 하나씩 받아 종류별로 정리한다.
        for (Sid current = Next(); current.Value != 0; current = Next())
        {
            uint genus = Genus(current);
            if (neighbors)
            {
                if ((genus & 2u) == 0) continue;
                (int Dx, int Dy)[] offsets = [(-1, 0), (1, 0), (0, -1), (0, 1)];
                // 네 방향 이웃 중 해당 종류의 객체를 없앤다.
                foreach (var offset in offsets)
                {
                    Sid candidate = At(x + offset.Dx, y + offset.Dy);
                    if (Genus(candidate) is uint g && (g & 4u) != 0) Need(_hooks.Destroy)(candidate, 0x100048u);
                }
            }
            else if ((genus & 0x1000002u) == 2u) Need(_hooks.Destroy)(current, 0x848u);
        }
    }

    /// <summary>004dbce0의 고정 신전 주소와 조건부 자기 저장을 구별한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public void Remove(Sid temple, int island)
    {
        if ((_pool.Slot(temple.Value)[11] & 1u) != 0) Need(_hooks.Assertion)("!vortex.isFree()", "\\Ns\\O\\Vortex.cpp", 0xea);
        Need(_hooks.State)(temple, 3);
        bool mine = false;
        if (_pool.Slot(temple.Value)[34] == _localOwner())
        {
            mine = true;
            float[] point = Position(temple);
            byte[] record = new byte[6];
            {
                ref ChunkEntry entry = ref _chunks.At(Cell(point[0]) / 16, Cell(point[1]) / 16);
                if (entry.Record is null || entry.Record.Length < 6) entry.Record = new byte[6];
                Array.Copy(entry.Record, record, 6);
            }
            if ((record[1] & 1u) == 0) Need(_hooks.Assertion)("newTerr.exists", "\\Ns\\O\\Vortex.cpp", 0xf7);
            byte[] records = new byte[120];
            uint owner = _pool.Slot(temple.Value)[34];
            Need(_hooks.ReadTerritory)(owner, records);
            if ((record[1] & 4u) == 0)
            {
                record[1] = (byte)((record[1] & 0xf7u) | 2u);
                // 비어 있는 영토 기록 칸을 찾아 섬 기록을 복사한다.
                for (int i = 0; i < 20; ++i) { if ((records[i * 6 + 1] & 1u) == 0) { Array.Copy(record, 0, records, i * 6, 6); break; } }
            }
            else
            {
                record[1] = unchecked((byte)(record[1] & 0xfbu));
                // 영토 기록 20칸에서 0x4 표시를 모두 끈다.
                for (int i = 0; i < 20; ++i) if ((records[i * 6 + 1] & 4u) != 0) records[i * 6 + 1] = unchecked((byte)(records[i * 6 + 1] & 0xfbu));
            }
            Need(_hooks.WriteTerritory)(owner, records);
            UpdateIslandRecord(island, record);
            Need(_hooks.Snapshot)();
        }
        Need(_hooks.Owner)(temple, 0);
        Surfaces(island, true);
        if (_islands.Exists(island) == 0) Need(_hooks.Assertion)("islandList.exists(islandId)", "\\Ns\\O\\Chunkmap.cpp", 0xc2);
        ChunkRect bounds = _chunks.Bounds(island);
        RawSquidFinder finder = new(_pool, _hash, _types);
        int current = finder.Begin(new SquidSearchArea(bounds.Left * 16, bounds.Top * 16, bounds.Right * 16, bounds.Bottom * 16 + 4));
        // 섬 영역의 객체를 탐색해 제거 대상인 것을 없앤다.
        while (current != 0)
        {
            int sid = current; current = finder.Next();
            Sid target = new((ushort)sid);
            if (Need(_hooks.Candidate)(target, island, 9999) || AdditionalCandidate(target, island)) Need(_hooks.Destroy)(target, 0x848u);
        }
        Surfaces(island, false);
        _islands.Delete(island);
        _revision.Value++;
        if (mine && Need(_hooks.OwnedIslands)(_localOwner()) == 0) Need(_hooks.RequestEdit)();
    }

    /// <summary>004dc050은 처음 선택한 신전 주소를 마지막 owner 조회까지 유지한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    public void Receive(int sender, ReadOnlySpan<byte> packet)
    {
        if (packet.Length < 8) throw new ArgumentOutOfRangeException(nameof(packet), "신전 51h 수신 8바이트 부족");
        Sid original = new(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(5, 2)));
        if ((_pool.Slot(original.Value)[11] & 1u) != 0) Need(_hooks.Assertion)("!vortex.isFree()", "\\Ns\\O\\Vortex.cpp", 0x14c);
        if (_islands.Exists(packet[4]) == 0)
        {
            string text = $"Can't ascend island {packet[4]}\n";
            Need(_hooks.Log)(text); return;
        }
        if (packet[7] != 0)
        {
            string text = $"Removing isle {packet[4]}\n";
            Need(_hooks.Log)(text);
            Remove(new Sid(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(5, 2))), packet[4]);
            return;
        }
        if (_server()) Need(_hooks.SendExcept)(sender, packet.ToArray());
        Need(_hooks.Regular)(new Sid(BinaryPrimitives.ReadUInt16LittleEndian(packet.Slice(5, 2))));
        uint owner = _pool.Slot(original.Value)[34];
        if (owner != _localOwner())
        {
            Need(_hooks.WarnAscend)(owner);
            Need(_hooks.Sound)("enemyIslandPreparing.wav");
            Need(_hooks.Sound)("islandRise.wav");
            return;
        }
        Need(_hooks.Sound)("preparingAscend.wav");
    }

    /// <summary>선택된 실제 하위만 요구한다. 2026-12-02 H-1f1b21b2에서 추가됐다.</summary>
    private static T Need<T>(T? callback) where T : class => callback ?? throw new InvalidOperationException("신전 섬 상승의 실제 장치 미연결");
}
