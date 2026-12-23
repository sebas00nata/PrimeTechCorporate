using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;
using PrimeTechHub.Mapa;

namespace PrimeTechHub.Ui
{
    /// <summary>Um movimento da câmara: quanto demora e onde ela está em cada instante (0 a 1).</summary>
    internal sealed class Passeio
    {
        /// <summary>Em milissegundos.</summary>
        public double Duracao;

        /// <summary>A pose no instante t; também diz que autocarros e que marca se veem. Corre fora da linha da janela.</summary>
        public Func<double, Extras, Pose> Em;

        /// <summary>O que fica por baixo no fim, do tamanho da imagem: se existir, a viagem funde-se com isso em vez de cortar.</summary>
        public volatile int[] Depois;
    }

    /// <summary>
    /// Mostra o mapa em movimento a 60 imagens por segundo, por cima de uma parte da janela. O WPF, a desenhar por software, não passa das 30
    /// quando se mexe o ecrã todo; por isso, só durante a viagem, há uma janela filha pintada por uma linha de execução própria.
    /// O rato e o teclado continuam a ser da janela do Hub. Parada, não existe: não gasta nada.
    /// </summary>
    internal sealed class Viagem
    {
        private const double FundirMs = 150, FundirNoFimMs = 320;

        private readonly Cena _cena;
        private readonly Tela _tela;
        private readonly Dispatcher _dispatcher;
        private readonly object _guarda = new object();
        private readonly Stopwatch _relogio = Stopwatch.StartNew();

        private IntPtr _janela;
        private int _largura, _altura, _numero;
        private Passeio _passeio;
        private double _inicio, _comecou;
        private int[] _antes;
        private bool _corre, _saltar;
        private Thread _linha;

        /// <param name="tela">Partilhada com quem pinta o mapa parado: só se usa com ela trancada.</param>
        public Viagem(Cena cena, Tela tela, Dispatcher dispatcher)
        {
            _cena = cena;
            _tela = tela;
            _dispatcher = dispatcher;
        }

        /// <summary>A janela está à vista (em movimento, ou já parada na última imagem até <see cref="Esconder"/>).</summary>
        public bool AVista { get; private set; }

        /// <summary>O tempo entre imagens da última viagem, em milissegundos (16,7 num ecrã de 60 Hz).</summary>
        public List<double> Tempos { get; private set; } = new List<double>();

        /// <summary>Chegou: na linha da janela, com a última imagem.</summary>
        public event Action<int[]> Chegou;

        /// <summary>Onde está a câmara agora, e em que parte da viagem (0 a 1).</summary>
        public Pose Agora(out double t)
        {
            lock (_guarda)
            {
                t = _corre && !_saltar ? Math.Min(1, (_relogio.Elapsed.TotalMilliseconds - _inicio) / _passeio.Duracao) : 1;
                return _passeio.Em(t, new Extras());
            }
        }

        /// <summary>Começa por cima do retângulo dado (em pontos do ecrã, dentro da janela).</summary>
        /// <param name="desvanecer">Funde o que se via antes com o mapa, em vez de cortar.</param>
        public bool Comecar(IntPtr pai, int x, int y, int largura, int altura, Passeio passeio, bool desvanecer)
        {
            Esconder();
            if (largura < 50 || altura < 50) return false;
            _antes = desvanecer ? Fotografar(pai, x, y, largura, altura) : null;
            _janela = Janela.Criar(pai, x, y, largura, altura);
            if (_janela == IntPtr.Zero) return false;
            _largura = largura;
            _altura = altura;
            AVista = true;
            Arrancar(passeio);
            return true;
        }

        /// <summary>Muda de destino a meio, sem parar.</summary>
        public void Mudar(Passeio passeio)
        {
            lock (_guarda)
            {
                if (_corre) { _passeio = passeio; _inicio = _relogio.Elapsed.TotalMilliseconds; _saltar = false; _numero++; return; }
            }
            Arrancar(passeio);
        }

        /// <summary>A última viagem foi cortada a meio por quem usa.</summary>
        public bool Saltou => _saltar;

        /// <summary>Vai já para a última imagem.</summary>
        public void Saltar()
        {
            lock (_guarda) _saltar = true;
        }

        /// <summary>Tira a janela do ecrã e para tudo. Pode chamar-se em qualquer altura.</summary>
        public void Esconder()
        {
            lock (_guarda) { _corre = false; _numero++; }
            // Nunca fica preso: a linha não espera por nada da janela, só acaba a imagem que tem em mãos.
            _linha?.Join(250);
            _linha = null;
            if (_janela != IntPtr.Zero) Janela.Destruir(_janela);
            _janela = IntPtr.Zero;
            _antes = null;
            AVista = false;
        }

