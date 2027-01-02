using Netstorm.Core.Original;

// 기존 Territory와 같은 현재 지도 기록·실제 게임 난수를 원문 저장 부모에 연결한다.
namespace Netstorm.Client.Host;

/// <summary>120바이트 영역 저장과 현재 지도 record 조회 장치다.</summary>
public sealed partial class NativeFortSnapshot
{
    /// <summary>getter의 현재120바이트 복사 뒤 pos 갱신과 signed end 진단을 원래 순서로 수행한다.</summary>
    private void ReadTerritory(uint slot, byte[] output)
    {
        if (Manager(unchecked((int)slot)) == 0) Surface.Storage.AssertDisplay("tm", @"\Ns\O\Template.cpp", 0x22e);
        FortTerritoryStream stream = Templates.SelectTerritory(slot);
        uint position = stream.Position;
        if (position > stream.Bytes.Length || stream.Bytes.Length - position < output.Length)
            throw new ArgumentOutOfRangeException(nameof(slot), "Native Territory 읽기120바이트 물리 범위 부족");
        stream.Bytes.Span.Slice((int)position, output.Length).CopyTo(output);
        stream.Position = unchecked(stream.Position + (uint)output.Length);
        if (unchecked((int)stream.End) < unchecked((int)stream.Position))
            Surface.Storage.AssertDisplay("pos<=end", @"c:\ns\o\memstream.h", 0x2e);
    }
    /// <summary>최초(0,0) selector와 현재 폭/높이 재조회를 보존하고 첫 일치6바이트를 복사한다.</summary>
    private byte[] IslandRecord(int island)
    {
        int x = 0, y = 0;
        ref ChunkEntry entry = ref SelectChunk(0, 0);
        int height = Surface.Storage.Chunks.YLength();
        if (height > 0)
        {
            // y 행 안에서 x를 진행하며 각 selector 복귀 뒤 현재 높이를 다시 읽는다.
            do
            {
                if (unchecked((sbyte)entry.Island) == island) return entry.Record.AsSpan(0, 6).ToArray();
                x = unchecked(x + 1);
                if (Surface.Storage.Chunks.XLength() <= x) { x = 0; y = unchecked(y + 1); }
                bool selected = y < height;
                if (selected) entry = ref SelectChunk(x, y);
                height = Surface.Storage.Chunks.YLength();
                if (y < height && !selected) throw new InvalidOperationException("Native record의 NULL selector 뒤 현재 지도 확장");
            } while (y < height);
        }
        return new byte[6];
    }
    /// <summary>기존120바이트→현재 섬/지도 또는 누락 seed→새 current stream 쓰기 순서다. 호출자는 같은 실제 게임 난수를 전달한다.</summary>
    public void Territory(uint slot, GameRandom random)
    {
        RawFortTerritorySave.SnapshotFortTerritory(unchecked((int)slot), new()
        {
            Load = (selected, output) => ReadTerritory(unchecked((uint)selected), output),
            Special = () => Surface.Gameplay.World.Editor,
            Island = (owner, region) => RawFortTerritorySave.FindFortTerritoryIsland(Surface.Storage.Islands.Records, Surface.Storage.OwnerMode.Fort, owner, region),
            AnyIsland = region => RawFortTerritorySave.FindAnyFortTerritoryIsland(Surface.Storage.Islands.Records, region),
            NoRegion = () => 127, Record = IslandRecord,
            Seed = (record, index) => RawFortTerritorySave.SeedFortTerritoryRecord(record, index, limit => random.Next(limit)),
            Manager = Manager, Create = manager => Create(slot, manager, "Territory"),
            Current = manager => { CheckManager(slot, manager); return Remember(Templates.CurrentWriteStream(slot)); }, Access = Access,
            Assertion = reason => Surface.Storage.AssertDisplay(reason == FortTerritorySaveAssertion.MissingManager ? "tm" : "pos+length <= alloc",
                reason == FortTerritorySaveAssertion.MissingManager ? @"\Ns\O\Template.cpp" : @"c:\ns\o\memstream.h",
                reason == FortTerritorySaveAssertion.MissingManager ? 0x209u : 0x24u),
        });
    }
}
