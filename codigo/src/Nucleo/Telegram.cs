using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CodigosNaTela.Nucleo;

public sealed class ErroDoTelegram(int codigo, string descricao) : Exception($"Telegram {codigo}: {descricao}") { public int Codigo => codigo; }

/// <summary>Bot da pessoa no Telegram. Só ouve a conta que se emparelhou com a senha mostrada no computador, e só procura códigos.</summary>
public sealed class Telegram : IDisposable
{
    private readonly HttpClient _http;
    private readonly string _token;
    private readonly CancellationTokenSource _fim = new();
    private readonly Dictionary<long, int> _erros = [];
    private int _errosAoTodo;

    public Telegram(string token, long dono, HttpMessageHandler? rede = null)
    {
        _token = token.Trim();
        Dono = dono;
        _http = rede is null ? new() : new(rede);
        _http.Timeout = TimeSpan.FromSeconds(75);
    }

    public long Dono { get; private set; }
    /// <summary>Nome de usuário do bot, sem o @. Vazio até a primeira conexão.</summary>
    public string Bot { get; private set; } = "";
    public string Senha { get; } = RandomNumberGenerator.GetString("ABCDEFGHJKMNPQRSTUVWXYZ23456789", 10);
    public string Situacao { get; private set; } = "Conectando…";
    public bool Conectado { get; private set; }

    public event Action<long, string>? Emparelhou;
    /// <summary>Código e a mensagem em que ele veio.</summary>
    public event Action<string, string>? Chegou;

    public static bool PareceToken(string t) => Regex.IsMatch(t.Trim(), @"^\d{6,12}:[A-Za-z0-9_-]{30,50}$");

    public void Ligar() => _ = Task.Run(Rodar);

    private async Task Rodar()
    {
        long proximo = 0;
        var espera = 2;
        while (!_fim.IsCancellationRequested)
        {
            try
            {
                if (Bot.Length == 0) Bot = (await Chamar("getMe", new { })).GetProperty("username").GetString()!;
                var novidades = await Chamar("getUpdates", new { offset = proximo, timeout = Conectado ? 50 : 0, allowed_updates = new[] { "message" } });
                (Conectado, Situacao, espera) = (true, "Conectado", 2);
                foreach (var n in novidades.EnumerateArray())
                {
                    proximo = n.GetProperty("update_id").GetInt64() + 1;
                    // Um recado com defeito não pode travar os seguintes.
                    try { await Tratar(n); } catch (Exception x) when (x is ErroDoTelegram or HttpRequestException or InvalidOperationException or KeyNotFoundException) { }
                }
            }
            catch (Exception) when (_fim.IsCancellationRequested) { return; }
            catch (ErroDoTelegram x) when (x.Codigo is 401 or 404) { (Conectado, Situacao) = (false, "O Telegram recusou este token"); return; }
            catch (Exception x)
            {
                Conectado = false;
                Situacao = x is ErroDoTelegram { Codigo: 409 } ? "Este bot já está em uso em outro computador. Crie um bot só para este" : "Sem conexão com o Telegram. Tentando de novo…";
                try { await Task.Delay(TimeSpan.FromSeconds(espera), _fim.Token); } catch (OperationCanceledException) { return; }
                espera = Math.Min(60, espera * 2);
            }
        }
    }

    private async Task Tratar(JsonElement n)
    {
        if (!n.TryGetProperty("message", out var m) || !m.TryGetProperty("from", out var de) || m.GetProperty("chat").GetProperty("type").GetString() != "private") return;
        var quem = de.GetProperty("id").GetInt64();
        var texto = m.TryGetProperty("text", out var t) ? t.GetString()!.Trim() : "";
        if (Dono == 0) { await Emparelhar(quem, de, texto); return; }
        // Desconhecidos não recebem nem resposta.
        if (quem != Dono) return;
        if (texto.StartsWith('/') || texto.Length == 0) { await Responder(quem, "Cole aqui um SMS com código, ou só o número, e ele aparece no computador."); return; }
        if (DateTimeOffset.UtcNow - DateTimeOffset.FromUnixTimeSeconds(m.GetProperty("date").GetInt64()) > TimeSpan.FromMinutes(5)) return;
        if (CodigoDeAcesso.DoTelegram(texto) is not { } codigo) { await Responder(quem, "Não achei um código nessa mensagem."); return; }
        Chegou?.Invoke(codigo, texto);
        await Responder(quem, "Apareceu no computador.");
    }

    private async Task Emparelhar(long quem, JsonElement de, string texto)
    {
        if (_errosAoTodo >= 30 || _erros.GetValueOrDefault(quem) >= 5) return;
        var dita = texto.StartsWith("/start", StringComparison.Ordinal) ? texto[6..].Trim() : texto;
        if (dita.Length == 0) { await Responder(quem, "Para emparelhar, mande a senha que aparece no computador."); return; }
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(dita.ToUpperInvariant()), Encoding.UTF8.GetBytes(Senha)))
        {
            _erros[quem] = _erros.GetValueOrDefault(quem) + 1;
            _errosAoTodo++;
            await Responder(quem, "Senha incorreta.");
            return;
        }
        Dono = quem;
        Emparelhou?.Invoke(quem, de.TryGetProperty("first_name", out var nome) ? nome.GetString() ?? "" : "");
        await Responder(quem, "Pronto, emparelhado. Cole aqui um SMS com código, ou só o número, e ele aparece no computador.");
    }

    private Task Responder(long quem, string texto) => Chamar("sendMessage", new { chat_id = quem, text = texto });

    private async Task<JsonElement> Chamar(string metodo, object dados)
    {
        using var r = await _http.PostAsJsonAsync($"https://api.telegram.org/bot{_token}/{metodo}", dados, _fim.Token);
        JsonElement j;
        try { j = await r.Content.ReadFromJsonAsync<JsonElement>(_fim.Token); }
        // Página de bloqueio da rede no lugar da resposta do Telegram: não quer dizer que o token está errado.
        catch (Exception x) when (x is JsonException or NotSupportedException) { throw new HttpRequestException("Resposta inesperada", x); }
        return j.GetProperty("ok").GetBoolean() ? j.GetProperty("result")
            : throw new ErroDoTelegram(j.GetProperty("error_code").GetInt32(), j.GetProperty("description").GetString() ?? "");
    }

    public void Dispose() { _fim.Cancel(); _http.Dispose(); }
}
