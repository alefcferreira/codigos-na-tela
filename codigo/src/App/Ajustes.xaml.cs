using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CodigosNaTela.Nucleo;

namespace CodigosNaTela;

/// <summary>A única janela do programa: conecta o iPhone e o Telegram e escolhe onde o código aparece.</summary>
public partial class Ajustes : Window
{
    private readonly App _app;
    private readonly DispatcherTimer _relogio = new() { Interval = TimeSpan.FromSeconds(1) };
    private string? _avisoSms, _avisoBot;
    private int _segundosSms, _segundosBot;

    public Ajustes(App app)
    {
        _app = app;
        InitializeComponent();
        Rodape.Text = $"Códigos na Tela {App.Versao} · Desenvolvido por LeFiM";
        Inicio.IsChecked = App.IniciaComWindows;
        var telas = System.Windows.Forms.Screen.AllScreens.OrderBy(t => t.Bounds.X).ToList();
        foreach (var (t, i) in telas.Select((t, i) => (t, i)))
        {
            var r = new RadioButton { Content = telas.Count == 1 ? "Monitor único" : $"Monitor {i + 1}, da esquerda para a direita{(t.Primary ? " (principal)" : "")}", Foreground = Foreground, Margin = new(0, 0, 18, 4), IsChecked = t.DeviceName == app.Tela.DeviceName };
            r.Checked += (_, _) => { _app.Dados.Monitor = t.Primary ? "" : t.DeviceName; _app.Dados.Salvar(); };
            Monitores.Children.Add(r);
        }
        _relogio.Tick += (_, _) => Desenhar();
        _relogio.Start();
        Closed += (_, _) => _relogio.Stop();
        Desenhar();
    }

    private void Desenhar()
    {
        static Visibility Se(bool v) => v ? Visibility.Visible : Visibility.Collapsed;
        if (_avisoSms is not null && --_segundosSms <= 0) _avisoSms = null;
        if (_avisoBot is not null && --_segundosBot <= 0) _avisoBot = null;

        var sms = _app.Sms;
        TextoSms.Text = _avisoSms ?? (sms is null ? "Cole o endereço secreto que já está na automação do seu celular, ou crie um novo. O mesmo endereço pode ser usado em mais de um computador."
            : sms.Conectado ? sms.Ultima ?? "Ligado, esperando códigos." : "Sem conexão com o ntfy.sh. Tentando de novo… Se não conectar, a rede pode estar bloqueando este site.");
        LinhaEndereco.Visibility = BotaoCriar.Visibility = Se(sms is null);
        BotaoCopiar.Visibility = BotaoTestar.Visibility = BotaoTirarSms.Visibility = Se(sms is not null);

        var bot = _app.Bot;
        TextoBot.Text = _avisoBot ?? (bot is null ? "Opcional. No Telegram, abra o @BotFather, mande /newbot e cole aqui o token. Use um bot só para este computador: o mesmo bot em dois computadores para de funcionar nos dois."
            : !bot.Conectado ? bot.Situacao
            : bot.Dono == 0 ? $"Conectado. Agora, no Telegram, abra @{bot.Bot} e mande esta senha: {bot.Senha}"
            : $"Emparelhado{(_app.Dados.NomeDoDono is { Length: > 0 } n ? " com " + n : "")}. Cole um SMS na conversa com @{bot.Bot} e o código aparece aqui.");
        LinhaToken.Visibility = Se(bot is null);
        BotaoTirarBot.Visibility = Se(bot is not null);
        BotaoSenha.Visibility = Se(bot is { Conectado: true, Dono: 0 });
    }

    private void AvisarSms(string t) { (_avisoSms, _segundosSms) = (t, 7); Desenhar(); }
    private void AvisarBot(string t) { (_avisoBot, _segundosBot) = (t, 7); Desenhar(); }

    internal static bool Copiar(string t) { try { Clipboard.SetText(t); return true; } catch (System.Runtime.InteropServices.COMException) { return false; } }

    private void AoUsarEndereco(object s, RoutedEventArgs e)
    {
        if (CodigosDoCelular.LerEndereco(Endereco.Text) is not { } endereco) { AvisarSms("Não parece o endereço certo. Copie o URL inteiro da automação do celular: ele começa com https://ntfy.sh/"); return; }
        Endereco.Clear();
        _app.UsarEndereco(endereco);
        Desenhar();
    }

    private void AoCriar(object s, RoutedEventArgs e)
    {
        _app.UsarEndereco(CodigosDoCelular.NovoEndereco());
        _app.AbrirTutorial();
        AvisarSms("Endereço criado. Copie e siga o tutorial.");
    }

    private void AoCopiarEndereco(object s, RoutedEventArgs e) { if (_app.Dados.Endereco is { } x) AvisarSms(Copiar(CodigosDoCelular.ParaMandar(x)) ? "Endereço copiado. Ele é secreto: quem tiver pode mandar mensagens para esta tela e ler os SMS que passarem por ele." : "Não consegui copiar. Tente de novo."); }
    private void AoVerTutorial(object s, RoutedEventArgs e) => _app.AbrirTutorial();
    private void AoTirarSms(object s, RoutedEventArgs e) { _app.UsarEndereco(null); AvisarSms("Desligado neste computador. A automação do celular continua como está."); }

    private async void AoTestar(object s, RoutedEventArgs e)
    {
        AvisarSms("Mandando um código de mentira…");
        _app.EsquecerUltimo();
        try { if (_app.Sms is { } c) await c.Testar(); }
        catch (Exception x) when (x is HttpRequestException or TimeoutException or OperationCanceledException) { AvisarSms("O ntfy.sh não respondeu. Confira a internet ou se a rede bloqueia este site."); }
    }

    private void AoConectar(object s, RoutedEventArgs e)
    {
        var ok = _app.ConectarBot(Token.Password);
        if (ok) { Token.Clear(); Desenhar(); } else AvisarBot("Isto não parece um token do BotFather. Copie a linha inteira, com os números, os dois pontos e as letras.");
    }

    private void AoCopiarSenha(object s, RoutedEventArgs e) { if (_app.Bot is { } b) AvisarBot(Copiar(b.Senha) ? $"Senha copiada. Mande para @{b.Bot} no Telegram." : "Não consegui copiar. Tente de novo."); }
    private void AoTirarBot(object s, RoutedEventArgs e) { _app.EsquecerBot(); Desenhar(); }
    private void AoMudarInicio(object s, RoutedEventArgs e) => App.IniciaComWindows = Inicio.IsChecked == true;
    private void AoVerExemplo(object s, RoutedEventArgs e) => _app.MostrarExemplo();

}
