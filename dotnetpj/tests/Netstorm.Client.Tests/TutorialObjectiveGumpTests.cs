using System.Text;
using Netstorm.Client.Display;
using Netstorm.Client.Mission;

namespace Netstorm.Client.Tests; // 튜토리얼 목표 글자 노드의 생성·동기화·수명을 검사한다.

/// <summary>cpp TutorialObjective.cpp 54~85행의 Clear/Sync를 같은 순서로 다루는지 확인한다.</summary>
public sealed class TutorialObjectiveGumpTests
{
    /// <summary>검사 전용 가짜 공통 등록표·출력 경계다.</summary>
    private sealed class FakeHosts
    {
        /// <summary>토큰별 생성 serial과 생존 여부다.</summary>
        public readonly Dictionary<uint, (uint Serial, bool Alive)> Nodes = [];
        /// <summary>다음 생성에 쓸 토큰 번호다.</summary>
        public uint NextToken = 1;
        /// <summary>다음 생성에 쓸 serial 번호다.</summary>
        public uint NextSerial = 100;
        /// <summary>생성된 토큰 순서다.</summary>
        public readonly List<uint> Created = [];
        /// <summary>표시 전용으로 켠 쌍이다.</summary>
        public readonly HashSet<(uint Token, uint Serial)> DisplayOnly = [];
        /// <summary>삭제 요청된 토큰 순서다.</summary>
        public readonly List<uint> Killed = [];
        /// <summary>줄별 추가 텍스트다.</summary>
        public readonly List<byte[]> Appended = [];
        /// <summary>부착 요청 기록이다.</summary>
        public readonly List<(uint Token, float X, float Y, uint Root, uint Mode)> Attached = [];
        /// <summary>현재 색으로 새 노드를 만들고 토큰을 돌려준다.</summary>
        public uint Create(byte color)
        {
            uint token = NextToken++;
            Nodes[token] = (NextSerial++, true);
            Created.Add(token);
            return token;
        }
        /// <summary>같은 생성 serial의 표시 전용 표식만 더하거나 지운다.</summary>
        public void SetDisplayOnly(uint token, uint serial, bool enabled)
        {
            if (enabled)
            {
                if (!Nodes.TryGetValue(token, out var node) || node.Serial != serial) throw new InvalidOperationException("표시 전용 serial 불일치");
                DisplayOnly.Add((token, serial));
            }
            else DisplayOnly.Remove((token, serial));
        }
        /// <summary>같은 문구 재동기화·문구 변경·Clear 뒤 노드와 표식이 남지 않음을 확인하는 호스트 묶음이다.</summary>
        public TutorialObjectiveGumpHosts Hosts() => new()
        {
            Create = Create,
            TryGetNode = token => Nodes.TryGetValue(token, out var node) ? node : null,
            SetDisplayOnly = SetDisplayOnly,
            Kill = token => { Killed.Add(token); Nodes.Remove(token); },
            AppendText = (token, bytes, context, length) => Appended.Add(bytes[..length]),
            Fit = (token, padWidth, padHeight) => { },
            Attach = (token, x, y, root, mode) => Attached.Add((token, x, y, root, mode)),
        };
    }

    /// <summary>실제 .chfnt 글꼴을 읽는다.</summary>
    private static BitmapFont LoadSlotZero()
    {
        string? directory = Netstorm.Assets.GameDataLocator.FindDataDirectory(); Assert.NotNull(directory);
        return new BitmapFont(File.ReadAllBytes(Path.Combine(directory!, "d", "!Arial.normal.14.700.chfnt")));
    }

    /// <summary>같은 문구 재동기화는 노드를 다시 만들지 않는다.</summary>
    [Fact]
    public void SameTextResyncKeepsNodesAndDisplayOnly()
    {
        BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        byte[] bytes = Encoding.ASCII.GetBytes("Place a total of 8 bridges.");
        var viewport = new ScreenRect(0, 0, 800, 600);
        gump.Sync(fake.Hosts(), 7, font, bytes, viewport, 3, 4);
        Assert.Single(fake.Created); Assert.Single(fake.DisplayOnly); Assert.Single(fake.Appended); Assert.Single(fake.Attached);
        Assert.Equal(bytes, gump.Text());
        int created = fake.Created.Count;
        gump.Sync(fake.Hosts(), 7, font, bytes, viewport, 3, 4);
        Assert.Equal(created, fake.Created.Count); Assert.Empty(fake.Killed);
        Assert.Single(fake.DisplayOnly);
    }

    /// <summary>문구 변경은 이전 노드와 표식을 지우고 새 줄을 만든다.</summary>
    [Fact]
    public void ChangedTextClearsOldNodesAndDisplayOnly()
    {
        BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        var viewport = new ScreenRect(0, 0, 800, 600);
        byte[] first = Encoding.ASCII.GetBytes("Place a total of 8 bridges.");
        byte[] second = Encoding.ASCII.GetBytes("Connect a Geyser to your Temple with bridges.");
        gump.Sync(fake.Hosts(), 7, font, first, viewport, 3, 4);
        uint oldToken = fake.Created[0];
        gump.Sync(fake.Hosts(), 7, font, second, viewport, 3, 4);
        Assert.Contains(oldToken, fake.Killed); Assert.DoesNotContain((oldToken, (uint)100), fake.DisplayOnly);
        Assert.Equal(2, fake.Created.Count); Assert.Single(fake.DisplayOnly);
        Assert.Equal(second, gump.Text());
    }

