// Native LUI panel backend. Client selections are validated server-side.
init()
{
    if (getdvar("mapname") == "mp_vlobby_room" || isdefined(level.lan_admin_started))
        return;
    level.lan_admin_started = true;
    default_dvar("lan_admin_enable", "1");
    default_dvar("lan_admin_maps", "mp_garena mp_convoy mp_dome mp_seatown mp_plaza2 mp_mogadishu mp_bootleg mp_hardhat mp_lambeth mp_bravo mp_courtyard_ss mp_alpha mp_paris mp_underground mp_backlot mp_bloc mp_bog mp_countdown mp_crash mp_crossfire mp_citystreets mp_farm mp_overgrown mp_pipeline mp_shipment mp_showdown mp_strike mp_vacant mp_cargoship mp_crash_snow mp_farm_spring mp_bog_summer mp_afghan mp_derail mp_estate mp_favela mp_highrise mp_invasion mp_checkpoint mp_quarry mp_rundown mp_rust mp_boneyard mp_nightshift mp_subbase mp_terminal mp_underpass mp_brecourt mp_complex mp_storm mp_abandon mp_trailerpark mp_fuel2 mp_compact");
    default_dvar("lan_admin_guids", "");
    default_dvar("lan_admin_request", "0");
    default_dvar("lan_admin_fallback", "1");
    default_dvar("lan_bots_enable", "1");
    default_dvar("lan_bots_quota", "8");
    default_dvar("lan_bots_minimum", "2");
    default_dvar("lan_bots_reserve", "2");
    level.lan_admin_maps = ["mp_garena"];
    foreach (map in strtok(getdvar("lan_admin_maps"), " "))
    {
        if (safe_map(map) && map != "mp_garena")
            level.lan_admin_maps[level.lan_admin_maps.size] = map;
    }
    if (!level.lan_admin_maps.size)
        level.lan_admin_maps = strtok("mp_garena mp_bog mp_pipeline mp_crash mp_backlot mp_shipment mp_terminal mp_highrise mp_rust", " ");
    level.lan_admin_modes = strtok("war ctf dm dom conf sd sab koth hp gun", " ");
    level.lan_admin_mode_names = strtok("Team Deathmatch;Capture The Flag;Free For All;Domination;Kill Confirmed;Search And Destroy;Sabotage;Headquarters;Hardpoint;Gun Game", ";");
    level thread register_players();
    level thread match_end();
    logprint("[LAN_ADMIN] mouse backend initialized\n");
}

default_dvar(name, value)
{
    if (getdvar(name) == "")
        setdvar(name, value);
}

safe_map(map)
{
    if (map.size < 4 || map.size > 60 || getsubstr(map, 0, 3) != "mp_")
        return false;
    for (i = 0; i < map.size; i++)
    {
        if (!issubstr("abcdefghijklmnopqrstuvwxyz0123456789_", getsubstr(map, i, i + 1)))
            return false;
    }
    return true;
}

authorized(player)
{
    if (!isdefined(player) || isbot(player) || istestclient(player) || !getdvarint("lan_admin_enable"))
        return false;
    if (!getdvarint("dedicated") && player ishost())
        return true;
    guid = tolower("" + player getguid());
    foreach (entry in strtok(tolower(getdvar("lan_admin_guids")), " ;"))
    {
        if (entry != "" && guid == entry)
            return true;
    }
    return false;
}

register_players()
{
    level endon("game_ended");
    for (;;)
    {
        wait 0.5;
        foreach (player in getentarray("player", "classname"))
        {
            if (authorized(player) && !isdefined(player.lan_admin_registered))
            {
                player.lan_admin_registered = true;
                player.lan_admin_open = false;
                player.lan_admin_last_request = getdvarint("lan_admin_request");
                player.lan_ui_epoch = 0;
                player.lan_ui_nonce = 0;
                player.lan_local_last_seq = getdvarint("lan_local_seq");
                if (!getdvarint("dedicated") && player ishost())
                    player setclientdvar("lan_admin_transport", "local");
                else
                    player setclientdvar("lan_admin_transport", "remote");
                player setclientdvar("lan_ui_open", 0);
                player thread input_loop();
                player thread ui_messages();
                player thread death_loop();
                logprint("[LAN_ADMIN] mouse admin registered slot=" + player getentitynumber() + "\n");
            }
        }
    }
}

