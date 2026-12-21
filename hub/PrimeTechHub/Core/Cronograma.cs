using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PrimeTechHub.Core
{
    /// <summary>Uma tarefa do cronograma da PAP: quem a faz e em que semanas.</summary>
    public sealed class CronoTarefa
    {
        public string Titulo { get; set; }
        public List<string> Pessoas { get; set; } = new List<string>();
        public int Ano { get; set; }
        public int MesDe { get; set; }
        public int SemanaDe { get; set; }
        public int MesAte { get; set; }
        public int SemanaAte { get; set; }
    }

    /// <summary>Um marco (entrega, defesa) ou uma interrupção letiva: fica no calendário como dia inteiro.</summary>
    public sealed class CronoMarco
    {
        public string Titulo { get; set; }
        public TipoEvento Tipo { get; set; }
        public DateTime Dia { get; set; }
        /// <summary>Último dia (inclusive), para as interrupções de vários dias.</summary>
        public DateTime? DiaFim { get; set; }
        public string Notas { get; set; }
    }

    /// <summary>O que o botão "Trazer o cronograma da PAP" vai criar (só o que ainda não está na Equipa).</summary>
    public sealed class ImportPlano
    {
        public List<EquipaTarefa> Tarefas { get; set; } = new List<EquipaTarefa>();
        public List<EquipaEvento> Eventos { get; set; } = new List<EquipaEvento>();
        public int Total => Tarefas.Count + Eventos.Count;
    }

    /// <summary>O cronograma de desenvolvimento da PAP (hub/cronograma.json), para pôr na Equipa.</summary>
    public sealed class Cronograma
    {
        public const string FileName = "cronograma.json";
        private const string DefaultResource = "cronograma.padrao.json";

        private static readonly string[] Meses =
            { "janeiro", "fevereiro", "março", "abril", "maio", "junho", "julho", "agosto", "setembro", "outubro", "novembro", "dezembro" };

        public List<CronoTarefa> Tarefas { get; set; } = new List<CronoTarefa>();
        public List<CronoMarco> Marcos { get; set; } = new List<CronoMarco>();

        // ---------- Semanas ----------

        /// <summary>Semana 1 = dias 1 a 7, 2 = 8 a 14, 3 = 15 a 21, 4 = 22 ao fim do mês.</summary>
        public static DateTime InicioDaSemana(int ano, int mes, int semana) => new DateTime(ano, mes, 1 + 7 * (semana - 1));

        public static DateTime FimDaSemana(int ano, int mes, int semana) =>
            semana >= 4 ? new DateTime(ano, mes, DateTime.DaysInMonth(ano, mes)) : new DateTime(ano, mes, 7 * semana);

        // ---------- Pessoas ----------

        /// <summary>
        /// O membro da equipa com o mesmo primeiro e último nome (sem acentos nem maiúsculas), ou null.
        /// Nomes de uma só palavra não coincidem, para não haver enganos ("David" ≠ "David Neves").
        /// </summary>
        public static Guid? Coincide(string nome, IEnumerable<Membro> membros)
        {
            var chave = PrimeiroEUltimo(nome);
            if (chave == null) return null;
            foreach (var m in membros ?? Enumerable.Empty<Membro>())
                if (m != null && m.Id != Guid.Empty && PrimeiroEUltimo(m.Nome) == chave) return m.Id;
            return null;
        }

        private static string PrimeiroEUltimo(string nome)
        {
            var p = TextSearch.Normalize(nome).Split(' ').Where(s => s.Length > 0).ToArray();
            return p.Length < 2 ? null : p[0] + " " + p[p.Length - 1];
        }

        private static string Chave(string titulo) => TextSearch.Normalize(titulo);

        // ---------- O plano ----------

        /// <summary>As tarefas e as marcações do cronograma que ainda não estão na Equipa (comparadas pelo título).</summary>
        private const string PrefixoNotas = "Cronograma da PAP: ";

        /// <summary>Já se trouxe o cronograma (há pelo menos uma tarefa com a nota dele): a faixa da Equipa deixa de aparecer,
        /// mesmo que depois apaguem ou mudem alguma coisa.</summary>
        public bool JaImportado(EquipaDados d) =>
            d != null && d.Tarefas.Any(t => t.Notas != null && t.Notas.StartsWith(PrefixoNotas, StringComparison.Ordinal));

        public ImportPlano Plano(EquipaDados d)
        {
            d = d ?? new EquipaDados();
            var tarefasJa = new HashSet<string>(d.Tarefas.Select(t => Chave(t.Titulo)));
            var eventosJa = new HashSet<string>(d.Eventos.Select(e => Chave(e.Titulo)));
            var plano = new ImportPlano();

            foreach (var t in Tarefas)
            {
                if (!tarefasJa.Add(Chave(t.Titulo))) continue;
                var responsavel = t.Pessoas.Select(p => Coincide(p, d.Membros)).FirstOrDefault(g => g.HasValue);
                plano.Tarefas.Add(new EquipaTarefa
                {
                    Titulo = t.Titulo,
                    Estado = EstadoTarefa.PorFazer,
                    Responsavel = responsavel,
                    Prazo = FimDaSemana(t.Ano, t.MesAte, t.SemanaAte),
                    Notas = PrefixoNotas + string.Join(" e ", t.Pessoas) + ", " + Periodo(t) + ".",
                });
            }

            foreach (var m in Marcos)
            {
                if (!eventosJa.Add(Chave(m.Titulo))) continue;
                plano.Eventos.Add(new EquipaEvento
                {
                    Titulo = m.Titulo,
                    Tipo = m.Tipo,
                    DiaTodo = true,
                    InicioUtc = Lisboa.ParaUtc(m.Dia),
                    // O fim é exclusivo: a meia-noite a seguir ao último dia.
                    FimUtc = m.DiaFim.HasValue ? Lisboa.ParaUtc(m.DiaFim.Value.AddDays(1)) : (DateTime?)null,
                    Notas = m.Notas,
                });
            }
            return plano;
        }

        private static string Periodo(CronoTarefa t)
        {
            if (t.MesDe == t.MesAte)
                return Meses[t.MesDe - 1] + (t.SemanaDe == t.SemanaAte
                    ? ", semana " + t.SemanaDe
                    : ", semanas " + t.SemanaDe + " a " + t.SemanaAte);
            return Meses[t.MesDe - 1] + " (semana " + t.SemanaDe + ") a " + Meses[t.MesAte - 1] + " (semana " + t.SemanaAte + ")";
        }

        // ---------- Ler ----------

        private sealed class SemanaJson { public int Mes { get; set; } public int Semana { get; set; } }
        private sealed class TarefaJson { public string Titulo { get; set; } public List<string> Pessoas { get; set; } public SemanaJson De { get; set; } public SemanaJson Ate { get; set; } }
        private sealed class MarcoJson { public string Titulo { get; set; } public string Tipo { get; set; } public int Mes { get; set; } public int Semana { get; set; } public string Dia { get; set; } public string Ate { get; set; } public string Notas { get; set; } }
        private sealed class FicheiroJson { public int Ano { get; set; } public List<TarefaJson> Tarefas { get; set; } public List<MarcoJson> Marcos { get; set; } }

        public static Cronograma Parse(string json)
        {
            try
            {
                var f = new JavaScriptSerializer().Deserialize<FicheiroJson>(json ?? "") ?? new FicheiroJson();
                int ano = f.Ano;
                var c = new Cronograma();
                foreach (var t in f.Tarefas ?? new List<TarefaJson>())
                {
                    if (t == null || string.IsNullOrWhiteSpace(t.Titulo) || t.De == null) continue;
                    var ate = t.Ate ?? t.De;
                    // Valida as datas já (um mês ou semana impossível dá erro aqui, não no botão).
                    InicioDaSemana(ano, t.De.Mes, Semana(t.De.Semana));
                    FimDaSemana(ano, ate.Mes, Semana(ate.Semana));
                    c.Tarefas.Add(new CronoTarefa
                    {
                        Titulo = t.Titulo.Trim(),
                        Pessoas = (t.Pessoas ?? new List<string>()).Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p.Trim()).ToList(),
                        Ano = ano, MesDe = t.De.Mes, SemanaDe = t.De.Semana, MesAte = ate.Mes, SemanaAte = ate.Semana,
                    });
                }
                foreach (var m in f.Marcos ?? new List<MarcoJson>())
                {
                    if (m == null || string.IsNullOrWhiteSpace(m.Titulo)) continue;
                    var dia = m.Dia != null ? Data(m.Dia) : InicioDaSemana(ano, m.Mes, Semana(m.Semana));
                    c.Marcos.Add(new CronoMarco
                    {
                        Titulo = m.Titulo.Trim(),
                        Tipo = Tipo(m.Tipo),
                        Dia = dia,
                        DiaFim = m.Ate != null ? Data(m.Ate) : (DateTime?)null,
                        Notas = string.IsNullOrWhiteSpace(m.Notas) ? null : m.Notas.Trim(),
                    });
                }
                return c;
            }
            catch (Exception e) when (!(e is FormatException))
            {
                throw new FormatException("O cronograma.json não está bem escrito: " + e.Message, e);
            }
        }

        private static int Semana(int s)
        {
            if (s < 1 || s > 4) throw new FormatException("Semana " + s + " não existe (vai de 1 a 4).");
            return s;
        }

        private static DateTime Data(string s) => DateTime.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static TipoEvento Tipo(string s)
        {
            switch ((s ?? "").Trim().ToLowerInvariant())
            {
                case "reuniao": return TipoEvento.Reuniao;
                case "entrega": return TipoEvento.Entrega;
                case "apresentacao": return TipoEvento.Apresentacao;
                default: return TipoEvento.Outro;
            }
        }

        /// <summary>O cronograma que vai dentro do .exe.</summary>
        public static Cronograma LoadDefault()
        {
            using (var s = typeof(Cronograma).Assembly.GetManifestResourceStream(DefaultResource))
            using (var r = new StreamReader(s))
                return Parse(r.ReadToEnd());
        }

        /// <summary>O hub/cronograma.json da cópia; se faltar ou estiver estragado, o que vai no .exe.</summary>
        public static Cronograma LoadFrom(string root)
        {
            try
            {
                var path = Path.Combine(root ?? "", "hub", FileName);
                if (File.Exists(path)) return Parse(File.ReadAllText(path));
            }
            catch (FormatException) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return LoadDefault();
        }
    }
}
