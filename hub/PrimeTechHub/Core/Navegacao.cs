using System;
using System.Collections.Generic;
using System.Linq;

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

        /// <summary>
        /// Depois de um redesenho, qual dos elementos novos fica com o teclado (-1 = nenhum). A chave ("tarefa-5/mover+1") diz de que
        /// item é; se esse botão já não existe, fica o cartão dele ("tarefa-5"). Sem chave, só um nome que não se repita:
        /// mais vale perder o sítio do que ir parar ao botão de outra tarefa.
        /// </summary>
        public static int Foco(IList<(string Chave, string Nome)> itens, string chave, string nome)
        {
            if (!string.IsNullOrEmpty(chave))
            {
                int barra = chave.IndexOf('/');
                int i = Indice(itens, x => x.Chave == chave);
                return i >= 0 || barra < 0 ? i : Indice(itens, x => x.Chave == chave.Substring(0, barra));
            }
            if (string.IsNullOrEmpty(nome) || itens.Count(x => x.Nome == nome) != 1) return -1;
            return Indice(itens, x => x.Nome == nome);
        }

        private static int Indice(IList<(string Chave, string Nome)> itens, Func<(string Chave, string Nome), bool> qual)
        {
            for (int i = 0; i < itens.Count; i++) if (qual(itens[i])) return i;
            return -1;
        }
    }
}
