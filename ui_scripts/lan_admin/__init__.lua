-- Fixed-size, mouse-only administration window. No scrolling or pick lists.
if not Engine or not LUI or not LUI.MenuBuilder or not Engine.IsMultiplayer() then return end
local ui = { menu=nil, confirmation=nil, epoch=-1, ticks=0, seenConfirmation=0, closing=false }
local modes = {"Team Deathmatch","Capture The Flag","Free For All","Domination","Kill Confirmed",
    "Search And Destroy","Sabotage","Headquarters","Hardpoint","Gun Game"}
local color = {ink={r=0.035,g=0.045,b=0.055},box={r=0.09,g=0.11,b=0.13},
    hover={r=0.20,g=0.23,b=0.25},text={r=0.94,g=0.95,b=0.96},
    muted={r=0.62,g=0.67,b=0.70},gold={r=0.88,g=0.80,b=0.35},red={r=0.96,g=0.48,b=0.43}}
game:addlocalizedstring("LAN_ARROW_BLANK"," ")

local function integer(name)
    -- Server-created dvars can be strings even when their contents are numeric.
    local raw = Engine.GetDvarString(name)
    local value = tonumber(raw)
    if value then return math.floor(value) end
    if raw == "true" then return 1 end
    if raw == "false" then return 0 end
    return tonumber(Engine.GetDvarInt(name)) or 0
end
local function text(name) return Engine.GetDvarString(name) or "" end
local function clean(value) return tostring(value or ""):gsub("%^%d",""):gsub("[%c]"," ") end
local function report(value)
    Engine.SetDvarFromString("lan_ui_error",clean(value))
    print("[LAN_ADMIN_UI] "..clean(value))
end
local function protect(callback)
    return function(...)
        local ok, problem=pcall(callback,...)
        if not ok then report(problem) end
    end
end
local function localHost()
    if text("lan_admin_transport")=="remote" then return false end
    return Engine.GetDvarBool("sv_running") == true or integer("sv_running") ~= 0
end
local function send(action,value)
    value=math.floor(tonumber(value) or 0)
    if localHost() then
        local seq=integer("lan_local_seq")+1
        Engine.SetDvarFromString("lan_local_msg_"..(seq%32),ui.epoch.."|"..action.."|"..value)
        Engine.SetDvarFromString("lan_local_seq",tostring(seq))
    else
        local ok,problem=pcall(Engine.NotifyServer,action,value)
        if not ok then report(problem) end
    end
