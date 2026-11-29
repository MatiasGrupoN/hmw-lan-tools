using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace HmwLanInstaller
{
    internal sealed class Package
    {
        internal string Version, Label, CoreHash;
        internal HashSet<string> AcceptedBoot = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        internal Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();
        internal static Package Load()
        {
            Package package = new Package();
            XDocument metadata;
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Payload.Manifest"))
            {
                if (stream == null) throw new InvalidDataException("Falta el manifiesto del instalador.");
                metadata = XDocument.Load(stream);
            }
            XElement root = metadata.Root;
            package.Version = (string)root.Attribute("version");
            package.Label = (string)root.Attribute("label");
            package.CoreHash = (string)root.Element("coreSha256");
            foreach (XElement element in root.Elements("acceptedBoot")) package.AcceptedBoot.Add(element.Value);
            foreach (XElement element in root.Elements("file"))
            {
                string name = (string)element.Attribute("name");
                using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Payload." + name))
                {
                    if (stream == null) throw new InvalidDataException("Falta un archivo del paquete: " + name);
                    using (GZipStream zip = new GZipStream(stream, CompressionMode.Decompress))
                    using (MemoryStream output = new MemoryStream())
                    {
                        byte[] buffer = new byte[8192]; int read;
                        while ((read = zip.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (output.Length + read > 32 * 1024 * 1024) throw new InvalidDataException("Archivo demasiado grande.");
                            output.Write(buffer, 0, read);
                        }
                        byte[] bytes = output.ToArray();
                        if (!String.Equals(Core.Hash(bytes), (string)element.Attribute("sha256"), StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("El paquete esta incompleto o dañado: " + name);
                        package.Files.Add(name, bytes);
                    }
                }
            }
            return package;
        }
    }

    internal sealed class Options
    {
        internal bool Host = true, Configure = true, BindKey = true, Voting = true;
    }
    internal sealed class Change
    {
        internal string Relative, BeforeHash, AfterHash;
        internal byte[] Bytes;
        internal bool Existed;
    }
    internal sealed class TextFile
    {
        internal string Text;
        internal Encoding Encoding;
        internal bool Bom;
        internal string Newline { get { return Text.Contains("\r\n") ? "\r\n" : "\n"; } }
        internal static TextFile Read(byte[] bytes)
        {
            TextFile file = new TextFile(); int offset = 0;
            if (bytes.Length >= 3 && bytes[0] == 239 && bytes[1] == 187 && bytes[2] == 191)
            { file.Encoding = new UTF8Encoding(false, true); file.Bom = true; offset = 3; }
            else if (bytes.Length >= 2 && bytes[0] == 255 && bytes[1] == 254)
            { file.Encoding = new UnicodeEncoding(false, false, true); file.Bom = true; offset = 2; }
            else if (bytes.Length >= 2 && bytes[0] == 254 && bytes[1] == 255)
            { file.Encoding = new UnicodeEncoding(true, false, true); file.Bom = true; offset = 2; }
            else file.Encoding = new UTF8Encoding(false, true);
            try { file.Text = file.Encoding.GetString(bytes, offset, bytes.Length - offset); }
            catch (DecoderFallbackException) { file.Encoding = Encoding.Default; file.Bom = false; file.Text = file.Encoding.GetString(bytes); }
            return file;
        }
        internal byte[] GetBytes()
        {
            byte[] body = Encoding.GetBytes(Text);
            if (!Bom) return body;
            byte[] prefix;
            if (Encoding.CodePage == 1200) prefix = new byte[] { 255, 254 };
            else if (Encoding.CodePage == 1201) prefix = new byte[] { 254, 255 };
            else prefix = new byte[] { 239, 187, 191 };
            return prefix.Concat(body).ToArray();
        }
    }

    internal static class Core
    {
        internal static readonly HashSet<string> Allowed = new HashSet<string>(new string[] {
            "hmw-mod/zone/hmw_pre_gfx.ff", "hmw-mod/user_scripts/mp/lan_admin.gsc",
            "hmw-mod/user_scripts/mp/lan_bots.gsc", "hmw-mod/user_scripts/mp/lan_ctf_visuals.gsc",
            "hmw-mod/user_scripts/mp/lan_mapvote.gsc", "server.cfg", "players2/keys_mp.cfg",
            "hmw-mod/zone/user_scripts/mp/lan_admin.gsc", "hmw-mod/zone/user_scripts/mp/lan_bots.gsc",
            "hmw-mod/zone/user_scripts/mp/lan_ctf_visuals.gsc", "hmw-mod/zone/user_scripts/mp/lan_mapvote.gsc",
            "zone/scripts/mp/spawbot.gsc"
        }, StringComparer.OrdinalIgnoreCase);
        internal static string Hash(byte[] bytes)
        { using (SHA256 sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
        internal static string HashFile(string path) { return Hash(File.ReadAllBytes(path)); }
        internal static void CheckRunning()
        {
            foreach (Process process in Process.GetProcessesByName("hmw-mod"))
            { process.Dispose(); throw new InvalidOperationException("Cerrá HMW por completo antes de instalar o restaurar."); }
        }
        internal static string GameRoot(string value)
        {
            if (String.IsNullOrWhiteSpace(value)) throw new InvalidOperationException("Elegí la carpeta donde está instalado el juego.");
            string root = Path.GetFullPath(value);
            if (root.Length > Path.GetPathRoot(root).Length) root = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!Directory.Exists(root) || !File.Exists(Path.Combine(root, "hmw-mod.exe")))
                throw new InvalidOperationException("Esa carpeta no contiene hmw-mod.exe. Elegí la carpeta del juego, no la del lanzador.");
            CheckLinks(root);
            return root;
        }
        internal static void CheckLinks(string value)
        {
            string current = Path.GetFullPath(value);
            while (!String.IsNullOrEmpty(current))
            {
                if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidOperationException("Elegí la ruta física del juego; esta ruta contiene un enlace o una carpeta redirigida.");
                DirectoryInfo parent = Directory.GetParent(current);
                if (parent == null) break;
                current = parent.FullName;
            }
        }
        internal static string Within(string root, string relative)
        {
            if (Path.IsPathRooted(relative) || relative.Contains(":")) throw new InvalidDataException("Ruta no permitida.");
            string full = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
            string prefix = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("La ruta sale de la carpeta elegida.");
            CheckLinks(full); return full;
        }
        internal static void Validate(string root, Package package)
        {
            string core = Within(root, "hmw-mod/zone/hmw_files.ff");
            string boot = Within(root, "hmw-mod/zone/hmw_pre_gfx.ff");
            if (!File.Exists(core) || !String.Equals(HashFile(core), package.CoreHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Esta versión de HMW no coincide con la comprobada por el instalador. No se reemplazó ningún archivo. Se necesita un paquete compatible.");
            if (!File.Exists(boot) || !package.AcceptedBoot.Contains(HashFile(boot)))
                throw new InvalidOperationException("El menú existente no es una base reconocida: puede ser de otra versión o de otro mod. No se reemplazó. Conservá ese archivo y usá un paquete compatible.");
        }
        internal static string SetDvar(string text, string key, string value, bool onlyIfMissing)
        {
            string pattern = "(?im)^([ \\t]*set(?:a|s)?[ \\t]+\"?" + Regex.Escape(key) + "\"?[ \\t]+)(?:\"[^\"\\r\\n]*\"|[^ \\t\\r\\n/]+)([^\\r\\n]*)";
            Regex regex = new Regex(pattern);
            if (regex.IsMatch(text))
            {
                if (onlyIfMissing) return text;
                return regex.Replace(text, delegate(Match match) { return match.Groups[1].Value + "\"" + value + "\"" + match.Groups[2].Value; });
            }
            string nl = text.Contains("\r\n") ? "\r\n" : "\n";
            return text.TrimEnd('\r', '\n') + nl + "set " + key + " \"" + value + "\"" + nl;
        }
        internal static byte[] Config(byte[] original, Package package, Options options)
        {
            TextFile file = TextFile.Read(original ?? package.Files["config"]);
            string text = file.Text;
            string[,] defaults = new string[,] { { "lan_admin_enable", "1" }, { "lan_admin_guids", "" },
                { "lan_bots_enable", "1" }, { "lan_bots_quota", "8" }, { "lan_bots_minimum", "2" },
                { "lan_bots_reserve", "2" }, { "lan_vote_time", "20" } };
            for (int i = 0; i < defaults.GetLength(0); i++) text = SetDvar(text, defaults[i, 0], defaults[i, 1], true);
            text = SetDvar(text, "lan_vote_enable", options.Voting ? "1" : "0", false);
            text = SetDvar(text, "sv_maprotation", "gametype ctf map mp_convoy gametype ctf map mp_bog gametype ctf map mp_pipeline", true);
            file.Text = text; return file.GetBytes();
        }
        internal static byte[] Bind(byte[] original)
        {
            TextFile file = TextFile.Read(original ?? new byte[0]);
            Regex regex = new Regex("(?im)^[ \\t]*bind[ \\t]+\"?F12\"?[ \\t]+[^\\r\\n]*");
            string binding = "bind F12 \"toggle lan_admin_request 0 1\"";
            if (regex.IsMatch(file.Text)) file.Text = regex.Replace(file.Text, binding);
            else file.Text = file.Text.TrimEnd('\r', '\n') + (file.Text.Length > 0 ? file.Newline : "") + binding + file.Newline;
            return file.GetBytes();
        }
        internal static List<Change> Plan(string root, Package package, Options options)
        {
            List<Change> changes = new List<Change>();
            Add(changes, root, "hmw-mod/zone/hmw_pre_gfx.ff", package.Files["boot"]);
            if (options.Host)
            {
                string[] names = { "admin", "bots", "flags", "votes" };
                string[] targets = { "lan_admin", "lan_bots", "lan_ctf_visuals", "lan_mapvote" };
                for (int i = 0; i < names.Length; i++)
                {
                    Add(changes, root, "hmw-mod/user_scripts/mp/" + targets[i] + ".gsc", package.Files[names[i]]);
                    Add(changes, root, "hmw-mod/zone/user_scripts/mp/" + targets[i] + ".gsc", package.Files[names[i]]);
                }
                string legacy = Within(root, "zone/scripts/mp/spawbot.gsc");
                if (File.Exists(legacy))
                {
                    string old = File.ReadAllText(legacy);
                    if (old.Contains("serverBotFill()") && Regex.IsMatch(old, @"spawnBots\s*\(\s*11\s*\)"))
                        Add(changes, root, "zone/scripts/mp/spawbot.gsc", package.Files["legacybots"]);
                }
                if (options.Configure)
                {
                    string config = Within(root, "server.cfg");
                    Add(changes, root, "server.cfg", Config(File.Exists(config) ? File.ReadAllBytes(config) : null, package, options));
                }
                if (options.BindKey)
                {
                    string keys = Within(root, "players2/keys_mp.cfg");
                    Add(changes, root, "players2/keys_mp.cfg", Bind(File.Exists(keys) ? File.ReadAllBytes(keys) : null));
                }
            }
            return changes;
        }
        private static void Add(List<Change> changes, string root, string relative, byte[] bytes)
        {
            if (!Allowed.Contains(relative)) throw new InvalidDataException("Archivo no permitido.");
            string target = Within(root, relative);
            bool exists = File.Exists(target);
            string after = Hash(bytes), before = exists ? HashFile(target) : "";
            if (exists && before == after) return;
            changes.Add(new Change { Relative = relative, Bytes = bytes, Existed = exists, BeforeHash = before, AfterHash = after });
        }
        internal static void AtomicWrite(string target, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            string temp = target + ".hmw-lan-" + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (FileStream stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
                if (File.Exists(target))
                {
                    try { File.Replace(temp, target, null); }
                    catch (UnauthorizedAccessException) { File.Copy(temp, target, true); }
                    catch (PlatformNotSupportedException) { File.Copy(temp, target, true); }
                }
                else File.Move(temp, target);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
        internal static string Install(string input, Package package, Options options, Action<string> progress, Action<int> beforeWrite)
        {
            CheckRunning(); string root = GameRoot(input); Validate(root, package);
            List<Change> changes = Plan(root, package, options);
            if (changes.Count == 0) return "Ya estaba instalada esta versión con las opciones elegidas. No hubo cambios.";
            long required = changes.Sum(c => (long)c.Bytes.Length + (c.Existed ? new FileInfo(Within(root, c.Relative)).Length : 0)) + 4194304;
            if (new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace < required) throw new IOException("No hay espacio suficiente para instalar y guardar el respaldo.");
            string backup = Within(root, "hmw-lan-backups/installer-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(backup);
            XElement manifest = new XElement("installation", new XAttribute("root", root), new XAttribute("version", package.Version), new XAttribute("state", "prepared"));
            foreach (Change change in changes)
            {
                string target = Within(root, change.Relative);
                if (change.Existed)
                {
                    string saved = Within(backup, change.Relative); Directory.CreateDirectory(Path.GetDirectoryName(saved));
                    File.Copy(target, saved, false);
                    if (HashFile(saved) != change.BeforeHash) throw new IOException("No se pudo verificar el respaldo de " + change.Relative);
                }
                manifest.Add(new XElement("file", new XAttribute("path", change.Relative), new XAttribute("existed", change.Existed),
                    new XAttribute("before", change.BeforeHash), new XAttribute("after", change.AfterHash)));
            }
            string manifestPath = Within(backup, "manifest.xml");
            new XDocument(manifest).Save(manifestPath);
            List<Change> written = new List<Change>();
            try
            {
                for (int i = 0; i < changes.Count; i++)
                {
                    Change change = changes[i]; if (beforeWrite != null) beforeWrite(i);
                    string target = Within(root, change.Relative);
                    if (File.Exists(target) != change.Existed || (change.Existed && HashFile(target) != change.BeforeHash))
                        throw new IOException("Un archivo cambió durante la instalación: " + change.Relative);
                    if (progress != null) progress("Instalando " + change.Relative);
                    written.Add(change); AtomicWrite(target, change.Bytes);
                    if (HashFile(target) != change.AfterHash) throw new IOException("No se pudo verificar " + change.Relative);
                }
                manifest.SetAttributeValue("state", "installed"); new XDocument(manifest).Save(manifestPath);
            }
            catch
            {
                foreach (Change change in written.AsEnumerable().Reverse())
                {
                    string target = Within(root, change.Relative);
                    if (change.Existed) AtomicWrite(target, File.ReadAllBytes(Within(backup, change.Relative)));
                    else if (File.Exists(target)) File.Delete(target);
                }
                manifest.SetAttributeValue("state", "rolled-back"); new XDocument(manifest).Save(manifestPath); throw;
            }
            return "Instalación terminada.\r\n\r\nRespaldo: " + backup + (options.Host ? "\r\n\r\nAbrí HMW, creá una partida privada y probá F12. Para activar la configuración, elegí Cargar server.cfg: Sí y aplicá mapa y modo." : "\r\n\r\nEsta PC ya tiene la interfaz para entrar a una partida del servidor que usa el mod.");
        }
        internal static string LatestBackup(string input)
        {
            string root = GameRoot(input), parent = Within(root, "hmw-lan-backups");
            if (!Directory.Exists(parent)) throw new InvalidOperationException("No se encontraron respaldos de este instalador.");
            foreach (string directory in Directory.GetDirectories(parent, "installer-*").OrderByDescending(p => p))
            {
                CheckLinks(directory); string file = Within(directory, "manifest.xml");
                if (File.Exists(file) && (string)XDocument.Load(file).Root.Attribute("state") == "installed") return file;
            }
            throw new InvalidOperationException("No se encontró una instalación pendiente de restaurar.");
        }
        internal static string Restore(string input, string manifestPath)
        {
            CheckRunning(); string root = GameRoot(input);
            string backup = Path.GetDirectoryName(Path.GetFullPath(manifestPath));
            string prefix = Within(root, "hmw-lan-backups") + Path.DirectorySeparatorChar;
            if (!backup.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("El respaldo no pertenece a la carpeta elegida.");
            CheckLinks(manifestPath);
            XDocument doc = XDocument.Load(manifestPath);
            if (!String.Equals((string)doc.Root.Attribute("root"), root, StringComparison.OrdinalIgnoreCase) || (string)doc.Root.Attribute("state") != "installed") throw new InvalidDataException("Respaldo no válido para esta instalación.");
            List<XElement> records = doc.Root.Elements("file").ToList(); HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (XElement record in records)
            {
                string relative = (string)record.Attribute("path");
                if (!Allowed.Contains(relative) || !seen.Add(relative)) throw new InvalidDataException("Archivo inesperado en el respaldo.");
                string target = Within(root, relative);
                if (!File.Exists(target) || HashFile(target) != (string)record.Attribute("after"))
                    throw new InvalidOperationException("El archivo cambió después de instalar: " + relative + ". No se restauró nada para conservar esos cambios.");
                if ((bool)record.Attribute("existed"))
                {
                    string saved = Within(backup, relative);
                    if (!File.Exists(saved) || HashFile(saved) != (string)record.Attribute("before")) throw new InvalidDataException("El respaldo está incompleto o dañado: " + relative);
                }
            }
            Dictionary<string, byte[]> installed = records.ToDictionary(r => (string)r.Attribute("path"), r => File.ReadAllBytes(Within(root, (string)r.Attribute("path"))));
            List<string> restored = new List<string>();
            try
            {
                foreach (XElement record in records)
                {
                    string relative = (string)record.Attribute("path"), target = Within(root, relative);
                    restored.Add(relative);
                    if ((bool)record.Attribute("existed")) AtomicWrite(target, File.ReadAllBytes(Within(backup, relative)));
                    else File.Delete(target);
                }
                doc.Root.SetAttributeValue("state", "restored"); doc.Save(manifestPath);
            }
            catch { foreach (string relative in restored) AtomicWrite(Within(root, relative), installed[relative]); throw; }
            return "Se restauraron los archivos anteriores. El respaldo se conservó en:\r\n" + backup;
        }
    }
}
