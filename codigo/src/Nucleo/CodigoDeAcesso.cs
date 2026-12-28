using System.Text.RegularExpressions;

namespace CodigosNaTela.Nucleo;

/// <summary>
/// Acha o código de acesso em um SMS, com as muitas frases que bancos, lojas e aplicativos usam. Prefere calar a mostrar
/// o número errado: pedido, protocolo, final de cartão, telefone e valor não são códigos.
/// </summary>
public static partial class CodigoDeAcesso
{
    private const RegexOptions Livre = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // "Código" que não é de acesso: sai do texto antes da busca, mantendo as posições.
    [GeneratedRegex(@"(?:c[oó]d(?:igo)?\.?|code|senha)\s+(?:de\s+|do\s+|da\s+|d[eo]\s+)?(?:rastre\w*|barras?|cliente|postal|promocional|pedido|produto|reserva|compra|desconto|objeto|entrega|retirada|atendimento|boleto|pix|convite|indica[çc][ãa]o)", Livre)]
    private static partial Regex OutroCodigo();
    [GeneratedRegex(@"cupo[mn]|\bdesconto\b|\d\s*% ?(?:off|de)", Livre)]
    private static partial Regex Propaganda();
    [GeneratedRegex(@"c[oó]digo|\bc[oó]d\b\.?|\bcode\b|\bpasscode\b|\botp\b|\bi?token\b|\bpin\b|\bsenha\b|\bpassword\b|\b2fa\b|\bcontrase[ñn]a\b|\bclave\b|\bchave de (?:acesso|seguran[çc]a|verifica\w+)", Livre)]
    private static partial Regex Forte();
    [GeneratedRegex(@"verif|confirm|autentic|authent|autoriz|authoriz|\blog[ -]?in\b|\bsign[ -]?(?:in|up)\b|\bacess|\baccess\b|\bentrar\b|ativa[rç]|activat|cadastr|\bconta\b|\baccount\b|identidade|redefin|recuper|\breset\b|seguran[çc]a|security", Livre)]
    private static partial Regex Motivo();
    [GeneratedRegex(@"\b(?:use|utilize|digite|informe|insira|inser[ie]r?|coloque|enter|type|introduz[ac]|ingres[ae]|digitar|usar|usando)\b[^\d\n.!?]{0,25}$", Livre)]
    private static partial Regex Mandando();
    [GeneratedRegex(@"(?:verif\w*|confirm\w*|autentic\w*|authent\w*|seguran[çc]a|security|acesso|access|login|ativa[çc][ãa]o)[^\d\n.!?]{0,25}(?::|\b[ée]h?\b|\bis\b|\bes\b)\W{0,3}$", Livre)]
    private static partial Regex Anuncia();
    [GeneratedRegex(@"^\W{0,3}(?:[ée]|is|es|eh)\s+(?:o\s+|a\s+)?(?:seu|sua|your|tu|su)\b[^\d\n.!?]{0,40}(?:verif|confirm|autentic|authent|acess|access|login|entrar|seguran|security|ativa)", Livre)]
    private static partial Regex Apresenta();
    [GeneratedRegex(@"\b(?:pedido|compra|cart[ãa]o|final|protocolo|ordem|order|nota|nf-?e?|fatura|boleto|cep|ag[êe]ncia|conta|valor|saldo|limite|ligue|tel(?:efone)?|fone|sac|central|contrato|matr[íi]cula|parcela|processo|sala|quarto|apto|apartamento|placa|voo|mesa|rua|av|avenida|objeto|ramal|pontos|em|ano|de)\b\.?\W{0,4}(?:n[ºo°.]\s*)?$", Livre)]
    private static partial Regex OutraCoisa();