input_loop()
{
    self endon("disconnect");
    level endon("game_ended");
    held = 0;
    latched = false;
    self.lan_ui_next_snapshot = 0;
    for (;;)
    {
        wait 0.05;
        if (!authorized(self))
        {
            self close_panel();
            continue;
        }
        if (!getdvarint("dedicated") && self ishost())
        {
            self drain_local_queue();
            request = getdvarint("lan_admin_request");
            if (request != self.lan_admin_last_request)
            {
                self.lan_admin_last_request = request;
                if (self.lan_admin_open)
                    self close_panel();
                else
                    self open_panel();
            }
        }
        if (!self.lan_admin_open && getdvarint("lan_admin_fallback") && self adsbuttonpressed() && self meleebuttonpressed())
        {
            held++;
            if (held >= 12 && !latched)
            {
                latched = true;
                self open_panel();
            }
        }
        else
        {
            held = 0;
            latched = false;
        }
        if (!self.lan_admin_open)
            continue;
        if (!self.lan_ui_ack && gettime() > self.lan_ui_opened_at + 8000)
        {
            self close_panel();
            logprint("[LAN_ADMIN] UI opening acknowledgement timeout\n");
            self iprintln("No se pudo abrir el panel de mouse. Revisar la consola.");
        }
        else if (self.lan_ui_ack && gettime() > self.lan_ui_heartbeat + 30000)
        {
            self close_panel();
        }
        else if (gettime() > self.lan_ui_next_snapshot)
        {
            self send_players();
            self.lan_ui_next_snapshot = gettime() + 2000;
        }
    }
}

open_panel()
{
    if (!authorized(self) || !isalive(self) || self.sessionstate != "playing" || game["state"] != "playing")
        return;
    self.lan_map = 0;
    self.lan_mode = 0;
    for (i = 0; i < level.lan_admin_maps.size; i++)
    {
        if (level.lan_admin_maps[i] == level.script)
            self.lan_map = i;
    }
    for (i = 0; i < level.lan_admin_modes.size; i++)
    {
        if (level.lan_admin_modes[i] == level.gametype)
            self.lan_mode = i;
    }
    self.lan_bot_on = getdvarint("lan_bots_enable") != 0;
    self.lan_quota = getdvarint("lan_bots_quota");
    self.lan_minimum = getdvarint("lan_bots_minimum");
    self.lan_player_slot = -1;
    self.lan_cfg = false;
    self.lan_confirmation = "";
    self.lan_ui_ack = false;
    self.lan_ui_opened_at = gettime();
    self.lan_ui_heartbeat = gettime();
    self.lan_ui_epoch++;
    self publish_maps();
    self publish("lan_ui_map", self.lan_map);
    self publish("lan_ui_mode", self.lan_mode);
    self publish("lan_ui_bot_on", self.lan_bot_on);
    self publish("lan_ui_quota", self.lan_quota);
    self publish("lan_ui_minimum", self.lan_minimum);
    self publish("lan_ui_status", "Selecciona las opciones y pulsa el boton Aplicar correspondiente.");
    self publish("lan_ui_confirm_nonce", 0);
    self send_players();
    self.lan_ui_next_snapshot = gettime() + 2000;
    self publish("lan_ui_epoch", self.lan_ui_epoch);
    self.lan_admin_open = true;
    self freezecontrols(true);
    self publish("lan_ui_open", 1);
    logprint("[LAN_ADMIN] mouse panel requested\n");
}

send_players()
{
    i = 0;
    foreach (player in getentarray("player", "classname"))
    {
        if (player == self)
            continue;
        label = player.name;
        if (label.size > 26)
            label = getsubstr(label, 0, 26);
        if (isbot(player) || istestclient(player))
            label += " [bot]";
        self publish("lan_ui_player_" + i, player getentitynumber() + "|" + label);
        i++;
    }
    self publish("lan_ui_player_count", i);
}

close_panel(resume)
{
    if (!isdefined(self.lan_admin_open) || !self.lan_admin_open)
        return;
    self.lan_admin_open = false;
    self.lan_confirmation = "";
    self publish("lan_ui_open", 0);
    if (!isdefined(resume) || resume)
        self freezecontrols(false);
    logprint("[LAN_ADMIN] mouse panel closed\n");
}

death_loop()
{
    self endon("disconnect");
    level endon("game_ended");
    for (;;)
    {
        self waittill("death");
        self close_panel();
    }
}

match_end()
{
    level waittill("game_ended");
    foreach (player in getentarray("player", "classname"))
        player close_panel(false);
}

ui_messages()
{
    self endon("disconnect");
    level endon("game_ended");
    for (;;)
    {
        self waittill("luinotifyserver", action, value);
        if (action == "lan_ad_toggle")
        {
            if (!authorized(self))
                continue;
            if (isdefined(self.lan_last_remote_toggle) && gettime() - self.lan_last_remote_toggle < 250)
                continue;
            self.lan_last_remote_toggle = gettime();
            logprint("[LAN_ADMIN] remote F12 request slot=" + self getentitynumber() + "\n");
            if (self.lan_admin_open)
                self close_panel();
            else
                self open_panel();
            continue;
        }
        self process_ui_action(action, value);
    }
}