        private void Arrancar(Passeio passeio)
        {
            lock (_guarda)
            {
                _passeio = passeio;
                _inicio = _comecou = _relogio.Elapsed.TotalMilliseconds;
                _saltar = false;
                _corre = true;
                _numero++;
            }
            _linha = new Thread(Correr) { IsBackground = true, Name = "Viagem", Priority = ThreadPriority.AboveNormal };
            _linha.Start();
        }

        private void Correr()
        {
            var janela = _janela;
            var extras = new Extras();
            var tempos = new List<double>(120);
            double anterior = -1;
            while (true)
            {
                Passeio p;
                double t, agora = _relogio.Elapsed.TotalMilliseconds;
                int numero;
                lock (_guarda)
                {
                    if (!_corre) return;
                    p = _passeio;
                    t = _saltar ? 1 : Math.Min(1, (agora - _inicio) / p.Duracao);
                    numero = _numero;
                }
                extras.Antes = _antes;
                extras.AntesVe = _saltar ? 0 : (int)(256 * Math.Max(0, 1 - (agora - _comecou) / FundirMs));
                double falta = (1 - t) * p.Duracao;
                if (p.Depois != null && falta < FundirNoFimMs)
                {
                    extras.Antes = p.Depois;
                    extras.AntesVe = (int)(256 * (1 - falta / FundirNoFimMs));
                }
                extras.Autocarros.Clear();
                extras.Marca = null;
                int[] ultima = null;
                try
                {
                    lock (_tela)
                    {
                        _cena.Desenhar(_tela, p.Em(t, extras), _largura, _altura, extras);
                        Janela.Pintar(janela, _tela.Pontos, _largura, _altura);
                        if (t >= 1) ultima = (int[])_tela.Pontos.Clone();
                    }
                }
                catch (Exception)
                {
                    // Uma viagem que falha não pode levar o Hub atrás: chega-se já, sem imagem.
                    t = 1;
                }
                if (t >= 1)
                {
                    lock (_guarda)
                    {
                        if (_numero != numero) continue; // mudou de destino nesta última imagem
                        _corre = false;
                    }
                    Tempos = tempos;
                    _dispatcher.BeginInvoke(new Action(() => { if (_numero == numero) Chegou?.Invoke(ultima); }), DispatcherPriority.Normal);
                    return;
                }
                Janela.EsperarEcra();
                double depois = _relogio.Elapsed.TotalMilliseconds;
                if (anterior >= 0) tempos.Add(depois - anterior);
                // Sem o compositor do Windows (sessão bloqueada, por exemplo) a espera volta logo: não se corre à solta.
                if (depois - agora < 3) Thread.Sleep(10);
                anterior = depois;
            }
        }

        /// <summary>O que está agora na janela, para a viagem começar por aí. Null se não der.</summary>
        private static int[] Fotografar(IntPtr janela, int x, int y, int largura, int altura) => Janela.Ler(janela, x, y, largura, altura);

        /// <summary>A janela filha e as chamadas do Windows.</summary>
        private static class Janela
        {
            private const string Classe = "PrimeTechHubViagem";
            private static readonly WndProc Mensagens = Tratar; // guardado: o Windows fica com o endereço
            private static ushort _registada;

            private delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);

            private static IntPtr Tratar(IntPtr h, uint m, IntPtr w, IntPtr l)
            {
                if (m == 0x0084) return new IntPtr(-1); // WM_NCHITTEST: o rato passa para o Hub
                if (m == 0x0014) return new IntPtr(1);  // WM_ERASEBKGND: não apaga, senão via-se um clarão
                return DefWindowProc(h, m, w, l);
            }

