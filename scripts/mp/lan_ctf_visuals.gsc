init()
{
    if (getdvar("mapname") == "mp_vlobby_room" || getdvar("mapname") == "mp_garena" || getdvar("g_gametype") != "ctf")
        return;
    if (isdefined(level.lan_ctf_visuals_started))
        return;
    level.lan_ctf_visuals_started = true;
    precacheModel("h1_flag_mp_domination_usmc_blue");
    precacheModel("h1_flag_mp_domination_arab_red");
    thread initialize_flag_visuals();
}

initialize_flag_visuals()
{
    level endon("game_ended");
    ready = false;
    while (!ready)
    {
        if (isdefined(level.teamflags) && isdefined(level.capzones)
            && isdefined(level.teamflags["allies"]) && isdefined(level.teamflags["axis"])
            && isdefined(level.capzones["allies"]) && isdefined(level.capzones["axis"]))
        {
            players = getentarray("player", "classname");
            for (i = 0; i < players.size; i++)
            {
                if (isdefined(players[i].sessionstate) && players[i].sessionstate == "playing")
                {
                    ready = true;
                    break;
                }
            }
        }
        wait 0.1;
    }
    wait 0.5;
    configure_flag("allies", "h1_flag_mp_domination_usmc_blue");
    configure_flag("axis", "h1_flag_mp_domination_arab_red");
    logprint("[LAN_CTF] visible ground flags installed map=" + getdvar("mapname") + "\n");
}

configure_flag(team, model)
{
    flag = level.teamflags[team];
    if (isdefined(flag.lan_ctf_flag_model))
        return;
    flag.lan_ctf_flag_model = model;
    flag.lan_ctf_native_onreset = flag.onreset;
    flag.lan_ctf_native_ondrop = flag.ondrop;
    flag.onreset = ::on_flag_reset;
    flag.ondrop = ::on_flag_drop;
    flag thread show_ground_flag();
    // Refresh the existing native capture marker once a client is active.
    level.capzones[team] maps\mp\gametypes\_gameobjects::setvisibleteam("any");
    level.capzones[team] thread maps\mp\gametypes\ctf::capturezoneeffects();
}

on_flag_reset()
{
    if (isdefined(self.lan_ctf_native_onreset))
        self [[self.lan_ctf_native_onreset]]();
    self thread show_ground_flag();
}

on_flag_drop(player)
{
    if (isdefined(self.lan_ctf_native_ondrop))
        self [[self.lan_ctf_native_ondrop]](player);
    self thread show_ground_flag();
}

show_ground_flag()
{
    level endon("game_ended");
    wait 0.1;
    if (!isdefined(self.visuals) || !isdefined(self.visuals[0]) || isdefined(self.carrier))
        return;
    // The native mode uses invisible tag_origin models and FX for flags.
    // Use a native flag model on the actual carry-object visual instead.
    maps\mp\gametypes\ctf::flageffectsstop();
    self.visuals[0] setmodel(self.lan_ctf_flag_model);
    self.visuals[0] notsolid();
    self.visuals[0] show();
}
