using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

namespace PrimeTechHub.Core
{
    /// <summary>Um autocarro que, segundo o horário, vai na estrada neste momento.</summary>
    public sealed class AutocarroNaEstrada
    {
        public string Linha, Partida, Chegada;

        /// <summary>A última paragem por onde passou e a próxima, com o nome completo.</summary>
        public string Ultima, Proxima;

        /// <summary>Quanto já andou da última para a próxima (0 a 1).</summary>
        public double Andou;

        public int MinutosAteProxima;

        /// <summary>Identifica a viagem enquanto ela durar.</summary>
        public string Chave;
    }

    /// <summary>
    /// Os horários da Ribatejana que vêm com a app (app/BussTrack/Resources/Raw/horarios_ribatejana.json) e as mesmas regras dela
    /// (Timetable.cs e TripNotes.cs): dias úteis ou fim de semana, feriados, período escolar, agosto e as notas de cada viagem.
    /// Diz onde os autocarros devem estar, não onde estão: não há GPS.
    /// </summary>
    public sealed class Horario
    {
        public const string Ficheiro = "app/BussTrack/Resources/Raw/horarios_ribatejana.json";

        private sealed class Viagem
        {
            public string Linha, Notas, Chave;
            public bool FimDeSemana;
            public List<(string Nome, int Minutos)> Paragens;
        }

        private readonly List<Viagem> _viagens = new List<Viagem>();

        public int Viagens => _viagens.Count;

        /// <summary>Nunca falha: sem ficheiro, ou com ele estragado, não há viagens.</summary>
        public static Horario LerDe(string raiz)
        {
            try
            {
                var f = Path.Combine(raiz, Ficheiro);
                return File.Exists(f) ? Ler(File.ReadAllText(f)) : new Horario();
            }
            catch (IOException) { return new Horario(); }
            catch (UnauthorizedAccessException) { return new Horario(); }
        }

        public static Horario Ler(string json)
        {
            var h = new Horario();
            try
            {
                var raiz = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(json ?? "") as Dictionary<string, object>;
                foreach (var l in Lista(raiz, "lines").OfType<Dictionary<string, object>>())
                    foreach (var t in Lista(l, "tables").OfType<Dictionary<string, object>>())
                    {
                        var nomes = Lista(t, "stops").Select(x => x as string).ToList();
                        bool fds = Valor(t, "days") as string == "fds";
                        foreach (var v in Lista(t, "trips").OfType<Dictionary<string, object>>()) h.Juntar(Valor(l, "number") as string, fds, nomes, v);
                    }
            }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException) { return new Horario(); }
            return h;
        }

        private void Juntar(string linha, bool fds, List<string> nomes, Dictionary<string, object> v)
        {
            var paragens = new List<(string, int)>();
            int i = 0, antes = -1;
            foreach (var hora in Lista(v, "t").Select(x => x as string))
            {
                var nome = i < nomes.Count ? nomes[i] : null;
                i++;
                if (nome == null || !Minutos(hora, out int m)) continue; // não pára aqui
                while (m < antes) m += 24 * 60; // passou da meia-noite
                antes = m;
                paragens.Add((nome, m));
            }
            if (linha == null || paragens.Count < 2) return;
            _viagens.Add(new Viagem
            {
                Linha = linha, FimDeSemana = fds, Notas = Valor(v, "note") as string ?? "", Paragens = paragens,
                Chave = linha + "/" + _viagens.Count,
            });
        }

        private static bool Minutos(string hora, out int minutos)
        {
            minutos = 0;
            var p = (hora ?? "").Split(':');
            if (p.Length != 2 || !int.TryParse(p[0], out int h) || !int.TryParse(p[1], out int m)) return false;
            minutos = h * 60 + m;
            return true;
        }

        private static object Valor(Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) ? v : null;
        private static IEnumerable<object> Lista(Dictionary<string, object> d, string k) => Valor(d, k) as object[] ?? new object[0];

        // ---------- Agora ----------