process_ui_action(action, value)
{
    if (!authorized(self) || !self.lan_admin_open || !isdefined(value))
        return;
    value = int(value);
    if (action != "lan_ad_ping")
        logprint("[LAN_ADMIN] action=" + action + " value=" + value + "\n");
    switch (action)
        {
            case "lan_ad_opened":
            case "lan_ad_ping":
                if (value == self.lan_ui_epoch)
                {
                    self.lan_ui_ack = true;
                    if (action == "lan_ad_opened")
                        logprint("[LAN_ADMIN] UI handshake received epoch=" + value + "\n");
                    self.lan_ui_heartbeat = gettime();
                }
                break;
            case "lan_ad_close":
                self close_panel();
                break;
            case "lan_ad_map":
                if (value >= 0 && value < level.lan_admin_maps.size)
                    self.lan_map = value;
                self.lan_confirmation = "";
                break;
            case "lan_ad_mode":
                if (value >= 0 && value < level.lan_admin_modes.size)
                    self.lan_mode = value;
                self.lan_confirmation = "";
                break;
            case "lan_ad_bot_on":
                if (value == 0 || value == 1)
                    self.lan_bot_on = value;
                break;
            case "lan_ad_quota":
                if (value >= 0 && value <= 16)
                    self.lan_quota = value;
                break;
            case "lan_ad_min":
                if (value >= 0 && value <= 16)
                    self.lan_minimum = value;
                break;
            case "lan_ad_player":
                if (value >= 0 && value < 18)
                    self.lan_player_slot = value;
                self.lan_confirmation = "";
                break;
            case "lan_ad_bots":
                setdvar("lan_bots_enable", self.lan_bot_on);
                setdvar("lan_bots_quota", self.lan_quota);
                setdvar("lan_bots_minimum", self.lan_minimum);
                self publish("lan_ui_status", "Configuracion de bots aplicada.");
                logprint("[LAN_ADMIN] bots settings applied\n");
                break;
            case "lan_ad_cfg":
                if (value == 0 || value == 1)
                    self.lan_cfg = value == 1;
                self.lan_confirmation = "";
                break;
            case "lan_ad_cancel":
                self.lan_confirmation = "";
                break;
            case "lan_ad_load":
                self prepare_confirmation("load");
                break;
            case "lan_ad_restart":
                self prepare_confirmation("restart");
                break;
            case "lan_ad_rotate":
                self prepare_confirmation("rotate");
                break;
            case "lan_ad_kick":
                self prepare_confirmation("kick");
                break;
            case "lan_ad_confirm":
                self perform_confirmation(value);
                break;
        }
}

prepare_confirmation(kind)
{
    if (self.lan_confirmation != "" && gettime() <= self.lan_confirm_until)
        return;
    if (!authorized(self))
        return;
    message = "";
    self.lan_confirm_target = undefined;
    if (kind == "load")
    {
        self.lan_confirm_map = level.lan_admin_maps[self.lan_map];
        self.lan_confirm_mode = level.lan_admin_modes[self.lan_mode];
        self.lan_confirm_cfg = self.lan_cfg;
        message = "Cargar " + self.lan_confirm_map + " en " + level.lan_admin_mode_names[self.lan_mode] + "? La partida actual se cerrara.";
    }
    else if (kind == "restart")
        message = "Reiniciar el mapa y el modo actuales?";
    else if (kind == "rotate")
    {
        if (getdvar("sv_maprotation") == "")
        {
            self publish("lan_ui_status", "No hay una rotacion de mapas configurada.");
            return;
        }
        message = "Pasar al siguiente mapa de la rotacion?";
    }
    else if (kind == "kick")
    {
        foreach (player in getentarray("player", "classname"))
        {
            if (player getentitynumber() == self.lan_player_slot && player != self && !authorized(player))
                self.lan_confirm_target = player;
        }
        if (!isdefined(self.lan_confirm_target))
        {
            self publish("lan_ui_status", "El jugador no esta disponible o es administrador.");
            return;
        }
        self.lan_confirm_guid = "" + self.lan_confirm_target getguid();
        message = "Expulsar a " + self.lan_confirm_target.name + "?";
    }
    else
        return;
    logprint("[LAN_ADMIN] confirmation requested kind=" + kind + "\n");
    self publish("lan_ui_status", "Confirma la accion en el panel para ejecutarla.");
    if (kind == "load" && self.lan_confirm_cfg)
        message += " Cargar server.cfg antes de iniciar.";
    self.lan_confirmation = kind;
    self.lan_confirm_until = gettime() + 30000;
    self.lan_ui_nonce++;
    self publish("lan_ui_confirm_text", message);
    self publish("lan_ui_confirm_nonce", self.lan_ui_nonce);
}

