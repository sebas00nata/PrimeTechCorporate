using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using PrimeTechHub.Core;
using PrimeTechHub.Mapa;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// «Agora na estrada», no Início: os autocarros que, segundo o horário da app, vão a caminho neste momento. Aparecem no mapa e numa
    /// lista; carregar num leva a câmara até ele. Atualiza-se de 20 em 20 segundos, e só enquanto o Início está à vista.
    /// </summary>
    public partial class MainWindow
    {
        private const int MaxNaLista = 5;

        private Horario _horario;
        private List<AutocarroNaEstrada> _naEstrada = new List<AutocarroNaEstrada>();
        private readonly Dictionary<int, Selo> _selosDasLinhas = new Dictionary<int, Selo>();
        private StackPanel _listaEstrada;
        private string _listaFeita;
        private DispatcherTimer _relogioEstrada;

        /// <summary>A viagem que a câmara está a acompanhar, ou null (a região toda).</summary>
        private string _seguido;

        private static DateTime AgoraEmPortugal => Lisboa.DeUtc(DateTime.UtcNow);

        private void AtualizarNaEstrada()
        {
            _naEstrada = _horario?.NaEstrada(AgoraEmPortugal).Where(a => OndeVai(a, out _, out _)).ToList() ?? new List<AutocarroNaEstrada>();
        }

        /// <summary>O lugar da lista no Início (vazio enquanto os horários não estão lidos, ou se esta cópia não os tiver).</summary>
        private FrameworkElement ListaNaEstrada()
        {
            _listaEstrada = new StackPanel { Margin = new Thickness(0, 34, 0, 0) };
            _listaFeita = null;
            if (_relogioEstrada == null)
            {
                _relogioEstrada = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
                _relogioEstrada.Tick += (s, e) => PassarOTempo();
            }
            _relogioEstrada.Start();
            FazerLista();
            return _listaEstrada;
        }

        private void PassarOTempo()
        {
            if (_separador != "inicio" || _listaEstrada == null || !_listaEstrada.IsVisible) { _relogioEstrada.Stop(); return; }
            if (WindowState == WindowState.Minimized || EmViagem || LeitorAberto) return;
            AtualizarNaEstrada();
            // O autocarro que se seguia chegou ao fim: volta-se à região.
            if (_seguido != null && _naEstrada.All(a => a.Chave != _seguido)) { Seguir(null); return; }
            FazerLista();
            PintarFundo();
        }

        private void FazerLista()
        {
            if (_listaEstrada == null || _horario == null || _horario.Viagens == 0) return;
            // Só se refaz quando muda alguma coisa que se leia: senão, tirava o teclado de onde estava.
            var agora = _seguido + "|" + string.Join("|", _naEstrada.Select(a => a.Chave + a.Proxima + a.MinutosAteProxima));
            if (_naEstrada.Count == 0) agora += AgoraEmPortugal.ToString("yyyyMMddHHmm");
            if (agora == _listaFeita) return;
            _listaFeita = agora;
            var foco = _listaEstrada.IsKeyboardFocusWithin ? (System.Windows.Input.Keyboard.FocusedElement as FrameworkElement)?.Tag as string : null;
            _listaEstrada.Children.Clear();

            var titulo = Texto("Agora na estrada", 22, "Texto", FontWeights.SemiBold, true);
            titulo.Foreground = Brushes.White;
            var cima = new DockPanel();
            if (_seguido != null)
            {
                var voltar = new Button { Style = (Style)FindResource("BotaoTexto"), Tag = "regiao", Content = "Ver a região toda", ToolTip = "Voltar a afastar a câmara (Esc)" };
                voltar.Click += (s, e) => Seguir(null);
                DockPanel.SetDock(voltar, Dock.Right);
                cima.Children.Add(voltar);
            }
            cima.Children.Add(titulo);
            _listaEstrada.Children.Add(cima);

            if (_naEstrada.Count == 0)
            {
                var p = _horario.Proxima(AgoraEmPortugal);
                var frase = Texto(p == null ? "Não há autocarros a circular nos próximos dias." :
                    "Nenhum autocarro a circular agora. O próximo é o " + p.Value.Linha + ", de " + p.Value.Partida + " para " + p.Value.Chegada + ", " + Quando(p.Value.Quando) + ".", 16, "Texto");
                frase.Margin = new Thickness(0, 10, 0, 0);
                _listaEstrada.Children.Add(frase);
                return;
            }
            var nota = Texto("Pelo horário da Ribatejana, não por GPS. Carrega num autocarro para ires ter com ele.", 13, "TextoSuave");
            nota.Margin = new Thickness(0, 4, 0, 10);
            _listaEstrada.Children.Add(nota);

            // Um de cada linha primeiro, para se verem todas; o que se está a seguir fica sempre na lista.
            var ordem = _naEstrada.GroupBy(a => a.Linha).SelectMany(g => g.Select((a, i) => (a, i))).OrderBy(x => x.a.Chave == _seguido ? -1 : x.i).Select(x => x.a)
                .Take(MaxNaLista).OrderBy(a => a.Linha, StringComparer.Ordinal).ThenBy(a => a.Chave, StringComparer.Ordinal).ToList();
            foreach (var a in ordem) _listaEstrada.Children.Add(LinhaDaLista(a));
            if (_naEstrada.Count > ordem.Count)
            {
                int mais = _naEstrada.Count - ordem.Count;
                var resto = Texto(mais == 1 ? "E mais um no mapa." : "E mais " + mais + " no mapa.", 13, "TextoSuave");
                resto.Margin = new Thickness(12, 8, 0, 0);
                _listaEstrada.Children.Add(resto);
            }
            if (foco != null)
                (_listaEstrada.Children.OfType<Button>().FirstOrDefault(b => b.Tag as string == foco) ?? _listaEstrada.Children.OfType<Button>().FirstOrDefault())?.Focus();
        }

        private static string Quando(DateTime q)
        {
            int dias = (q.Date - AgoraEmPortugal.Date).Days;
            string dia = dias == 0 ? "hoje" : dias == 1 ? "amanhã" : q.ToString("dddd", System.Globalization.CultureInfo.GetCultureInfo("pt-PT"));
            return dia + " às " + q.ToString("HH:mm");
        }

        private Button LinhaDaLista(AutocarroNaEstrada a)
        {
            OndeVai(a, out var rota, out _);
            var g = new Grid();
            foreach (var l in new[] { GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = l });
            g.Children.Add(new Border
            {
                Background = new SolidColorBrush(CorDaRota(rota)), CornerRadius = new CornerRadius(6), Padding = new Thickness(9, 3, 9, 4), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = a.Linha, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = Res("SobreDestaque") },
            });
            var percurso = Texto(a.Partida + " para " + a.Chegada, 16, "Texto", FontWeights.SemiBold);
            percurso.TextWrapping = TextWrapping.NoWrap;
            percurso.TextTrimming = TextTrimming.CharacterEllipsis;
            percurso.Margin = new Thickness(14, 0, 14, 0);
            percurso.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(percurso, 1);
            g.Children.Add(percurso);
            string proxima = Horario.Terra(a.Proxima), minutos = a.MinutosAteProxima + " min";
            var falta = Texto(proxima + " em " + minutos, 14, "TextoSuave");
            falta.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(falta, 2);
            g.Children.Add(falta);

            var b = new Button
            {
                Style = (Style)FindResource("BotaoTexto"), Tag = a.Chave, Content = g, Padding = new Thickness(12, 9, 12, 9), Margin = new Thickness(-12, 0, 0, 2),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
            };
            if (a.Chave == _seguido) b.Background = Res("DestaqueFundo");
            AutomationProperties.SetName(b, "Linha " + a.Linha + ", de " + a.Partida + " para " + a.Chegada + ". Chega a " + proxima + " em " + minutos + (a.Chave == _seguido ? ". A seguir no mapa" : ""));
            b.Click += (s, e) => Seguir(a.Chave == _seguido ? null : a.Chave);
            return b;
        }

        private static Color CorDaRota(Rota r) => Color.FromRgb((byte)(r.Cor >> 16), (byte)(r.Cor >> 8), (byte)r.Cor);

        // ---------- No mapa ----------

        /// <summary>Leva a câmara até um autocarro, ou de volta à região (null).</summary>
        private void Seguir(string chave)
        {
            if (_separador != "inicio" || _cena == null || chave == _seguido) return;
            _seguido = chave;
            FazerLista();
            VoarParaPoseAtual();
        }

        private void PorNaEstrada(Extras extras)
        {
            foreach (var a in _naEstrada)
            {
                if (!OndeVai(a, out var rota, out var metros)) continue;
                rota.Em(metros, out var x, out var y);
                if (!_selosDasLinhas.TryGetValue(rota.Cor, out var selo))
                    _selosDasLinhas[rota.Cor] = selo = SeloAutocarro(CorDaRota(rota), Color.FromRgb(0x06, 0x11, 0x1F), 26);
                extras.Autocarros.Add(new AutocarroNoMapa { X = x, Y = y, Selo = selo });
            }
        }

        /// <summary>A linha e o sítio dela por onde vai um autocarro do horário.</summary>
        private bool OndeVai(AutocarroNaEstrada a, out Rota rota, out double metros)
        {
            metros = 0;
            rota = _mapa?.Rotas.FirstOrDefault(r => r.Numero == a.Linha);
            var de = rota?.Paragens.FirstOrDefault(p => p.Nome == a.Ultima);
            var ate = rota?.Paragens.FirstOrDefault(p => p.Nome == a.Proxima);
            if (de == null || ate == null) return false;
            metros = de.Metros + (ate.Metros - de.Metros) * a.Andou;
            return true;
        }

        /// <summary>O autocarro seguido: onde vai e para que lado. Falso se já não circula.</summary>
        private bool Seguido(out int linha, out double metros, out int sentido)
        {
            linha = 0;
            metros = 0;
            sentido = 1;
            var a = _seguido == null ? null : _naEstrada.FirstOrDefault(x => x.Chave == _seguido);
            if (a == null || !OndeVai(a, out var rota, out metros)) return false;
            linha = Array.IndexOf(_mapa.Rotas, rota);
            sentido = rota.Paragens.First(p => p.Nome == a.Proxima).Metros >= rota.Paragens.First(p => p.Nome == a.Ultima).Metros ? 1 : -1;
            return true;
        }
    }
}
