using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("HMW LAN Console")]
[assembly: AssemblyProduct("HMW LAN Console")]
[assembly: AssemblyVersion("0.1.1.0")]
[assembly: AssemblyFileVersion("0.1.1.0")]
[assembly: AssemblyInformationalVersion("0.1.1-preview")]

namespace HmwConsole
{
    public class MapItem
    {
        public string Id;
        public MapItem(string id) { Id = id; }
        public override string ToString() { return Catalog.MapName(Id) + "  ·  " + Id; }
    }
    public class Preview : Control
    {
        public Image Picture;
        public string Map = "", Subtitle = "Consultá el servidor para ver el mapa actual";
        public Preview() { DoubleBuffered = true; BackColor = Color.FromArgb(22, 34, 47); }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e); Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Picture != null)
            {
                float scale = Math.Min((float)Width / Picture.Width, (float)Height / Picture.Height);
                int w = (int)(Picture.Width * scale), h = (int)(Picture.Height * scale);
                g.DrawImage(Picture, (Width - w) / 2, (Height - h) / 2, w, h);
            }
            else
            {
                using (Pen grid = new Pen(Color.FromArgb(32, 48, 65)))
                {
                    for (int x = 0; x < Width; x += 28) g.DrawLine(grid, x, 0, x, Height);
                    for (int y = 0; y < Height; y += 28) g.DrawLine(grid, 0, y, Width, y);
                }
                using (Font f = new Font("Segoe UI", 22, FontStyle.Bold))
                    TextRenderer.DrawText(g, Map.Length > 0 ? Catalog.MapName(Map) : "MAPA ACTUAL", f, new Rectangle(20, Height / 2 - 45, Width - 40, 50), Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, Subtitle, Font, new Rectangle(20, Height / 2 + 10, Width - 40, 60), Color.FromArgb(173, 190, 205), TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
            }
        }
        protected override void Dispose(bool disposing) { if (disposing && Picture != null) Picture.Dispose(); base.Dispose(disposing); }
    }
    public class MainWindow : Form
    {
        public const string Version = "0.1.1-preview";
        readonly Color ink = Color.FromArgb(20, 31, 43), muted = Color.FromArgb(93, 108, 122), accent = Color.FromArgb(229, 181, 79);
        SavedData data;
        ListBox servers = new ListBox(); ComboBox profiles = new ComboBox(), modes = new ComboBox(), maps = new ComboBox();
        TextBox profileName = new TextBox(), rotation = new TextBox(), command = new TextBox(), configPreview = new TextBox();
        TextBox log = new TextBox(); DataGridView players = new DataGridView(); Preview preview = new Preview();
        Label connection = new Label(), currentMap = new Label(), currentMode = new Label(), population = new Label(), detail = new Label();
        Label footer = new Label(), modeHelp = new Label(); TabControl tabs = new TabControl(), editorTabs = new TabControl();
        NumericUpDown minutes, score, rounds, wins, respawn, quota, minimum, reserve, voteSeconds, flagReturn, bombTimer, plant, defuse;
        CheckBox bots = new CheckBox(), voting = new CheckBox(), friendly = new CheckBox(), killcam = new CheckBox(), hardcore = new CheckBox(), halfTime = new CheckBox(), cfg = new CheckBox(), auto = new CheckBox();
        List<Control> networkControls = new List<Control>(); Panel ctfPanel, sdPanel;
        bool busy, loading, demo; Snapshot snapshot;
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        public MainWindow()
        {
            Text = "HMW LAN Console · " + Version; Size = new Size(1240, 840); MinimumSize = new Size(1120, 790);
            StartPosition = FormStartPosition.CenterScreen; Font = new Font("Segoe UI", 10); BackColor = Color.FromArgb(241, 244, 247); ForeColor = ink;
            data = Store.Load(); Build(); ReloadServers(null); ReloadProfiles(null);
            timer.Interval = 15000; timer.Tick += async (s, e) => { if (auto.Checked && !busy && !demo && SelectedServer != null && SelectedServer.Password.Length > 0) await RefreshServer(false); }; timer.Start();
            FormClosing += (s, e) => { if (busy) { e.Cancel = true; MessageBox.Show(this, "Esperá a que termine la operación en curso.", "Operación en curso"); } else { timer.Stop(); timer.Dispose(); } };
        }
        Server SelectedServer { get { return servers.SelectedItem as Server; } }
        Profile SelectedProfile { get { return profiles.SelectedItem as Profile; } }
        void Guard(Action action) { try { action(); } catch (Exception e) { Error(e); } }
        void Error(Exception e) { footer.Text = "No se completó la operación"; WriteLog("ERROR: " + e.Message); MessageBox.Show(this, e.Message, "HMW LAN Console", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        bool Confirm(string text) { return MessageBox.Show(this, text, "Confirmar en el servidor", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes; }
        Button Button(string text, Action action, bool primary = false)
        {
            Button b = new Button { Text = text, AutoSize = false, Height = 36, Width = 150, FlatStyle = FlatStyle.Flat, BackColor = primary ? accent : Color.White, ForeColor = ink, Cursor = Cursors.Hand, Margin = new Padding(0, 3, 8, 3) };
            b.FlatAppearance.BorderColor = Color.FromArgb(210, 218, 226); b.Click += (s, e) => Guard(action); return b;
        }
        Button NetButton(string text, Func<Task> action, bool primary = false)
        {
            Button b = Button(text, async () => { try { await action(); } catch (Exception e) { Error(e); } }, primary); networkControls.Add(b); return b;
        }
        Label Label(string text, int size = 10, bool bold = false) { return new Label { Text = text, AutoSize = false, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular), ForeColor = ink, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }; }
        FlowLayoutPanel Flow(params Control[] controls) { FlowLayoutPanel f = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0) }; f.Controls.AddRange(controls); return f; }
        TableLayoutPanel Table(int columns) { TableLayoutPanel t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = columns, Padding = new Padding(0), Margin = new Padding(0) }; for (int i = 0; i < columns; i++) t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns)); return t; }
        void Row(TableLayoutPanel table, string title, Control control)
        {
            int row = table.RowCount++; table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            Label label = Label(title); label.Dock = DockStyle.Top; label.Height = 30; label.Margin = new Padding(0, 5, 0, 0);
            table.Controls.Add(label, 0, row); control.Dock = DockStyle.Fill; control.Margin = new Padding(6, 5, 2, 5); table.Controls.Add(control, 1, row);
        }
        NumericUpDown Number(int maximum, int value = 0, int decimals = 0) { return new NumericUpDown { Maximum = maximum, Value = value, DecimalPlaces = decimals, Increment = decimals > 0 ? 0.5m : 1 }; }
        CheckBox Check(CheckBox c, string text) { c.Text = text; c.AutoSize = true; c.Margin = new Padding(0, 8, 20, 0); return c; }
        TabPage Page(TabControl tab, string name) { TabPage p = new TabPage(name) { BackColor = Color.White, Padding = new Padding(16) }; tab.TabPages.Add(p); return p; }
        void Build()
        {
            TableLayoutPanel root = Table(2); root.ColumnStyles.Clear(); root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 238)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowCount = 3; root.RowStyles.Add(new RowStyle(SizeType.Absolute, 83)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); Controls.Add(root);
            Panel brand = new Panel { Dock = DockStyle.Fill, BackColor = ink, Padding = new Padding(20, 10, 8, 8) };
            TableLayoutPanel brandLayout = Table(1); brandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30)); brandLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            Label brandText = Label("HMW / LAN", 14, true); brandText.ForeColor = accent; Label brandVersion = Label("CONSOLE  " + Version, 9); brandVersion.ForeColor = Color.FromArgb(156, 177, 195);
            brandLayout.Controls.Add(brandText, 0, 0); brandLayout.Controls.Add(brandVersion, 0, 1); brand.Controls.Add(brandLayout); root.Controls.Add(brand, 0, 0);
            Panel header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(22, 12, 20, 10) };
            TableLayoutPanel ht = Table(2); ht.ColumnStyles[0].Width = 65; ht.ColumnStyles[1].Width = 35;
            ht.Controls.Add(Label("Control de servidores", 21, true), 0, 0); connection = Label("Sin consultar · listo para conectar", 10); connection.ForeColor = muted; ht.Controls.Add(connection, 1, 0); header.Controls.Add(ht); root.Controls.Add(header, 1, 0);
            Panel side = new Panel { Dock = DockStyle.Fill, BackColor = ink, Padding = new Padding(16, 8, 16, 14) };
            TableLayoutPanel st = Table(1); st.RowCount = 7; foreach (int h in new[] { 36, 1, 42, 42, 42, 58, 46 }) st.RowStyles.Add(new RowStyle(h == 1 ? SizeType.Percent : SizeType.Absolute, h == 1 ? 100 : h));
            Label sl = Label("MIS SERVIDORES", 10, true); sl.ForeColor = Color.FromArgb(156, 177, 195); st.Controls.Add(sl, 0, 0);
            servers.Dock = DockStyle.Fill; servers.IntegralHeight = false; servers.BorderStyle = BorderStyle.None; servers.BackColor = Color.FromArgb(31, 46, 62); servers.ForeColor = Color.White; servers.ItemHeight = 32;
            servers.SelectedIndexChanged += (s, e) => { snapshot = null; demo = false; ResetDashboard(); }; st.Controls.Add(servers, 0, 1);
            Button add = Button("+ Agregar servidor", () => EditServer(true)); add.Dock = DockStyle.Fill; st.Controls.Add(add, 0, 2);
            Button edit = Button("Editar conexión", () => EditServer(false)); edit.Dock = DockStyle.Fill; st.Controls.Add(edit, 0, 3);
            Button remove = Button("Quitar de la lista", () => { Server s = SelectedServer; if (s != null && Confirm("¿Quitar «" + s.Name + "» de la lista? No afecta al servidor.")) { data.Servers.Remove(s); Store.Save(data); ReloadServers(null); } }); remove.Dock = DockStyle.Fill; st.Controls.Add(remove, 0, 4);
            Label tip = Label("Dedicado HMW · UDP\nLa clave RCON se configura en server.cfg.", 9); tip.ForeColor = Color.FromArgb(156, 177, 195); st.Controls.Add(tip, 0, 5);
            Button example = Button("Ver ejemplo sin conexión", Demo); example.Dock = DockStyle.Fill; st.Controls.Add(example, 0, 6); side.Controls.Add(st); root.Controls.Add(side, 0, 1);
            tabs.Dock = DockStyle.Fill; tabs.Margin = new Padding(18, 16, 18, 10); tabs.Font = Font; root.Controls.Add(tabs, 1, 1);
            BuildDashboard(Page(tabs, "Partida")); BuildProfiles(Page(tabs, "Configuraciones")); BuildConsole(Page(tabs, "Consola RCON"));
            Label version = Label("  Windows · aplicación portátil", 9); version.ForeColor = muted; root.Controls.Add(version, 0, 2);
            footer = Label("Seleccioná un servidor y pulsá Consultar. No se envían comandos al abrir la aplicación.", 9); footer.ForeColor = muted; root.Controls.Add(footer, 1, 2);
        }
        void BuildDashboard(TabPage page)
        {
            TableLayoutPanel t = Table(1); t.RowCount = 6;
            foreach (float height in new[] { 44f, 210f, 76f, 42f, 100f, 48f }) t.RowStyles.Add(new RowStyle(height == 100 ? SizeType.Percent : SizeType.Absolute, height));
            auto.Text = "Actualizar cada 15 s"; auto.AutoSize = true; auto.Margin = new Padding(14, 9, 0, 0);
            Button refresh = NetButton("Consultar servidor", () => RefreshServer(true), true); refresh.Width = 170; t.Controls.Add(Flow(refresh, auto), 0, 0);
            preview.Dock = DockStyle.Fill; preview.Margin = new Padding(0, 6, 0, 10); t.Controls.Add(preview, 0, 1);
            TableLayoutPanel cards = Table(3); currentMap = Label("Mapa\nSin consultar", 12, true); currentMode = Label("Modo\nSin consultar", 12, true); population = Label("Jugadores\n—", 12, true); cards.Controls.Add(currentMap, 0, 0); cards.Controls.Add(currentMode, 1, 0); cards.Controls.Add(population, 2, 0); t.Controls.Add(cards, 0, 2);
            detail = Label("Tiempo restante / marcador por equipos: no informados por RCON.", 9); detail.ForeColor = muted; t.Controls.Add(detail, 0, 3);
            players.Dock = DockStyle.Fill; players.AllowUserToAddRows = false; players.AllowUserToDeleteRows = false; players.ReadOnly = true; players.RowHeadersVisible = false; players.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            players.BackgroundColor = Color.White; players.BorderStyle = BorderStyle.FixedSingle; players.SelectionMode = DataGridViewSelectionMode.FullRowSelect; players.MultiSelect = false;
            players.Columns.Add("slot", "ID"); players.Columns[0].FillWeight = 25; players.Columns.Add("name", "Jugador"); players.Columns[1].FillWeight = 150; players.Columns.Add("kind", "Tipo"); players.Columns.Add("score", "Puntos"); players.Columns.Add("ping", "Ping"); t.Controls.Add(players, 0, 4);
            Button image = Button("Elegir otra imagen", AssignImage); Button clear = Button("Usar automática", () => { if (snapshot == null || snapshot.Map.Length == 0) return; data.Images.RemoveAll(x => x.Map == snapshot.Map); Store.Save(data); LoadImage(snapshot.Map); });
            Button kick = NetButton("Expulsar jugador", Kick); t.Controls.Add(Flow(image, clear, kick), 0, 5); page.Controls.Add(t);
        }
        void BuildProfiles(TabPage page)
        {
            TableLayoutPanel all = Table(1); all.RowCount = 4; all.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); all.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); all.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); all.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            profiles.DropDownStyle = ComboBoxStyle.DropDownList; profiles.Width = 300; profiles.SelectedIndexChanged += (s, e) => { if (SelectedProfile != null) FillProfile(SelectedProfile); };
            Button fresh = Button("+ Nuevo", () => { Profile p = new Profile { Name = "Nuevo perfil" }; data.Profiles.Add(p); Store.Save(data); ReloadProfiles(p.Id); }); fresh.Width = 100;
            Button duplicate = Button("Duplicar", () => { Profile p = ReadProfile(); p = p.Clone(); p.Name += " (copia)"; data.Profiles.Add(p); Store.Save(data); ReloadProfiles(p.Id); }); duplicate.Width = 100;
            Button delete = Button("Eliminar", () => { Profile p = SelectedProfile; if (p != null && Confirm("¿Eliminar el perfil «" + p.Name + "»?")) { data.Profiles.Remove(p); Store.Save(data); ReloadProfiles(null); } }); delete.Width = 100;
            all.Controls.Add(Flow(profiles, fresh, duplicate, delete), 0, 0);
            TableLayoutPanel nameRow = Table(2); nameRow.ColumnStyles[0].Width = 22; nameRow.ColumnStyles[1].Width = 78; Row(nameRow, "Nombre del perfil", profileName); all.Controls.Add(nameRow, 0, 1);
            editorTabs.Dock = DockStyle.Fill; all.Controls.Add(editorTabs, 0, 2);
            TabPage game = Page(editorTabs, "Partida y reglas"); TableLayoutPanel columns = Table(2); columns.ColumnStyles[0].Width = 52; columns.ColumnStyles[1].Width = 48;
            TableLayoutPanel left = Table(2); left.ColumnStyles[0].Width = 48; left.ColumnStyles[1].Width = 52;
            modes.DropDownStyle = ComboBoxStyle.DropDownList; modes.Items.AddRange(Catalog.ModeNames); modes.SelectedIndexChanged += (s, e) => ModeChanged();
            maps.DropDownStyle = ComboBoxStyle.DropDown; foreach (string map in Catalog.Maps) maps.Items.Add(new MapItem(map));
            minutes = Number(180, 10, 1); score = Number(10000, 3); rounds = Number(100, 1); wins = Number(100, 1); respawn = Number(120);
            Row(left, "Modo", modes); Row(left, "Mapa inicial", maps); Row(left, "Minutos (0 = sin límite)", minutes); Row(left, "Puntuación / capturas", score); Row(left, "Límite de rondas", rounds); Row(left, "Rondas para ganar", wins); Row(left, "Reaparición (segundos)", respawn);
            columns.Controls.Add(left, 0, 0);
            TableLayoutPanel right = Table(1); right.Padding = new Padding(18, 0, 0, 0);
            right.RowCount = 6; foreach (int h in new[] { 35, 35, 35, 115, 115, 55 }) right.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            right.Controls.Add(Check(friendly, "Fuego amigo"), 0, 0); right.Controls.Add(Check(killcam, "Cámara de muerte"), 0, 1); right.Controls.Add(Check(hardcore, "Hardcore"), 0, 2);
            ctfPanel = new Panel { Dock = DockStyle.Fill }; TableLayoutPanel ct = Table(2); flagReturn = Number(300, 30); Row(ct, "Devolver bandera (s)", flagReturn); Row(ct, "Cambio de lado", halfTime); ctfPanel.Controls.Add(ct); right.Controls.Add(ctfPanel, 0, 3);
            sdPanel = new Panel { Dock = DockStyle.Fill }; TableLayoutPanel sd = Table(2); bombTimer = Number(300, 45); plant = Number(60, 5); defuse = Number(60, 5); bombTimer.Minimum = plant.Minimum = defuse.Minimum = 1;
            Row(sd, "Bomba (s)", bombTimer); Row(sd, "Plantar (s)", plant); Row(sd, "Desactivar (s)", defuse); sdPanel.Controls.Add(sd); right.Controls.Add(sdPanel, 0, 4);
            modeHelp = Label("", 9); modeHelp.ForeColor = muted; right.Controls.Add(modeHelp, 0, 5); columns.Controls.Add(right, 1, 0); game.Controls.Add(columns);
            TabPage botsPage = Page(editorTabs, "Bots y votación"); TableLayoutPanel bt = Table(2); bt.ColumnStyles[0].Width = 55; bt.ColumnStyles[1].Width = 45;
            quota = Number(64, 8); minimum = Number(64, 2); reserve = Number(32, 2); reserve.Minimum = 1; voteSeconds = Number(60, 20); voteSeconds.Minimum = 10;
            Row(bt, "Activar bots de LAN Tools", bots); Row(bt, "Población objetivo (humanos + bots)", quota); Row(bt, "Mínimo de bots", minimum); Row(bt, "Plazas libres para nuevos jugadores", reserve); Row(bt, "Votación al finalizar", voting); Row(bt, "Tiempo para votar (10–60 s)", voteSeconds);
            Label botNote = Label("Garena (NoBots) es solo para humanos. La cuota se conserva para otros mapas.\nRequiere los scripts LAN Tools en el dedicado; evitá otros controladores de bots.", 10); bt.Controls.Add(botNote, 0, bt.RowCount); bt.SetColumnSpan(botNote, 2); bt.RowStyles.Add(new RowStyle(SizeType.Absolute, 84)); botsPage.Controls.Add(bt);
            TabPage rotationPage = Page(editorTabs, "Rotación y carga"); TableLayoutPanel rt = Table(1); rt.RowCount = 4; rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 55)); rt.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 44)); rt.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
            rt.Controls.Add(Label("Una entrada por línea. Ejemplo: gametype ctf map mp_crash\nLa lista no instala mapas: deben existir en el servidor y en los clientes.", 10), 0, 0);
            rotation.Multiline = true; rotation.ScrollBars = ScrollBars.Vertical; rotation.Dock = DockStyle.Fill; rotation.Font = new Font("Consolas", 10); rt.Controls.Add(rotation, 0, 1);
            rt.Controls.Add(Check(cfg, "Ejecutar server.cfg antes de aplicar este perfil"), 0, 2); Label note = Label("El archivo server.cfg debe existir en el servidor. Después se aplican los valores del perfil.\nLa contraseña RCON y los datos de conexión no forman parte del perfil.", 10); note.ForeColor = muted; rt.Controls.Add(note, 0, 3); rotationPage.Controls.Add(rt);
            TabPage codePage = Page(editorTabs, "Vista .cfg"); configPreview.Multiline = true; configPreview.ReadOnly = true; configPreview.ScrollBars = ScrollBars.Both; configPreview.WordWrap = false; configPreview.Font = new Font("Consolas", 10); configPreview.Dock = DockStyle.Fill; codePage.Controls.Add(configPreview);
            editorTabs.SelectedIndexChanged += (s, e) => { if (editorTabs.SelectedTab == codePage) Guard(() => configPreview.Text = ReadProfile().Cfg()); };
            Button save = Button("Guardar perfil", () => { Profile p = ReadProfile(); int i = data.Profiles.FindIndex(x => x.Id == p.Id); if (i < 0) data.Profiles.Add(p); else data.Profiles[i] = p; Store.Save(data); ReloadProfiles(p.Id); footer.Text = "Perfil guardado. No se enviaron cambios al servidor."; }, true);
            Button export = Button("Exportar .cfg", ExportProfile); Button apply = NetButton("Aplicar y cargar mapa", ApplyProfile, true); apply.Width = 205;
            all.Controls.Add(Flow(save, export, apply), 0, 3); page.Controls.Add(all);
        }
        void BuildConsole(TabPage page)
        {
            TableLayoutPanel t = Table(1); t.RowCount = 4; t.RowStyles.Add(new RowStyle(SizeType.Absolute, 48)); t.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); t.RowStyles.Add(new RowStyle(SizeType.Absolute, 42)); t.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            Button restart = NetButton("Reiniciar mapa", () => ActionCommand("map_restart", "¿Reiniciar la partida actual?"));
            Button rotate = NetButton("Siguiente rotación", () => ActionCommand("map_rotate", "¿Avanzar a la siguiente entrada de la rotación?")); rotate.Width = 175;
            Button load = NetButton("Leer server.cfg", () => ActionCommand("exec server.cfg", "¿Ejecutar server.cfg en el servidor? Puede cambiar los ajustes y cargar un mapa."));
            t.Controls.Add(Flow(restart, rotate, load), 0, 0);
            log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Both; log.WordWrap = false; log.Dock = DockStyle.Fill; log.BackColor = Color.FromArgb(20, 31, 43); log.ForeColor = Color.FromArgb(206, 220, 230); log.Font = new Font("Consolas", 10); t.Controls.Add(log, 0, 1);
            TableLayoutPanel input = Table(2); input.ColumnStyles[0].Width = 80; input.ColumnStyles[1].Width = 20; command.Dock = DockStyle.Fill; command.Margin = new Padding(0, 7, 10, 2); input.Controls.Add(command, 0, 0);
            Button send = NetButton("Enviar", ManualCommand, true); send.Dock = DockStyle.Fill; input.Controls.Add(send, 1, 0); command.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; if (!busy) await ManualCommand(); } }; t.Controls.Add(input, 0, 2);
            Label privacy = Label("Se guarda un registro local sin la clave de conexión. Los comandos manuales se confirman antes de enviarse.", 9); privacy.ForeColor = muted; t.Controls.Add(privacy, 0, 3); page.Controls.Add(t);
        }
        void ReloadServers(string id)
        {
            servers.Items.Clear(); foreach (Server s in data.Servers) servers.Items.Add(s);
            if (servers.Items.Count > 0) { servers.SelectedIndex = Math.Max(0, data.Servers.FindIndex(x => x.Id == id)); }
        }
        void ReloadProfiles(string id)
        {
            profiles.Items.Clear(); foreach (Profile p in data.Profiles) profiles.Items.Add(p);
            if (profiles.Items.Count > 0) profiles.SelectedIndex = Math.Max(0, data.Profiles.FindIndex(x => x.Id == id));
            else FillProfile(new Profile());
        }
        void EditServer(bool fresh)
        {
            if (busy) return; Server old = fresh ? null : SelectedServer; if (!fresh && old == null) return;
            using (Form form = new Form { Text = fresh ? "Agregar servidor" : "Editar conexión", Size = new Size(540, 430), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Font = Font })
            {
                TableLayoutPanel t = Table(2); t.Padding = new Padding(20); t.ColumnStyles[0].Width = 37; t.ColumnStyles[1].Width = 63;
                TextBox name = new TextBox { Text = old == null ? "Servidor LAN" : old.Name }, host = new TextBox { Text = old == null ? "127.0.0.1" : old.Host }, password = new TextBox { UseSystemPasswordChar = true, Text = old == null ? "" : old.Password };
                NumericUpDown port = Number(65535, old == null ? 27016 : old.Port); port.Minimum = 1; CheckBox remember = new CheckBox { Checked = old != null && old.ProtectedPassword.Length > 0, Text = "Recordar en este usuario de Windows", AutoSize = true };
                Row(t, "Nombre", name); Row(t, "IP o nombre", host); Row(t, "Puerto UDP", port); Row(t, "Contraseña RCON", password); Row(t, "Guardar clave", remember);
                Label help = Label("La clave debe coincidir con rcon_password del servidor. Si la recordás, se cifra para tu usuario de Windows. Sin marcar, dura solo esta sesión.", 9); int helpRow = t.RowCount++; t.Controls.Add(help, 0, helpRow); t.SetColumnSpan(help, 2); t.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
                Button save = Button("Guardar servidor", () => { Server s = new Server { Id = old == null ? Guid.NewGuid().ToString("N") : old.Id, Name = name.Text.Trim(), Host = host.Text.Trim(), Port = (int)port.Value, Password = password.Text }; s.Validate(); if (s.Password.Any(Char.IsWhiteSpace)) throw new Exception("La clave RCON de HMW no puede contener espacios."); s.ProtectedPassword = remember.Checked && s.Password.Length > 0 ? Store.Protect(s.Password) : ""; int i = old == null ? -1 : data.Servers.IndexOf(old); if (i < 0) data.Servers.Add(s); else data.Servers[i] = s; Store.Save(data); ReloadServers(s.Id); form.DialogResult = DialogResult.OK; form.Close(); }, true);
                t.Controls.Add(save, 1, t.RowCount); form.Controls.Add(t); form.AcceptButton = save; form.ShowDialog(this);
            }
        }
        void ModeChanged()
        {
            string mode = modes.SelectedIndex >= 0 ? Catalog.Modes[modes.SelectedIndex] : "ctf";
            if (ctfPanel == null) return; ctfPanel.Visible = mode == "ctf"; sdPanel.Visible = mode == "sd";
            modeHelp.Text = mode == "ctf" ? "CTF: el límite de puntuación corresponde a capturas." : "Las opciones se aplican al modo seleccionado. 0 depende de las reglas nativas.";
            if (!loading && score != null) { score.Value = mode == "ctf" ? 3 : mode == "sd" ? 1 : mode == "dm" ? 30 : mode == "dom" ? 200 : 100; minutes.Value = mode == "sd" ? 2.5m : 10; }
        }
        void FillProfile(Profile p)
        {
            loading = true;
            try
            {
                profileName.Text = p.Name; modes.SelectedIndex = Math.Max(0, Array.IndexOf(Catalog.Modes, p.Mode));
                maps.SelectedIndex = -1; foreach (MapItem item in maps.Items) if (item.Id == p.Map) { maps.SelectedItem = item; break; } if (maps.SelectedIndex < 0) maps.Text = p.Map;
                minutes.Value = p.Minutes; score.Value = p.Score; rounds.Value = p.Rounds; wins.Value = p.Wins; respawn.Value = p.Respawn; quota.Value = p.Quota; minimum.Value = p.Minimum; reserve.Value = p.Reserve; voteSeconds.Value = p.VoteSeconds;
                flagReturn.Value = p.FlagReturn; bombTimer.Value = p.BombTimer; plant.Value = p.PlantTime; defuse.Value = p.DefuseTime;
                bots.Checked = p.Bots; voting.Checked = p.Voting; friendly.Checked = p.FriendlyFire; killcam.Checked = p.Killcam; hardcore.Checked = p.Hardcore; halfTime.Checked = p.HalfTime; cfg.Checked = p.LoadServerCfg;
                rotation.Text = System.Text.RegularExpressions.Regex.Replace(p.Rotation, @"\s+(?=gametype )", "\r\n"); configPreview.Text = p.Cfg(); ModeChanged();
            }
            finally { loading = false; }
        }
        Profile ReadProfile()
        {
            Profile p = new Profile { Id = SelectedProfile == null ? Guid.NewGuid().ToString("N") : SelectedProfile.Id, Name = profileName.Text.Trim(), Mode = Catalog.Modes[Math.Max(0, modes.SelectedIndex)], Map = maps.SelectedItem is MapItem && maps.Text == maps.SelectedItem.ToString() ? ((MapItem)maps.SelectedItem).Id : maps.Text.Trim(), Minutes = minutes.Value,
                Score = (int)score.Value, Rounds = (int)rounds.Value, Wins = (int)wins.Value, Respawn = (int)respawn.Value, Quota = (int)quota.Value, Minimum = (int)minimum.Value, Reserve = (int)reserve.Value, VoteSeconds = (int)voteSeconds.Value,
                Bots = bots.Checked, Voting = voting.Checked, FriendlyFire = friendly.Checked, Killcam = killcam.Checked, Hardcore = hardcore.Checked, HalfTime = halfTime.Checked, LoadServerCfg = cfg.Checked,
                FlagReturn = (int)flagReturn.Value, BombTimer = (int)bombTimer.Value, PlantTime = (int)plant.Value, DefuseTime = (int)defuse.Value, Rotation = rotation.Text };
            p.Commands(); return p;
        }
        void ExportProfile()
        {
            Profile p = ReadProfile(); using (SaveFileDialog d = new SaveFileDialog { Filter = "Configuración HMW (*.cfg)|*.cfg", FileName = "perfil-" + p.Mode + ".cfg" }) if (d.ShowDialog(this) == DialogResult.OK) { File.WriteAllText(d.FileName, p.Cfg(), new UTF8Encoding(false)); footer.Text = "Configuración exportada sin claves. Todavía no se aplicó al servidor."; }
        }
        void SetBusy(bool value)
        {
            busy = value; foreach (Control c in networkControls) c.Enabled = !value; servers.Enabled = !value; command.Enabled = !value; auto.Enabled = !value;
            footer.Text = value ? "Esperando respuesta del servidor…" : "Operación finalizada. Revisá la respuesta en Consola RCON.";
        }
        async Task Network(Func<Server, Task> task)
        {
            if (busy) return; Server s = SelectedServer; if (s == null) { Error(new Exception("Agregá y seleccioná un servidor.")); return; }
            if (demo) { Error(new Exception("Estás viendo un ejemplo. Pulsá Consultar servidor para salir del ejemplo y conectar.")); return; }
            SetBusy(true); try { await task(s); } catch (Exception e) { connection.Text = "No se confirmó la operación"; Error(e); } finally { SetBusy(false); }
        }
        async Task RefreshServer(bool manual)
        {
            if (busy || SelectedServer == null) return;
            if (demo) { snapshot = null; ResetDashboard(); } demo = false;
            await Network(async s => { Snapshot state = await Rcon.Status(s); snapshot = state; DisplaySnapshot(); if (manual) WriteLog("Consulta a " + s.Name + " [" + s.Host + ":" + s.Port + "]\r\n" + state.Raw); connection.Text = "Respondió · " + DateTime.Now.ToString("HH:mm:ss"); });
        }
        void ResetDashboard()
        {
            currentMap.Text = "Mapa\nSin consultar"; currentMode.Text = "Modo\nSin consultar"; population.Text = "Jugadores\n—"; connection.Text = "Sin consultar · listo para conectar"; players.Rows.Clear(); preview.Map = ""; preview.Subtitle = "Consultá el servidor para ver el mapa actual"; SetPicture(null);
        }
        void DisplaySnapshot()
        {
            currentMap.Text = "Mapa\n" + Catalog.MapName(snapshot.Map); currentMode.Text = "Modo\n" + (snapshot.Mode.Length > 0 ? Catalog.ModeName(snapshot.Mode) : "No informado");
            population.Text = "Jugadores  " + snapshot.Players.Count + (snapshot.Max.Length > 0 ? " / " + snapshot.Max : "") + "\n" + snapshot.Players.Count(x => !x.Bot) + " humanos · " + snapshot.Players.Count(x => x.Bot) + " bots";
            players.Rows.Clear(); foreach (Player p in snapshot.Players) { int i = players.Rows.Add(p.Slot, p.Name, p.Bot ? "Bot" : "Humano", p.Score, p.Ping); players.Rows[i].Tag = p; }
            LoadImage(snapshot.Map); if (demo) connection.Text = "EJEMPLO · datos simulados, sin conexión";
        }
        void SetPicture(Image image) { Image previous = preview.Picture; preview.Picture = image; if (previous != null) previous.Dispose(); preview.Invalidate(); }
        void LoadImage(string map)
        {
            preview.Map = map; preview.Subtitle = "Sin imagen en el catálogo · podés elegir una imagen local"; Image image = null; MapImage item = data.Images.FirstOrDefault(x => x.Map == map);
            string origin = "No disponible";
            if (item != null && File.Exists(item.File)) try { using (Image input = Image.FromFile(item.File)) image = new Bitmap(input); origin = "Imagen personalizada"; } catch { preview.Subtitle = "No se pudo abrir la imagen guardada"; }
            if (image == null)
            {
                string automatic = Catalog.AutomaticImage(map, AppDomain.CurrentDomain.BaseDirectory);
                if (automatic != null) try { using (Image input = Image.FromFile(automatic)) image = new Bitmap(input); origin = "Catálogo local automático"; } catch { preview.Subtitle = "La imagen del catálogo no se pudo abrir"; }
            }
            detail.Text = "Tiempo restante / marcador por equipos: no informados por RCON.\nImagen: " + origin;
            SetPicture(image);
        }
        void AssignImage()
        {
            if (snapshot == null || snapshot.Map.Length == 0) throw new Exception("Consultá un servidor o abrí el ejemplo primero.");
            using (OpenFileDialog d = new OpenFileDialog { Filter = "Imagen de mapa|*.png;*.jpg;*.jpeg;*.bmp" }) if (d.ShowDialog(this) == DialogResult.OK) { using (Image image = Image.FromFile(d.FileName)) { if (image.Width > 8192 || image.Height > 8192) throw new Exception("Elegí una imagen de hasta 8192 píxeles por lado."); } data.Images.RemoveAll(x => x.Map == snapshot.Map); data.Images.Add(new MapImage { Map = snapshot.Map, File = d.FileName }); Store.Save(data); LoadImage(snapshot.Map); }
        }
        async Task ApplyProfile()
        {
            Profile p; try { p = ReadProfile(); } catch (Exception e) { Error(e); return; }
            Server s = SelectedServer; if (s == null) { Error(new Exception("Seleccioná un servidor.")); return; }
            if (!Confirm("Aplicar «" + p.Name + "» a «" + s.Name + "» (" + s.Host + ":" + s.Port + ")\n\n" + Catalog.MapName(p.Map) + " · " + Catalog.ModeName(p.Mode) + "\n\nSe enviarán las reglas y se cargará el mapa. La partida actual se interrumpe. Si falla una orden, pueden quedar ajustes parcialmente aplicados.")) return;
            await Network(async target =>
            {
                // Authentication check before the first mutation.
                await Rcon.Status(target);
                if (p.LoadServerCfg) { WriteLog("> exec server.cfg"); WriteLog(await Rcon.Send(target, "exec server.cfg")); await Task.Delay(1200); }
                foreach (string batch in Rcon.Batches(p.Commands())) { WriteLog("> " + batch); WriteLog(await Rcon.Send(target, batch)); }
                WriteLog("> map " + p.Map); WriteLog(await Rcon.Send(target, "map " + p.Map)); WriteLog("Órdenes enviadas. Consultá el servidor después de la carga para verificar mapa y modo.");
                snapshot = null; ResetDashboard();
            });
        }
        async Task ActionCommand(string cmd, string question)
        {
            if (SelectedServer == null) { Error(new Exception("Seleccioná un servidor.")); return; }
            if (Confirm(question + "\nServidor: " + SelectedServer.Name)) await Network(async s => { WriteLog("> " + cmd); WriteLog(await Rcon.Send(s, cmd)); });
        }
        async Task ManualCommand()
        {
            string cmd = command.Text.Trim(); if (cmd.Length == 0 || busy) return;
            if (System.Text.RegularExpressions.Regex.IsMatch(cmd, @"(?i)(rcon_password|g_password|password|rcon\s+login)")) { Error(new Exception("Esta primera versión no cambia ni registra contraseñas desde la consola. Configuralas en el servidor y en Editar conexión.")); return; }
            await ActionCommand(cmd, "¿Enviar esta orden?\n" + cmd);
        }
        async Task Kick()
        {
            if (players.SelectedRows.Count != 1 || !(players.SelectedRows[0].Tag is Player)) return;
            Player selected = (Player)players.SelectedRows[0].Tag;
            if (!Confirm("¿Expulsar a «" + selected.Name + "» del servidor seleccionado?")) return;
            await Network(async s => { Snapshot now = await Rcon.Status(s); Player current = now.Players.FirstOrDefault(x => x.Slot == selected.Slot && x.Guid == selected.Guid); if (current == null) throw new Exception("El jugador ya no ocupa esa plaza. Actualizá la lista."); string cmd = "clientkick " + selected.Slot; WriteLog("> " + cmd); WriteLog(await Rcon.Send(s, cmd)); });
        }
        void WriteLog(string message)
        {
            if (String.IsNullOrWhiteSpace(message)) message = "Respuesta vacía: orden recibida, efecto no verificado.";
            foreach (Server server in data.Servers) message = Store.Redact(message, server);
            string line = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + "\r\n";
            if (log.TextLength > 180000) log.Text = log.Text.Substring(log.TextLength - 90000); log.AppendText(line);
            try { Directory.CreateDirectory(Store.Folder); string path = Path.Combine(Store.Folder, "console.log"); if (File.Exists(path) && new FileInfo(path).Length > 2 * 1024 * 1024) File.Move(path, path + "." + DateTime.Now.ToString("yyyyMMddHHmmss")); File.AppendAllText(path, line, Encoding.UTF8); } catch { }
        }
        public void Demo()
        {
            if (busy) return; demo = true; auto.Checked = false;
            snapshot = new Snapshot { Map = "mp_convoy", Mode = "ctf", Max = "18", Hostname = "Ejemplo sin conexión" };
            snapshot.Players.Add(new Player { Slot = 0, Name = "Jugador de ejemplo", Guid = "example", Ping = "22", Score = 125 });
            snapshot.Players.Add(new Player { Slot = 1, Name = "Bot de ejemplo", Guid = "bot-example", Bot = true, Ping = "0", Score = 40 }); DisplaySnapshot(); footer.Text = "DEMOSTRACIÓN: no se enviaron comandos. Consultar servidor conecta al servidor seleccionado.";
        }
        public void RenderPreview(string directory)
        {
            Directory.CreateDirectory(directory); Demo();
            for (int i = 0; i < tabs.TabCount; i++) { tabs.SelectedIndex = i; PerformLayout(); Application.DoEvents(); using (Bitmap bmp = new Bitmap(Width, Height)) { DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height)); bmp.Save(Path.Combine(directory, "console-" + i + ".png")); } }
            tabs.SelectedIndex = 1;
            for (int i = 0; i < editorTabs.TabCount; i++) { editorTabs.SelectedIndex = i; PerformLayout(); Application.DoEvents(); using (Bitmap bmp = new Bitmap(Width, Height)) { DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height)); bmp.Save(Path.Combine(directory, "profile-" + i + ".png")); } }
            tabs.SelectedIndex = 0;
        }
    }
    public static class Program
    {
        [STAThread] public static int Main(string[] args)
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                if (args.Length == 2 && args[0] == "--preview") { Store.Folder = Path.Combine(args[1], "preview-data"); using (MainWindow window = new MainWindow()) { window.ShowInTaskbar = false; window.StartPosition = FormStartPosition.Manual; window.Location = new Point(-20000, -20000); window.Show(); window.RenderPreview(args[1]); window.Close(); } return 0; }
                Application.Run(new MainWindow()); return 0;
            }
            catch (Exception e) { MessageBox.Show("No se pudo abrir la consola. No se modificó ningún servidor.\n\n" + e.Message, "HMW LAN Console", MessageBoxButtons.OK, MessageBoxIcon.Error); return 1; }
        }
    }
}
