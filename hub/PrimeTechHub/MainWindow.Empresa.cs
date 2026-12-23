using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PrimeTechHub.Core;
using PrimeTechHub.Ui;

namespace PrimeTechHub
{
    /// <summary>
    /// "Documentos privados" na página Empresa: o plano de negócios, as projeções, a componente de gestão e o relatório
    /// não estão no repositório (é público). O Hub lê-os de uma pasta escolhida em cada PC e nunca os copia.
    /// </summary>
    public partial class MainWindow
    {
        /// <summary>A pasta escolhida neste PC (ou a dos testes automáticos, que não se grava). Null = por escolher.</summary>
        private string PastaPrivadaAtual
        {
            get
            {
                var teste = Environment.GetEnvironmentVariable("PRIMETECH_HUB_PASTA_PRIVADA");
                return !string.IsNullOrWhiteSpace(teste) ? teste : _settings.PastaPrivada;
            }
        }

        /// <summary>Testes automáticos: nunca gravam as definições verdadeiras de quem usa o Hub neste PC.</summary>
        private static bool EmTeste =>
            Environment.GetEnvironmentVariable("PRIMETECH_HUB_SEGUNDO_PLANO") == "1" ||
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PRIMETECH_HUB_PASTA_PRIVADA"));

        private void EscolherPastaPrivada()
        {
            if (EmTeste) return;
            using (var d = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Escolhe a pasta onde estão os documentos da empresa (por exemplo, a pasta partilhada da equipa no OneDrive).",
                ShowNewFolderButton = false,
            })
            {
                var atual = PastaPrivadaAtual;
                if (!string.IsNullOrEmpty(atual) && Directory.Exists(atual)) d.SelectedPath = atual;
                var dono = new System.Windows.Forms.NativeWindow();
                dono.AssignHandle(new System.Windows.Interop.WindowInteropHelper(this).Handle);
                try
                {
                    if (d.ShowDialog(dono) != System.Windows.Forms.DialogResult.OK || string.IsNullOrWhiteSpace(d.SelectedPath)) return;
                }
                finally { dono.ReleaseHandle(); }
                _settings.PastaPrivada = d.SelectedPath;
                _settings.Save(Settings.DefaultPath);
            }
            RedesenharMantendoPosicao();
        }

        private void EsquecerPastaPrivada()
        {
            if (EmTeste) return;
            _settings.PastaPrivada = null;
            _settings.Save(Settings.DefaultPath);
            RedesenharMantendoPosicao();
        }

        private FrameworkElement BlocoPrivados()
        {
            var sp = new StackPanel();
            const string privado = "Privado · só neste PC";
            var pasta = PastaPrivadaAtual;
            if (string.IsNullOrWhiteSpace(pasta))
            {
                sp.Children.Add(TituloSecao("Documentos privados", privado));
                sp.Children.Add(CaixaPrivada(
                    "Os documentos de negócio ficam fora do GitHub",
                    "O plano de negócios, as projeções financeiras, a componente de gestão e o relatório da PAP não estão no repositório, " +
                    "porque ele é público. Escolhe a pasta deste PC onde eles estão (por exemplo, a pasta partilhada da equipa no OneDrive) " +
                    "e o Hub mostra-os aqui. Os ficheiros não saem do PC.",
                    Botao("Escolher a pasta", true, EscolherPastaPrivada)));
                return sp;
            }

            bool existe;
            try { existe = Directory.Exists(pasta); } catch (Exception) { existe = false; }
            if (!existe)
            {
                sp.Children.Add(TituloSecao("Documentos privados", privado));
                sp.Children.Add(CaixaPrivada(
                    "Não encontro a pasta dos documentos",
                    "A pasta «" + pasta + "» já não existe neste PC, ou está num disco que não está ligado.",
                    Botao("Escolher outra pasta", true, EscolherPastaPrivada),
                    Botao("Esquecer a pasta", false, EsquecerPastaPrivada)));
                return sp;
            }

            var docs = DocumentosPrivados.Procurar(pasta);
            if (docs.Count == 0)
            {
                sp.Children.Add(TituloSecao("Documentos privados", privado));
                sp.Children.Add(CaixaPrivada(
                    "Nenhum documento conhecido nesta pasta",
                    "Procurei em «" + pasta + "» o plano de negócios, as projeções financeiras, a componente de gestão, o relatório da PAP " +
                    "e o cronograma, mas não encontrei nenhum. Confirma se é a pasta certa.",
                    Botao("Escolher outra pasta", true, EscolherPastaPrivada)));
                return sp;
            }

            foreach (var seccao in docs.GroupBy(d => d.Seccao))
            {
                sp.Children.Add(TituloSecao(seccao.Key, privado));
                var g = Grelha(Colunas(MapaAVista ? 300 : 380));
                foreach (var d in seccao) g.Children.Add(CartaoPrivado(d));
                sp.Children.Add(g);
            }

            var rodape = new DockPanel { Margin = new Thickness(0, 10, 0, 0) };
            var mudar = new Button { Style = (Style)FindResource("BotaoTexto"), Content = "Mudar a pasta", Padding = new Thickness(8, 4, 8, 4) };
            mudar.Click += (s, e) => EscolherPastaPrivada();
            DockPanel.SetDock(mudar, Dock.Right);
            rodape.Children.Add(mudar);
            var onde = Texto("Lidos de «" + pasta + "».", 13, "TextoSuave");
            onde.VerticalAlignment = VerticalAlignment.Center;
            onde.TextTrimming = TextTrimming.CharacterEllipsis;
            onde.TextWrapping = TextWrapping.NoWrap;
            onde.ToolTip = pasta;
            rodape.Children.Add(onde);
            sp.Children.Add(rodape);
            return sp;
        }

