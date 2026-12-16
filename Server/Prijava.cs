using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;

namespace Server
{
    internal class Prijava
    {
        private static readonly string[] Dozvoljene = { "an", "po", "as" };

        //FORMA
        public static bool TryParse(string poruka, out string ime, out string[] igre)
        {
            ime = null;
            igre = null;

            const string prefiks = "PRIJAVA:";
            if (poruka == null || !poruka.StartsWith(prefiks))
                return false;

            string []delovi = poruka.Substring(prefiks.Length).Split(',');
            if (delovi.Length > 2)
                return false;

            string imeIgraca = delovi[0].Trim();
            if (imeIgraca == "")
                return false;

            List<string> lista = new List<string>();
            for(int i = 1; i<delovi.Length; i++)
            {
                string igra = delovi[i].Trim().ToLower();
                if (!Dozvoljene.Contains(igra))
                    return false;
                lista.Add(igra);
            }

            ime = imeIgraca;
            igre = lista.ToArray();
            return true;
        }
    }
}
