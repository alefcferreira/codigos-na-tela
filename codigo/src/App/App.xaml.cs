using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Windows;
using CodigosNaTela.Nucleo;
using Microsoft.Win32;
using Formas = System.Windows.Forms;

namespace CodigosNaTela;

/// <summary>Fica na bandeja e mostra na tela os códigos que chegam do celular.</summary>
public partial class App : Application
{
    private const string ChaveDeInicio = @"Software\Microsoft\Windows\CurrentVersion\Run", Nome = "CodigosNaTela";
    private Mutex? _unica;
    private EventWaitHandle? _pedidoDeAbrir;
    private Formas.NotifyIcon? _bandeja;
    private PainelDeCodigo? _painel;
    private Ajustes? _ajustes;
    private Tutorial? _tutorial;
    private bool _sobreAberto;
    private (string Codigo, string Mensagem, string Titulo, DateTime Quando)? _ultimo;

    internal Dados Dados { get; private set; } = new();
    internal Telegram? Bot { get; private set; }
    internal CodigosDoCelular? Sms { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _unica = new Mutex(true, @"Local\CodigosNaTela.Unica", out var primeira);
        _pedidoDeAbrir = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\CodigosNaTela.Abrir");
        // Abrir de novo só mostra a janela do que já está rodando.
        if (!primeira) { _pedidoDeAbrir.Set(); Shutdown(); return; }
        ThreadPool.RegisterWaitForSingleObject(_pedidoDeAbrir, (_, _) => Dispatcher.BeginInvoke(AbrirAjustes), null, Timeout.Infinite, false);
        DispatcherUnhandledException += (_, x) => { Dados.Registrar(x.Exception); x.Handled = true; };

        // Redes de trabalho costumam sair por um proxy que pede o usuário do Windows.
        if (HttpClient.DefaultProxy is { } proxy) proxy.Credentials = CredentialCache.DefaultCredentials;

        Dados = Dados.Ler();
        MontarBandeja();
        LigarBot();
        LigarSms();
        // Depois de configurado, abre só na bandeja.
        if (Dados.Endereco is null && Dados.Dono == 0) AbrirAjustes();
        if (e.Args.Contains("--exemplo")) MostrarExemplo();
    }

