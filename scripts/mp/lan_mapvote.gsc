// LAN end-of-match voting; clients submit only validated numeric choices.
init()
{
    if (getdvar("mapname") == "mp_vlobby_room" || isdefined(level.lan_vote_installed))
        return;
    level.lan_vote_installed = true;
    replacefunc(scripts\mp\mapvote::start, ::native_vote_entry);
    level thread install_endwait();
    level thread register_voters();
}

native_vote_entry()
{
    if (vote_allowed(false))
        run_vote();
}

install_endwait()
{
    wait 1;
    if (isdefined(level.endgamewaitfunc))
        level.lan_vote_previous_endwait = level.endgamewaitfunc;
    level.endgamewaitfunc = ::endwait;
}

endwait(force, notifies, extra, winner)
{
    if (getdvarint("lan_vote_enable"))
        run_vote();
    if (isdefined(level.lan_vote_previous_endwait))
        [[level.lan_vote_previous_endwait]](force, notifies, extra, winner);
    else
        wait 4;
}

exit_requested()
{
    return isdefined(level.lan_vote_exit_requested) && level.lan_vote_exit_requested;
}

vote_allowed(force)
{
    return getdvarint("lan_vote_enable") && (!isdefined(force) || !force) && !exit_requested();
}

request_exit()
{
    // Ending the local host's private game is an exit, not another round.
    if (getdvarint("dedicated") || !self ishost())
        return;
    level.lan_vote_exit_requested = true;
    level.lan_vote_active = false;
    publish_all("lan_vote_open", 0);
    logprint("[LAN_VOTE] host requested normal exit; voting suppressed\n");
}

valid_mode(mode)
{
    return issubstr(" war ctf dm dom conf sd sab koth hp gun gtnw dz ", " " + mode + " ");
}

valid_map(map)
{
    if (map.size < 4 || map.size > 60 || getsubstr(map, 0, 3) != "mp_")
        return false;
    for (i = 0; i < map.size; i++)
        if (!issubstr("abcdefghijklmnopqrstuvwxyz0123456789_", getsubstr(map, i, i + 1)))
            return false;
    return true;
}

// Each entry keeps its configured mode. The cursor advances only on fallback.
parse_rotation(value)
{
    entries = [];
    words = strtok(value, " ");
    mode = "ctf";
    for (i = 0; i < words.size; i++)
    {
        if (words[i] == "gametype" && i + 1 < words.size)
        {
            i++;
            if (valid_mode(words[i]))
                mode = words[i];
        }
        else if (words[i] == "map" && i + 1 < words.size)
        {
            i++;
            if (valid_map(words[i]))
            {
                entry = spawnstruct();
                entry.map = words[i];
                entry.mode = mode;
                entry.remaining = "gametype " + mode + " ";
                for (j = i + 1; j < words.size; j++)
                    entry.remaining += words[j] + " ";
                entries[entries.size] = entry;
            }
        }
    }
    return entries;
}

build_catalog()
{
    rotation = parse_rotation(getdvar("sv_maprotation"));
    level.lan_vote_maps = [];
    level.lan_vote_modes = ["ctf"];
    catalogchars = 0;
    foreach (entry in rotation)
    {
        if (!contains(level.lan_vote_maps, entry.map) && level.lan_vote_maps.size < 64 && catalogchars + entry.map.size + 1 <= 1400)
        {
            level.lan_vote_maps[level.lan_vote_maps.size] = entry.map;
            catalogchars += entry.map.size + 1;
        }
        if (!contains(level.lan_vote_modes, entry.mode))
            level.lan_vote_modes[level.lan_vote_modes.size] = entry.mode;
    }
    return rotation;
}

contains(values, value)
{
    foreach (item in values)
        if (item == value)
            return true;
    return false;
}

fallback(rotation)
{
    current = parse_rotation(getdvar("sv_maprotationcurrent"));
    if (current.size)
        return current[0];
    return rotation[0];
}

