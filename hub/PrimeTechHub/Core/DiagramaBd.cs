using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace PrimeTechHub.Core
{
    /// <summary>Uma tabela da base de dados e o que guarda.</summary>
    public sealed class TabelaBd
    {
        public string Nome;
        public readonly List<string> Campos = new List<string>();
    }

    /// <summary>«linhas» «tem» «viagens».</summary>
    public sealed class LigacaoBd
    {
        public string De, Para, Verbo;
    }

    /// <summary>Lê base-dados/diagrama.mmd: é de lá que vêm as tabelas e as ligações da página da base de dados, para nunca ficarem atrás dela.</summary>
    public sealed class DiagramaBd
    {
        public readonly List<TabelaBd> Tabelas = new List<TabelaBd>();
        public readonly List<LigacaoBd> Ligacoes = new List<LigacaoBd>();

        /// <summary>Null se esta cópia não tiver o diagrama, ou se ele não tiver tabelas.</summary>
        public static DiagramaBd LerDe(string raiz)
        {
            try
            {
                var d = Ler(File.ReadAllText(Path.Combine(raiz, "base-dados", "diagrama.mmd")));
                return d.Tabelas.Count > 0 ? d : null;
            }
            catch (IOException) { return null; }
            catch (System.UnauthorizedAccessException) { return null; }
        }

        public static DiagramaBd Ler(string texto)
        {
            var d = new DiagramaBd();
            TabelaBd aberta = null;
            foreach (var bruta in texto.Split('\n'))
            {
                var linha = bruta.Trim();
                if (linha.Length == 0 || linha.StartsWith("%%")) continue;
                Match m;
                if (aberta != null)
                {
                    if (linha == "}") { aberta = null; continue; }
                    m = Regex.Match(linha, @"^\w+\s+(\w+)");
                    if (m.Success) aberta.Campos.Add(m.Groups[1].Value);
                }
                else if ((m = Regex.Match(linha, @"^(\w+)\s*\{$")).Success)
                    d.Tabelas.Add(aberta = new TabelaBd { Nome = m.Groups[1].Value });
                else if ((m = Regex.Match(linha, @"^(\w+)\s+\S*--\S*\s+(\w+)\s*:\s*""([^""]*)""$")).Success)
                    d.Ligacoes.Add(new LigacaoBd { De = m.Groups[1].Value, Para = m.Groups[2].Value, Verbo = m.Groups[3].Value });
            }
            return d;
        }

        /// <summary>As tabelas ligadas a uma.</summary>
        public IEnumerable<string> LigadasA(string tabela) =>
            Ligacoes.Where(l => l.De == tabela).Select(l => l.Para).Concat(Ligacoes.Where(l => l.Para == tabela).Select(l => l.De)).Distinct();
    }

    /// <summary>Onde fica cada tabela no desenho e o que se diz dela a quem não programa.</summary>
    public static class TabelasExplicadas
    {
        public const int Colunas = 5, Linhas = 4;

        public static readonly Dictionary<string, (int Coluna, int Linha, string Frase)> Todas = new Dictionary<string, (int, int, string)>
        {
            ["administradores"] = (0, 0, "Quem pode entrar no painel do CEO."),
            ["perfis"] = (1, 0, "O nome e o plano de cada pessoa que criou conta."),
            ["favoritas"] = (2, 0, "As linhas que cada pessoa marcou com a estrela."),
            ["linhas"] = (3, 0, "As cinco linhas da Ribatejana, com o número, a cor e o traçado no mapa."),
            ["percurso_paragens"] = (4, 0, "Por que paragens passa cada linha e por que ordem, na ida e na volta."),
            ["codigos_app"] = (0, 1, "Os códigos de um minuto que levam a conta do site para a app sem escrever a palavra-passe outra vez."),
            ["auth_users"] = (1, 1, "As contas: o email de cada pessoa. A palavra-passe fica só no Supabase, cifrada."),
            ["viagens"] = (3, 1, "Cada viagem do horário: de que linha é, em que sentido vai e em que dias se faz."),
            ["paragens"] = (4, 1, "As paragens e o sítio delas no mapa."),
            ["condutores"] = (1, 2, "Os condutores e a conta com que cada um entra."),
            ["servicos"] = (2, 2, "Uma viagem num certo dia: que autocarro a faz e quem o conduz."),
            ["horas"] = (3, 2, "A que horas cada viagem passa em cada paragem."),
            ["notas"] = (4, 2, "As letras do horário, como «só em período escolar», e o que querem dizer."),
            ["autocarros"] = (1, 3, "Os autocarros da frota."),
            ["posicao_atual"] = (2, 3, "Onde está agora cada autocarro em serviço. É o que a app vai ler para o mostrar no mapa."),
            ["posicoes"] = (3, 3, "Por onde cada autocarro foi passando durante o serviço."),
            ["versao_horarios"] = (4, 3, "Diz à app se há horários mais novos para descarregar."),
        };

        /// <summary>O nome que se mostra (as contas chamam-se auth.users no Supabase).</summary>
        public static string Nome(string tabela) => tabela == "auth_users" ? "auth.users" : tabela;
    }
}