    private void MontarBandeja()
    {
        var menu = new Formas.ContextMenuStrip();
        menu.Items.Add("Mostrar o último código", null, (_, _) => { if (_ultimo is { } u) Mostrar(u.Codigo, u.Mensagem, u.Titulo, u.Quando); else _bandeja!.ShowBalloonTip(3000, "Códigos na Tela", "Nenhum código chegou ainda.", Formas.ToolTipIcon.None); });
        menu.Items.Add("Configurações", null, (_, _) => AbrirAjustes());
        menu.Items.Add("Tutorial", null, (_, _) => AbrirTutorial());
        menu.Items.Add("Sobre", null, (_, _) => MostrarSobre());
        menu.Items.Add(new Formas.ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => { _bandeja!.Visible = false; Bot?.Dispose(); Sms?.Dispose(); Shutdown(); });
        _bandeja = new() { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!), Text = "Códigos na Tela", ContextMenuStrip = menu, Visible = true };
        _bandeja.MouseClick += (_, e) => { if (e.Button == Formas.MouseButtons.Left) AbrirAjustes(); };
    }

    /// <summary>A versão do App.csproj, como 1.0.1.</summary>
    internal static string Versao { get; } = typeof(App).Assembly.GetName().Version!.ToString(3);

    private void MostrarSobre()
    {
        // Uma janela só, mesmo clicando de novo no menu.
        if (_sobreAberto) return;
        _sobreAberto = true;
        try { MessageBox.Show($"Códigos na Tela {Versao}\nDesenvolvido por LeFiM\n© 2026 LeFiM", "Sobre", MessageBoxButton.OK, MessageBoxImage.None); }
        finally { _sobreAberto = false; }
    }

    internal void AbrirAjustes()
    {
        if (_ajustes is null) { _ajustes = new(this); _ajustes.Closed += (_, _) => _ajustes = null; _ajustes.Show(); }
        if (_ajustes.WindowState == WindowState.Minimized) _ajustes.WindowState = WindowState.Normal;
        _ajustes.Activate();
    }

    internal void AbrirTutorial()
    {
        if (_tutorial is null) { _tutorial = new(this); _tutorial.Closed += (_, _) => _tutorial = null; _tutorial.Ir(Aba.Iphone); _tutorial.Show(); }
        if (_tutorial.WindowState == WindowState.Minimized) _tutorial.WindowState = WindowState.Normal;
        _tutorial.Activate();
    }

    // Telegram
    private void LigarBot()
    {
        Bot?.Dispose();
        Bot = null;
        if (Dados.Token is not { } token) return;
        var b = new Telegram(token, Dados.Dono);
        b.Emparelhou += (id, nome) => Dispatcher.BeginInvoke(() => { if (Bot != b) return; (Dados.Dono, Dados.NomeDoDono) = (id, nome); Dados.Salvar(); });
        b.Chegou += (codigo, texto) => Dispatcher.BeginInvoke(() => Chegou(codigo, texto, "Código pelo Telegram"));
        Bot = b;
        b.Ligar();
    }

    internal bool ConectarBot(string token)
    {
        if (!Telegram.PareceToken(token)) return false;
        (Dados.Token, Dados.Dono, Dados.NomeDoDono) = (token.Trim(), 0, "");
        Dados.Salvar();
        LigarBot();
        return true;
    }

    internal void EsquecerBot() { (Dados.Token, Dados.Dono, Dados.NomeDoDono) = (null, 0, ""); Dados.Salvar(); LigarBot(); }

    // SMS do iPhone
    private void LigarSms()
    {
        Sms?.Dispose();
        Sms = null;
        if (Dados.Endereco is not { } e) return;
        Sms = new(e);
        Sms.Chegou += (codigo, sms, de) => Dispatcher.BeginInvoke(() => Chegou(codigo, sms, de.Length > 0 ? "SMS de " + de : "Código recebido por SMS"));
        Sms.Ligar();
    }

    internal void UsarEndereco(string? endereco) { Dados.Endereco = endereco; Dados.Salvar(); LigarSms(); }

    // Painel
    private void Chegou(string codigo, string mensagem, string titulo)
    {
        // O mesmo código pode vir por dois caminhos, como duas automações no iPhone.
        if (_ultimo is { } u && u.Codigo == codigo && DateTime.Now - u.Quando < TimeSpan.FromMinutes(3)) return;
        _ultimo = (codigo, mensagem, titulo, DateTime.Now);
        Mostrar(codigo, mensagem, titulo, DateTime.Now);
    }

    /// <summary>Antes de um teste: o código de mentira é sempre o mesmo e seria tomado por repetido.</summary>
    internal void EsquecerUltimo() => _ultimo = null;

    internal void MostrarExemplo() => Mostrar("482913", "Seu código de verificação é 482913. Não compartilhe com ninguém.", "Exemplo", DateTime.Now);

    private async void Mostrar(string codigo, string mensagem, string titulo, DateTime quando)
    {
        var copiou = Copiar(codigo);
        if (_painel is null) { _painel = new(Copiar) { Tela = () => Tela }; _painel.Closed += (_, _) => _painel = null; }
        _painel.Mostrar(titulo, codigo, mensagem.Length > 300 ? mensagem[..300] + "…" : mensagem, copiou, quando);
        await Task.Delay(TimeSpan.FromMinutes(2));
        try { if (Clipboard.GetText() == codigo) Clipboard.Clear(); } catch (COMException) { }
    }

    internal Formas.Screen Tela => Formas.Screen.AllScreens.FirstOrDefault(t => t.DeviceName == Dados.Monitor) ?? Formas.Screen.PrimaryScreen!;

    private static bool Copiar(string codigo)
    {
        try
        {
            // O código não entra no histórico da área de transferência (Win+V) nem é sincronizado com outros aparelhos.
            var d = new DataObject();
            d.SetText(codigo);
            foreach (var f in new[] { "CanIncludeInClipboardHistory", "CanUploadToCloudClipboard", "ExcludeClipboardContentFromMonitorProcessing" }) d.SetData(f, new MemoryStream(new byte[4]));
            Clipboard.SetDataObject(d, true);
            return true;
        }
        // Área de transferência ocupada por outro programa: o código continua na tela.
        catch (COMException) { return false; }
    }

    internal static bool IniciaComWindows
    {
        get { using var k = Registry.CurrentUser.OpenSubKey(ChaveDeInicio); return k?.GetValue(Nome) is string s && s.Trim('"').Equals(Environment.ProcessPath, StringComparison.OrdinalIgnoreCase); }
        set { using var k = Registry.CurrentUser.CreateSubKey(ChaveDeInicio); if (value) k.SetValue(Nome, $"\"{Environment.ProcessPath}\""); else k.DeleteValue(Nome, false); }
    }
}