    /// <summary>Clear 뒤 노드와 표식이 남지 않고 다시 동기화하면 새로 만든다.</summary>
    [Fact]
    public void ClearRemovesNodesAndDisplayOnly()
    {
        BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        var viewport = new ScreenRect(0, 0, 800, 600);
        byte[] bytes = Encoding.ASCII.GetBytes("Reach 200 Storm Power.");
        gump.Sync(fake.Hosts(), 7, font, bytes, viewport, 3, 4);
        Assert.Single(fake.Created);
        gump.Clear(fake.Hosts());
        Assert.Empty(fake.DisplayOnly); Assert.Single(fake.Killed);
        Assert.Empty(gump.Text());
        gump.Sync(fake.Hosts(), 7, font, bytes, viewport, 3, 4);
        Assert.Equal(2, fake.Created.Count);
    }

    /// <summary>부모가 먼저 정리한 노드는 다시 생성한다.</summary>
    [Fact]
    public void DeadParentNodeTriggersRecreation()
    {
        BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        var viewport = new ScreenRect(0, 0, 800, 600);
        byte[] bytes = Encoding.ASCII.GetBytes("Reach 600 Storm Power.");
        gump.Sync(fake.Hosts(), 7, font, bytes, viewport, 3, 4);
        uint token = fake.Created[0];
        uint serial = fake.Nodes[token].Serial;
        fake.Nodes[token] = (serial, false);
        gump.Sync(fake.Hosts(), 7, font, bytes, viewport, 3, 4);
        Assert.Equal(2, fake.Created.Count);
        Assert.DoesNotContain((token, serial), fake.DisplayOnly);
        Assert.DoesNotContain(token, fake.Killed);
    }

    /// <summary>지도 표시 높이를 초과하면 원본처럼 거부한다.</summary>
    [Fact]
    public void OversizedTextThrowsWithoutLeavingNodes()
    {
        BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        var viewport = new ScreenRect(0, 0, 100, 20);
        byte[] bytes = Encoding.ASCII.GetBytes("Place a total of 8 bridges. Place a total of 19 bridges. Connect a Geyser to your Temple with bridges.");
        Assert.Throws<InvalidOperationException>(() => gump.Sync(fake.Hosts(), 7, font, bytes, viewport, 3, 4));
        Assert.Empty(fake.DisplayOnly);
    }

    /// <summary>빈 안내·없는 루트·좁은 지도는 노드를 만들지 않는다.</summary>
    [Fact]
    public void EmptyBytesOrRootOrTinyViewportCreatesNothing()
    {
        BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        gump.Sync(fake.Hosts(), 7, font, [], new ScreenRect(0, 0, 800, 600), 3, 4);
        gump.Sync(fake.Hosts(), 0, font, Encoding.ASCII.GetBytes("Reach 200 Storm Power."), new ScreenRect(0, 0, 800, 600), 3, 4);
        gump.Sync(fake.Hosts(), 7, font, Encoding.ASCII.GetBytes("Reach 200 Storm Power."), new ScreenRect(0, 0, 10, 10), 3, 4);
        Assert.Empty(fake.Created); Assert.Empty(fake.DisplayOnly); Assert.Empty(gump.Text());
    }

    /// <summary>지도 영역이 바뀌면 이전 줄을 지우고 새 우측 하단에 다시 붙인다. 2026-12-15 2.192 DN-TUT-3c에서 추가했다.</summary>
    [Fact]
    public void ViewportChangeRecreatesNodesAtNewCorner()
    {
        BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        byte[] bytes = Encoding.ASCII.GetBytes("Press F4 to return to your island, or place a bridge.");
        var wide = new ScreenRect(0, 0, 1024, 768);
        var narrow = new ScreenRect(0, 0, 800, 600);
        gump.Sync(fake.Hosts(), 7, font, bytes, wide, 3, 4);
        uint oldToken = fake.Created[0];
        float oldX = fake.Attached[0].X;
        gump.Sync(fake.Hosts(), 7, font, bytes, narrow, 3, 4);
        Assert.Contains(oldToken, fake.Killed);
        Assert.DoesNotContain(fake.DisplayOnly, pair => pair.Token == oldToken);
        Assert.Equal(2, fake.Created.Count); Assert.Single(fake.DisplayOnly);
        Assert.Equal(bytes, gump.Text());
        Assert.True(fake.Attached[1].X < oldX);
    }

    /// <summary>영역을 되돌리면 원래 자리에 다시 붙고 쌓인 노드가 없다. 2026-12-15 2.192 DN-TUT-3c에서 추가했다.</summary>
    [Fact]
    public void ViewportChangeBackRestoresOriginalCorner()
    {
        BitmapFont font = LoadSlotZero();
        var fake = new FakeHosts();
        var gump = new TutorialObjectiveGump();
        byte[] bytes = Encoding.ASCII.GetBytes("Press F4 to return to your island, or place a bridge.");
        var wide = new ScreenRect(0, 0, 1024, 768);
        var narrow = new ScreenRect(0, 0, 800, 600);
        gump.Sync(fake.Hosts(), 7, font, bytes, wide, 3, 4);
        float firstX = fake.Attached[0].X;
        gump.Sync(fake.Hosts(), 7, font, bytes, narrow, 3, 4);
        gump.Sync(fake.Hosts(), 7, font, bytes, wide, 3, 4);
        Assert.Equal(3, fake.Created.Count);
        Assert.Contains(fake.Created[0], fake.Killed); Assert.Contains(fake.Created[1], fake.Killed);
        Assert.Single(fake.DisplayOnly);
        Assert.Equal(bytes, gump.Text());
        Assert.Equal(firstX, fake.Attached[2].X);
    }
}
