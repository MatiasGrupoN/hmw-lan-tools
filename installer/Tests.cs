using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace HmwLanInstaller
{
    internal static class Tests
    {
        static int checks;
        static void Assert(bool value, string message) { if (!value) throw new Exception(message); checks++; }
        static void Refuses(Action action, string label)
        {
            bool refused = false;
            try { action(); } catch { refused = true; }
            Assert(refused, label);
        }
        static string MakeGame(string root, Package package)
        {
            Directory.CreateDirectory(root); Directory.CreateDirectory(Path.Combine(root, "hmw-mod/zone"));
            File.WriteAllText(Path.Combine(root, "hmw-mod.exe"), "fixture only; never executable");
            File.WriteAllText(Path.Combine(root, "hmw-mod/zone/hmw_files.ff"), "fixture core");
            File.WriteAllText(Path.Combine(root, "hmw-mod/zone/hmw_pre_gfx.ff"), "fixture original boot");
            package.CoreHash = Core.HashFile(Path.Combine(root, "hmw-mod/zone/hmw_files.ff"));
            package.AcceptedBoot.Add(Core.HashFile(Path.Combine(root, "hmw-mod/zone/hmw_pre_gfx.ff")));
            return root;
        }
        static void CheckLayout(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                Assert(child.Left >= 0 && child.Top >= 0 && child.Right <= parent.ClientSize.Width && child.Bottom <= parent.ClientSize.Height, "Control clipped: " + child.Text);
                CheckLayout(child);
            }
        }
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--check-game")
            {
                try
                {
                    Package actual = Package.Load();
                    string game = Core.GameRoot(args[1]); Core.Validate(game, actual);
                    List<Change> plan = Core.Plan(game, actual, new Options());
                    Console.WriteLine("PASS: actual game matches compatibility fingerprints; " + plan.Count + " planned changes, no files written.");
                    foreach (Change change in plan) Console.WriteLine(change.Relative);
                    return 0;
                }
                catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
            }
            string output = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-results", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(output);
            try
            {
                Package package = Package.Load();
                Assert(package.Files.Count == 7, "Payload missing files");
                Assert(Encoding.UTF8.GetString(package.Files["admin"]).Contains("default_dvar(\"lan_admin_guids\", \"\")"), "Personal administrator embedded");
                Assert(!Encoding.UTF8.GetString(package.Files["config"]).Split('\n').Any(line => line.TrimStart().StartsWith("set rcon_password ", StringComparison.OrdinalIgnoreCase)), "Private config embedded");
                string host = MakeGame(Path.Combine(output, "host"), package);
                Directory.CreateDirectory(Path.Combine(host, "players2"));
                string originalConfig = "set rcon_password \"test-only-local-value\"\r\nset sv_maprotation \"gametype dom map mp_bog\"\r\nset lan_bots_quota \"5\"\r\nset lan_vote_enable \"0\" // keep this comment\r\n";
                byte[] originalKeys = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes("bind W \"+forward\"\r\nbind \"F12\" \"old-command\"\r\n// acción\r\n")).ToArray();
                File.WriteAllText(Path.Combine(host, "server.cfg"), originalConfig, new UTF8Encoding(false));
                File.WriteAllBytes(Path.Combine(host, "players2/keys_mp.cfg"), originalKeys);
                string legacyPath = Path.Combine(host, "zone/scripts/mp/spawbot.gsc");
                Directory.CreateDirectory(Path.GetDirectoryName(legacyPath));
                string originalLegacy = "init() { serverBotFill(); } serverBotFill() { spawnBots(11); }";
                File.WriteAllText(legacyPath, originalLegacy);
                Core.Install(host, package, new Options(), null, null);
                Assert(File.ReadAllText(legacyPath).Contains("HMW_LAN_TOOLS_LEGACY_BOTS_DISABLED"), "Legacy bot filler remained active");
                Assert(File.Exists(Path.Combine(host, "hmw-mod/zone/user_scripts/mp/lan_admin.gsc")), "Dedicated scripts absent");
                string config = File.ReadAllText(Path.Combine(host, "server.cfg"));
                Assert(config.Contains("test-only-local-value"), "Existing credential lost");
                Assert(config.Contains("gametype dom map mp_bog"), "Rotation overwritten");
                Assert(config.Contains("lan_bots_quota \"5\""), "Bot preferences overwritten");
                Assert(config.Contains("lan_vote_enable \"1\" // keep this comment"), "Voting setting not merged");
                Assert(File.ReadAllText(Path.Combine(host, "players2/keys_mp.cfg")).Contains("bind W \"+forward\""), "Other binding lost");
                Assert(File.ReadAllText(Path.Combine(host, "players2/keys_mp.cfg")).Contains("toggle lan_admin_request"), "F12 missing");
                Assert(File.ReadAllBytes(Path.Combine(host, "players2/keys_mp.cfg"))[0] == 239, "Text encoding BOM changed");
                Assert(File.Exists(Path.Combine(host, "hmw-mod/user_scripts/mp/lan_mapvote.gsc")), "Server script absent");
                Assert(Core.Plan(host, package, new Options()).Count == 0, "Repeated install should be idempotent");
                string manifest = Core.LatestBackup(host), boot = Path.Combine(host, "hmw-mod/zone/hmw_pre_gfx.ff");
                byte[] goodConfig = File.ReadAllBytes(Path.Combine(host, "server.cfg"));
                File.AppendAllText(Path.Combine(host, "server.cfg"), "// changed after installing\r\n");
                string bootHash = Core.HashFile(boot);
                Refuses(delegate { Core.Restore(host, manifest); }, "Restore overwrote later edits");
                Assert(Core.HashFile(boot) == bootHash, "Restore partially changed UI before rejecting edits");
                File.WriteAllBytes(Path.Combine(host, "server.cfg"), goodConfig);
                Core.Restore(host, manifest);
                Assert(File.ReadAllText(Path.Combine(host, "server.cfg")) == originalConfig, "Config restore not exact");
                Assert(File.ReadAllBytes(Path.Combine(host, "players2/keys_mp.cfg")).SequenceEqual(originalKeys), "Bindings restore not exact");
                Assert(File.ReadAllText(boot) == "fixture original boot", "UI restore not exact");
                Assert(!File.Exists(Path.Combine(host, "hmw-mod/user_scripts/mp/lan_mapvote.gsc")), "New script not removed on restore");
                Assert(File.ReadAllText(legacyPath) == originalLegacy, "Legacy bot script restore not exact");
                Assert(!File.Exists(Path.Combine(host, "hmw-mod/zone/user_scripts/mp/lan_admin.gsc")), "Dedicated scripts left after restore");
                Refuses(delegate { Core.LatestBackup(host); }, "Restored backup still considered installed");

                string rollback = MakeGame(Path.Combine(output, "rollback"), package);
                Refuses(delegate { Core.Install(rollback, package, new Options(), null, delegate(int i) { if (i == 2) throw new IOException("Injected disk error"); }); }, "Injected error ignored");
                Assert(File.ReadAllText(Path.Combine(rollback, "hmw-mod/zone/hmw_pre_gfx.ff")) == "fixture original boot", "Failed install did not roll back UI");
                Assert(!File.Exists(Path.Combine(rollback, "hmw-mod/user_scripts/mp/lan_admin.gsc")), "Failed install left script");

                string client = MakeGame(Path.Combine(output, "client"), package);
                Core.Install(client, package, new Options { Host = false }, null, null);
                Assert(!File.Exists(Path.Combine(client, "server.cfg")), "Client received server config");
                Assert(!Directory.Exists(Path.Combine(client, "hmw-mod/user_scripts")), "Client received server scripts");
                Assert(!Directory.Exists(Path.Combine(client, "players2")), "Client bindings changed");
                Core.Restore(client, Core.LatestBackup(client));

                string fresh = MakeGame(Path.Combine(output, "fresh"), package);
                Core.Install(fresh, package, new Options(), null, null);
                string rotation = File.ReadAllLines(Path.Combine(fresh, "server.cfg")).Single(l => l.StartsWith("set sv_maprotation "));
                Assert(rotation.Contains("mp_convoy") && !rotation.Contains("mp_garena"), "Fresh install requires missing Garena");
                string freshManifest = Core.LatestBackup(fresh), savedBoot = Path.Combine(Path.GetDirectoryName(freshManifest), "hmw-mod/zone/hmw_pre_gfx.ff");
                File.WriteAllText(savedBoot, "corrupted backup");
                Refuses(delegate { Core.Restore(fresh, freshManifest); }, "Corrupt backup accepted");

                string incompatible = MakeGame(Path.Combine(output, "incompatible"), package);
                File.WriteAllText(Path.Combine(incompatible, "hmw-mod/zone/hmw_files.ff"), "different version");
                Refuses(delegate { Core.Install(incompatible, package, new Options(), null, null); }, "Wrong HMW version accepted");
                Assert(!Directory.Exists(Path.Combine(incompatible, "hmw-lan-backups")), "Wrong version changed files");
                Refuses(delegate { Core.Within(host, "../escape.txt"); }, "Path traversal accepted");
                Assert(Core.SetDvar("set lan_bots_quota 4\n", "lan_bots_quota", "8", true).Contains("quota 4"), "Unquoted setting not preserved");

                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                using (MainForm form = new MainForm(Package.Load()))
                {
                    form.Opacity = 0; form.ShowInTaskbar = false; form.Show(); Application.DoEvents(); form.PerformLayout(); CheckLayout(form);
                    using (Bitmap bitmap = new Bitmap(form.Width, form.Height))
                    { form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size)); bitmap.Save(Path.Combine(output, "installer-preview.png")); }
                }
                File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last-test-results.txt"), output);
                Console.WriteLine("PASS: " + checks + " checks: payload, host/client install, config/bind preservation, repeat install, backups, exact restore, rollback, incompatible version, corrupted backup, changed-file guard and path validation.");
                Console.WriteLine("Results: " + output); return 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); return 1; }
        }
    }
}
