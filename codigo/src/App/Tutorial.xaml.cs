using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CodigosNaTela.Nucleo;

namespace CodigosNaTela;

public enum Aba { Iphone, Android, Telegram }

/// <summary>Passo a passo para configurar um celular do zero. O endereço secreto só vai para a área de transferência, nunca para a tela.</summary>
public partial class Tutorial : Window
{
    private readonly App _app;
    private readonly DispatcherTimer _relogio = new() { Interval = TimeSpan.FromSeconds(8) };

    public Tutorial(App app)
    {
        _app = app;
        InitializeComponent();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 40);
        AbaIphone.Checked += (_, _) => Montar(Iphone);
        AbaAndroid.Checked += (_, _) => Montar(Android);
        AbaTelegram.Checked += (_, _) => Montar(DoTelegram);
        _relogio.Tick += (_, _) => { _relogio.Stop(); CaixaAviso.Visibility = Visibility.Collapsed; };
        Closed += (_, _) => _relogio.Stop();
    }

    internal void Ir(Aba aba) => (aba switch { Aba.Android => AbaAndroid, Aba.Telegram => AbaTelegram, _ => AbaIphone }).IsChecked = true;

    private void Montar(Action cartoes)
    {
        Conteudo.Children.Clear();
        cartoes();
        Rolagem.ScrollToTop();
    }

    // As três abas
    private void Endereco(string ondeColar) => Cartao("1. Crie o seu endereço secreto",
        "É o caminho entre o celular e este computador. Quem cria é este programa, não o Telegram.",
        ["Clique em Copiar meu endereço. Se ainda não existir, ele é criado na hora.",
         "Passe para o celular do jeito que preferir, como nas Mensagens Salvas do Telegram.",
         $"Ele será usado {ondeColar}. Não mostre a ninguém: quem tiver o endereço consegue ler os SMS que passarem por ele."],
        ("Copiar meu endereço", CopiarEndereco));

    private void Teste() => Cartao("3. Teste", "",
        ["Na janela Configurações, clique em Testar. Se o código aparecer, o computador está pronto.",
         "Peça para alguém mandar um SMS para o celular: Seu código é 482913",
         "Se o primeiro teste funcionar e o SMS não aparecer, o problema está na automação do celular. Confira o endereço e o método POST."]);

    private void Iphone()
    {
        Endereco("na automação do app Atalhos");
        Cartao("2. Jeito rápido: peça para o iPhone montar",
            "Para iPhone com iOS 27 e Apple Intelligence (iPhone 15 Pro ou mais novo). Nos outros, use o passo a passo abaixo.",
            ["Clique em Copiar pedido pronto. O seu endereço já vai dentro dele.",
             "Passe o texto para o iPhone e abra o app Atalhos.",
             "Crie um atalho novo, escolha a opção de descrever o que você quer e cole o pedido.",
             "Confira o resultado antes de salvar: os dois gatilhos, o método POST e os campos sms e de."],
            ("Copiar pedido pronto", () => { if (ComEndereco() is { } e) Avisar(Ajustes.Copiar(Pedido(CodigosDoCelular.ParaMandar(e))) ? "Pedido copiado, com o seu endereço secreto dentro. Não compartilhe este texto." : NaoCopiou); }));
        Citacao(Pedido("https://ntfy.sh/SEU-ENDEREÇO-SECRETO"));
        Cartao("2. Ou monte passo a passo: o gatilho", "No app Atalhos. Os nomes podem mudar um pouco conforme a versão do iOS.",
            ["Toque em Automação, embaixo, e depois no +. No iOS 27, as automações ficam junto dos atalhos.",
             "Toque em Mensagem.",
             "Toque no Remetente em azul-claro, à esquerda do “é”, e troque por Mensagem. O da direita abre os contatos.",
             "Deve ficar: Mensagem contém código",
             "Deixe Confirmar Antes de Executar desligado. Em versões antigas, marque Executar Imediatamente e toque em Seguinte."]);
        Cartao("Depois, a ação", "",
            ["Toque em Buscar, digite URL e escolha “Obter Conteúdo de URL”.",
             "Toque em URL e cole o endereço secreto.",
             "Toque na setinha ao lado para abrir os detalhes. Em Método, escolha POST.",
             "Em Corpo do Pedido, deixe JSON. Toque em adicionar campo e escolha Texto.",
             "À esquerda, escreva sms. À direita, escolha a variável Entrada do Atalho.",
             "Para ver quem mandou, adicione outro campo de Texto chamado de, com Entrada do Atalho. Toque na etiqueta e escolha Remetente.",
             "Volte pela setinha. Ele salva sozinho."]);
        Cartao("Para não perder nenhum código", "",
            ["Crie outra automação igual com a palavra cod. Ela pega “codigo”, sem acento, e “code”.",
             "Se quiser, repita com senha e com token. Mensagens comuns com essas palavras passam pelo mesmo caminho, mas só códigos aparecem no computador."]);
        Teste();
    }

    private void Android()
    {
        Endereco("no app MacroDroid");
        Cartao("2. Monte no MacroDroid: o gatilho", "O Android não tem um app como o Atalhos. O MacroDroid é gratuito, com anúncios, e uma macro só resolve. Os nomes podem mudar um pouco conforme a versão.",
            ["Instale o MacroDroid pela Play Store, abra e toque em Adicionar Macro.",
             "Em Gatilhos, toque no + e procure por SMS. Escolha SMS Recebido (SMS Received).",
             "Escolha Qualquer Número (Any Number). “Qualquer Contato” deixaria de fora as empresas.",
             "No conteúdo da mensagem, escolha Contém (Contains) e escreva: código",
             "Adicione um segundo gatilho igual, com: cod",
             "Autorize o MacroDroid a ler SMS quando o celular pedir."]);
        Cartao("Depois, a ação", "",
            ["Em Ações, toque no + e procure por HTTP. Escolha Solicitação HTTP (HTTP Request).",
             "Em método, escolha POST. Em URL, cole o endereço secreto.",
             "No corpo do conteúdo (Content Body), escolha o tipo text/plain e escreva: {sms_message}",
             "Não ponha mais nada no corpo. Essa etiqueta é trocada pelo texto do SMS.",
             "Salve a macro com um nome, como Códigos na Tela, e deixe ligada."],
            ("Copiar {sms_message}", () => Avisar(Ajustes.Copiar("{sms_message}") ? "Copiado." : NaoCopiou)));
        Cartao("Para não parar sozinho", "",
            ["Nas configurações do Android, abra Aplicativos, MacroDroid, Bateria e escolha Sem restrições.",
             "Em Xiaomi, Samsung e outros, permita também o início automático, se houver essa opção."]);
        Teste();
        Cartao("Se o código demorar ou não chegar", "O Android 17 pode segurar por 3 horas os SMS com código antes de liberar para outros apps. É uma proteção do sistema, e este programa não tem como mudar. Nesse caso, use o Telegram: copie o SMS e cole na conversa com o seu bot.", [],
            ("Ver o Telegram", () => Ir(Aba.Telegram)));
    }

    private void DoTelegram()
    {
        Cartao("Para que serve", "É opcional e funciona em qualquer celular. Você cola um SMS na conversa com o seu bot e o código aparece no computador. O bot não lê os SMS sozinho: quem faz isso é a automação do iPhone ou do Android.", []);
        Cartao("1. Crie o seu bot e o link dele", "",
            ["No Telegram, procure por @BotFather, com o selo azul de verificado, e abra a conversa.",
             "Mande: /newbot",
             "Mande um nome para o bot. Pode ser qualquer um, como Meus Códigos.",
             "Mande um nome de usuário que ninguém usa e que termine em bot, como meus_codigos_123_bot.",
             "O BotFather responde com duas coisas: o link do bot, como t.me/meus_codigos_123_bot, e o token, uma linha com números, dois pontos e letras.",
             "O link serve para abrir a conversa. O token é a chave do bot: não mostre a ninguém."],
            ("Copiar /newbot", () => Avisar(Ajustes.Copiar("/newbot") ? "Copiado. Mande para o @BotFather." : NaoCopiou)));
        Cartao("2. Ligue o bot a este computador", "",
            ["Copie o token, cole em Telegram na janela Configurações e clique em Conectar.",
             "A janela mostra uma senha. Clique em Copiar senha.",
             "Abra o link do seu bot, toque em Começar e mande a senha.",
             "Quando ele responder “Pronto, emparelhado”, só a sua conta consegue usar o bot."],
            ("Abrir Configurações", _app.AbrirAjustes));
        Cartao("3. Teste", "", ["Mande para o bot: Seu código é 482913", "O código aparece no computador, já copiado."]);
        Cartao("Bom saber", "", ["Use um bot diferente em cada computador. O mesmo bot em dois para de funcionar nos dois.", "Se o token vazar, mande /revoke ao @BotFather para trocar e conecte de novo."]);
    }

    private static string Pedido(string url) =>
        "Crie uma automação que execute imediatamente, sem pedir confirmação e sem me notificar. Gatilho: quando eu receber uma mensagem de qualquer remetente que contenha \"código\". Adicione também um segundo gatilho igual, para mensagens que contenham \"cod\". " +
        $"Ação única: Obter Conteúdo de URL, com o endereço {url} , método POST, corpo do pedido em JSON, com dois campos de texto: \"sms\" com o conteúdo da mensagem recebida e \"de\" com o remetente da mensagem recebida. Não mostre nenhum resultado.";

    // Botões
    private const string NaoCopiou = "Não consegui copiar. Tente de novo.";

    private string? ComEndereco()
    {
        if (_app.Dados.Endereco is null) _app.UsarEndereco(CodigosDoCelular.NovoEndereco());
        return _app.Dados.Endereco;
    }

    private void CopiarEndereco()
    {
        var novo = _app.Dados.Endereco is null;
        if (ComEndereco() is { } e) Avisar(Ajustes.Copiar(CodigosDoCelular.ParaMandar(e)) ? (novo ? "Endereço criado e copiado." : "Endereço copiado. É o mesmo que este computador já usa.") : NaoCopiou);
    }

    private void Avisar(string texto)
    {
        Aviso.Text = texto;
        CaixaAviso.Visibility = Visibility.Visible;
        _relogio.Stop();
        _relogio.Start();
    }

    // Desenho
    private static readonly Brush Cinza = Cor("#B0AEA5"), Fundo = Cor("#30302E"), Laranja = Cor("#D97757");
    private static Brush Cor(string c) { var b = (Brush)new BrushConverter().ConvertFromString(c)!; b.Freeze(); return b; }

    private void Cartao(string titulo, string texto, string[] passos, (string Nome, Action Fazer)? botao = null)
    {
        var p = new StackPanel();
        p.Children.Add(new TextBlock { Text = titulo, FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        if (texto.Length > 0) p.Children.Add(new TextBlock { Text = texto, Foreground = Cinza, TextWrapping = TextWrapping.Wrap, Margin = new(0, 4, 0, 0) });
        foreach (var (passo, i) in passos.Select((x, i) => (x, i + 1)))
        {
            var linha = new DockPanel { Margin = new(0, 8, 0, 0) };
            linha.Children.Add(new TextBlock { Text = $"{i}.", Foreground = Laranja, FontWeight = FontWeights.SemiBold, Width = 24 });
            linha.Children.Add(new TextBlock { Text = passo, TextWrapping = TextWrapping.Wrap });
            p.Children.Add(linha);
        }
        if (botao is { } b)
        {
            var bt = new Button { Content = b.Nome, Background = Cor("#C6613F"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new(0, 12, 0, 0) };
            bt.Click += (_, _) => b.Fazer();
            p.Children.Add(bt);
        }
        Conteudo.Children.Add(new Border { Background = Fundo, CornerRadius = new(12), Padding = new(18, 14, 18, 14), Margin = new(0, 0, 0, 12), Child = p });
    }

    private void Citacao(string texto) => Conteudo.Children.Add(new Border { BorderBrush = Laranja, BorderThickness = new(2, 0, 0, 0), Padding = new(14, 2, 8, 2), Margin = new(8, 0, 0, 16),
        Child = new TextBlock { Text = texto, Foreground = Cinza, FontSize = 12.5, TextWrapping = TextWrapping.Wrap } });
}
