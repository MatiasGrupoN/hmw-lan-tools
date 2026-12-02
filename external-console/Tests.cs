using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace HmwConsole
{
    public static class Tests
    {
        static int checks;
        static void Check(bool test, string message) { checks++; if (!test) throw new Exception(message); }
        static void Reject(Action action, string message) { try { action(); } catch { checks++; return; } throw new Exception(message); }
        static byte[] Reply(string body) { return new byte[] {255, 255, 255, 255}.Concat(Encoding.UTF8.GetBytes("print\n" + body)).ToArray(); }
        static readonly string Raw = "map: mp_convoy\nnum score bot ping guid name address qport\n--- ----- --- ---- ---- ---- ------- -----\n 0 125 No 22 abc123 Jugador con espacios 127.0.0.1:27017 1024\n 3 40 Yes 0 bot4 Robot de prueba 0.0.0.0:0 0\n";
        static async Task RunUdp()
        {
            using (UdpClient fake = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
            {
                fake.Client.ReceiveTimeout = 5000;
                int port = ((IPEndPoint)fake.Client.LocalEndPoint).Port;
                Server server = new Server { Host = "127.0.0.1", Port = port, Password = "test-local-only" };
                Task worker = Task.Run(() =>
                {
                    for (int i = 0; i < 5; i++)
                    {
                        IPEndPoint source = null; byte[] req = fake.Receive(ref source);
                        string text = Encoding.UTF8.GetString(req.Skip(4).ToArray());
                        Check(req.Take(4).All(x => x == 255), "Wrong out-of-band prefix");
                        Check(text.StartsWith("rcon test-local-only "), "RCON wire format mismatch");
                        if (i == 0)
                        {
                            Check(text.EndsWith("status"), "Status not requested first");
                            byte[] a = Reply(Raw.Substring(0, 50)), b = Reply(Raw.Substring(50)); fake.Send(a, a.Length, source); fake.Send(b, b.Length, source);
                        }
                        else
                        {
                            string body = i == 1 ? "\"g_gametype\" is: \"ctf\" default: \"war\"\n\"sv_hostname\" is: \"Mi LAN\"\n\"sv_maxclients\" is: \"18\"\n" : i == 2 ? "Invalid rcon password" : i == 3 ? "" : "^2respuesta limpia\n";
                            byte[] reply = Reply(body); fake.Send(reply, reply.Length, source);
                        }
                    }
                });
                Snapshot snapshot = await Rcon.Status(server);
                Check(snapshot.Map == "mp_convoy" && snapshot.Mode == "ctf" && snapshot.Max == "18", "Dashboard dvars not parsed");
                Check(snapshot.Players.Count == 2 && snapshot.Players[0].Name == "Jugador con espacios" && snapshot.Players[1].Bot, "Status table or names not parsed");
                bool denied = false; try { await Rcon.Send(server, "status"); } catch (Exception e) { denied = e.Message.Contains("rechazó"); } Check(denied, "Bad password accepted");
                Check(await Rcon.Send(server, "set lan_vote_enable 1") == "", "Empty acknowledgement mishandled");
                Check((await Rcon.Send(server, "status")).Contains("respuesta limpia"), "Response color not stripped");
                await worker;
            }
        }
        public static int Main(string[] args)
        {
            try
            {
                Check(Encoding.UTF8.GetString(Rcon.Packet("secret", "status").Skip(4).ToArray()) == "rcon secret status", "Protocol packet mismatch");
                Reject(() => Rcon.Packet("two words", "status"), "Space in password accepted");
                Reject(() => Rcon.Packet("secret", "status\nquit"), "Multiline command accepted");
                Check(Rcon.Decode(new byte[] {1,2,3}) == null, "Invalid reply accepted");
                Check(Rcon.Decode(Reply("^1test")) == "test", "Print framing wrong");
                Profile p = new Profile(); Check(p.Commands().Any(x => x == "set scr_ctf_returntime \"30\""), "CTF options missing");
                Check(p.Cfg().EndsWith("map mp_convoy\r\n"), "CFG does not launch selected map");
                p.Map = "mp_crash; quit"; Reject(() => p.Commands(), "Map injection accepted"); p.Map = "mp_convoy";
                p.Rotation = "gametype ctf map mp_crash;quit"; Reject(() => p.Commands(), "Rotation injection accepted"); p.Rotation = "gametype ctf map mp_crash";
                p.Minimum = p.Quota + 1; Reject(() => p.Commands(), "Invalid bot minimum accepted"); p.Minimum = 2;
                p.Mode = "sd"; Check(p.Commands().Any(x => x.StartsWith("set scr_sd_bombtimer ")), "SD options missing");
                Check(!p.Cfg().Contains("rcon_password") && !p.Cfg().Contains("lan_admin_guids"), "Profile exports private settings");
                var batch = Rcon.Batches(Enumerable.Repeat("set x \"1\"", 300)).ToList(); Check(batch.Count > 1 && batch.All(x => Encoding.UTF8.GetByteCount(x) <= 1050), "Command batching exceeds budget");
                Store.Folder = Path.Combine(args[0], "persistence-test-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(Store.Folder);
                Server s = new Server { Password = "private-test-only" }; s.ProtectedPassword = Store.Protect(s.Password);
                SavedData data = new SavedData(); data.Servers.Add(s); data.Profiles.Add(p); Store.Save(data);
                Check(!File.ReadAllText(Store.FilePath).Contains(s.Password), "Password persisted in plaintext");
                Check(Store.Load().Servers[0].Password == s.Password, "Remembered password did not round-trip");
                s.ProtectedPassword = ""; Store.Save(data); Check(Store.Load().Servers[0].Password == "", "Session password was persisted");
                Check(Store.Redact("value=" + s.Password, s) == "value=[clave oculta]", "Password redaction failed");
                Check(File.Exists(Store.FilePath + ".bak"), "Settings backup absent");
                string imageRoot = Path.Combine(args[0], "image-catalog"); Directory.CreateDirectory(Path.Combine(imageRoot, "MapImages"));
                string automatic = Path.Combine(imageRoot, "MapImages/mp_convoy.jpg"); File.WriteAllText(automatic, "fixture");
                Check(Path.GetFullPath(Catalog.AutomaticImage("mp_convoy", imageRoot)) == Path.GetFullPath(automatic), "Automatic map image missing");
                Check(Catalog.AutomaticImage("mp_garena", imageRoot) == null, "Missing map image should have a fallback");
                Check(Catalog.AutomaticImage("../../other", imageRoot) == null, "Map image path traversal accepted");
                Directory.CreateDirectory(Path.Combine(Store.Folder, "MapImages")); string local = Path.Combine(Store.Folder, "MapImages/mp_convoy.png"); File.WriteAllText(local, "local fixture");
                Check(Path.GetFullPath(Catalog.AutomaticImage("mp_convoy", imageRoot)) == Path.GetFullPath(local), "User catalog should override bundled images");
                RunUdp().GetAwaiter().GetResult();
                Console.WriteLine("PASS: " + checks + " checks: UDP framing, multi-packet response, authentication, status parser, CFG safety, batches, encrypted storage and backups."); return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }
    }
}