perform_confirmation(nonce)
{
    if (!authorized(self) || self.lan_confirmation == "" || nonce != self.lan_ui_nonce || gettime() > self.lan_confirm_until)
        return;
    kind = self.lan_confirmation;
    logprint("[LAN_ADMIN] executing confirmed action=" + kind + "\n");
    self.lan_confirmation = "";
    if (kind == "kick")
    {
        target = self.lan_confirm_target;
        if (isdefined(target) && target != self && !authorized(target) && "" + target getguid() == self.lan_confirm_guid)
        {
            logprint("[LAN_ADMIN] mouse kick slot=" + target getentitynumber() + "\n");
            kick(target getentitynumber());
            self publish("lan_ui_status", "Jugador expulsado.");
        }
        return;
    }
    level.lan_admin_reloading = true;
    self close_panel();
    wait 0.5;
    if (kind == "load" && safe_map(self.lan_confirm_map))
    {
        if (self.lan_confirm_cfg && (getdvarint("dedicated") || !self ishost()))
        {
            executecommand("exec server.cfg\n");
            wait 0.5;
        }
        setdvar("ui_gametype", self.lan_confirm_mode);
        setdvar("g_gametype", self.lan_confirm_mode);
        foreach (player in getentarray("player", "classname"))
            player setclientdvar("ui_gametype", self.lan_confirm_mode);
        wait 0.5;
        logprint("[LAN_ADMIN] issuing map command=" + self.lan_confirm_map + " mode=" + self.lan_confirm_mode + "\n");
        if (!getdvarint("dedicated") && self ishost())
            self request_local_launch("load", self.lan_confirm_map, self.lan_confirm_mode, self.lan_confirm_cfg);
        else
            executecommand("map " + self.lan_confirm_map + "\n");
    }
    else if (kind == "restart")
        map_restart(true);
    else if (kind == "rotate")
    {
        if (!getdvarint("dedicated") && self ishost())
            self request_local_launch("rotate", "", "", false);
        else
            executecommand("map_rotate\n");
    }
}

// Listen-host data is written locally as well as sent through client commands.
publish(name, value)
{
    if (!getdvarint("dedicated") && self ishost())
        setdvar(name, value);
    self setclientdvar(name, value);
}

publish_maps()
{
    chunk = "";
    index = 0;
    foreach (map in level.lan_admin_maps)
    {
        if (chunk.size + map.size + 1 > 200)
        {
            if (index >= 8)
                return;
            self publish("lan_ui_maps_" + index, chunk);
            index++;
            chunk = "";
        }
        chunk += map + " ";
    }
    if (index >= 8)
        return;
    self publish("lan_ui_maps_" + index, chunk);
    index++;
    while (index < 8)
    {
        self publish("lan_ui_maps_" + index, "");
        index++;
    }
    self publish("lan_ui_map_count", level.lan_admin_maps.size);
}

// Numbered slots preserve ordering if several UI changes occur in one frame.
drain_local_queue()
{
    if (!authorized(self) || getdvarint("dedicated") || !self ishost())
        return;
    highest = getdvarint("lan_local_seq");
    if (highest < self.lan_local_last_seq)
        self.lan_local_last_seq = highest;
    if (highest - self.lan_local_last_seq > 32)
    {
        self.lan_local_last_seq = highest;
        self publish("lan_ui_status", "Repite la ultima accion: la cola de controles se lleno.");
        return;
    }
    while (self.lan_local_last_seq < highest)
    {
        self.lan_local_last_seq++;
        parts = strtok(getdvar("lan_local_msg_" + (self.lan_local_last_seq % 32)), "|");
        if (parts.size != 3)
            continue;
        if (int(parts[0]) != self.lan_ui_epoch)
            continue;
        self process_ui_action(parts[1], int(parts[2]));
    }
}

request_local_launch(kind, map, mode, loadcfg)
{
    self publish("lan_ui_launch_cfg", loadcfg);
    self publish("lan_ui_launch_kind", kind);
    self publish("lan_ui_launch_map", map);
    self publish("lan_ui_launch_mode", mode);
    serial = getdvarint("lan_ui_launch_serial") + 1;
    self publish("lan_ui_launch_serial", serial);
    logprint("[LAN_ADMIN] local console launch requested serial=" + serial + "\n");
}
