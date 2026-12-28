using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace CodigosNaTela;

/// <summary>Aviso no canto de baixo do monitor escolhido. Não tira o foco do programa em uso, para bastar colar.</summary>
public partial class PainelDeCodigo : Window
{
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Esq, Topo, Dir, Base; }
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint h, out Rect r);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint h, nint depois, int x, int y, int l, int a, uint modo);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] private static extern nint SetWindowLongPtr(nint h, int i, nint v);

    private readonly Func<string, bool> _copiar;
    private readonly DispatcherTimer _fim = new() { Interval = TimeSpan.FromSeconds(1) };
    private int _restam;

    public required Func<System.Windows.Forms.Screen> Tela { get; init; }

    public PainelDeCodigo(Func<string, bool> copiar)
    {
        _copiar = copiar;
        InitializeComponent();
        SizeChanged += (_, _) => Posicionar();
        // Com o mouse em cima, o painel espera.
        _fim.Tick += (_, _) => { if (!IsMouseOver && --_restam <= 0) Close(); };
        Closed += (_, _) => _fim.Stop();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var h = new WindowInteropHelper(this).Handle;
        SetWindowLongPtr(h, -20, GetWindowLongPtr(h, -20) | 0x08000000 | 0x80);
        Posicionar();
    }

    private void Posicionar()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h == 0) return;
        var a = Tela().WorkingArea;
        // Em outro monitor a escala muda o tamanho: a segunda vez acerta o canto.
        for (var i = 0; i < 2; i++)
        {
            if (!GetWindowRect(h, out var r)) return;
            SetWindowPos(h, -1, a.Right - (r.Dir - r.Esq) - 16, a.Bottom - (r.Base - r.Topo) - 16, 0, 0, 0x1 | 0x10);
        }
    }

    /// <summary>Sempre o mais recente: um código novo toma o lugar do anterior.</summary>
    public void Mostrar(string titulo, string codigo, string mensagem, bool copiado, DateTime quando)
    {
        (Titulo.Text, Codigo.Text, Mensagem.Text, Hora.Text) = (titulo, codigo, mensagem, quando.ToString("HH:mm:ss"));
        Estado.Text = copiado ? "Já copiado: é só colar com Ctrl+V" : "Clique em Copiar para usar";
        _restam = 60;
        _fim.Start();
        Show();
        Posicionar();
    }

    private void AoCopiar(object s, RoutedEventArgs e) => Estado.Text = _copiar(Codigo.Text) ? "Copiado: é só colar com Ctrl+V" : "Não consegui copiar. Tente de novo.";
    private void AoFechar(object s, RoutedEventArgs e) => Close();
}
