using System.Collections.Generic;

namespace PrimeTechHub.Core
{
    /// <summary>A barra lateral é vertical: as páginas entram do lado para onde se foi.</summary>
    public static class Navegacao
    {
        /// <summary>1 = a página nova vem de baixo; -1 = vem de cima. Se não se souber, vem de baixo.</summary>
        public static int Sentido(IList<string> ordem, string de, string para)
        {
            int a = ordem.IndexOf(de), b = ordem.IndexOf(para);
            return a >= 0 && b >= 0 && b < a ? -1 : 1;
        }
    }
}