end
local function split(value)
    local result={};for word in value:gmatch("%S+") do result[#result+1]=word end;return result
end
local function readMaps()
    local chunks={};for i=0,7 do chunks[#chunks+1]=text("lan_ui_maps_"..i) end
    local maps=split(table.concat(chunks," "))
    return maps,#maps==integer("lan_ui_map_count") and maps[1]=="mp_garena"
end
local function mapName(id)
    if id=="mp_garena" then return "Garena (NoBots)" end
    local key="MPUI_"..id:gsub("^mp_",""):upper()
    local value=clean(Engine.Localize(key))
    if value~="" and value~=key and not value:find("UNLOCALIZED") then return value end
    return id:gsub("^mp_",""):gsub("_"," "):gsub("^%l",string.upper)
end
local function readPlayers()
    local result={}
    for i=0,math.min(17,integer("lan_ui_player_count")-1) do
        local slot,name=text("lan_ui_player_"..i):match("^(%d+)|(.*)$")
        if slot then result[#result+1]={id=tonumber(slot),label=clean(name)} end
    end
    return result
end
local function rect(x,y,w,h)
    return {leftAnchor=true,rightAnchor=false,topAnchor=true,bottomAnchor=false,
        left=x,right=x+w,top=y,bottom=y+h}
end
local function image(parent,x,y,w,h,tint,alpha)
    local state=rect(x,y,w,h);state.material=RegisterMaterial("white")
    state.color=tint;state.alpha=alpha or 1
    local value=LUI.UIImage.new(state);parent:addElement(value);return value
end
local function label(parent,value,x,y,w,h,tint,align)
    local state=rect(x,y,w,h);state.font=CoD.TextSettings.BodyFont.Font
    state.color=tint or color.text;state.alignment=align or LUI.Alignment.Left
    local element=LUI.UIText.new(state);element:setText(value);parent:addElement(element);return element
end
local function button(parent,id,value,x,y,w,h,callback,danger)
    local element=LUI.UIElement.new(rect(x,y,w,h));element.id=id
    element.m_requireFocusType=FocusType.MouseOver
    element:setHandleMouseButton(true);element:setHandleMouseMove(true)
    local background=image(element,0,0,w,h,color.box)
    background:registerAnimationState("hover",{color=color.hover})
    background:registerAnimationState("normal",{color=color.box})
    label(element,value,7,math.floor((h-20)/2),w-14,20,danger and color.red or color.text,LUI.Alignment.Center)
    element:registerEventHandler("mouseenter",function() background:animateToState("hover",80) end)
    element:registerEventHandler("mouseleave",function() background:animateToState("normal",80) end)
    element:registerEventHandler("leftmousedown",protect(function(...)
        local modalButton=id=="confirm_yes" or id=="confirm_no"
        if not modalButton and (ui.confirmation or (ui.blockClicksUntil and ui.ticks<=ui.blockClicksUntil)) then return true end
        callback(...)
        return true
    end))
    parent:addElement(element);return element
end
local function selector(parent,id,caption,x,y,w,getValue,change)
    label(parent,caption,x,y,w,16,color.muted)
    local top=y+21
    image(parent,x+42,top,w-84,38,color.box,0.65)
    local value=label(parent,getValue(),x+49,top+9,w-98,20,color.text,LUI.Alignment.Center)
    button(parent,id.."_prev","<",x,top,38,38,function() change(-1);value:setText(getValue()) end)
    button(parent,id.."_next",">",x+w-38,top,38,38,function() change(1);value:setText(getValue()) end)
    return value
end
local function dismissConfirmation()
    ui.blockClicksUntil=ui.ticks+3
    if ui.confirmation and ui.panel then ui.panel:removeElement(ui.confirmation) end
    ui.confirmation=nil
end
local function close(notify)
    if ui.closing then return end
    ui.closing=true
    if notify then send("lan_ad_close",ui.epoch) end
    dismissConfirmation()
    for _,key in ipairs({"menu"}) do
        if ui[key] then pcall(LUI.FlowManager.RequestLeaveMenu,ui[key]) end
    end
    ui.confirmation,ui.menu=nil,nil;ui.opening=false;ui.closing=false
end
local function wrap(value,count,delta)
    if count<1 then return 0 end
    return (value+delta+count)%count
end
local function bounded(value,delta) return math.max(0,math.min(16,value+delta)) end

local function buildAdminMenu(controller)
    local menu=LUI.MenuTemplate.new(controller,{menu_title="LAN_ARROW_BLANK",menu_width=1,
        menu_top_indent=0,exclusiveController=0,uppercase_title=false,showTopRightSmallBar=false})
    ui.menu=menu;ui.opening=false
    menu.list:registerAnimationState("lan_unused_list",{alpha=0})
    menu.list:animateToState("lan_unused_list",0)
    local shade=LUI.UIImage.new({leftAnchor=true,rightAnchor=true,topAnchor=true,bottomAnchor=true,
        left=0,right=0,top=0,bottom=0,material=RegisterMaterial("white"),color={r=0,g=0,b=0},alpha=0.65})
    menu:insertElement(shade,1)
    local panel=LUI.UIElement.new({leftAnchor=false,rightAnchor=false,topAnchor=false,bottomAnchor=false,
        left=-490,right=490,top=-310,bottom=310})
    menu:addElement(panel)
    ui.panel=panel
    image(panel,0,0,980,620,color.ink,0.98);image(panel,0,0,980,3,color.gold)
    image(panel,28,110,924,1,color.muted,0.28)
    label(panel,"LANEROS MDQ",28,19,800,14,color.gold)
    label(panel,"Administracion de partida",28,43,830,29)
    label(panel,"Elige con las flechas y aplica cada seccion por separado.",28,82,830,15,color.muted)
    button(panel,"close_x","X",910,22,42,34,function() close(true) end)
    label(panel,"PARTIDA",28,127,440,17,color.gold)
    label(panel,"BOTS",512,127,440,17,color.gold)
    ui.maps,ui.mapsValid=readMaps()
    ui.map=integer("lan_ui_map");if ui.map<0 or ui.map>=#ui.maps then ui.map=0 end
    ui.mode=math.max(0,math.min(#modes-1,integer("lan_ui_mode")))
    ui.botOn=integer("lan_ui_bot_on")~=0 and 1 or 0
    ui.quota=bounded(integer("lan_ui_quota"),0);ui.minimum=bounded(integer("lan_ui_minimum"),0)
    ui.playerSlot=-1;ui.loadCfg=false
    selector(panel,"map","Mapa",28,159,440,function()
        if not ui.mapsValid then return "Lista de mapas no disponible" end
        return mapName(ui.maps[ui.map+1]).."  ("..(ui.map+1).."/"..#ui.maps..")"
    end,function(delta)
        if ui.mapsValid then ui.map=wrap(ui.map,#ui.maps,delta);send("lan_ad_map",ui.map) end
    end)
    selector(panel,"mode","Modo de juego",28,235,440,function() return modes[ui.mode+1] end,function(delta)
        ui.mode=wrap(ui.mode,#modes,delta);send("lan_ad_mode",ui.mode)
    end)
    selector(panel,"config","Cargar server.cfg",28,311,440,function() return ui.loadCfg and "Si" or "No" end,function()
        ui.loadCfg=not ui.loadCfg;send("lan_ad_cfg",ui.loadCfg and 1 or 0)
    end)
    button(panel,"apply_game","Aplicar mapa y modo",28,389,440,38,function()
        if ui.mapsValid then send("lan_ad_load",0) end
    end)
    label(panel,"SESION",28,450,440,17,color.gold)
    button(panel,"restart","Reiniciar mapa actual",28,482,440,32,function() send("lan_ad_restart",0) end)
    button(panel,"rotate","Siguiente mapa de la rotacion",28,522,440,32,function() send("lan_ad_rotate",0) end)
    button(panel,"close","Cerrar panel",28,562,440,30,function() close(true) end)
    selector(panel,"bots","Bots automaticos",512,159,440,function()
        return ui.botOn==1 and "Activados" or "Desactivados"
    end,function() ui.botOn=1-ui.botOn;send("lan_ad_bot_on",ui.botOn) end)
    selector(panel,"quota","Humanos + bots",512,235,440,function() return tostring(ui.quota) end,function(delta)
        ui.quota=bounded(ui.quota,delta);send("lan_ad_quota",ui.quota)
    end)
    selector(panel,"minimum","Minimo de bots",512,311,440,function() return tostring(ui.minimum) end,function(delta)
        ui.minimum=bounded(ui.minimum,delta);send("lan_ad_min",ui.minimum)
    end)
    button(panel,"apply_bots","Aplicar bots",512,388,440,38,function() send("lan_ad_bots",0) end)
    label(panel,"JUGADORES",512,453,440,17,color.gold)
    local function selectedPlayer()
        for _,player in ipairs(readPlayers()) do if player.id==ui.playerSlot then return player.label end end
        return "Seleccionar con las flechas"
    end
    selector(panel,"player","Jugador",512,482,440,selectedPlayer,function(delta)
        local entries=readPlayers();if #entries==0 then return end
        local current=delta>0 and -1 or 0
        for i,player in ipairs(entries) do if player.id==ui.playerSlot then current=i-1 end end
        local entry=entries[wrap(current,#entries,delta)+1]
        ui.playerSlot=entry.id;send("lan_ad_player",entry.id)
    end)
    button(panel,"kick","Expulsar jugador",512,552,440,36,function() send("lan_ad_kick",0) end,true)
    ui.status=label(panel,clean(text("lan_ui_status")),28,602,700,14,color.muted)
    label(panel,"Esc: volver al juego",750,602,202,14,color.muted,LUI.Alignment.Right)
    menu:AddBackButton(protect(function() close(true) end))
    menu:addEventHandler("menu_close",function()
        if ui.menu==menu then ui.menu=nil;ui.opening=false;if not ui.closing then send("lan_ad_close",ui.epoch) end end
    end)
    send("lan_ad_opened",ui.epoch)
    return menu
end
LUI.MenuBuilder.registerType("lan_admin_mouse",buildAdminMenu)

-- Listen-server map commands must run in the local console context.
ui.seenLaunch=integer("lan_ui_launch_serial")
local allowedModes={war=true,ctf=true,dm=true,dom=true,conf=true,sd=true,sab=true,koth=true,hp=true,gun=true,gtnw=true,dz=true}
local function handleLaunch()
    if not localHost() then return false end
    local serial=integer("lan_ui_launch_serial")
    if serial>ui.seenLaunch then
        ui.seenLaunch=serial
        local kind=text("lan_ui_launch_kind")
        local map=text("lan_ui_launch_map")
        local mode=text("lan_ui_launch_mode")
        local command
        if kind=="load" and map:match("^mp_[a-z0-9_]+$") and #map<=60 and allowedModes[mode] then
            command=(integer("lan_ui_launch_cfg")==1 and "exec server.cfg; " or "").."set ui_gametype "..mode.."; set g_gametype "..mode.."; map "..map
        elseif kind=="rotate" then command="map_rotate" end
        if not command then report("Solicitud de mapa no valida");return false end
        close(false)
        ui.pendingLaunch={command=command,ticks=3}
    end
    if ui.pendingLaunch then
        ui.pendingLaunch.ticks=ui.pendingLaunch.ticks-1
        if ui.pendingLaunch.ticks<=0 then
            local command=ui.pendingLaunch.command;ui.pendingLaunch=nil
            print("[LAN_ADMIN_UI] executing local console: "..command)
            local ok,problem=pcall(Engine.Exec,command,0)
            if not ok then report(problem) end
        end
        return true
    end
    return false
end
ui.seenBotSpawn=integer("lan_bot_spawn_serial")
local function handleBotSpawn()
    if not localHost() then return end
    local serial=integer("lan_bot_spawn_serial")
    if serial~=ui.seenBotSpawn then
        ui.seenBotSpawn=serial
        if integer("lan_bots_enable")==1 and not Engine.InFrontend() then
            local ok,problem=pcall(Engine.Exec,"spawnbot 1",0)
            if not ok then report(problem) end
        end
    end
end

local vote={menu=nil,session=-1,opening=false,serial=0}
local modeLabels={ctf="Capturar la Bandera",war="Duelo por Equipos",dm="Todos contra Todos",dom="Dominacion",conf="Baja Confirmada",sd="Buscar y Destruir",sab="Sabotaje",koth="Cuartel General",hp="Punto Caliente",gun="Juego de Armas",gtnw="Guerra Termonuclear",dz="Zona de Lanzamiento"}
local function closeVote()
    if vote.menu then pcall(LUI.FlowManager.RequestLeaveMenu,vote.menu) end
    vote.menu=nil;vote.opening=false
end
local function leaveVote()
    vote.dismissedSession=vote.session
    closeVote()
    Engine.SetDvarFromString("lan_vote_open","0")
    local ok,problem=pcall(Engine.Exec,"disconnect",0)
    if not ok then vote.dismissedSession=nil;report(problem) end
end
local function submitVote()
    if #vote.maps==0 or #vote.modes==0 then return end
    local packet=vote.session*4096+vote.map*32+vote.mode
    if localHost() then
        local seq=integer("lan_vote_local_seq")+1
        Engine.SetDvarFromString("lan_vote_local_"..(seq%32),tostring(packet))
        Engine.SetDvarFromString("lan_vote_local_seq",tostring(seq))
    else
        local ok,problem=pcall(Engine.NotifyServer,"lan_vote",packet)
        if not ok then report(problem) end
    end
    vote.feedback:setText("Voto enviado. Puedes cambiarlo antes de que termine el tiempo.")
end
local function buildVote(controller)
    local menu=LUI.MenuTemplate.new(controller,{menu_title="LAN_ARROW_BLANK",menu_width=1,menu_top_indent=0,
        exclusiveController=0,uppercase_title=false,showTopRightSmallBar=false})
    vote.menu=menu;vote.opening=false
    menu.list:registerAnimationState("lan_unused_list",{alpha=0});menu.list:animateToState("lan_unused_list",0)
    local panel=LUI.UIElement.new({leftAnchor=false,rightAnchor=false,topAnchor=false,bottomAnchor=false,
        left=-440,right=440,top=-265,bottom=265})
    menu:addElement(panel)
    image(panel,0,0,880,530,color.ink,0.99);image(panel,0,0,880,3,color.gold)
    label(panel,"SIGUIENTE PARTIDA",30,22,820,18,color.gold)
    label(panel,"Votacion de mapa y modo",30,54,820,30)
    vote.timer=label(panel,"",30,102,820,20,color.gold)
    selector(panel,"vote_map","Mapa",30,150,820,function() return mapName(vote.maps[vote.map+1] or "").." ("..(vote.map+1).."/"..#vote.maps..")" end,function(delta)
        vote.map=wrap(vote.map,#vote.maps,delta)
    end)
    selector(panel,"vote_mode","Modo de juego",30,226,820,function() return modeLabels[vote.modes[vote.mode+1]] or vote.modes[vote.mode+1] or "" end,function(delta)
        vote.mode=wrap(vote.mode,#vote.modes,delta)
    end)
    button(panel,"vote_submit","Votar mapa y modo",30,310,820,44,submitVote)
    vote.feedback=label(panel,"El modo inicial es Capturar la Bandera. Tu voto se envia al pulsar Votar.",30,371,820,16,color.muted)
    vote.leading=label(panel,"",30,405,820,20,color.text)
    label(panel,"Sin votos: "..clean(text("lan_vote_fallback")),30,449,820,18,color.muted)
    label(panel,"Los bots no votan. Esc: salir al menu.",30,487,590,16,color.muted)
    button(panel,"vote_exit","Salir al menu",640,475,210,34,leaveVote)
    menu:AddBackButton(leaveVote)
    menu:addEventHandler("menu_close",function() if vote.menu==menu then vote.menu=nil;vote.opening=false end end)
    return menu
end
local function voteTick()
    local requested=integer("lan_vote_open")==1 and not Engine.InFrontend()
    if not requested then if vote.menu or vote.opening then closeVote() end;return false end
    local session=integer("lan_vote_session")
    if vote.dismissedSession==session then return false end
    if vote.session~=session then
        closeVote();close(false);vote.session=session
        local chunks={};for i=0,7 do chunks[#chunks+1]=text("lan_vote_maps_"..i) end
        vote.maps=split(table.concat(chunks," "));vote.modes=split(text("lan_vote_modes"));vote.map=0;vote.mode=0
    end
    if #vote.maps==0 or #vote.modes==0 then return false end
    if vote.opening and ui.clock-(vote.openingAt or 0)>=10 then vote.opening=false end
    if not vote.menu and not vote.opening then
        vote.opening=true;vote.openingAt=ui.clock;vote.serial=vote.serial+1
        local name="lan_vote_window_"..vote.serial
        LUI.MenuBuilder.registerType(name,buildVote)
        local ok,problem=pcall(LUI.FlowManager.RequestPopupMenu,nil,name)
        if not ok then vote.opening=false;report(problem) end
    end
    if vote.menu then
        vote.timer:setText("Tiempo: "..integer("lan_vote_seconds").." s     Votos: "..text("lan_vote_count"))
        vote.leading:setText("Mas votado: "..clean(text("lan_vote_leading")))
    end
    return true
end

ui.lastRemoteToggle=integer("lan_admin_request")
local function pollRemoteToggle()
    local current=integer("lan_admin_request")
    if current==ui.lastRemoteToggle then return end
    ui.lastRemoteToggle=current
    local host=localHost()
    print("[LAN_ADMIN_UI] F12 request="..current.." transport="..text("lan_admin_transport").." local="..tostring(host))
    if host then return end
    local ok,problem=pcall(Engine.NotifyServer,"lan_ad_toggle",current)
    if not ok then report(problem) end
end

local function tick()
    pollRemoteToggle()
    ui.clock=(ui.clock or 0)+1
    ui.ticks=ui.ticks+1
    if voteTick() then return end
    handleBotSpawn()
    if handleLaunch() then return end
    local requested=integer("lan_ui_open")==1 and not Engine.InFrontend()
    if not requested then
        if ui.menu or ui.confirmation then close(false) end
        ui.failedEpoch=nil;return
    end
    local epoch=integer("lan_ui_epoch")
    if ui.menu and epoch~=ui.epoch then close(false) end
    if ui.opening and ui.clock-(ui.openingAt or 0)>=10 then
        ui.opening=false
        print("[LAN_ADMIN_UI] retrying popup creation")
    end
    if not ui.menu and not ui.opening and ui.failedEpoch~=epoch then
        ui.epoch=epoch;ui.seenConfirmation=0;ui.opening=true
        ui.openingAt=ui.clock
        ui.openSerial=(ui.openSerial or 0)+1
        local menuName="lan_admin_mouse_"..ui.openSerial
        LUI.MenuBuilder.registerType(menuName,buildAdminMenu)
        local ok,problem=pcall(LUI.FlowManager.RequestPopupMenu,nil,menuName)
        if not ok then report(problem);ui.failedEpoch=epoch;ui.opening=false;send("lan_ad_close",epoch) end
    end
    if not ui.menu then return end
    if ui.ticks%20==0 then send("lan_ad_ping",ui.epoch) end
    if ui.status then ui.status:setText(clean(text("lan_ui_status")):sub(1,95)) end
    local nonce=integer("lan_ui_confirm_nonce")
    if nonce>0 and nonce~=ui.seenConfirmation and not ui.confirmation then
        ui.seenConfirmation=nonce
        local overlay=LUI.UIElement.new(rect(0,0,980,620))
        overlay:setHandleMouseButton(true);overlay:setHandleMouseMove(true)
        overlay.m_requireFocusType=FocusType.MouseOver
        overlay:registerEventHandler("leftmousedown",function() return true end)
        image(overlay,0,0,980,620,{r=0,g=0,b=0},0.88)
        image(overlay,90,195,800,230,color.ink)
        image(overlay,90,195,800,3,color.gold)
        label(overlay,"Confirmar accion",118,220,744,28,color.gold)
        label(overlay,clean(text("lan_ui_confirm_text")),118,265,744,20)
        button(overlay,"confirm_yes","Confirmar y ejecutar",118,338,354,46,function()
            dismissConfirmation();send("lan_ad_confirm",nonce)
        end)
        button(overlay,"confirm_no","Cancelar",508,338,354,46,function() dismissConfirmation();send("lan_ad_cancel",0) end)
        ui.confirmation=overlay;ui.panel:addElement(overlay)
    end
end
local function installWatcher()
    if ui.installing then return end
    local root=Engine.GetLuiRoot();if not root or root==ui.watchedRoot then return end
    ui.installing=true;ui.watchedRoot=root
    root:registerEventHandler("lan_admin_arrow_tick",protect(tick))
    root:addElement(LUI.UITimer.new(100,"lan_admin_arrow_tick"))
    ui.installing=false
    Engine.SetDvarFromString("lan_admin_ui_ready","1")
    print("[LAN_ADMIN_UI] dedicated bridge v2 registered")
end
local originalBuild=LUI.MenuBuilder.BuildRegisteredType
LUI.MenuBuilder.BuildRegisteredType=function(...)
    local result=originalBuild(...);local ok,problem=pcall(installWatcher);if not ok then report(problem) end;return result
end
local ok,problem=pcall(installWatcher);if not ok then report(problem) end
