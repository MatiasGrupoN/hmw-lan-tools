// LAN quota controller. Human clients are never selected for removal.
init()
{
    if (getdvar("mapname") == "mp_vlobby_room")
        return;
    if (isdefined(level.lan_bots_started))
        return;
    level.lan_bots_started = true;
    level thread maintain_population();
}

maintain_population()
{
    level endon("game_ended");
    wait 5;
    logprint("[LAN_BOTS] quota controller active\n");
    for (;;)
    {
        wait 1;
        if (getdvar("mapname") == "mp_vlobby_room" || (isdefined(level.lan_admin_reloading) && level.lan_admin_reloading))
            continue;
        if (isdefined(level.gametype))
            setdvar("ui_gametype", level.gametype);
        players = getentarray("player", "classname");
        bots = [];
        humans = 0;
        foreach (player in players)
        {
            if (isbot(player) || istestclient(player))
            {
                bots[bots.size] = player;
            }
            else
            {
                humans++;
                if (isdefined(level.gametype) && (!isdefined(player.lan_ui_mode) || player.lan_ui_mode != level.gametype))
                {
                    player setclientdvar("ui_gametype", level.gametype);
                    player.lan_ui_mode = level.gametype;
                }
            }
        }
        maximum = getdvarint("sv_maxclients");
        partymaximum = getdvarint("party_maxplayers");
        if (partymaximum > 0 && partymaximum < maximum)
            maximum = partymaximum;
        if (maximum < 2)
            continue;
        reserve = getdvarint("lan_bots_reserve");
        if (reserve < 1)
            reserve = 1;
        if (reserve >= maximum)
            reserve = maximum - 1;
        room = maximum - humans - reserve;
        if (room < 0)
            room = 0;
        desired = getdvarint("lan_bots_quota") - humans;
        minimum = getdvarint("lan_bots_minimum");
        if (minimum < 0)
            minimum = 0;
        if (desired < minimum)
            desired = minimum;
        if (desired > room)
            desired = room;
        // Garena has no complete navigation graph: never populate it with bots.
        if (getdvar("mapname") == "mp_garena" || !getdvarint("lan_bots_enable"))
            desired = 0;
        summary = humans + " humans, " + bots.size + " bots, target=" + desired;
        if (!isdefined(level.lan_bots_last_summary) || level.lan_bots_last_summary != summary)
        {
            level.lan_bots_last_summary = summary;
            logprint("[LAN_BOTS] " + summary + "\n");
        }
        if (bots.size > desired)
        {
            // Re-check the entity before kicking; never kick a human client.
            bot = bots[bots.size - 1];
            if (isdefined(bot) && (isbot(bot) || istestclient(bot)))
                kick(bot getentitynumber());
        }
        else if (bots.size < desired)
        {
            host = undefined;
            if (!getdvarint("dedicated"))
            {
                foreach (player in players)
                {
                    if (!isbot(player) && !istestclient(player) && player ishost())
                        host = player;
                }
            }
            if (isdefined(host))
            {
                serial = getdvarint("lan_bot_spawn_serial") + 1;
                setdvar("lan_bot_spawn_serial", serial);
                host setclientdvar("lan_bot_spawn_serial", serial);
            }
            else
                executecommand("spawnbot 1\n");
            wait 1.5;
        }
    }
}
