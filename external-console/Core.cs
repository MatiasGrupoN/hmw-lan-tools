using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace HmwConsole
{
    public class Server
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "Servidor LAN", Host = "127.0.0.1", ProtectedPassword = "";
        public int Port = 27016;
        [XmlIgnore] public string Password = "";
        public override string ToString() { return Name; }
        public void Validate()
        {
            if (String.IsNullOrWhiteSpace(Name) || Name.Length > 80) throw new Exception("Escribí un nombre de hasta 80 caracteres.");
            if (String.IsNullOrWhiteSpace(Host) || Host.Any(Char.IsWhiteSpace) || Host.Contains("/") || Host.Length > 253) throw new Exception("IP o nombre de servidor no válido. El puerto va por separado.");
            if (Port < 1 || Port > 65535) throw new Exception("El puerto debe estar entre 1 y 65535.");
        }
    }
    public class Profile
    {
        public string Id = Guid.NewGuid().ToString("N"), Name = "CTF LAN con bots";
        public string Mode = "ctf", Map = "mp_convoy";
        public decimal Minutes = 10;
        public int Score = 3, Rounds = 1, Wins = 1, Respawn = 0, Quota = 8, Minimum = 2, Reserve = 2, VoteSeconds = 20;
        public int FlagReturn = 30, BombTimer = 45, PlantTime = 5, DefuseTime = 5;
        public bool Bots = true, Voting = true, FriendlyFire = false, Killcam = true, Hardcore = false, HalfTime = true, LoadServerCfg = false;
        public string Rotation = "gametype ctf map mp_convoy gametype ctf map mp_bog gametype ctf map mp_pipeline";
        public override string ToString() { return Name; }
        public Profile Clone() { Profile p = (Profile)MemberwiseClone(); p.Id = Guid.NewGuid().ToString("N"); return p; }
        public List<string> Commands()
        {
            if (String.IsNullOrWhiteSpace(Name) || Name.Length > 80) throw new Exception("El perfil necesita un nombre de hasta 80 caracteres.");
            Catalog.Mode(Mode); Catalog.SafeMap(Map);
            if (Minutes < 0 || Minutes > 180 || Score < 0 || Score > 10000 || Rounds < 0 || Rounds > 100 || Wins < 0 || Wins > 100 || Respawn < 0 || Respawn > 120)
                throw new Exception("Revisá los límites de tiempo, puntuación y rondas.");
            if (Quota < 0 || Quota > 64 || Minimum < 0 || Minimum > Quota || Reserve < 1 || Reserve > 32) throw new Exception("Bots: el mínimo no puede superar la cuota; reservá al menos una plaza.");
            if (VoteSeconds < 10 || VoteSeconds > 60 || FlagReturn < 0 || FlagReturn > 300 || BombTimer < 1 || BombTimer > 300 || PlantTime < 1 || PlantTime > 60 || DefuseTime < 1 || DefuseTime > 60)
                throw new Exception("Revisá los tiempos de votación y del modo.");
            string rotation = Catalog.Rotation(Rotation);
            List<string> c = new List<string>();
            Action<string, object> add = (key, value) => c.Add("set " + key + " \"" + Convert.ToString(value, CultureInfo.InvariantCulture) + "\"");
            string prefix = "scr_" + Mode + "_";
            add(prefix + "timelimit", Minutes); add(prefix + "scorelimit", Score); add(prefix + "roundlimit", Rounds); add(prefix + "winlimit", Wins); add(prefix + "playerrespawndelay", Respawn);
            add("scr_team_fftype", FriendlyFire ? 1 : 0); add("scr_game_allowkillcam", Killcam ? 1 : 0); add("scr_hardcore", Hardcore ? 1 : 0);
            add("lan_bots_enable", Bots ? 1 : 0); add("lan_bots_quota", Quota); add("lan_bots_minimum", Minimum); add("lan_bots_reserve", Reserve);
            add("enableBotScript", 0); add("lan_vote_enable", Voting ? 1 : 0); add("lan_vote_time", VoteSeconds); add("sv_maprotation", rotation);
            if (Mode == "ctf") { add("scr_ctf_returntime", FlagReturn); add("scr_ctf_halftime", HalfTime ? 1 : 0); }
            if (Mode == "sd") { add("scr_sd_bombtimer", BombTimer); add("scr_sd_planttime", PlantTime); add("scr_sd_defusetime", DefuseTime); }
            add("ui_gametype", Mode); add("g_gametype", Mode);
            return c;
        }
        public string Cfg()
        {
            List<string> commands = Commands();
            return "// HMW LAN Console 0.1.1-preview\r\n// Perfil: " + Regex.Replace(Name, "[\\r\\n]", " ") + "\r\n// Sin claves ni datos de conexión. Ejecutar en el servidor.\r\n" +
                (LoadServerCfg ? "exec server.cfg\r\n" : "") + String.Join("\r\n", commands) + "\r\nmap " + Map + "\r\n";
        }
    }
    public class MapImage { public string Map, File; }
    public class SavedData
    {
        public int Format = 1;
        public List<Server> Servers = new List<Server>();
        public List<Profile> Profiles = new List<Profile>();
        public List<MapImage> Images = new List<MapImage>();
    }
    public static class Catalog
    {
        public static readonly string[] Modes = { "ctf", "war", "dm", "dom", "sd", "conf", "sab", "koth", "hp", "gun" };
        public static readonly string[] ModeNames = { "Capturar la Bandera", "Duelo por equipos", "Todos contra todos", "Dominación", "Buscar y destruir", "Baja confirmada", "Sabotaje", "Cuartel general", "Punto caliente", "Juego de armas" };
        public static readonly string[] Maps = { "mp_garena", "mp_convoy", "mp_bog", "mp_pipeline", "mp_crash", "mp_backlot", "mp_bloc", "mp_countdown", "mp_crossfire", "mp_citystreets", "mp_farm", "mp_overgrown", "mp_shipment", "mp_showdown", "mp_strike", "mp_vacant", "mp_cargoship", "mp_crash_snow", "mp_dome", "mp_terminal", "mp_highrise", "mp_rust", "mp_afghan", "mp_favela", "mp_brecourt", "mp_checkpoint", "mp_derail", "mp_estate", "mp_invasion", "mp_quarry", "mp_rundown", "mp_boneyard", "mp_nightshift", "mp_subbase", "mp_underpass" };
        public static string MapName(string map)
        {
            string[] ids = { "mp_garena", "mp_convoy", "mp_citystreets", "mp_farm", "mp_cargoship", "mp_brecourt", "mp_checkpoint", "mp_boneyard" };
            string[] names = { "Garena (NoBots)", "Ambush", "District", "Downpour", "Wet Work", "Wasteland", "Karachi", "Scrapyard" };
            int i = Array.IndexOf(ids, map); if (i >= 0) return names[i];
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase((map ?? "Sin mapa").Replace("mp_", "").Replace('_', ' '));
        }
        public static string ModeName(string mode) { int i = Array.IndexOf(Modes, mode); return i >= 0 ? ModeNames[i] : mode; }
        public static string AutomaticImage(string map, string applicationDirectory)
        {
            if (map == null || !Regex.IsMatch(map, @"\Amp_[a-z0-9_]{1,55}\z")) return null;
            foreach (string folder in new[] { Path.Combine(Store.Folder, "MapImages"), Path.Combine(applicationDirectory, "MapImages") })
                foreach (string extension in new[] { ".jpg", ".png", ".jpeg", ".bmp" })
                {
                    string file = Path.Combine(folder, map + extension);
                    if (File.Exists(file)) return file;
                }
            return null;
        }
        public static void Mode(string mode) { if (!Modes.Contains(mode)) throw new Exception("Modo no reconocido."); }
        public static void SafeMap(string map) { if (map == null || !Regex.IsMatch(map, @"\Amp_[a-z0-9_]{1,55}\z")) throw new Exception("Usá un identificador de mapa como mp_crash."); }
        public static string Rotation(string raw)
        {
            string[] t = Regex.Split((raw ?? "").Trim(), @"\s+");
            if (t.Length < 4 || t.Length > 160 || t.Length % 4 != 0) throw new Exception("Rotación: repetí gametype ctf map mp_crash, una o más veces.");
            for (int i = 0; i < t.Length; i += 4) { if (t[i] != "gametype" || t[i + 2] != "map") throw new Exception("Formato de rotación no válido."); Mode(t[i + 1]); SafeMap(t[i + 3]); }
            string r = String.Join(" ", t); if (Encoding.UTF8.GetByteCount(r) > 900) throw new Exception("La rotación es demasiado larga para esta versión."); return r;
        }
    }
    public static class Store
    {
        public static string Folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
        public static string FilePath { get { return Path.Combine(Folder, "console.xml"); } }
        public static string Protect(string password) { return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(password), null, DataProtectionScope.CurrentUser)); }
        public static string Unprotect(string password) { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(password), null, DataProtectionScope.CurrentUser)); }
        public static SavedData Load()
        {
            if (!File.Exists(FilePath))
            {
                SavedData d = new SavedData(); d.Servers.Add(new Server()); d.Profiles.Add(new Profile());
                d.Profiles.Add(new Profile { Name = "CTF competitivo", Bots = false, FriendlyFire = true, Score = 5, Minutes = 15 });
                d.Profiles.Add(new Profile { Name = "Duelo casual", Mode = "war", Score = 100, Minutes = 15 }); return d;
            }
            SavedData data;
            var settings = new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit, MaxCharactersInDocument = 2 * 1024 * 1024 };
            using (var reader = System.Xml.XmlReader.Create(FilePath, settings)) data = (SavedData)new XmlSerializer(typeof(SavedData)).Deserialize(reader);
            if (data.Format != 1) throw new Exception("Formato de datos desconocido. Conservá tu respaldo.");
            foreach (Server s in data.Servers) { try { s.Password = String.IsNullOrEmpty(s.ProtectedPassword) ? "" : Unprotect(s.ProtectedPassword); } catch (CryptographicException) { s.Password = ""; } }
            return data;
        }
        public static void Save(SavedData data)
        {
            Directory.CreateDirectory(Folder); string temp = FilePath + ".tmp";
            using (var stream = File.Create(temp)) new XmlSerializer(typeof(SavedData)).Serialize(stream, data);
            if (File.Exists(FilePath)) { File.Copy(FilePath, FilePath + ".bak", true); }
            File.Copy(temp, FilePath, true); File.Delete(temp);
        }
        public static string Redact(string text, Server server) { return !String.IsNullOrEmpty(server.Password) ? text.Replace(server.Password, "[clave oculta]") : text; }
    }
    public class Player
    {
        public int Slot, Score; public bool Bot; public string Ping, Guid, Name;
    }
    public class Snapshot
    {
        public string Map = "", Mode = "", Hostname = "", Max = "", Raw = "";
        public List<Player> Players = new List<Player>();
        public static Snapshot Parse(string raw)
        {
            Snapshot s = new Snapshot { Raw = raw };
            Match map = Regex.Match(raw, @"(?im)^\s*map:\s*(\S+)"); if (map.Success) s.Map = map.Groups[1].Value;
            foreach (string line in raw.Split('\n'))
            {
                Match p = Regex.Match(line, @"^\s*(\d+)\s+(-?\d+)\s+(Yes|No)\s+(\d+|CNCT|ZMBI)\s+(\S+)\s+(.+?)\s+(\S+)\s+(\d+)\s*$");
                if (p.Success) s.Players.Add(new Player { Slot = Int32.Parse(p.Groups[1].Value), Score = Int32.Parse(p.Groups[2].Value), Bot = p.Groups[3].Value == "Yes", Ping = p.Groups[4].Value, Guid = p.Groups[5].Value, Name = p.Groups[6].Value.Trim() });
            }
            return s;
        }
        public static string Dvar(string raw, string name)
        {
            Match m = Regex.Match(raw, "(?im)\\\"?" + Regex.Escape(name) + "\\\"?\\s+is:\\s*\\\"([^\\\"]*)\\\"");
            return m.Success ? m.Groups[1].Value : "";
        }
    }
    public static class Rcon
    {
        public static byte[] Packet(string password, string command)
        {
            if (String.IsNullOrEmpty(password) || password.Any(Char.IsWhiteSpace) || password.Contains("\0") || password.Length > 128) throw new Exception("Ingresá una clave RCON sin espacios (limitación del protocolo de HMW).");
            if (String.IsNullOrWhiteSpace(command) || command.Contains("\0") || command.Contains("\r") || command.Contains("\n")) throw new Exception("El comando debe ocupar una sola línea.");
            byte[] body = Encoding.UTF8.GetBytes("rcon " + password + " " + command);
            if (body.Length > 1400) throw new Exception("Comando demasiado largo. Dividilo en varias órdenes.");
            return new byte[] { 255, 255, 255, 255 }.Concat(body).ToArray();
        }
        public static string Decode(byte[] bytes)
        {
            if (bytes.Length < 9 || bytes.Take(4).Any(x => x != 255)) return null;
            string text = Encoding.UTF8.GetString(bytes, 4, bytes.Length - 4).TrimEnd('\0');
            if (!text.StartsWith("print\n") && !text.StartsWith("print ")) return null;
            return Regex.Replace(text.Substring(6), @"\^[0-9]", "");
        }
        public static Task<string> Send(Server server, string command)
        {
            server.Validate(); byte[] packet = Packet(server.Password, command);
            return Task.Run(() =>
            {
                IPAddress ip;
                if (!IPAddress.TryParse(server.Host, out ip)) ip = Dns.GetHostAddresses(server.Host).FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork);
                if (ip == null) throw new Exception("No se pudo resolver el servidor.");
                using (UdpClient client = new UdpClient(ip.AddressFamily))
                {
                    client.Connect(new IPEndPoint(ip, server.Port)); client.Client.ReceiveTimeout = 3000;
                    client.Send(packet, packet.Length); StringBuilder result = new StringBuilder(); bool received = false;
                    DateTime until = DateTime.UtcNow.AddSeconds(5);
                    while (DateTime.UtcNow < until)
                    {
                        try
                        {
                            IPEndPoint remote = null; string text = Decode(client.Receive(ref remote)); if (text == null) continue;
                            received = true; result.Append(text); if (result.Length > 256000) throw new Exception("Respuesta demasiado grande."); client.Client.ReceiveTimeout = 250;
                        }
                        catch (SocketException e) { if (e.SocketErrorCode != SocketError.TimedOut) throw; break; }
                    }
                    if (!received) throw new Exception("Sin respuesta RCON. Revisá IP, puerto UDP, firewall y rcon_password en el dedicado.");
                    string answer = result.ToString();
                    if (answer.IndexOf("invalid rcon password", StringComparison.OrdinalIgnoreCase) >= 0) throw new Exception("El servidor rechazó la contraseña RCON.");
                    return answer;
                }
            });
        }
        public static async Task<Snapshot> Status(Server server)
        {
            string raw = await Send(server, "status"); Snapshot s = Snapshot.Parse(raw);
            if (String.IsNullOrEmpty(s.Map)) throw new Exception("El servidor respondió, pero no informó una partida activa. Revisá la consola.");
            string info = await Send(server, "g_gametype; sv_hostname; sv_maxclients");
            s.Mode = Snapshot.Dvar(info, "g_gametype"); s.Hostname = Snapshot.Dvar(info, "sv_hostname"); s.Max = Snapshot.Dvar(info, "sv_maxclients"); s.Raw += "\r\n" + info; return s;
        }
        public static IEnumerable<string> Batches(IEnumerable<string> commands)
        {
            string batch = "";
            foreach (string c in commands) { if (Encoding.UTF8.GetByteCount(batch + "; " + c) > 1050 && batch.Length > 0) { yield return batch; batch = ""; } batch += (batch.Length > 0 ? "; " : "") + c; }
            if (batch.Length > 0) yield return batch;
        }
    }
}
