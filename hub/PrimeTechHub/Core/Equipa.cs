using System;
using System.Collections.Generic;
using System.Linq;

namespace PrimeTechHub.Core
{
    public enum TipoEvento { Reuniao, Entrega, Apresentacao, Outro }

    public enum EstadoTarefa { PorFazer, EmCurso, Feito }

    /// <summary>Uma reunião, entrega ou apresentação do calendário da equipa. As horas guardam-se em UTC.</summary>
    public sealed class EquipaEvento
    {
        public long Id { get; set; }
        public string Titulo { get; set; }
        public TipoEvento Tipo { get; set; }
        public DateTime InicioUtc { get; set; }
        public DateTime? FimUtc { get; set; }
        public bool DiaTodo { get; set; }
        public string Local { get; set; }
        public string Notas { get; set; }
        public List<Guid> Participantes { get; set; } = new List<Guid>();
        public Guid? CriadoPor { get; set; }
    }

    public sealed class EquipaTarefa
    {
        public long Id { get; set; }
        public string Titulo { get; set; }
        public EstadoTarefa Estado { get; set; }
        public Guid? Responsavel { get; set; }
        /// <summary>Só a data (sem hora).</summary>
        public DateTime? Prazo { get; set; }
        public string Notas { get; set; }
    }

    public sealed class EquipaAviso
    {
        public long Id { get; set; }
        public string Texto { get; set; }
        public Guid? CriadoPor { get; set; }
        public DateTime CriadoEmUtc { get; set; }
    }

    /// <summary>Um CEO da equipa (para "Quem vai" e "Responsável").</summary>
    public sealed class Membro
    {
        public Guid Id { get; set; }
        public string Nome { get; set; }

        /// <summary>Primeira letra do primeiro e do último nome ("Sebastião Torres" → "ST").</summary>
        public string Iniciais
        {
            get
            {
                var partes = (Nome ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (partes.Length == 0) return "?";
                var s = partes[0].Substring(0, 1);
                if (partes.Length > 1) s += partes[partes.Length - 1].Substring(0, 1);
                return s.ToUpperInvariant();
            }
        }
    }

    /// <summary>Tudo o que o separador Equipa mostra, lido de uma vez.</summary>
    public sealed class EquipaDados
    {
        public List<EquipaEvento> Eventos { get; set; } = new List<EquipaEvento>();
        public List<EquipaTarefa> Tarefas { get; set; } = new List<EquipaTarefa>();
        public List<EquipaAviso> Avisos { get; set; } = new List<EquipaAviso>();
        public List<Membro> Membros { get; set; } = new List<Membro>();
        public DateTime LidoEmUtc { get; set; }

        public string NomeDe(Guid? id) => id.HasValue ? Membros.FirstOrDefault(m => m.Id == id.Value)?.Nome : null;
    }
}