publish(player, name, value)
{
    if (!getdvarint("dedicated") && player ishost())
        setdvar(name, value);
    player setclientdvar(name, value);
}

publish_all(name, value)
{
    foreach (player in getentarray("player", "classname"))
        if (!isbot(player) && !istestclient(player))
            publish(player, name, value);
}

register_voters()
{
    for (;;)
    {
        foreach (player in getentarray("player", "classname"))
        {
            if (!isbot(player) && !istestclient(player) && !isdefined(player.lan_vote_registered))
            {
                player.lan_vote_registered = true;
                player.lan_vote_choice = -1;
                player.lan_vote_last_seq = getdvarint("lan_vote_local_seq");
                player thread listen_votes();
                player thread listen_local_votes();
                if (isdefined(level.lan_vote_active) && level.lan_vote_active)
                    send_context(player);
                else
                    publish(player, "lan_vote_open", 0);
            }
        }
        wait 0.25;
    }
}

listen_votes()
{
    self endon("disconnect");
    for (;;)
    {
        self waittill("luinotifyserver", action, value);
        if (action == "end_game")
        {
            self request_exit();
            continue;
        }
        if (action == "lan_vote" && isdefined(value))
            self accept_vote(int(value));
    }
}

listen_local_votes()
{
    self endon("disconnect");
    for (;;)
    {
        wait 0.05;
        if (getdvarint("dedicated") || !self ishost())
            continue;
        highest = getdvarint("lan_vote_local_seq");
        if (highest < self.lan_vote_last_seq || highest - self.lan_vote_last_seq > 32)
            self.lan_vote_last_seq = highest;
        while (self.lan_vote_last_seq < highest)
        {
            self.lan_vote_last_seq++;
            self accept_vote(getdvarint("lan_vote_local_" + (self.lan_vote_last_seq % 32)));
        }
    }
}

accept_vote(packet)
{
    if (!isdefined(level.lan_vote_active) || !level.lan_vote_active || isbot(self) || istestclient(self))
        return;
    session = int(packet / 4096);
    choice = packet % 4096;
    mapindex = int(choice / 32);
    modeindex = choice % 32;
    if (session != level.lan_vote_session || mapindex >= level.lan_vote_maps.size || modeindex >= level.lan_vote_modes.size || packet < 0)
        return;
    self.lan_vote_choice = choice;
    publish(self, "lan_vote_selection", choice);
    logprint("[LAN_VOTE] accepted slot=" + self getentitynumber() + " choice=" + choice + "\n");
}

send_context(player)
{
    chunk = "";
    part = 0;
    foreach (map in level.lan_vote_maps)
    {
        if (chunk.size + map.size + 1 > 200)
        {
            publish(player, "lan_vote_maps_" + part, chunk);
            part++;
            chunk = "";
        }
        chunk += map + " ";
    }
    publish(player, "lan_vote_maps_" + part, chunk);
    part++;
    while (part < 8)
    {
        publish(player, "lan_vote_maps_" + part, "");
        part++;
    }
    modes = "";
    foreach (mode in level.lan_vote_modes)
        modes += mode + " ";
    publish(player, "lan_vote_modes", modes);
    publish(player, "lan_vote_fallback", level.lan_vote_fallback.map + " / " + level.lan_vote_fallback.mode);
    publish(player, "lan_vote_selection", -1);
    publish(player, "lan_vote_session", level.lan_vote_session);
    publish(player, "lan_vote_seconds", level.lan_vote_seconds);
    publish(player, "lan_vote_open", 1);
    player setclientomnvar("ui_toggle_final_scoreboard", 0);
}