            public static IntPtr Criar(IntPtr pai, int x, int y, int largura, int altura)
            {
                var modulo = GetModuleHandle(null);
                if (_registada == 0)
                {
                    var c = new ClasseJanela { Tamanho = (uint)Marshal.SizeOf(typeof(ClasseJanela)), Proc = Marshal.GetFunctionPointerForDelegate(Mensagens), Modulo = modulo, Nome = Classe };
                    _registada = RegisterClassEx(ref c);
                    if (_registada == 0) return IntPtr.Zero;
                }
                // O WPF não pode pintar por cima da viagem.
                int estilo = GetWindowLong(pai, -16);
                if ((estilo & 0x02000000) == 0) SetWindowLong(pai, -16, estilo | 0x02000000); // WS_CLIPCHILDREN
                // (Nunca com WS_EX_TRANSPARENT: o Windows deixava o WPF pintar por cima do mapa, e ele piscava.)
                var h = CreateWindowEx(0x08000000, Classe, "", 0x40000000, x, y, largura, altura, pai, IntPtr.Zero, modulo, IntPtr.Zero);
                if (h != IntPtr.Zero) SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040); // por cima, sem ativar
                return h;
            }

            public static void Destruir(IntPtr h) => DestroyWindow(h);

            public static unsafe void Pintar(IntPtr h, int[] pontos, int largura, int altura)
            {
                var dc = GetDC(h);
                if (dc == IntPtr.Zero) return;
                var bi = Formato(largura, altura);
                fixed (int* p = pontos) SetDIBitsToDevice(dc, 0, 0, (uint)largura, (uint)altura, 0, 0, 0, (uint)altura, (IntPtr)p, ref bi, 0);
                GdiFlush();
                ReleaseDC(h, dc);
            }

            public static int[] Ler(IntPtr h, int x, int y, int largura, int altura)
            {
                IntPtr dc = GetDC(h), mem = IntPtr.Zero, bmp = IntPtr.Zero, velho = IntPtr.Zero;
                if (dc == IntPtr.Zero) return null;
                try
                {
                    mem = CreateCompatibleDC(dc);
                    var bi = Formato(largura, altura);
                    bmp = CreateDIBSection(dc, ref bi, 0, out var bits, IntPtr.Zero, 0);
                    if (mem == IntPtr.Zero || bmp == IntPtr.Zero) return null;
                    velho = SelectObject(mem, bmp);
                    if (!BitBlt(mem, 0, 0, largura, altura, dc, x, y, 0x00CC0020)) return null;
                    GdiFlush();
                    var r = new int[largura * altura];
                    Marshal.Copy(bits, r, 0, r.Length);
                    return r;
                }
                finally
                {
                    if (velho != IntPtr.Zero) SelectObject(mem, velho);
                    if (bmp != IntPtr.Zero) DeleteObject(bmp);
                    if (mem != IntPtr.Zero) DeleteDC(mem);
                    ReleaseDC(h, dc);
                }
            }

            public static void EsperarEcra()
            {
                try { DwmFlush(); }
                catch (DllNotFoundException) { }
            }

            private static Cabecalho Formato(int largura, int altura) =>
                new Cabecalho { Tamanho = 40, Largura = largura, Altura = -altura, Planos = 1, Bits = 32 };

            [StructLayout(LayoutKind.Sequential)]
            private struct Cabecalho
            {
                public int Tamanho, Largura, Altura;
                public short Planos, Bits;
                public int Compressao, TamanhoImagem, X, Y, Usadas, Importantes;
            }

            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
            private struct ClasseJanela
            {
                public uint Tamanho, Estilo;
                public IntPtr Proc;
                public int ExtraClasse, ExtraJanela;
                public IntPtr Modulo, Icone, Cursor, Fundo;
                public string Menu, Nome;
                public IntPtr IconePequeno;
            }

            [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern ushort RegisterClassEx(ref ClasseJanela c);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateWindowEx(int ex, string classe, string nome, int estilo, int x, int y, int l, int a, IntPtr pai, IntPtr menu, IntPtr modulo, IntPtr p);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
            [DllImport("user32.dll")] private static extern bool DestroyWindow(IntPtr h);
            [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr h, IntPtr depois, int x, int y, int l, int a, uint f);
            [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr h, int i);
            [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr h, int i, int v);
            [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr h);
            [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr h, IntPtr dc);
            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string nome);
            [DllImport("gdi32.dll")] private static extern int SetDIBitsToDevice(IntPtr dc, int x, int y, uint l, uint a, int sx, int sy, uint de, uint linhas, IntPtr bits, ref Cabecalho bi, uint uso);
            [DllImport("gdi32.dll")] private static extern bool GdiFlush();
            [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
            [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref Cabecalho bi, uint uso, out IntPtr bits, IntPtr seccao, uint desvio);
            [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
            [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr o);
            [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
            [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr d, int x, int y, int l, int a, IntPtr o, int ox, int oy, uint op);
            [DllImport("dwmapi.dll")] private static extern int DwmFlush();
        }
    }
}
