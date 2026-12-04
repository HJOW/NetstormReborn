// CPP RootServerListDisk의 현재 목록/논리 이름 효과를 보호된 고정 파일 장치에 연결한다.
// 파일 부재면 현재 목록을 유지하고 빈 파일이면 LoadServerNames로 빈 목록을 확정한다.
export function loadClientRootServerList(client,host) { const bytes=host.rootServers.load();if(bytes!==null)client.nsInfoGlobals().loadServerNames(bytes); }
// 원문 파일명 고리를 먼저 쓰고 현재 행의 BYTE를 같은 사용자 저장 장치로 전달한다. 파일 쓰기는 host만 수행한다.
export function saveClientRootServerList(client,host) { const root=client.gameDirectory(),data=client.configuration().substituteLocal('{DataDir}');client.files().fileNameOwner().format([{kind:-2,text:root},{kind:-2,text:data},{kind:-3,text:'!rootservers.dat'}]);return host.rootServers.save(client.nsInfoGlobals().servers); }
