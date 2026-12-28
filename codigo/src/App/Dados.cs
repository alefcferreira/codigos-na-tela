using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace CodigosNaTela;

/// <summary>Configuração em %LOCALAPPDATA%\CodigosNaTela. O token e o endereço ficam cifrados: só esta conta do Windows, neste computador, consegue ler.</summary>
public sealed class Dados
{
    public string? TokenCifrado { get; set; }
    public string? EnderecoCifrado { get; set; }
    public long Dono { get; set; }
    public string NomeDoDono { get; set; } = "";
    /// <summary>Onde o painel abre. Vazio é o monitor principal.</summary>
    public string Monitor { get; set; } = "";

    public static string Pasta { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodigosNaTela");
    private static string Caminho => Path.Combine(Pasta, "config.json");
    private static readonly JsonSerializerOptions Opcoes = new() { WriteIndented = true };

    public string? Token { get => Abrir(TokenCifrado); set => TokenCifrado = Fechar(value); }
    public string? Endereco { get => Abrir(EnderecoCifrado); set => EnderecoCifrado = Fechar(value); }

    private static string? Fechar(string? texto) => texto is null ? null : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(texto), null, DataProtectionScope.CurrentUser));

    private static string? Abrir(string? cifrado)
    {
        if (cifrado is null) return null;
        // Configuração copiada de outro computador ou de outra conta: é preciso conectar de novo.
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(cifrado), null, DataProtectionScope.CurrentUser)); }
        catch (Exception x) when (x is CryptographicException or FormatException) { return null; }
    }

    public static Dados Ler()
    {
        try { return File.Exists(Caminho) ? JsonSerializer.Deserialize<Dados>(File.ReadAllText(Caminho)) ?? new() : new(); }
        catch (Exception x) when (x is JsonException or IOException or UnauthorizedAccessException) { Registrar(x); return new(); }
    }

    // As propriedades abertas não vão para o arquivo.
    private sealed record Arquivo(string? TokenCifrado, string? EnderecoCifrado, long Dono, string NomeDoDono, string Monitor);

    public void Salvar()
    {
        try
        {
            Directory.CreateDirectory(Pasta);
            File.WriteAllText(Caminho + ".tmp", JsonSerializer.Serialize(new Arquivo(TokenCifrado, EnderecoCifrado, Dono, NomeDoDono, Monitor), Opcoes));
            File.Move(Caminho + ".tmp", Caminho, true);
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException) { Registrar(x); }
    }

    /// <summary>Só o tipo e o lugar do erro: a mensagem poderia trazer um código ou o endereço secreto.</summary>
    public static void Registrar(Exception x)
    {
        try
        {
            Directory.CreateDirectory(Pasta);
            var arquivo = Path.Combine(Pasta, "erros.log");
            if (File.Exists(arquivo) && new FileInfo(arquivo).Length > 500_000) File.Delete(arquivo);
            File.AppendAllText(arquivo, $"{DateTime.Now:dd/MM HH:mm:ss} {x.GetType().Name}\n{x.StackTrace}\n");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
