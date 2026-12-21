using System.Collections.Generic;
using System.Linq;

namespace PrimeTechHub.Core
{
    /// <summary>O projeto visto como uma linha de autocarro: uma paragem por cada parte de "Estado do projeto".</summary>
    public class Percurso
    {
        /// <summary>Feitas, em curso e por fazer; dentro de cada, a ordem do README.</summary>
        public IList<StatusRow> Paragens { get; private set; }

        /// <summary>A paragem onde está o autocarro: a última em curso; sem nenhuma, a última feita; sem nenhuma, a primeira. Vazio = -1.</summary>
        public int Autocarro { get; private set; }

        public static Percurso De(StatusInfo estado)
        {
            // (OrderBy mantém a ordem do README dentro de cada estado; o enum já está pela ordem do percurso.)
            var p = (estado?.Linhas ?? new List<StatusRow>()).OrderBy(l => (int)l.Nivel).ToList();
            int onde = p.FindLastIndex(l => l.Nivel == StatusLevel.EmCurso);
            if (onde < 0) onde = p.FindLastIndex(l => l.Nivel == StatusLevel.Feito);
            if (onde < 0 && p.Count > 0) onde = 0;
            return new Percurso { Paragens = p, Autocarro = onde };
        }
    }
}
