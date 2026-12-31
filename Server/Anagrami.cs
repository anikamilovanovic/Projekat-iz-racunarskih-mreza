using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Server
{
    internal class Anagrami
    {
        private string rec; //bar 7 slova
        private string predlozenAnagram;
        private string[] reci = { "PROZORI", "UCIONICA", "PLANETA", "KOMPJUTER", "BIBLIOTEKA", "PUTOVANJE"};
        private static Random random = new Random();

        public string Rec
        {
            get { return rec; }
        }

        public int Poeni
        {
            get { return rec.Length; }
        }

        public Anagrami()
        {
            UcitajRec();
        }

        public void UcitajRec() {
            rec = reci[random.Next(reci.Length)];
        }

        public bool ProveriAnagram(string anagram) {
            if (anagram == null)
                return false;
            
            predlozenAnagram = anagram.Trim().ToUpper();

            // ista rec se ne racuna kao anagram
            if (predlozenAnagram == rec)
                return false;

            char[] slovaReci = rec.ToCharArray();
            char[] slovaAnagrama = predlozenAnagram.ToCharArray();

            Array.Sort(slovaReci);
            Array.Sort(slovaAnagrama);

            return new string(slovaReci) == new string(slovaAnagrama);
        }
    }
}
