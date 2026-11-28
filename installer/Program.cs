using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace HmwLanInstaller
{
    internal sealed class MainForm : Form
    {
        readonly Package package;
        readonly TextBox folder = new TextBox();
        readonly RadioButton host = new RadioButton(), client = new RadioButton();
        readonly CheckBox configure = new CheckBox(), bind = new CheckBox(), voting = new CheckBox();
        readonly Button browse = new Button(), install = new Button(), restore = new Button();
        readonly Label status = new Label();
        bool busy;
        internal MainForm(Package payload)
        {
            package = payload;
            Text = "Instalador · HMW LAN Tools " + package.Version;
            ClientSize = new Size(760, 690); MinimumSize = Size; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10F); BackColor = Color.FromArgb(244, 246, 248);
            AutoScaleMode = AutoScaleMode.Dpi;
            TableLayoutPanel page = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24), ColumnCount = 1, RowCount = 10 };
            int[] heights = { 48, 44, 26, 38, 55, 126, 54, 72, 45, 25 };
            foreach (int height in heights) page.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            Controls.Add(page);
            Label title = new Label { Text = "HMW LAN Tools", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 22F, FontStyle.Bold), ForeColor = Color.FromArgb(29, 40, 51) };
            page.Controls.Add(title, 0, 0);
            page.Controls.Add(new Label { Text = "Instalá el panel F12, bots, CTF y votación en tu juego.\r\nCompatible con " + package.Label + ".", Dock = DockStyle.Fill }, 0, 1);
            page.Controls.Add(new Label { Text = "Carpeta del juego (donde está hmw-mod.exe)", Dock = DockStyle.Fill }, 0, 2);
            TableLayoutPanel destination = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Margin = new Padding(0) };
            destination.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); destination.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            folder.Dock = DockStyle.Fill; folder.AccessibleName = "Carpeta del juego"; folder.Margin = new Padding(0, 3, 8, 3);
            browse.Text = "Buscar…"; browse.Dock = DockStyle.Fill; browse.Margin = new Padding(0);
            browse.Click += delegate { using (FolderBrowserDialog dialog = new FolderBrowserDialog { Description = "Elegí la carpeta que contiene hmw-mod.exe", ShowNewFolderButton = false }) { if (Directory.Exists(folder.Text)) dialog.SelectedPath = folder.Text; if (dialog.ShowDialog(this) == DialogResult.OK) folder.Text = dialog.SelectedPath; } };
            destination.Controls.Add(folder, 0, 0); destination.Controls.Add(browse, 1, 0); page.Controls.Add(destination, 0, 3);
            FlowLayoutPanel roles = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 0, 0), WrapContents = false };
            host.Text = "Voy a crear partidas (host)"; host.AutoSize = true; host.Checked = true; host.Margin = new Padding(0, 0, 28, 0);
            client.Text = "Solo voy a entrar a partidas"; client.AutoSize = true;
            roles.Controls.Add(host); roles.Controls.Add(client); page.Controls.Add(roles, 0, 4);
            GroupBox options = new GroupBox { Text = "Opciones para la PC que crea partidas", Dock = DockStyle.Fill };
            FlowLayoutPanel choices = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(12, 8, 8, 5), WrapContents = false };
            configure.Text = "Preparar server.cfg y conservar sus opciones existentes"; configure.AutoSize = true; configure.Checked = true;
            bind.Text = "Asignar F12 al panel (guarda una copia de la tecla anterior)"; bind.AutoSize = true; bind.Checked = true;
            voting.Text = "Activar votación al final de la partida, con CTF preseleccionado"; voting.AutoSize = true; voting.Checked = true;
            choices.Controls.Add(configure); choices.Controls.Add(bind); choices.Controls.Add(voting); options.Controls.Add(choices); page.Controls.Add(options, 0, 5);
            host.CheckedChanged += delegate { configure.Enabled = bind.Enabled = host.Checked; voting.Enabled = host.Checked && configure.Checked; };
            configure.CheckedChanged += delegate { voting.Enabled = host.Checked && configure.Checked; };
            page.Controls.Add(new Label { Text = "Se hace un respaldo antes de cambiar archivos. No incluye el juego ni Garena.\r\nPara instalar o restaurar, HMW debe estar cerrado.", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(80, 91, 103), Padding = new Padding(0, 8, 0, 0) }, 0, 6);
            status.Text = "Listo para comenzar. Elegí la carpeta del juego y el tipo de instalación.";
            status.Dock = DockStyle.Fill; status.BackColor = Color.White; status.Padding = new Padding(10); status.BorderStyle = BorderStyle.FixedSingle; status.AutoEllipsis = true;
            page.Controls.Add(status, 0, 7);
            FlowLayoutPanel actions = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 5, 0, 0), Margin = new Padding(0), WrapContents = false };
            install.Margin = new Padding(4, 0, 0, 0); restore.Margin = new Padding(4, 0, 0, 0);
            install.Text = "Instalar / actualizar"; install.Width = 185; install.Height = 34; install.BackColor = Color.FromArgb(31, 92, 133); install.ForeColor = Color.White; install.FlatStyle = FlatStyle.Flat;
            restore.Text = "Restaurar respaldo"; restore.Width = 175; restore.Height = 34;
            actions.Controls.Add(install); actions.Controls.Add(restore); page.Controls.Add(actions, 0, 8);
            page.Controls.Add(new Label { Text = "Versión de prueba · conservá el respaldo hasta comprobar tu partida", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8F), ForeColor = Color.DimGray, TextAlign = ContentAlignment.MiddleLeft }, 0, 9);
            install.Click += InstallClick; restore.Click += RestoreClick;
            FormClosing += delegate(object sender, FormClosingEventArgs args) { if (busy) { args.Cancel = true; MessageBox.Show(this, "Esperá a que termine la operación para cerrar.", "Operación en curso"); } };
        }
        void Busy(bool value)
        {
            busy = value; install.Enabled = restore.Enabled = browse.Enabled = folder.Enabled = host.Enabled = client.Enabled = !value;
            configure.Enabled = bind.Enabled = !value && host.Checked; voting.Enabled = !value && host.Checked && configure.Checked;
            UseWaitCursor = value;
        }
        void Progress(string text)
        { if (!IsDisposed) BeginInvoke(new Action(delegate { status.Text = text; })); }
        async void InstallClick(object sender, EventArgs args)
        {
            Options options = new Options { Host = host.Checked, Configure = configure.Checked, BindKey = bind.Checked, Voting = voting.Checked };
            string path = folder.Text;
            Busy(true); status.Text = "Comprobando carpeta, versión y archivos…";
            try
            {
                string result = await Task.Run(delegate { return Core.Install(path, package, options, Progress, null); });
                status.Text = "Instalación terminada. El respaldo quedó guardado dentro de la carpeta del juego.";
                MessageBox.Show(this, result, "HMW LAN Tools", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error) { ShowError(error); }
            finally { Busy(false); }
        }
        async void RestoreClick(object sender, EventArgs args)
        {
            try
            {
                string path = folder.Text, manifest = Core.LatestBackup(path);
                if (MessageBox.Show(this, "Se restaurará la última instalación guardada en:\r\n" + Path.GetDirectoryName(manifest) + "\r\n\r\nSi algún archivo fue modificado después, se detendrá para conservar esos cambios. ¿Continuar?", "Restaurar respaldo", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                Busy(true); status.Text = "Comprobando y restaurando el respaldo…";
                string result = await Task.Run(delegate { return Core.Restore(path, manifest); });
                status.Text = "Respaldo restaurado."; MessageBox.Show(this, result, "HMW LAN Tools", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error) { ShowError(error); }
            finally { Busy(false); }
        }
        void ShowError(Exception error)
        {
            string message = error is UnauthorizedAccessException ? "Windows no permite escribir en esa carpeta. Revisá sus permisos o ejecutá el instalador como administrador si tu instalación lo requiere." : error.Message;
            status.Text = "No se completó la operación. Revisá el mensaje de detalle.";
            MessageBox.Show(this, message, "No se pudo completar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            try { Application.Run(new MainForm(Package.Load())); }
            catch (Exception error) { MessageBox.Show(error.Message, "No se pudo abrir el instalador", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
    }
}
