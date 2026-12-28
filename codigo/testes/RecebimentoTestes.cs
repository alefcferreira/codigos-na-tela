using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using CodigosNaTela.Nucleo;

namespace CodigosNaTela.Testes;

public class RecebimentoTestes
{
    /// <summary>Imita o Telegram: entrega as novidades enfileiradas e guarda o que foi respondido.</summary>
    private sealed class Rede : HttpMessageHandler
    {
        public readonly ConcurrentQueue<object> Novidades = new();
        public readonly BlockingCollection<string> Respostas = [];
        private int _n = 1;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage p, CancellationToken fim)
        {
            object r = true;
            var metodo = p.RequestUri!.Segments[^1];
            if (metodo == "getMe") r = new { username = "meu_bot" };
            else if (metodo == "getUpdates") { object? n; while (!Novidades.TryDequeue(out n)) await Task.Delay(5, fim); r = new[] { n }; }
            else Respostas.Add(JsonDocument.Parse(await p.Content!.ReadAsStringAsync(fim)).RootElement.GetProperty("text").GetString()!, fim);
            return new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(new { ok = true, result = r }), Encoding.UTF8, "application/json") };
        }
        public void Escrever(long quem, string texto, int minutosAtras = 0, string tipo = "private") => Novidades.Enqueue(new { update_id = _n++,
            message = new { from = new { id = quem, first_name = "Ana" }, chat = new { id = quem, type = tipo }, text = texto, date = DateTimeOffset.UtcNow.AddMinutes(-minutosAtras).ToUnixTimeSeconds() } });
        public string Resposta() => Respostas.TryTake(out var t, 5000) ? t : throw new TimeoutException();
    }

    private const string Token = "123456789:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    [Fact]
    public async Task SoOuveQuemSeEmparelhou()
    {
        var rede = new Rede();
        using var t = new Telegram(Token, 0, rede);
        var codigos = new BlockingCollection<string>();
        t.Chegou += (c, _) => codigos.Add(c);
        t.Ligar();
        rede.Escrever(7, "482913");
        Assert.Contains("incorreta", rede.Resposta());
        rede.Escrever(5, "/start " + t.Senha.ToLowerInvariant());
        Assert.Contains("emparelhado", rede.Resposta());
        Assert.Equal(5, t.Dono);
        rede.Escrever(7, "111222");
        rede.Escrever(5, "333444", 30);
        rede.Escrever(5, "555666", tipo: "group");
        rede.Escrever(5, "oi, tudo bem?");
        Assert.Contains("Não achei", rede.Resposta());
        rede.Escrever(5, "Seu código de verificação é 482913. Não compartilhe.");
        Assert.Contains("computador", rede.Resposta());
        Assert.Equal("482913", codigos.Take());
        await Task.Delay(50);
        Assert.Empty(codigos);
    }

    [Fact]
    public async Task ParaDeAceitarSenhasDepoisDeCincoErros()
    {
        var rede = new Rede();
        using var t = new Telegram(Token, 0, rede);
        t.Ligar();
        for (var i = 0; i < 5; i++) { rede.Escrever(7, "errada" + i); rede.Resposta(); }
        rede.Escrever(7, t.Senha);
        await Task.Delay(200);
        Assert.Equal(0, t.Dono);
    }

    /// <summary>Imita o ntfy.sh: um sinal de vida, uma mensagem sem código e um SMS.</summary>
    private sealed class Ntfy : HttpMessageHandler
    {
        private int _vez;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage p, CancellationToken fim)
        {
            if (_vez++ > 0) await Task.Delay(-1, fim);
            var linhas = new object[] { new { @event = "keepalive" }, new { @event = "message", message = "oi" }, new { @event = "message", message = JsonSerializer.Serialize(new { sms = "Seu código é 482913", de = "28282" }) } };
            return new(HttpStatusCode.OK) { Content = new StringContent(string.Join("\n", linhas.Select(l => JsonSerializer.Serialize(l)))) };
        }
    }

    [Fact]
    public void RecebeOSmsDoIphone()
    {
        using var c = new CodigosDoCelular("codigos-teste", new Ntfy());
        var chegou = new BlockingCollection<(string, string, string)>();
        c.Chegou += (a, b, d) => chegou.Add((a, b, d));
        c.Ligar();
        Assert.True(chegou.TryTake(out var x, 5000));
        Assert.Equal(("482913", "Seu código é 482913", "28282"), x);
    }

    [Fact]
    public void LeOTextoPuroDoAndroid()
    {
        // O MacroDroid manda só o texto do SMS, com aspas e quebras de linha como vieram.
        const string sms = "Banco \"X\":\nseu código é 482913";
        var linha = JsonSerializer.Serialize(new { @event = "message", message = sms });
        Assert.Equal(sms, CodigosDoCelular.Mensagem(linha));
        Assert.Equal("482913", CodigosDoCelular.Extrair(CodigosDoCelular.Mensagem(linha)!));
        Assert.Equal("", CodigosDoCelular.Remetente(linha));
    }

    [Fact]
    public void AceitaOEnderecoComoEstaNoAtalhos()
    {
        var e = CodigosDoCelular.NovoEndereco();
        Assert.Equal(e, CodigosDoCelular.LerEndereco(e));
        Assert.Equal(e, CodigosDoCelular.LerEndereco($"  {CodigosDoCelular.ParaMandar(e)}\n"));
        Assert.Equal(e, CodigosDoCelular.LerEndereco($"https://ntfy.sh/{e}"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("curto")]
    [InlineData("https://outrosite.com/abcdefghijklmnopqrstuvwxyz0123")]
    [InlineData("http://ntfy.sh/abcdefghijklmnopqrstuvwxyz0123")]
    public void RecusaEnderecoErrado(string colado) => Assert.Null(CodigosDoCelular.LerEndereco(colado));
}