        private static bool EhPdf(DocPrivado d) => d.Extensao == ".pdf";

        private static string TipoLegivel(DocPrivado d)
        {
            switch (d.Extensao)
            {
                case ".pdf": return "PDF · abre aqui no Hub";
                case ".xlsx": case ".xls": case ".ods": return "Folha de cálculo · abre no Excel";
                default: return "Documento · abre no Word";
            }
        }

        private Button CartaoPrivado(DocPrivado d)
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var topo = new DockPanel { Margin = new Thickness(0, 0, 0, 16) };
            var cadeado = Icone("lock", 18, "TextoSuave");
            cadeado.ToolTip = "Privado: só existe neste PC";
            DockPanel.SetDock(cadeado, Dock.Right);
            topo.Children.Add(cadeado);
            var folha = d.Extensao.StartsWith(".xl") || d.Extensao == ".ods";
            topo.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { QuadradoIcone(folha ? "table" : "file-text") } });
            grid.Children.Add(topo);

            var meio = new StackPanel();
            var nome = Texto(d.Titulo, 18, "Texto", FontWeights.SemiBold, true);
            nome.Foreground = Brushes.White;
            meio.Children.Add(nome);
            var desc = Texto(d.Descricao, 14, "TextoSuave");
            desc.Margin = new Thickness(0, 6, 0, 0);
            meio.Children.Add(desc);
            var tipo = Texto(TipoLegivel(d), 13, "Destaque");
            tipo.Margin = new Thickness(0, 10, 0, 0);
            meio.Children.Add(tipo);
            Grid.SetRow(meio, 1);
            grid.Children.Add(meio);

            var abrir = Botao("Abrir", true, () => AbrirPrivado(d));
            abrir.Margin = new Thickness(0, 18, 0, 0);
            abrir.HorizontalAlignment = HorizontalAlignment.Left;
            abrir.ToolTip = Path.GetFileName(d.Caminho);
            Grid.SetRow(abrir, 2);
            grid.Children.Add(abrir);

            var card = CartaoInterativo(grid, () => AbrirPrivado(d), "Documento privado · " + d.Titulo);
            card.MinHeight = 220;
            return card;
        }

        private async void AbrirPrivado(DocPrivado d)
        {
            if (!File.Exists(d.Caminho))
            {
                Mensagem("O ficheiro já não está na pasta:\n" + d.Caminho, TipoNota.Aviso);
                RedesenharMantendoPosicao();
                return;
            }
            if (EhPdf(d))
            {
                _viewer.PastaExtra = PastaPrivadaAtual;
                await OpenDocAsync(d.Titulo, d.Caminho);
            }
            else OpenOutside(d.Caminho);
        }

        private Button Botao(string texto, bool principal, Action acao)
        {
            var b = new Button
            {
                Style = (Style)FindResource(principal ? "BotaoPrincipal" : "BotaoSecundario"),
                Content = texto,
                Padding = new Thickness(16, 9, 16, 9),
                FontSize = 14,
            };
            // Marca o clique como tratado: dentro de um cartão, não abre também o cartão.
            b.Click += (s, e) => { e.Handled = true; acao(); };
            return b;
        }

        private FrameworkElement CaixaPrivada(string titulo, string texto, params Button[] botoes)
        {
            var caixa = new Border
            {
                Background = Res("Cartao"),
                BorderBrush = Res("Linha"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(26, 24, 26, 24),
            };
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var q = QuadradoIcone("lock", 48, 24);
            q.VerticalAlignment = VerticalAlignment.Top;
            q.Margin = new Thickness(0, 0, 20, 0);
            g.Children.Add(q);
            var sp = new StackPanel();
            var t = Texto(titulo, 18, "Texto", FontWeights.SemiBold, true);
            t.Foreground = Brushes.White;
            sp.Children.Add(t);
            var f = Texto(texto, 14, "TextoSuave");
            f.Margin = new Thickness(0, 8, 0, 0);
            f.MaxWidth = 760;
            f.HorizontalAlignment = HorizontalAlignment.Left;
            f.LineHeight = 23;
            sp.Children.Add(f);
            var linha = new WrapPanel { Margin = new Thickness(0, 18, 0, 0) };
            foreach (var b in botoes) { b.Margin = new Thickness(0, 0, 10, 0); linha.Children.Add(b); }
            sp.Children.Add(linha);
            Grid.SetColumn(sp, 1);
            g.Children.Add(sp);
            caixa.Child = g;
            return caixa;
        }
    }
}
