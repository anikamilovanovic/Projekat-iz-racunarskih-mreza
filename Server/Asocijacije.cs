using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Server
{
    internal class Asocijacije
    {
        private string[][] Polja;
        bool[][] Otvoreno;
        private string KonacnoResenje;

        private string[] naziviKolona = { "A", "B", "C", "D" };
        private string[] resenjaKolona;
        private bool[] koloneResene;
        private int pogresniPokusajiZaredom;
        private bool igraZavrsena;
        private int ukupniPoeni;


        public const int MaxPogresnihPokušaja = 5;
        public const int PoeniZaKonacnoResenje = 10;
        public const int BonusZaKolonu = 2;


        public bool IgraZavrsena => igraZavrsena;
        public int UkupniPoeni => ukupniPoeni;
        public int PogresniPokusajiZaredom => pogresniPokusajiZaredom;



        public Asocijacije()
        {
            InicijalizujStrukture();
            UcitajAsocijaciju("asocijacija.txt");
        }

        private void InicijalizujStrukture()
        {
            Polja = new string[4][];
            Otvoreno = new bool[4][];
            resenjaKolona = new string[4];
            koloneResene = new bool[4];

            for (int i = 0; i < 4; i++)
            {
                Polja[i] = new string[4];
                Otvoreno[i] = new bool[4];
                resenjaKolona[i] = string.Empty;
                koloneResene[i] = false;
            }

            KonacnoResenje = string.Empty;
            pogresniPokusajiZaredom = 0;
            igraZavrsena = false;
            ukupniPoeni = 0;
        }

        public void UcitajAsocijaciju(string pitanja)
        {
            InicijalizujStrukture();

            string putanja = pitanja;
            if (!File.Exists(putanja))
            {
                string uIzlaznomFolderu = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, pitanja);
                if (File.Exists(uIzlaznomFolderu))
                {
                    putanja = uIzlaznomFolderu;
                }
            }

            if (!File.Exists(putanja))
            {
                throw new FileNotFoundException($"Nije pronađen fajl za asocijaciju: {pitanja}");
            }

            string[] linije = File.ReadAllLines(putanja, Encoding.UTF8);

            foreach (string sirovaLinija in linije)
            {
                string linija = sirovaLinija.Trim();
                if (string.IsNullOrWhiteSpace(linija))
                {
                    continue;
                }

                string[] delovi = linija.Split('|');
                string oznaka = delovi[0].Trim().ToUpperInvariant();

                int indeksKolone = Array.IndexOf(naziviKolona, oznaka);
                if (indeksKolone >= 0 && delovi.Length >= 6)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        Polja[indeksKolone][j] = delovi[j + 1].Trim();
                        Otvoreno[indeksKolone][j] = false;
                    }
                    resenjaKolona[indeksKolone] = delovi[5].Trim();
                }
                else if (oznaka == "KONACNO" && delovi.Length >= 2)
                {
                    KonacnoResenje = delovi[1].Trim();
                }
            }
        }

        public string PrikaziPolja()
        {
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < 4; i++)
            {
                string statusKolone = koloneResene[i] ? $" [REŠENO: {resenjaKolona[i]}]" : "";
                sb.AppendLine($"Kolona {naziviKolona[i]}{statusKolone}:");

                for (int j = 0; j < 4; j++)
                {
                    string oznakaPolja = $"{naziviKolona[i]}{j + 1}";
                    string vrednost = (Otvoreno[i][j] || koloneResene[i]) ? Polja[i][j] : "???";
                    sb.AppendLine($"  {oznakaPolja}: {vrednost}");
                }
            }

            string konacnoPrikaz = igraZavrsena && !string.IsNullOrWhiteSpace(KonacnoResenje) && koloneResene.All(k => k)
                ? KonacnoResenje
                : "???";
            sb.AppendLine($"Konačno rešenje: {konacnoPrikaz}");
            sb.AppendLine($"Poeni: {ukupniPoeni} | Pogrešni pokušaji zaredom: {pogresniPokusajiZaredom}/{MaxPogresnihPokušaja}");

            return sb.ToString();
        }

        public string ObradiPotez(string unos)
        {
            if (igraZavrsena)
            {
                return "Igra je već završena.";
            }

            if (string.IsNullOrWhiteSpace(unos))
            {
                return "Unos je prazan. Koristi format npr. A1, A:odgovor ili K:odgovor.";
            }

            string cistUnos = unos.Trim();

            // 1. Pogađanje konačnog rešenja: K:odgovor
            if (cistUnos.StartsWith("K:", StringComparison.OrdinalIgnoreCase))
            {
                string pokusaj = cistUnos.Substring(2).Trim();
                if (NormalizujTekst(pokusaj) == NormalizujTekst(KonacnoResenje))
                {
                    OtvoriSve();
                    ukupniPoeni += PoeniZaKonacnoResenje;
                    pogresniPokusajiZaredom = 0;
                    igraZavrsena = true;
                    return $"Bravo! Tačno konačno rešenje (+{PoeniZaKonacnoResenje} poena). Ukupno: {ukupniPoeni}.";
                }

                return RegistrujPogresanPokusaj("Netačno konačno rešenje.");
            }

            // 2. Pogađanje rešenja kolone: A:odgovor, B:odgovor...
            int dvotacka = cistUnos.IndexOf(':');
            if (dvotacka > 0)
            {
                string oznakaKolone = cistUnos.Substring(0, dvotacka).Trim().ToUpperInvariant();
                string pokusaj = cistUnos.Substring(dvotacka + 1).Trim();
                int idx = Array.IndexOf(naziviKolona, oznakaKolone);

                if (idx < 0)
                {
                    return $"Nepoznata kolona '{oznakaKolone}'.";
                }

                if (koloneResene[idx])
                {
                    return $"Kolona {oznakaKolone} je već rešena.";
                }

                if (NormalizujTekst(pokusaj) == NormalizujTekst(resenjaKolona[idx]))
                {
                    int neotvorenaPolja = 0;
                    for (int j = 0; j < 4; j++)
                    {
                        if (!Otvoreno[idx][j])
                        {
                            neotvorenaPolja++;
                            Otvoreno[idx][j] = true;
                        }
                    }

                    koloneResene[idx] = true;
                    int osvojeno = neotvorenaPolja + BonusZaKolonu;
                    ukupniPoeni += osvojeno;
                    pogresniPokusajiZaredom = 0;

                    return $"Tačno rešenje kolone {oznakaKolone} ({resenjaKolona[idx]})! +{osvojeno} poena ({neotvorenaPolja} neotvorenih polja + {BonusZaKolonu}).";
                }

                return RegistrujPogresanPokusaj($"Netačno rešenje za kolonu {oznakaKolone}.");
            }

            // 3. Otvaranje polja: npr. A1 .. D4
            string kodPolja = cistUnos.ToUpperInvariant();
            if (kodPolja.Length == 2)
            {
                string kolonaStr = kodPolja[0].ToString();
                int idxKolone = Array.IndexOf(naziviKolona, kolonaStr);

                if (idxKolone >= 0 && int.TryParse(kodPolja[1].ToString(), out int brojPolja) && brojPolja >= 1 && brojPolja <= 4)
                {
                    int idxPolja = brojPolja - 1;
                    if (Otvoreno[idxKolone][idxPolja])
                    {
                        return $"Polje {kodPolja} je već otvoreno: {Polja[idxKolone][idxPolja]}";
                    }

                    Otvoreno[idxKolone][idxPolja] = true;
                    return $"Otvoreno polje {kodPolja}: {Polja[idxKolone][idxPolja]}";
                }
            }

            return "Nepoznat format unosa. Koristi A1, A:odgovor ili K:odgovor.";
        }

        private string RegistrujPogresanPokusaj(string poruka)
        {
            pogresniPokusajiZaredom++;
            if (pogresniPokusajiZaredom >= MaxPogresnihPokušaja)
            {
                OtvoriSve();
                igraZavrsena = true;
                return $"{poruka} Dostignuto {MaxPogresnihPokušaja} pogrešnih pokušaja zaredom — igra je završena!";
            }

            return $"{poruka} Pogrešnih zaredom: {pogresniPokusajiZaredom}/{MaxPogresnihPokušaja}.";
        }

        private void OtvoriSve()
        {
            for (int i = 0; i < 4; i++)
            {
                koloneResene[i] = true;
                for (int j = 0; j < 4; j++)
                {
                    Otvoreno[i][j] = true;
                }
            }
        }

        private string NormalizujTekst(string tekst)
        {
            return string.IsNullOrWhiteSpace(tekst)
                ? string.Empty
                : tekst.Trim().ToLowerInvariant();
        }


    }
}
