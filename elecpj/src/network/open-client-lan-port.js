// 같은 최상위 window의 origin/token과 실제 transferable 포트를 보호 preload에 연결한다.
import {LanSocketPort} from './lan-socket-port.js';
// 사용: await openClientLanPort(host,app._view()). 생성/접속 성공 값을 대신 쓰지 않는다.
export async function openClientLanPort(host,view) {
    const token=view.crypto.randomUUID();let accept,reject;const delivered=new Promise((resolve,fail)=>{accept=resolve;reject=fail;}),receive=(event)=>{if(event.source!==view||event.origin!==view.location.origin||event.data?.type!=='netstorm:lan-port'||event.data?.token!==token)return;view.removeEventListener('message',receive);if(event.ports.length!==1)reject(new Error('Client LAN 실제 포트 인계 형식'));else accept(event.ports[0]);}; // 다른 문서/이전 세대의 실제 포트는 선택하지 않는다.
    view.addEventListener('message',receive);let transferred=null;
    try{const [port]=await Promise.all([delivered.then((value)=>{transferred=value;return value;}),host.lan.open(token)]);return new LanSocketPort(port);}catch(error){transferred?.close();throw error;}finally{view.removeEventListener('message',receive);}
}