collect_votes()
{
    counts = [];
    total = 0;
    humans = 0;
    foreach (player in getentarray("player", "classname"))
    {
        if (isbot(player) || istestclient(player))
            continue;
        humans++;
        if (!isdefined(player.lan_vote_choice) || player.lan_vote_choice < 0)
            continue;
        key = "" + player.lan_vote_choice;
        if (!isdefined(counts[key]))
            counts[key] = 0;
        counts[key]++;
        total++;
    }
    result = spawnstruct();
    result.total = total;
    result.humans = humans;
    result.winner = -1;
    result.best = 0;
    // Ascending order makes ties deterministic, preferring CTF on the same map.
    for (m = 0; m < level.lan_vote_maps.size; m++)
    {
        for (g = 0; g < level.lan_vote_modes.size; g++)
        {
            choice = m * 32 + g;
            key = "" + choice;
            if (isdefined(counts[key]) && counts[key] > result.best)
            {
                result.best = counts[key];
                result.winner = choice;
            }
        }
    }
    return result;
}

run_vote()
{
    if (!vote_allowed(false))
        return;
    if (isdefined(level.lan_vote_completed))
        return;
    level.lan_vote_completed = true;
    rotation = build_catalog();
    if (!rotation.size)
    {
        logprint("[LAN_VOTE] no valid rotation; voting skipped\n");
        return;
    }
    level.lan_vote_fallback = fallback(rotation);
    level.lan_vote_seconds = getdvarint("lan_vote_time");
    if (level.lan_vote_seconds < 10 || level.lan_vote_seconds > 60)
        level.lan_vote_seconds = 20;
    session = (getdvarint("lan_vote_serial") % 100000) + 1;
    setdvar("lan_vote_serial", session);
    level.lan_vote_session = session;
    level.lan_vote_active = true;
    level.lan_admin_reloading = true;
    foreach (player in getentarray("player", "classname"))
    {
        if (!isbot(player) && !istestclient(player))
        {
            player.lan_vote_choice = -1;
            send_context(player);
        }
    }
    for (seconds = level.lan_vote_seconds; seconds > 0; seconds--)
    {
        if (exit_requested())
        {
            level.lan_vote_active = false;
            publish_all("lan_vote_open", 0);
            return;
        }
        result = collect_votes();
        publish_all("lan_vote_seconds", seconds);
        publish_all("lan_vote_count", result.total + "/" + result.humans);
        leading = "Sin votos: sigue la rotacion";
        if (result.winner >= 0)
            leading = level.lan_vote_maps[int(result.winner / 32)] + " / " + level.lan_vote_modes[result.winner % 32] + " (" + result.best + " votos)";
        publish_all("lan_vote_leading", leading);
        wait 1;
    }
    if (exit_requested())
    {
        level.lan_vote_active = false;
        publish_all("lan_vote_open", 0);
        return;
    }
    result = collect_votes();
    level.lan_vote_active = false;
    publish_all("lan_vote_open", 0);
    next = level.lan_vote_fallback;
    if (result.winner >= 0)
    {
        next = spawnstruct();
        next.map = level.lan_vote_maps[int(result.winner / 32)];
        next.mode = level.lan_vote_modes[result.winner % 32];
    }
    else
        setdvar("sv_maprotationcurrent", next.remaining);
    logprint("[LAN_VOTE] next=" + next.map + " mode=" + next.mode + " votes=" + result.total + "\n");
    setdvar("ui_gametype", next.mode);
    setdvar("g_gametype", next.mode);
    host = undefined;
    foreach (player in getentarray("player", "classname"))
        if (!isbot(player) && !istestclient(player) && player ishost())
            host = player;
    if (!getdvarint("dedicated") && isdefined(host))
    {
        publish(host, "lan_ui_launch_kind", "load");
        publish(host, "lan_ui_launch_map", next.map);
        publish(host, "lan_ui_launch_mode", next.mode);
        publish(host, "lan_ui_launch_cfg", 0);
        publish(host, "lan_ui_launch_serial", getdvarint("lan_ui_launch_serial") + 1);
    }
    else
    {
        wait 0.5;
        executecommand("map " + next.map + "\n");
    }
    // Keep the normal exit path from overriding the voted map/rotation cursor.
    for (;;)
        wait 1;
}
