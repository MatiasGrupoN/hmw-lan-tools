events, menus, localized = {}, {}, {}
dvars = {lan_ui_open=1,lan_ui_epoch=1,sv_running="1",lan_ui_maps_0="mp_garena mp_bog",lan_ui_map_count="2",lan_ui_map=1,
    lan_ui_mode=0,lan_ui_bot_on=1,lan_ui_quota=8,lan_ui_minimum=2,
    lan_ui_player_count=1,lan_ui_player_0="3|Invitado",lan_ui_confirm_nonce=0,lan_ui_status="Listo"}
local function element(state)
    local e = {children={},handlers={},states={},initial=state}
    function e:setHandleMouseButton() end
    function e:setHandleMouseMove() end
    function e:addElement(child) self.children[#self.children+1]=child end
    function e:removeElement(child) for i,v in ipairs(self.children) do if v==child then table.remove(self.children,i);return end end end
    function e:insertElement(child,index) table.insert(self.children,index,child) end
    function e:registerAnimationState(name,state) self.states[name]=state end
    function e:animateToState() end
    function e:setText(value) self.value=value end
    function e:registerEventHandler(name,callback) self.handlers[name]={callback} end
    function e:addEventHandler(name,callback)
        self.handlers[name]=self.handlers[name] or {}
        table.insert(self.handlers[name],callback)
    end
    return e
end
root=element()
executed={}
Engine={Exec=function(command,controller) executed[#executed+1]=command end,IsMultiplayer=function() return true end,InFrontend=function() return false end,
    GetDvarInt=function() return 0 end,
    GetDvarBool=function(name) return dvars[name]=="1" end,
    GetDvarString=function(name) return tostring(dvars[name] or "") end,
    SetDvarFromString=function(name,value)
 dvars[name]=value
 if name=="lan_local_seq" then
  local raw=dvars["lan_local_msg_"..(tonumber(value)%32)]
  local epoch,action,arg=raw:match("^(%d+)|([^|]+)|(-?%d+)$")
  assert(tonumber(epoch)==tonumber(dvars.lan_ui_epoch),"wrong epoch")
  events[#events+1]={action,tonumber(arg)}
 end
 end,
    GetLuiRoot=function() return root end,
    Localize=function(key) return localized[key] or key end,
    NotifyServer=function(action,value) error("local host used remote channel");
        assert(type(value)=="number" and value==math.floor(value),"non-integer protocol value")
        events[#events+1]={action,value}
    end}
game={addlocalizedstring=function(_,key,value) localized[key]=value end}
CoD={TextSettings={BodyFont={Font="body"},TitleFontSmall={Font="title"}}}
RegisterMaterial=function(name) return name end
FocusType={MouseOver=1}
LUI={Alignment={Right=2,Left=0,Center=1},UIImage={new=element},UIText={new=element},UIElement={new=element},
    UITimer={new=function() return element() end},Options={InitScrollingList=function() error("scroll forbidden") end},
    MenuBuilder={m_types_build={}},FlowManager={},MenuTemplate={}}
function LUI.MenuBuilder.registerType(name,callback) LUI.MenuBuilder.m_types_build[name]=callback end
function LUI.MenuBuilder.BuildRegisteredType(name) return LUI.MenuBuilder.m_types_build[name](0) end
function LUI.MenuTemplate.new()
    local m=element();m.list=element();m:addElement(m.list);m.buttons={}
    function m:AddButton(_,callback)
        local button=element();button.callback=callback
        self.buttons[#self.buttons+1]=button;self.list:addElement(button);return button
    end
    function m:AddBackButton(callback) self.back=callback end
    return m
end
function LUI.FlowManager.RequestPopupMenu(_,name)
    local menu=LUI.MenuBuilder.BuildRegisteredType(name)
    menus[#menus+1]=menu;return menu
end
function LUI.FlowManager.RequestLeaveMenu(menu)
    assert(menu,"attempted to close nil menu")
    menu.closed=true
    for _,callback in ipairs(menu.handlers.menu_close or {}) do callback() end
end
function LUI.yesnopopup(spec)
    lastConfirmation=spec
    return element()
end
function tick()
    for _,callback in ipairs(root.handlers.lan_admin_arrow_tick or {}) do callback() end
    assert(not dvars.lan_ui_error,"Lua callback failed: "..tostring(dvars.lan_ui_error))
end
function last(action,value)
    local e=events[#events]
    assert(e and e[1]==action and e[2]==value,"unexpected action; expected "..action)
end
function count(action)
    local n=0;for _,e in ipairs(events) do if e[1]==action then n=n+1 end end;return n
end


-- MODULE_UNDER_TEST

function find(e,id)
 if e.id==id then return e end
 for _,child in ipairs(e.children) do local result=find(child,id);if result then return result end end
end
function click(id)
 local e=find(menus[#menus],id);assert(e,"missing control "..id)
 e.handlers.leftmousedown[1]()
 assert(not dvars.lan_ui_error,tostring(dvars.lan_ui_error))
end
tick();local main=menus[#menus];last("lan_ad_opened",1)
click("map_prev");last("lan_ad_map",0)
function hasLabelFragment(e,fragment)
 if e.value and tostring(e.value):find(fragment,1,true) then return true end
 for _,child in ipairs(e.children) do if hasLabelFragment(child,fragment) then return true end end
 return false
end
assert(hasLabelFragment(main,"Garena (NoBots)"),"Garena must be labeled NoBots")
click("map_prev");last("lan_ad_map",1)
click("map_next");last("lan_ad_map",0)
click("mode_next");last("lan_ad_mode",1)
click("config_next");last("lan_ad_cfg",1)
click("config_prev");last("lan_ad_cfg",0)
assert(count("lan_ad_load")==0)
click("apply_game");last("lan_ad_load",0)
for i=1,25 do click("quota_next") end;last("lan_ad_quota",16)
for i=1,25 do click("minimum_prev") end;last("lan_ad_min",0)
assert(count("lan_ad_bots")==0)
click("apply_bots");last("lan_ad_bots",0)
click("player_next");last("lan_ad_player",3)
click("kick");last("lan_ad_kick",0)
dvars.lan_ui_confirm_nonce="7";tick()
local before=count("lan_ad_load");click("apply_game");assert(count("lan_ad_load")==before,"background click leaked through modal")
click("confirm_no");for i=1,4 do tick() end
assert(count("lan_ad_confirm")==0)
dvars.lan_ui_confirm_nonce="8";tick();click("confirm_yes");last("lan_ad_confirm",8)
local before=count("lan_ad_load");click("apply_game");assert(count("lan_ad_load")==before,"same click activated underlying Apply")
for i=1,100 do tick() end
assert(not main.closed,"unexpected panel close")
local n=0
function bounds(e)
 if e.id then
  n=n+1;local s=e.initial
  assert(s.left>=0 and s.top>=0 and s.right<=980 and s.bottom<=620,"outside panel "..e.id)
 end
 for _,child in ipairs(e.children) do bounds(child) end
end
bounds(main);assert(n==21,"control count "..n)
click("close_x");last("lan_ad_close",1);assert(main.closed)
dvars.lan_ui_open="0";tick();dvars.lan_ui_epoch="2";dvars.lan_ui_open="1";dvars.lan_ui_confirm_nonce="0";tick()
last("lan_ad_opened",2);assert(menus[#menus]~=main)
print("PASS: string dvars, ordered mailbox, Garena, arrows, clamps, explicit apply, confirmations, heartbeat, close/reopen, 21 controls inside panel; no scrolling")


dvars.lan_ui_launch_kind="load";dvars.lan_ui_launch_map="mp_garena";dvars.lan_ui_launch_mode="ctf";dvars.lan_ui_launch_serial="1"
for i=1,5 do tick() end
assert(#executed==1 and executed[1]=="set ui_gametype ctf; set g_gametype ctf; map mp_garena","local launch command")
for i=1,5 do tick() end;assert(#executed==1,"replayed launch")
dvars.lan_ui_error=nil;dvars.lan_ui_launch_map="mp_bog; quit";dvars.lan_ui_launch_serial="2"
-- Bad requests must be rejected without executing a console command.
for _,cb in ipairs(root.handlers.lan_admin_arrow_tick) do cb() end
assert(#executed==1 and dvars.lan_ui_error,"invalid map accepted")
print("PASS: confirmed local console launch, correct map/mode sequence, no replay, rejects injected commands")

dvars.lan_ui_error=nil;dvars.lan_ui_open="0";tick()
local request=LUI.FlowManager.RequestPopupMenu
local rejected=false
LUI.FlowManager.RequestPopupMenu=function(_,name)
 if not rejected then rejected=true;return nil end
 return request(_,name)
end
dvars.lan_ui_epoch="3";dvars.lan_ui_open="1"
for i=1,15 do tick() end
local acknowledged=false;for _,event in ipairs(events) do if event[1]=="lan_ad_opened" and event[2]==3 then acknowledged=true end end;assert(acknowledged,"popup retry did not acknowledge epoch 3")
assert(rejected,"did not exercise missing popup callback")
local before=#executed;dvars.lan_bots_enable="1";dvars.lan_bot_spawn_serial="1";tick()
assert(#executed==before+1 and executed[#executed]=="spawnbot 1","bot console transport")
for i=1,5 do tick() end;assert(#executed==before+1,"bot request replayed")
print("PASS: popup reopens after missing factory callback; bot request reaches local console once")

dvars.lan_ui_launch_map="mp_garena";dvars.lan_ui_launch_mode="ctf";dvars.lan_ui_launch_cfg="1";dvars.lan_ui_launch_serial="3"
for i=1,5 do tick() end
assert(executed[#executed]=="exec server.cfg; set ui_gametype ctf; set g_gametype ctf; map mp_garena","config must execute before chosen mode and map")
print("PASS: optional server.cfg, default off, executes before chosen map/mode")

dvars.lan_ui_open="0";dvars.lan_vote_open="1";dvars.lan_vote_session="4"
dvars.lan_vote_maps_0="mp_garena mp_convoy";dvars.lan_vote_modes="ctf war dom"
dvars.lan_vote_fallback="mp_convoy / dom";dvars.lan_vote_seconds="20";dvars.lan_vote_count="0/2";dvars.lan_vote_leading="Sin votos"
for i=1,5 do tick() end;local votingMenu=menus[#menus]
function hasText(e,value)
 if e.value==value then return true end
 for _,child in ipairs(e.children) do if hasText(child,value) then return true end end
 return false
end
assert(hasText(votingMenu,"Capturar la Bandera"),"CTF not preselected")
assert(find(votingMenu,"vote_map_next") and find(votingMenu,"vote_mode_next"),"missing voting selectors")
click("vote_map_next");click("vote_submit")
local seq=tonumber(dvars.lan_vote_local_seq);assert(tonumber(dvars["lan_vote_local_"..(seq%32)])==4*4096+32,"wrong vote pair or session")
click("vote_mode_next");click("vote_submit")
seq=tonumber(dvars.lan_vote_local_seq);assert(tonumber(dvars["lan_vote_local_"..(seq%32)])==4*4096+33,"vote change not delivered")
dvars.lan_vote_open="0";tick();assert(votingMenu.closed,"vote window must close before map transition")
dvars.lan_vote_open="1";dvars.lan_vote_session="5";tick()
assert(menus[#menus]~=votingMenu and hasText(menus[#menus],"Capturar la Bandera"),"next match did not reset to CTF")
print("PASS: map/mode voting, CTF default every match, atomic numeric packet, changed vote, close and reopen next match")

for i=1,5 do tick() end
local exitMenu=menus[#menus];local before=#executed
click("vote_exit");assert(exitMenu.closed,"exit must close voting")
assert(executed[#executed]=="disconnect" and #executed==before+1,"exit did not disconnect")
dvars.lan_vote_open="1";for i=1,5 do tick() end
assert(menus[#menus]==exitMenu and exitMenu.closed,"dismissed vote reopened")
dvars.lan_vote_session="6";for i=1,5 do tick() end
assert(menus[#menus]~=exitMenu,"new match must still allow voting")
menus[#menus].back();assert(executed[#executed]=="disconnect","Escape/back did not exit")
print("PASS: vote exit button and Escape disconnect; dismissed session cannot reopen; later match can vote")

dvars.lan_vote_open="0";dvars.lan_ui_open="0";tick()
local notifications={};Engine.NotifyServer=function(action,value) notifications[#notifications+1]={action,value} end
dvars.sv_running="0";tick()
dvars.lan_admin_request="1";tick()
assert(#notifications==1 and notifications[1][1]=="lan_ad_toggle","remote F12 was not sent")
for i=1,5 do tick() end;assert(#notifications==1,"held F12 duplicated request")
dvars.lan_ui_epoch="9";dvars.lan_ui_open="1";tick()
assert(notifications[#notifications][1]=="lan_ad_opened" and notifications[#notifications][2]==9,"remote UI did not acknowledge")
for i=1,5 do tick() end;click("restart");assert(notifications[#notifications][1]=="lan_ad_restart","remote action not delivered")
dvars.lan_admin_request="0";tick();assert(notifications[#notifications][1]=="lan_ad_toggle","second remote F12 missing")
print("PASS: remote F12 bridge, no repeated toggles, remote acknowledgement and admin action")

-- Dedicated transport overrides stale local server state.
dvars.sv_running="1";dvars.lan_admin_transport="remote"
local prior=#notifications
dvars.lan_admin_request="1";tick()
assert(#notifications==prior+1 and notifications[#notifications][1]=="lan_ad_toggle","stale sv_running blocked remote F12")
print("PASS: dedicated transport overrides stale sv_running")
