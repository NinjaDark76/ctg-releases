using System.Reflection;
using System.Diagnostics;

namespace PortariaInstaller;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var form = new Form { Text = "Instalar Portaria · Quinta de Tamboré", Width = 520, Height = 310, StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, BackColor = Color.White, Font = new Font("Segoe UI", 10) };
        form.Controls.Add(new Label { Text = "⌂", Left = 28, Top = 25, Width = 58, Height = 58, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI Symbol", 32), ForeColor = Color.FromArgb(31, 68, 102), BackColor = Color.FromArgb(235, 241, 247) });
        form.Controls.Add(new Label { Text = "Portaria Quinta de Tamboré", Left = 105, Top = 34, Width = 370, Height = 32, Font = new Font("Segoe UI", 16, FontStyle.Bold), ForeColor = Color.FromArgb(27, 53, 78) });
        form.Controls.Add(new Label { Text = "Instale o aplicativo neste computador. Seus cadastros serão guardados localmente no perfil do Windows.", Left = 30, Top = 112, Width = 445, Height = 55, ForeColor = Color.FromArgb(83, 99, 116) });
        var progress = new ProgressBar { Left = 30, Top = 184, Width = 445, Height = 16, Visible = false, Style = ProgressBarStyle.Marquee };
        form.Controls.Add(progress);
        var install = new Button { Text = "INSTALAR", Left = 315, Top = 220, Width = 160, Height = 42, BackColor = Color.FromArgb(37, 145, 99), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
        install.FlatAppearance.BorderSize = 0;
        install.Click += (_, _) =>
        {
            try
            {
                install.Enabled = false; progress.Visible = true;
                var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.1.0";
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "QuintaDeTambore", version);
                Directory.CreateDirectory(folder);
                var target = Path.Combine(folder, "PortariaQuintaDeTambore.exe");
                using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream("portaria.payload.exe") ?? throw new InvalidOperationException("O pacote do aplicativo não foi encontrado."))
                using (var output = File.Create(target)) source.CopyTo(output);
                var startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs"); Directory.CreateDirectory(startMenu);
                var shortcut = Path.Combine(startMenu, "Portaria Quinta de Tamboré.url"); File.WriteAllText(shortcut, "[InternetShortcut]\r\nURL=" + new Uri(target).AbsoluteUri + "\r\nIconFile=" + target + "\r\nIconIndex=0\r\n", System.Text.Encoding.Unicode);
                progress.Visible = false;
                MessageBox.Show(form, "Instalação concluída. O atalho foi criado no menu Iniciar.", "Instalação concluída", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                form.Close();
            }
            catch (Exception ex) { progress.Visible = false; install.Enabled = true; MessageBox.Show(form, "Não foi possível concluir a instalação:\r\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        form.Controls.Add(install);
        var cancel = new Button { Text = "CANCELAR", Left = 195, Top = 220, Width = 105, Height = 42, FlatStyle = FlatStyle.Flat, ForeColor = Color.FromArgb(83, 99, 116) };
        cancel.Click += (_, _) => form.Close(); form.Controls.Add(cancel);
        Application.Run(form);
    }
}

