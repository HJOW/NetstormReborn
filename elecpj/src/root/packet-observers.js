// R의 송신 관찰기 필드/진단/현재 길이 쓰기다. 근거: cpppj/src/root/PacketObservers.cpp.

// 선택된 비정렬 BYTE/WORD/DWORD만 읽고 실제 x86 unsigned 폭으로 반환한다.
function read(packet,offset,width) {
    if(!(packet instanceof Uint8Array)||offset>packet.length||width>packet.length-offset)throw new RangeError('R 관찰기 필드의 실제 물리 부족');
    let value=0;
    // 선언 길이와 물리 길이를 같게 강제하지 않고 선택된 필드만 조립한다.
    for(let byte=0;byte<width;byte++)value|=packet[offset+byte]<<(byte*8);
    return value>>>0;
}
// 헤더의 하위 WORD만 쓰고 나머지 패킷 물리는 보존한다.
function length(packet,value) { if(packet.length<4)throw new RangeError('R 관찰기 헤더의 실제 물리 부족');packet[2]=value;packet[3]=value>>>8; }
// 원문의 signed BYTE를 DWORD 모듈러 합으로 표현한다.
function signedByte(packet,offset) { return ((read(packet,offset,1)<<24)>>24)>>>0; }

// 수신/빈 관찰기는 물리를 읽지 않는다. 진단 callback이 고친 필드는 계산 시점에 다시 읽는다.
export function observeRootPacketFields(type,packet,sending,assertion) {
    if(!(sending>>>0))return;type&=255; // 공개 인자의 원문 DWORD/BYTE 폭을 실제 선택 전에 보존한다.
    // sentinel일 때만 실제 진단 장치를 요구하고 복귀 뒤 다음 검사/현재 필드 계산을 계속한다.
    const check=(offset,width,invalid,expression,line)=>{
        if(read(packet,offset,width)!==invalid)return;
        if(typeof assertion!=='function')throw new Error('R 관찰기의 선택된 진단 장치 누락');
        assertion(expression,'c:\\ns\\o\\_p_packets.cpp',line);
    };
    switch(type){
    case 0x0b:case 0x0c:check(8,4,0xffffffff,'extraDataLen != (int)-1',type===0x0b?885:917);length(packet,read(packet,8,4)+12);break;
    case 0x0f:
        check(12,4,0xffffffff,'rootServerLen != (int)-1',949);check(10,1,255,'numChals != (char)-1',950);check(11,1,255,'numFriendsInChal != (char)-1',951);
        length(packet,read(packet,12,4)+20+signedByte(packet,10)*3+signedByte(packet,11)*5);break;
    case 0x16:check(5,1,255,'numFriends != (char)-1',1109);length(packet,signedByte(packet,5)*4+14);break;
    case 0x1a:check(14,1,255,'numClients != (unsigned char)-1',1164);length(packet,read(packet,14,1)*71+15);break;
    case 0x1c:check(45,1,255,'nameLen != (unsigned char)-1',1223);length(packet,read(packet,45,1)+46);break;
    case 0x20:check(18,1,255,'nameLen != (unsigned char)-1',1329);length(packet,read(packet,18,1)+53);break;
    case 0x21:check(4,1,255,'numPlayers != (unsigned char)-1',1411);length(packet,read(packet,4,1)+5);break;
    case 0x26:check(4,2,65535,'modLen != (unsigned short)-1',1512);check(6,1,255,'contactLen != (unsigned char)-1',1513);length(packet,read(packet,4,2)+9+read(packet,6,1));break;
    case 0x27:check(12,1,255,'len != (unsigned char)-1',1550);check(13,4,0xffffffff,'fortFileSize != (int)-1',1551);length(packet,read(packet,12,1)+17+read(packet,13,4));break;
    case 0x2a:check(12,4,0xffffffff,'fortFileSize != (int)-1',1647);length(packet,read(packet,12,4)+17);break;
    case 0x2b:check(51,1,255,'nameLen != (unsigned char)-1',1682);length(packet,read(packet,51,1)+59);break;
    case 0x30:check(13,2,65535,'nodeCount != (short)-1',1811);length(packet,read(packet,13,2)+24);break;
    case 0x31:check(4,4,0xffffffff,'len != (int)-1',1864);length(packet,read(packet,4,4)+8);break;
    case 0x3f:check(26,1,255,'sidCount != (unsigned char)-1',1990);length(packet,read(packet,26,1)*2+27);break;
    case 0x41:
        check(10,2,65535,'nameLen != (short)-1',2074);check(12,2,0xffffffff,'bufferLen != (short)-1',2075);check(14,1,255,'addrLen != (unsigned char)-1',2076);
        length(packet,read(packet,10,2)+15+read(packet,12,2)+read(packet,14,1)*4);break; // 원문 WORD와ffffffff 비교가 거짓이어도 읽기 순서는 보존한다.
    case 0x55:check(4,4,0xffffffff,'count != (int)-1',2265);length(packet,read(packet,4,4)+8);break;
    case 0x56:check(8,4,0xffffffff,'dataLength != (int)-1',2293);length(packet,read(packet,8,4)+12);break;
    case 0x57:check(8,4,0xffffffff,'specLength != (int)-1',2323);length(packet,read(packet,8,4)+12);break;
    case 0x5f:check(6,4,0xffffffff,'count != (int)-1',2408);length(packet,read(packet,6,4)*2+10);break;
    case 0x62:check(4,4,0xffffffff,'count != (int)-1',2473);length(packet,read(packet,4,4)*2+8);break;
    case 0x67:case 0x85:check(5,2,65535,'dataLen != (unsigned short)-1',type===0x67?2564:2601);length(packet,read(packet,5,2)+7);break;
    case 0x69:check(4,1,255,'len != (unsigned char)-1',2652);length(packet,read(packet,4,1)+5);break;
    case 0x70:check(4,4,0xffffffff,'tellLength != (int)-1',2756);length(packet,read(packet,4,4)+8);break;
    case 0x71:check(9,1,255,'descLen != (unsigned char)-1',2784);length(packet,read(packet,9,1)+10);break;
    case 0x72:check(6,4,0xffffffff,'len != (int)-1',2816);length(packet,read(packet,6,4)+10);break;
    case 0x75:check(16,4,0xffffffff,'count != (int)-1',2848);length(packet,read(packet,16,4)*2+20);break;
    case 0x7a:check(8,1,255,'dataLength != (unsigned char)-1',2944);length(packet,read(packet,8,1)+9);break;
    case 0x7b:check(9,1,255,'addrLen != (char)-1',2981);length(packet,signedByte(packet,9)+10);break;
    case 0x7d:check(16,2,65535,'numSids != (unsigned short)-1',3031);length(packet,read(packet,16,2)*2+22);break;
    case 0x81:check(4,4,0xffffffff,'numPlayers != (int)-1',3130);length(packet,read(packet,4,4)*4+8);break;
    default:break; // 빈 관찰기/폐기7f·80은 필드·진단·길이 쓰기가 없다. NULL 여부는 등록표가 구별한다.
    }
}
