// 새 맵 이름 창과 같은 장식·입력 칸·돌 버튼에 한 열 목록과 화살표 버튼을 더해 맵 목록 창을 조립한다. (2027-01-01 CP1609, CP-MAPLIST-2)
// 목록 칸의 한 줄 글자를 만든다. font는 게임 글꼴 번호다.
std::uint32_t MapListLabel(std::string_view text,float width,int font) {
    const auto token=AllocateSaveFort(0xa4);costText->Construct(token,static_cast<std::int32_t>(width),20,0,0);
    const std::array<std::uint32_t,8> context{2,static_cast<std::uint32_t>(font),palette.basic[7],0,0,0,1,1};costText->AppendText(token,{text.data(),text.size()},context,static_cast<std::int32_t>(text.size()));costText->Fit(token);return token;
}
// 스크롤바의 화살표 버튼을 따로 만든다. direction은 1이 오른쪽, 3이 왼쪽이다.
std::uint32_t MapListArrow(std::uint32_t direction) {
    const auto token=Allocate(0x178,2);saveFortOwned.insert(token);return sliderWidgets->ConstructArrow(token,32,20,direction,0,palette.basic[0]);
}
// 화살표 버튼을 켜거나 끈다. 꺼진 버튼은 흐리게 그리고 누를 수 없다.
void EnableMapListArrow(std::uint32_t token,bool enabled) {
    constexpr std::uint32_t kButtonDisabled=1; // ButtonGump의 비활성 비트다.
    auto& node=*arrows.at(token);node.buttonFlags=enabled ? node.buttonFlags&~kButtonDisabled : node.buttonFlags|kButtonDisabled;
    node.textContext[2]=enabled ? palette.basic[7] : drawState.disabled;Redraw(token,false);
}
// 지금 검색어와 페이지로 목록, 페이지 숫자, 화살표를 다시 만든다. 창과 검색 칸은 그대로 둔다.
void FillMapList(std::uint32_t root,int page) {
    auto& list=mapLists.at(root);list.view=BuildMapListView(list.names,list.query,page,list.rows);
    for (auto* old:{&list.menu,&list.empty,&list.pager}) { if (*old) common.lifetime.Kill(*old);*old=0; } // 이전 페이지의 글과 목록을 닫는다.
    if (!list.view.rows.empty()) {
        saveFortOwned.insert(widgets->BeginVertical(0x40000));
        for (const auto index:list.view.rows) { const auto& row=list.context.rows.at(index);controls->AddChecked(row.checked,row.label,kReadFortCommand,list.context.store(row.name),true,row.enabled); } // 고른 맵은 원래 목록과 같은 명령으로 연다.
        list.menu=menu->TakeCurrent();auto& node=*menus.at(list.menu);node.menuFlags&=~0x200000U; // 열 수 없는 맵을 눌렀을 때 목록이 사라지지 않게, 고른 뒤 스스로 닫는 표시를 뺀다.
        node.targetWidth=node.itemWidth=list.listWidth;menu->SetWidth(list.menu,list.listWidth);Attach(list.menu,list.listX,list.listY,root,0); // 이름 길이와 관계없이 줄의 너비를 같게 한다.
    } else { list.empty=MapListLabel(list.context.empty,list.listWidth,0);const auto& node=*common.node(list.empty);Attach(list.empty,list.listX+(list.listWidth-node.baseWidth)*0.5F,list.listY+static_cast<float>(list.rows*kMapListRowHeight)*0.5F-10.0F,root,0); }
    list.pager=MapListLabel(std::to_string(list.view.page+1)+" / "+std::to_string(list.view.pages),120,0);const auto& number=*common.node(list.pager);
    Attach(list.pager,(saveFortRoots.at(root)->baseWidth-number.baseWidth)*0.5F,list.pagerY+(20.0F-number.baseHeight)*0.5F,root,0);
    EnableMapListArrow(list.previous,list.view.page>0);EnableMapListArrow(list.next,list.view.page+1<list.view.pages);common.changed();
}
// 창을 만들고 첫 페이지를 보인다. 창의 크기와 버튼 자리는 닫을 때까지 바뀌지 않는다.
std::uint32_t ShowMapList(MapListWindowContext context) {
    SaveFortNameDialogContext building;building.editor=context.editor;building.translate=[](auto text) { return std::string(text); };if (saveFortBuilding) throw std::logic_error("맵 목록 창의 재귀 생성");saveFortBuilding=&building;
    struct Reset { Impl& state;~Reset() { state.saveFortBuilding=nullptr; } };const Reset reset{*this}; // 만드는 동안만 빌리는 문맥을 돌려놓는다.
    const auto rows=MapListPageRows(common.create.screenHeight);const auto width=static_cast<float>(std::clamp(common.create.screenWidth-40,240,380)),listHeight=static_cast<float>(rows*kMapListRowHeight);
    const auto token=AllocateSaveFort(0x128);decoration->Construct(token,width,listHeight+154.0F);auto& root=*saveFortRoots.at(token);root.vtable=0x00517d00U;root.command=68;root.canCancel=1;
    auto& list=mapLists[token];list.context=std::move(context);list.rows=rows;list.listX=20.0F;list.listY=70.0F;list.listWidth=width-40.0F;list.pagerY=list.listY+listHeight+9.0F;
    for (const auto& row:list.context.rows) list.names.push_back(row.name); // 표시 글이 아니라 파일 이름으로 찾는다.
    root.title=MapListLabel(list.context.title,width-40.0F,3);common.attach(root.title,(width-common.node(root.title)->baseWidth)*0.5F,11.0F,token,0);
    const auto label=MapListLabel(list.context.search,120,0);const auto& caption=*common.node(label);common.attach(label,20.0F,42.0F+(18.0F-caption.baseHeight)*0.5F,token,0);
    const float entryX=20.0F+caption.baseWidth+12.0F; // 이름표 길이에 맞춰 검색 칸을 남은 너비로 채운다.
    root.entry=AllocateSaveFort(0x110);textEntries->Backend().Construct(root.entry,static_cast<std::int32_t>(width-24.0F-entryX),18,"",0,0,palette.basic[5]);auto& entry=*textEntries->Node(root.entry);entry.maxLength=0x29;entry.multiline=0;entry.changeNotice=1; // 글자가 바뀐 것을 창이 받는다. 칸이 쓰지 않는 Page Up/Down과 Esc는 원래 부모 창으로 올라온다.
    common.attach(root.entry,entryX,42.0F,token,0);const auto border=AllocateSaveFort(0xb8);backgroundCreate->Construct(border,entry.baseWidth+8.0F,entry.baseHeight+4.0F,0x03e40000U,1,decorationState.backgroundType,decorationState.backgroundFrame);common.attach(border,entryX-4.0F,40.0F,token,0);
    const auto box=AllocateSaveFort(0xb8);backgroundCreate->Construct(box,list.listWidth+4.0F,listHeight+4.0F,0x03e40000U,1,decorationState.backgroundType,decorationState.backgroundFrame);common.node(box)->secondaryDepth=0xffffffffU;common.attach(box,list.listX-2.0F,list.listY-2.0F,token,0); // 줄이 적은 페이지에서도 목록 자리가 그대로 보이게 한다.
    list.previous=MapListArrow(3);list.next=MapListArrow(1);common.attach(list.previous,width*0.5F-82.0F,list.pagerY,token,0);common.attach(list.next,width*0.5F+50.0F,list.pagerY,token,0);
    root.ok=AllocateHelp(0x170);root.cancel=AllocateHelp(0x170);saveFortOwned.insert(root.ok);saveFortOwned.insert(root.cancel);
    for (const auto& [button,text]:{std::pair{root.ok,&list.context.create},std::pair{root.cancel,&list.context.cancel}}) { common.stones.Construct(button,70,18,text->c_str(),palette.named.at(8).index,nullptr);common.stones.FitToText(button);common.node(button)->baseWidth=std::max(common.node(button)->baseWidth,70.0F);common.node(button)->width=common.node(button)->baseWidth; } // 짧은 글의 버튼도 누르기 쉽게 최소 너비를 둔다.
    const auto first=common.node(root.ok)->baseWidth,total=first+common.node(root.cancel)->baseWidth+15.0F,buttonY=list.pagerY+32.0F;common.attach(root.ok,(width-total)*0.5F,buttonY,token,0);common.attach(root.cancel,(width-total)*0.5F+first+15.0F,buttonY,token,0);
    FillMapList(token,0);
    common.attach(token,(static_cast<float>(common.create.screenWidth)-width)*0.5F,(static_cast<float>(common.create.screenHeight)-root.baseHeight)*0.5F,common.create.entries[0],0);common.tree.AddDepth(token,static_cast<std::uint32_t>(-76));SetModal(token,true);return token;
}
// 버튼, 글자 변경, 페이지 키를 처리한다. 나머지는 창의 기본 동작에 맡긴다. 키를 뗀 사건은 구분해서, 한 번 누르면 한 페이지만 움직인다. (2027-01-01 CP1610에서 떼는 사건을 구분했다)
std::uint32_t HandleMapList(std::uint32_t token,std::uint32_t event,std::uint32_t first,std::uint32_t second) {
    constexpr std::uint32_t kPressed=0x0200002c,kEnter=0x02000038,kChanged=0x020000bf,kPageUp=0x210000,kPageDown=0x220000,kEscape=27; // 돌 버튼, 입력 칸의 두 통지, 세 키다.
    const auto code=event&(InputCode::kRelease|0x03ffffffU);const auto& root=*saveFortRoots.at(token);auto& list=mapLists.at(token);const auto pressed=[&](std::uint32_t button) { return code==kPressed && first==common.node(button)->serial; };
    if (pressed(root.cancel) || code==kEscape) { const auto closed=list.context.closed;common.lifetime.Kill(token);if (closed) closed();return 1; }
    if (pressed(root.ok)) { list.context.createMap();return 1; }
    if (pressed(list.previous) || code==kPageUp) { if (list.view.page>0) FillMapList(token,list.view.page-1);return 1; }
    if (pressed(list.next) || code==kPageDown) { if (list.view.page+1<list.view.pages) FillMapList(token,list.view.page+1);return 1; }
    if (code==kChanged) { // 커서만 움직인 통지에서는 목록을 다시 만들지 않는다.
        const auto* buffer=textEntries->Storage().Find(textEntries->Node(root.entry)->buffer);if (!buffer) throw std::logic_error("맵 검색 칸의 문자 저장소 없음");
        if (std::string text(buffer->Text());text!=list.query) { list.query=std::move(text);FillMapList(token,0); }
        return 1;
    }
    if (code==kEnter) return 1; // Enter로는 아무것도 열지 않는다.
    return BaseHelp(token,event,first,second);
}
