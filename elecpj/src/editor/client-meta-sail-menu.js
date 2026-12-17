// 메타 빈 공간 우클릭의 항해 메뉴를 현재 공통 Gump에 작성한다.
import {cameraFtolLow} from '../../../webpj/www/render/camera-view.js';
// 현재 메뉴 스택에 제목·항해 명령을 쓴 뒤 원문 중앙 좌표로 부착한다.
export function openClientMetaSailMenu(app,point,parameter){
 const world=app._campaignWorld,root=app._clientGump,ui=app._campaignProduction?.ui;if(!world||!root||!ui||!Number.isInteger(point?.x)||!Number.isInteger(point?.y))throw new TypeError('메타 항해 메뉴의 실제 World·좌표 부재');
 const menu=ui.borrowNsInfoParts().menu;menu.beginFancy();menu.title(app._menuLabel('Battle Island\n'));menu.entry(app._menuLabel('Sail to here'),0x0200006c,parameter>>>0,true,true,false);
 if(app._campaignWorld!==world||app._clientGump!==root||app._campaignProduction?.ui!==ui)throw new Error('메타 항해 메뉴의 현재 World/UI 교체');const token=menu.current(),node=root.node(token);if(!node)throw new Error('메타 항해 메뉴의 현재 노드 부재');const x=cameraFtolLow(point.x-node.baseWidth*0.5),y=cameraFtolLow(point.y-node.baseHeight*0.5);menu.attachObject(0,x,y);
}
