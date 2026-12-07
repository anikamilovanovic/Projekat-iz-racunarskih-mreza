using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Server
{
    internal class Igrac
    {
        private int id;
        private string ime;
        private int[] poeni;    //duzina je broj igara koje je igrac izabrao
        bool Kvisko;

        public Igrac(int id, string ime, int[] poeni, bool Kvisko) {
            this.id = id;
            this.ime = ime;
            this.poeni = poeni;
            this.Kvisko = Kvisko;
        }
    }
}