    // Fora: dinheiro, datas, horas, porcentagens, endereços da internet e pedaços de números maiores, como telefones.
    [GeneratedRegex(@"(?<![\w.,/:+*#=&@-])(?<!R\$ ?)(?<!\(\d\d\) ?)(?<!\d[ -])(?:[A-Z]{1,3}-)?(?<c>\d{3}[ -]\d{3,4}|\d{2} \d{2} \d{2}|\d(?:[ -]\d){3,7}|\d{4} \d{4}|\d{4,8})(?![\w/%*@]|:\d|[.,-]\d| \d| ?(?:reais|km|pontos|horas|h\b|min))|(?<=:)(?<c>\d{4,8})(?![\w/%*@]|:\d|[.,-]\d| \d)")]
    private static partial Regex Numero();
    // Letras com números, em maiúsculas: AB12C9, X7K-29P.
    [GeneratedRegex(@"(?<![\w./:=&@-])(?<c>(?=[A-Z0-9-]*\d)(?=[A-Z0-9-]*[A-Z])[A-Z0-9]{2,5}-?[A-Z0-9]{2,5})(?![\w/@-])")]
    private static partial Regex Misto();

    public static string? Extrair(string sms)
    {
        if (sms.Length > 2000) return null;
        var texto = OutroCodigo().Replace(sms, m => new string('_', m.Length));
        var fortes = Forte().Matches(texto);
        if (Propaganda().IsMatch(texto) && !Motivo().IsMatch(texto)) return null;

        (string Codigo, double Nota) melhor = ("", 0);
        foreach (var (m, misto) in Numero().Matches(texto).Select(m => (m, false)).Concat(Misto().Matches(texto).Select(m => (m, true))))
        {
            var g = m.Groups["c"];
            var antes = texto[Math.Max(0, m.Index - 60)..m.Index];
            var depois = texto[(m.Index + m.Length)..];
            var valor = Regex.Replace(g.Value, "[ -]", "");
            if (valor.Length is < 4 or > 10) continue;
            var perto = fortes.Count == 0 ? int.MaxValue : fortes.Min(f => f.Index < m.Index ? m.Index - f.Index - f.Length : f.Index - m.Index - m.Length + 5);
            var colado = Mandando().IsMatch(antes) || Anuncia().IsMatch(antes) || Apresenta().IsMatch(depois);
            // Sem a palavra "código" ou parecida, a frase inteira precisa falar de acesso.
            var nota = perto <= 120 ? 100 - perto / 2.0 : colado && Motivo().IsMatch(texto) ? 45 : 0;
            if (nota == 0) continue;
            if (colado) nota += 25;
            if (OutraCoisa().IsMatch(antes) && perto > 12 && !colado) continue;
            if (OutraCoisa().IsMatch(antes) && perto > 4) nota -= 30;
            // "Senha" costuma vir em conselhos: só vale com o número logo ao lado.
            if (perto != int.MaxValue && !colado && perto > 45 && fortes.All(f => f.Value.StartsWith("senha", StringComparison.OrdinalIgnoreCase))) continue;
            if (Regex.IsMatch(valor, @"^(?:19|20)\d\d$")) nota -= 40;
            if (misto) { if (perto > 40) continue; nota -= 15; }
            else if (valor.Length is >= 5 and <= 7) nota += 8;
            if (nota > melhor.Nota) melhor = (valor, nota);
        }
        return melhor.Nota > 20 ? melhor.Codigo : null;
    }

    [GeneratedRegex(@"\b(?:seu|sua|your|tu|su)\b|verif|n[ãa]o compartilhe|don.?t share|expira|expires|v[áa]lid|\bG-\d", Livre)]
    private static partial Regex JeitoDeSms();
    [GeneratedRegex(@"^\W*(?:claude\W+)?(?:n[oa] projeto|mud[ea]|troqu?[ea]|alter[ea]|coloqu?[ea]|cri[ea]|fa[çc]a|faz|abr[ae]|escrev[ae]|mand[ae]|adicion[ea]|corrij[ae]|corrige|quero|preciso|anot[ae]|digit[ae]|p[õo]e)\b", Livre)]
    private static partial Regex Ordem();

    /// <summary>Mensagem do Telegram que é um SMS copiado, ou só o número, e não um pedido.</summary>
    public static string? DoTelegram(string texto) =>
        Regex.IsMatch(texto.Trim(), @"^(?:\d{4,8}|\d{3}[ -]\d{3})$") ? Regex.Replace(texto, @"\D", "")
        : !Ordem().IsMatch(texto) && JeitoDeSms().IsMatch(texto) ? Extrair(texto) : null;
}