        /// <summary>Os autocarros na estrada em <paramref name="agora"/> (hora de Portugal), por linha.</summary>
        public List<AutocarroNaEstrada> NaEstrada(DateTime agora)
        {
            var r = new List<AutocarroNaEstrada>();
            // Os que partiram ontem e ainda não chegaram contam as horas a partir das 24.
            for (int dia = 0; dia <= 1; dia++)
            {
                var data = agora.Date.AddDays(-dia);
                double m = (agora - data).TotalMinutes;
                foreach (var v in _viagens)
                {
                    var p = v.Paragens;
                    if (m < p[0].Minutos || m >= p[p.Count - 1].Minutos || !Circula(v, data)) continue;
                    int i = p.FindLastIndex(x => x.Minutos <= m);
                    double troco = p[i + 1].Minutos - p[i].Minutos;
                    r.Add(new AutocarroNaEstrada
                    {
                        Linha = v.Linha, Chave = v.Chave, Partida = Terra(p[0].Nome), Chegada = Terra(p[p.Count - 1].Nome),
                        Ultima = p[i].Nome, Proxima = p[i + 1].Nome, Andou = troco > 0 ? (m - p[i].Minutos) / troco : 0,
                        MinutosAteProxima = Math.Max(1, (int)Math.Ceiling(p[i + 1].Minutos - m)),
                    });
                }
            }
            return r.OrderBy(a => a.Linha, StringComparer.Ordinal).ThenBy(a => a.Chave, StringComparer.Ordinal).ToList();
        }

        /// <summary>A próxima partida depois de <paramref name="agora"/>, até uma semana à frente. Null se não houver nenhuma.</summary>
        public (string Linha, string Partida, string Chegada, DateTime Quando)? Proxima(DateTime agora)
        {
            for (int dia = 0; dia <= 7; dia++)
            {
                var data = agora.Date.AddDays(dia);
                double m = (agora - data).TotalMinutes;
                var v = _viagens.Where(x => x.Paragens[0].Minutos > m && Circula(x, data)).OrderBy(x => x.Paragens[0].Minutos).FirstOrDefault();
                if (v != null)
                    return (v.Linha, Terra(v.Paragens[0].Nome), Terra(v.Paragens[v.Paragens.Count - 1].Nome), data.AddMinutes(v.Paragens[0].Minutos));
            }
            return null;
        }

        /// <summary>"Porto Alto (Lidl)" → "Porto Alto".</summary>
        public static string Terra(string nome) => nome.Split(new[] { " (" }, StringSplitOptions.None)[0];

        // ---------- Que dias (iguais às da app) ----------

        private static bool Circula(Viagem v, DateTime dia)
        {
            if (v.FimDeSemana != FimDeSemanaOuFeriado(dia)) return false;
            bool ferias = Ferias(dia), agosto = dia.Month == 8 && ferias && !v.FimDeSemana;
            bool Nota(char c) => v.Notas.IndexOf(c) >= 0;
            if (Nota('A') && ferias || Nota('D') && !ferias) return false;
            if (Nota('N') && agosto || Nota('G') && !agosto) return false;
            if (Nota('L') && dia == Pascoa(dia.Year).AddDays(39)) return false; // quinta-feira da Ascensão
            return !(Nota('K') && dia.Month == 6 && dia.Day == 13);
        }

        private static readonly HashSet<int> Fixos = new HashSet<int> { 101, 425, 501, 610, 815, 1005, 1101, 1201, 1208, 1225 };

        internal static bool FimDeSemanaOuFeriado(DateTime d)
        {
            var p = Pascoa(d.Year);
            return d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday || Fixos.Contains(d.Month * 100 + d.Day)
                || d == p.AddDays(-2) || d == p.AddDays(60);
        }

        internal static bool Ferias(DateTime d)
        {
            var p = Pascoa(d.Year);
            return d.Month == 7 || d.Month == 8 || (d.Month == 9 && d.Day < 14) || (d.Month == 12 && d.Day >= 20) || (d.Month == 1 && d.Day <= 3)
                || (d >= p.AddDays(-48) && d <= p.AddDays(-46)) || (d >= p.AddDays(-6) && d <= p.AddDays(5));
        }

        internal static DateTime Pascoa(int ano)
        {
            int a = ano % 19, b = ano / 100, c = ano % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7, m = (a + 11 * h + 22 * l) / 451;
            return new DateTime(ano, (h + l - 7 * m + 114) / 31, (h + l - 7 * m + 114) % 31 + 1);
        }
    }
}
