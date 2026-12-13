using System.Buffers.Binary;
using Netstorm.Client;

namespace Netstorm.Client.Tests; // 참가자 메뉴의 연결 없는 원본 주소 구문을 검사한다.

/// <summary>원본 주소 family·포트·플래그와 이름 해석 경계를 확인한다.</summary>
public sealed class ClientPlayerMenuAddressTests
{
    /// <summary>UDP 숫자 주소와 여러 플래그를 원본 20바이트에 반영한다.</summary>
    [Fact]
    public void NumericAddressUsesOriginalFieldLayout()
    {
        byte[] bytes = ClientPlayerMenuAddress.Parse("udp,192.168.0.1:6800,csnr");
        Assert.Equal(20, bytes.Length); Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(bytes));
        Assert.Equal(6800, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(2, 2)));
        Assert.Equal(new byte[] { 192, 168, 0, 1 }, bytes.AsSpan(4, 4).ToArray());
        Assert.Equal(0x9a6u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(16, 4)));
    }

    /// <summary>Winsock 원본의 8진수와 16진수 숫자 주소 문법을 유지한다.</summary>
    [Fact]
    public void NumericAddressAcceptsWinsockOctalAndHexForms()
    {
        Assert.Equal(new byte[] { 8, 0, 0, 1 }, ClientPlayerMenuAddress.Parse("udp,010.0.0.1:80").AsSpan(4, 4).ToArray());
        Assert.Equal(new byte[] { 127, 0, 0, 1 }, ClientPlayerMenuAddress.Parse("udp,0x7f000001:80").AsSpan(4, 4).ToArray());
    }

    /// <summary>와일드카드와 명시 포트는 원본 family와 하위 16비트를 유지한다.</summary>
    [Fact]
    public void WildcardAndExplicitPortUseOriginalRules()
    {
        byte[] bytes = ClientPlayerMenuAddress.Parse("tcp,*:123,b", 65537);
        Assert.Equal(2, BinaryPrimitives.ReadUInt16LittleEndian(bytes)); Assert.Equal(1, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(2, 2)));
        Assert.Equal(0x11u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(16, 4)));
        byte[] local = ClientPlayerMenuAddress.Parse("*");
        Assert.Equal(20, BinaryPrimitives.ReadUInt16LittleEndian(local)); Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(local.AsSpan(16, 4)));
    }

    /// <summary>IPX 점 위치의 원본 네트워크 0과 여섯 노드 바이트를 유지한다.</summary>
    [Fact]
    public void IpxUsesOriginalDotAndNodeBehavior()
    {
        byte[] bytes = ClientPlayerMenuAddress.Parse("ipx,DEADBEEF.010203040506:42");
        Assert.Equal(6, BinaryPrimitives.ReadUInt16LittleEndian(bytes)); Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(2, 4)));
        Assert.Equal(new byte[] { 1, 2, 3, 4, 5, 6 }, bytes.AsSpan(6, 6).ToArray());
        Assert.Equal(42, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(12, 2)));
    }

    /// <summary>숫자가 아닌 이름은 선택적 로컬 공급자만 호출하며 기본 경로는 네트워크 조회를 하지 않는다.</summary>
    [Fact]
    public void NameResolutionIsExplicitAndOptional()
    {
        byte[] unresolved = ClientPlayerMenuAddress.Parse("udp,example-invalid:80");
        Assert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(unresolved.AsSpan(4, 4)));
        string? observed = null;
        byte[] resolved = ClientPlayerMenuAddress.Parse("tcp,my-host:80", resolveLocalName: name => { observed = name; return 0x0100007f; });
        Assert.Equal("my-host", observed); Assert.Equal(new byte[] { 127, 0, 0, 1 }, resolved.AsSpan(4, 4).ToArray());
        Assert.Equal(80, BinaryPrimitives.ReadUInt16BigEndian(resolved.AsSpan(2, 2)));
    }

    /// <summary>첫 NUL과 IPX 노드의 실제 80바이트 범위를 지킨다.</summary>
    [Fact]
    public void NulAndIpxBufferBoundaryArePreserved()
    {
        byte[] bytes = ClientPlayerMenuAddress.Parse("udp,127.0.0.1:8\0:999");
        Assert.Equal(8, BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(2, 2)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientPlayerMenuAddress.Parse(new string('A', 73) + ".12"));
    }
}
