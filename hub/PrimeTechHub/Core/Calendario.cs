using System;
using System.Collections.Generic;
using System.Linq;

namespace PrimeTechHub.Core
{
    /// <summary>A hora de Portugal continental, seja qual for o fuso do PC (como no 004_ceo.sql).</summary>
    public static class Lisboa
    {
        public static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");

        public static DateTime DeUtc(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso);

        public static DateTime ParaUtc(DateTime lisboa)
        {
            var l = DateTime.SpecifyKind(lisboa, DateTimeKind.Unspecified);
            // A hora que não existe (quando os relógios saltam para a frente) passa para a seguinte.
            if (Fuso.IsInvalidTime(l)) l = l.AddHours(1);
            return TimeZoneInfo.ConvertTimeToUtc(l, Fuso);
        }

        public static DateTime Hoje(DateTime agoraUtc) => DeUtc(agoraUtc).Date;
    }

    /// <summary>Contas do calendário e do "Esta semana": grelha do mês, eventos de um dia, prazos.</summary>
    public static class Calendario
    {
        /// <summary>Os 42 dias (6 semanas, de segunda a domingo) que a grelha do mês mostra.</summary>
        public static DateTime[] Grelha(int ano, int mes)
        {
            var primeiro = new DateTime(ano, mes, 1);
            int recuar = ((int)primeiro.DayOfWeek + 6) % 7; // segunda = 0
            var inicio = primeiro.AddDays(-recuar);
            return Enumerable.Range(0, 42).Select(i => inicio.AddDays(i)).ToArray();
        }

        private static DateTime DiaInicio(EquipaEvento e) => Lisboa.DeUtc(e.InicioUtc).Date;

        // O fim é exclusivo: um evento das 23:00 às 00:00 não aparece no dia seguinte.
        private static DateTime DiaFim(EquipaEvento e)
        {
            if (!e.FimUtc.HasValue || e.FimUtc.Value <= e.InicioUtc) return DiaInicio(e);
            var fim = Lisboa.DeUtc(e.FimUtc.Value.AddTicks(-1)).Date;
            return fim < DiaInicio(e) ? DiaInicio(e) : fim;
        }

        /// <summary>Quando o evento deixa de estar "por vir": o fim, o fim do dia (dia inteiro) ou o início.</summary>
        private static DateTime FimUtc(EquipaEvento e)
        {
            if (e.FimUtc.HasValue) return e.FimUtc.Value;
            if (e.DiaTodo) return Lisboa.ParaUtc(DiaInicio(e).AddDays(1));
            return e.InicioUtc;
        }

        /// <summary>Os eventos desse dia (de Lisboa): os de dia inteiro primeiro, depois por hora.</summary>
        public static List<EquipaEvento> DoDia(IEnumerable<EquipaEvento> eventos, DateTime dia)
        {
            var d = dia.Date;
            return eventos.Where(e => DiaInicio(e) <= d && d <= DiaFim(e))
                .OrderByDescending(e => e.DiaTodo).ThenBy(e => e.InicioUtc).ToList();
        }

        /// <summary>Dias até à próxima apresentação (0 no próprio dia); null se não houver nenhuma marcada.</summary>
        public static int? DiasParaApresentacao(IEnumerable<EquipaEvento> eventos, DateTime agoraUtc)
        {
            var hoje = Lisboa.Hoje(agoraUtc);
            var dias = eventos.Where(e => e.Tipo == TipoEvento.Apresentacao)
                .Select(DiaInicio).Where(d => d >= hoje).ToList();
            return dias.Count == 0 ? (int?)null : (dias.Min() - hoje).Days;
        }

        /// <summary>Os próximos <paramref name="n"/> eventos (os que estão a decorrer contam).</summary>
        public static List<EquipaEvento> Proximos(IEnumerable<EquipaEvento> eventos, DateTime agoraUtc, int n) =>
            eventos.Where(e => FimUtc(e) >= agoraUtc).OrderBy(e => e.InicioUtc).Take(n).ToList();

        /// <summary>Tarefas por acabar com prazo já passado ou nos próximos 7 dias, as mais urgentes primeiro.</summary>
        public static List<EquipaTarefa> AAcabar(IEnumerable<EquipaTarefa> tarefas, DateTime agoraUtc)
        {
            var limite = Lisboa.Hoje(agoraUtc).AddDays(7);
            return tarefas.Where(t => t.Estado != EstadoTarefa.Feito && t.Prazo.HasValue && t.Prazo.Value.Date <= limite)
                .OrderBy(t => t.Prazo.Value).ToList();
        }

        /// <summary>As minhas tarefas por acabar: primeiro as que têm prazo (a mais urgente primeiro), depois as sem prazo.</summary>
        public static List<EquipaTarefa> MinhasTarefas(IEnumerable<EquipaTarefa> tarefas, Guid eu) =>
            tarefas.Where(t => t.Estado != EstadoTarefa.Feito && t.Responsavel == eu)
                .OrderBy(t => t.Prazo.HasValue ? 0 : 1).ThenBy(t => t.Prazo ?? DateTime.MaxValue).ToList();

        /// <summary>Os eventos em que participo ou que marquei, de agora até ao fim do 7.º dia (hoje conta como o 1.º).</summary>
        public static List<EquipaEvento> MinhaSemana(IEnumerable<EquipaEvento> eventos, Guid eu, DateTime agoraUtc)
        {
            var limite = Lisboa.ParaUtc(Lisboa.Hoje(agoraUtc).AddDays(7));
            return eventos.Where(e => (e.CriadoPor == eu || e.Participantes.Contains(eu)) && FimUtc(e) >= agoraUtc && e.InicioUtc < limite)
                .OrderBy(e => e.InicioUtc).ToList();
        }

        /// <summary>
        /// Ao guardar um evento de dia inteiro que durava vários dias (por exemplo, as férias da Páscoa),
        /// o fim acompanha a data nova e mantém o número de dias. Um só dia, ou um evento com horas: null.
        /// </summary>
        public static DateTime? FimDiaTodo(EquipaEvento original, DateTime novoInicioUtc)
        {
            if (original == null || !original.DiaTodo || !original.FimUtc.HasValue || original.FimUtc.Value <= original.InicioUtc) return null;
            int dias = (Lisboa.DeUtc(original.FimUtc.Value).Date - DiaInicio(original)).Days;
            if (dias <= 1) return null;
            return Lisboa.ParaUtc(Lisboa.DeUtc(novoInicioUtc).Date.AddDays(dias));
        }

        public static bool Atrasada(EquipaTarefa t, DateTime agoraUtc) =>
            t.Estado != EstadoTarefa.Feito && t.Prazo.HasValue && t.Prazo.Value.Date < Lisboa.Hoje(agoraUtc);

        /// <summary>"há 5 min", "há 2 h", "há 3 dias"; passado um mês, a data.</summary>
        public static string Ha(DateTime utc, DateTime agoraUtc)
        {
            var d = agoraUtc - utc;
            if (d.TotalMinutes < 1) return "agora mesmo";
            if (d.TotalHours < 1) return "há " + (int)d.TotalMinutes + " min";
            if (d.TotalDays < 1) return "há " + (int)d.TotalHours + " h";
            if (d.TotalDays < 30)
            {
                int dias = (int)d.TotalDays;
                return "há " + dias + (dias == 1 ? " dia" : " dias");
            }
            return "a " + Lisboa.DeUtc(utc).ToString("dd/MM/yyyy");
        }
    }
}
