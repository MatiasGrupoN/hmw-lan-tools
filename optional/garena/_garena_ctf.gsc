main()
{
    if (isdefined(level.garena_ctf_visuals_started))
        return;
    level.garena_ctf_visuals_started = true;
    precacheModel("h1_flag_mp_domination_usmc_blue");
    precacheModel("h1_flag_mp_domination_arab_red");
    thread diagnose_ctf();
    thread initialize_flag_visuals();
}

// Record native initialization without creating or moving any objectives.
diagnose_ctf()
{
    level endon("game_ended");
    wait 3;
    logprint("[GARENA_CTF] mode=" + getdvar("g_gametype") + " matchrules=" + isusingmatchrulesdata() + "\n");
    if (isdefined(game["attackers"]))
        logprint("[GARENA_CTF] attackers=" + game["attackers"] + " defenders=" + game["defenders"] + "\n");
    diagnose_team("allies");
    diagnose_team("axis");
    wait 12;
    diagnose_team("allies");
    diagnose_team("axis");
    iprintln("CTF: diagnostico guardado");
}

diagnose_team(team)
{
    markers = getentarray("ctf_flag_" + team, "targetname");
    zones = getentarray("ctf_zone_" + team, "targetname");
    flag_ready = false;
    zone_ready = false;
    if (isdefined(level.teamflags))
        flag_ready = isdefined(level.teamflags[team]);
    if (isdefined(level.capzones))
        zone_ready = isdefined(level.capzones[team]);
    logprint("[GARENA_CTF] " + team + " markers=" + markers.size + " zones=" + zones.size + " flag=" + flag_ready + " capzone=" + zone_ready + "\n");
    if (markers.size > 0)
        logprint("[GARENA_CTF] " + team + " marker_origin=" + markers[0].origin + "\n");
    if (flag_ready)
        logprint("[GARENA_CTF] " + team + " flag_origin=" + level.teamflags[team].origin + " visuals=" + level.teamflags[team].visuals.size + "\n");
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
}

configure_flag(team, model)
{
    flag = level.teamflags[team];
    flag.garena_flag_model = model;
    flag.garena_native_onreset = flag.onreset;
    flag.garena_native_ondrop = flag.ondrop;
    flag.onreset = ::on_flag_reset;
    flag.ondrop = ::on_flag_drop;
    flag thread show_ground_flag();
    // Refresh the existing native capture marker once a client is active.
    level.capzones[team] maps\mp\gametypes\_gameobjects::setvisibleteam("any");
    level.capzones[team] thread maps\mp\gametypes\ctf::capturezoneeffects();
}

on_flag_reset()
{
    self [[self.garena_native_onreset]]();
    self thread show_ground_flag();
}

on_flag_drop(player)
{
    self [[self.garena_native_ondrop]](player);
    self thread show_ground_flag();
}

show_ground_flag()
{
    level endon("game_ended");
    wait 0.1;
    if (isdefined(self.carrier))
        return;
    // The native mode uses invisible tag_origin models and FX for flags.
    // Use a native flag model on the actual carry-object visual instead.
    maps\mp\gametypes\ctf::flageffectsstop();
    self.visuals[0] setmodel(self.garena_flag_model);
    self.visuals[0] notsolid();
    self.visuals[0] show();
}
