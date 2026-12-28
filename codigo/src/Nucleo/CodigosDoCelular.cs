using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CodigosNaTela.Nucleo;

/// <summary>Recebe os SMS que uma automação do celular manda para um endereço secreto do ntfy.sh e tira deles o código.</summary>
public sealed class CodigosDoCelular(string endereco, HttpMessageHandler? rede = null) : IDisposable
{
    private readonly HttpClient _http = new(rede ?? new SocketsHttpHandler()) { Timeout = Timeout.InfiniteTimeSpan };
    private readonly CancellationTokenSource _fim = new();

    /// <summary>Código, texto e remetente do SMS (vazio se o Atalhos não mandar o campo "de").</summary>
    public event Action<string, string, string>? Chegou;
    public bool Conectado { get; private set; }

    /// <summary>O que chegou por último, sem o conteúdo: mostra se o problema está no iPhone ou aqui.</summary>
    public string? Ultima { get; private set; }

    /// <summary>Manda um SMS inventado pelo mesmo caminho do iPhone.</summary>
    public async Task Testar()
    {
        using var corpo = JsonContent.Create(new { sms = "Teste: seu código é 482913" });
        using var r = await _http.PostAsync(ParaMandar(endereco), corpo, _fim.Token).WaitAsync(TimeSpan.FromSeconds(15));
        r.EnsureSuccessStatusCode();
    }

    public static string NovoEndereco() => "codigos-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(20));

    /// <summary>Aceita o endereço inteiro, como está no app Atalhos, ou só a parte secreta. Null se não servir.</summary>
    public static string? LerEndereco(string colado)
    {
        var m = Regex.Match(colado.Trim(), @"^(?:https://ntfy\.sh/)?([A-Za-z0-9_-]{24,64})(?:/json)?/?(?:\?\S*)?$");
        return m.Success ? m.Groups[1].Value : null;
    }

    /// <summary>Sem guardar no servidor nem repassar a outros serviços: quem não estiver ouvindo na hora não recebe.</summary>
    public static string ParaMandar(string endereco) => $"https://ntfy.sh/{endereco}?cache=no&firebase=no";

    public void Ligar() => _ = Task.Run(Rodar);

    private async Task Rodar()
    {
        var espera = 2;
        while (!_fim.IsCancellationRequested)
        {
            try
            {
                using var r = await _http.GetAsync($"https://ntfy.sh/{endereco}/json", HttpCompletionOption.ResponseHeadersRead, _fim.Token);
                r.EnsureSuccessStatusCode();
                using var leitor = new StreamReader(await r.Content.ReadAsStreamAsync(_fim.Token));
                while (true)
                {
                    // O servidor manda um sinal a cada 45 segundos; silêncio maior é conexão morta.
                    using var prazo = CancellationTokenSource.CreateLinkedTokenSource(_fim.Token);
                    prazo.CancelAfter(TimeSpan.FromSeconds(120));
                    if (await leitor.ReadLineAsync(prazo.Token) is not { } linha) break;
                    Conectado = true;
                    espera = 2;
                    if (Mensagem(linha) is not { } sms) continue;
                    var codigo = Extrair(sms);
                    Ultima = $"Última mensagem do celular às {DateTime.Now:HH:mm:ss}: " + (codigo is not null ? "código reconhecido" : string.IsNullOrWhiteSpace(sms) ? "chegou vazia. No iPhone, confira a Entrada do Atalho no campo sms; no Android, o corpo {sms_message}" : "sem código no texto");
                    if (codigo is not null) Chegou?.Invoke(codigo, sms, Remetente(linha));
                }
            }
            catch (Exception) when (_fim.IsCancellationRequested) { return; }
            catch (Exception x) when (x is HttpRequestException or IOException or OperationCanceledException) { }
            Conectado = false;
            try { await Task.Delay(TimeSpan.FromSeconds(espera), _fim.Token); } catch (OperationCanceledException) { return; }
            espera = Math.Min(60, espera * 2);
        }
    }

    /// <summary>Texto do SMS dentro de uma linha do ntfy. O Atalhos manda o corpo em JSON, com o SMS em um campo qualquer.</summary>
    public static string? Mensagem(string linha)
    {
        try
        {
            using var j = JsonDocument.Parse(linha);
            if (j.RootElement.GetProperty("event").GetString() != "message") return null;
            var texto = j.RootElement.GetProperty("message").GetString() ?? "";
            if (!texto.StartsWith('{')) return texto;
            try
            {
                using var corpo = JsonDocument.Parse(texto);
                return string.Join("\n", corpo.RootElement.EnumerateObject().Where(p => p.Name != "de" && p.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number).Select(p => p.Value.ToString()));
            }
            catch (JsonException) { return texto; }
        }
        catch (Exception x) when (x is JsonException or KeyNotFoundException or InvalidOperationException) { return null; }
    }

    public static string Remetente(string linha)
    {
        try
        {
            using var j = JsonDocument.Parse(linha);
            using var corpo = JsonDocument.Parse(j.RootElement.GetProperty("message").GetString() ?? "");
            return corpo.RootElement.TryGetProperty("de", out var de) && de.ValueKind == JsonValueKind.String ? de.GetString()!.Trim() : "";
        }
        catch (Exception x) when (x is JsonException or KeyNotFoundException or InvalidOperationException) { return ""; }
    }

    /// <summary>O código de verificação do SMS, sem espaços nem traços, ou null se não houver um.</summary>
    public static string? Extrair(string sms) => CodigoDeAcesso.Extrair(sms);

    public void Dispose() { _fim.Cancel(); _http.Dispose(); }
}
