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
        //Polja koja zahteva postavka zadatka
        private string[][] polja;
        private bool[][] otvoreno;
        private string konacnoResenje;

        // Pomocna polja za pracenje stanja igre
        private string[] naziviKolona = { "A", "B", "C", "D" };
        private bool[] koloneResene;
        private int pogresniPokusajiZaredom;
        private int ukupniPoeni;
        private bool igraZavrsena;

        //Konstante za bodovanje i zavrsetak igre
        public const int MaxPogresnihPokusaja = 5;
        public const int PoeniZaKonacnoResenje = 10;
        public const int BonusZaKolonu = 2;


        // Properties za pristup podacima o igri
        public bool IgraZavrsena
        {
            get { return igraZavrsena; }
        }

        public int UkupniPoeni
        {
            get { return ukupniPoeni; }
        }

        public int PogresniPokusajiZaredom
        {
            get { return pogresniPokusajiZaredom; }
        }

        // Konstruktor
        public Asocijacije()
        {
            UcitajAsocijaciju("asocijacija.txt");
        }

        // Ucitavanje asocijacije iz tekstualne datoteke
        public void UcitajAsocijaciju(string nazivFajla)
        {
            polja = new string[4][];
            otvoreno = new bool[4][];
            koloneResene = new bool[4];

            // Svaka kolona ima 4 polja i jedno resenje
            for (int i = 0; i < 4; i++)
            {
                polja[i] = new string[5];
                otvoreno[i] = new bool[4];
            }

            ukupniPoeni = 0;
            pogresniPokusajiZaredom = 0;
            igraZavrsena = false;
            konacnoResenje = "";

            // Putanja do datoteke u folderu programa
            string putanja = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, nazivFajla);

            if (!File.Exists(putanja))
            {
                throw new FileNotFoundException(
                    "Datoteka nije pronadjena: " + nazivFajla);
            }

            string[] linije = File.ReadAllLines(putanja, Encoding.UTF8);

            // Obrada svake linije iz datoteke
            foreach (string linija in linije)
            {
                if (string.IsNullOrWhiteSpace(linija))
                {
                    continue;
                }

                string[] delovi = linija.Split('|');
                string oznaka = delovi[0].Trim().ToUpper();

                // Ucitavanje konacnog resenja
                if (oznaka == "KONACNO")
                {
                    if (delovi.Length != 2)
                    {
                        throw new FormatException(
                            "Neispravan format konacnog resenja.");
                    }

                    konacnoResenje = delovi[1].Trim();
                }
                else
                {
                    // Pronalazenje indeksa kolone A, B, C ili D
                    int kolona = Array.IndexOf(naziviKolona, oznaka);

                    if (kolona == -1 || delovi.Length != 6)
                    {
                        throw new FormatException(
                            "Neispravan format kolone u datoteci.");
                    }

                    // Prva cetiri elementa su polja, peti je resenje
                    for (int j = 0; j < 5; j++)
                    {
                        polja[kolona][j] = delovi[j + 1].Trim();
                    }
                }
            }

            // Provera da li su ucitana sva polja i resenja
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 5; j++)
                {
                    if (string.IsNullOrWhiteSpace(polja[i][j]))
                    {
                        throw new FormatException(
                            "Nedostaju podaci u asocijaciji.");
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(konacnoResenje))
            {
                throw new FormatException(
                    "Nedostaje konacno resenje.");
            }
        }

        // Prikaz trenutnog stanja svih kolona
        public string PrikaziPolja()
        {
            StringBuilder prikaz = new StringBuilder();

            for (int i = 0; i < 4; i++)
            {
                prikaz.AppendLine("Kolona " + naziviKolona[i]);

                for (int j = 0; j < 4; j++)
                {
                    string oznaka = naziviKolona[i] + (j + 1);

                    // Prikazujemo samo otvorena polja
                    if (otvoreno[i][j])
                    {
                        prikaz.AppendLine(oznaka + ": " + polja[i][j]);
                    }
                    else
                    {
                        prikaz.AppendLine(oznaka + ": ???");
                    }
                }

                // Resenje kolone se prikazuje kada je pogodjeno
                // ili kada se igra zavrsi
                if (koloneResene[i] || igraZavrsena)
                {
                    prikaz.AppendLine(naziviKolona[i] + ": " + polja[i][4]);
                }
                else
                {
                    prikaz.AppendLine(naziviKolona[i] + ": ???");
                }

                prikaz.AppendLine();
            }

            if (igraZavrsena)
            {
                prikaz.AppendLine("Konacno resenje: " + konacnoResenje);
            }
            else
            {
                prikaz.AppendLine("Konacno resenje: ???");
            }

            prikaz.AppendLine("Poeni: " + ukupniPoeni);

            prikaz.AppendLine("Pogresni pokusaji zaredom: "
                + pogresniPokusajiZaredom + "/5");

            return prikaz.ToString();
        }

        // Obrada unosa koji igrac posalje
        public string ObradiPotez(string unos)
        {
            if (igraZavrsena)
            {
                return "Igra je vec zavrsena.";
            }

            if (string.IsNullOrWhiteSpace(unos))
            {
                return "Unos ne sme biti prazan.";
            }

            unos = unos.Trim();

            // Provera da li igrac pokusava da pogodi resenje
            if (unos.Contains(":"))
            {
                string[] delovi = unos.Split(':');

                if (delovi.Length != 2)
                {
                    return "Neispravan format unosa.";
                }

                string oznaka = delovi[0].Trim().ToUpper();
                string odgovor = delovi[1].Trim();

                if (odgovor == "")
                {
                    return "Odgovor ne sme biti prazan.";
                }

                // Primer: K:Računarska mreža
                if (oznaka == "K")
                {
                    return ProveriKonacnoResenje(odgovor);
                }

                // Primer: A:Mreža
                int kolona = Array.IndexOf(naziviKolona, oznaka);

                if (kolona == -1)
                {
                    return "Nepostojeca kolona.";
                }

                return ProveriKolonu(kolona, odgovor);
            }

            // Ako nema dvotacke, igrac pokusava da otvori polje
            return OtvoriPolje(unos);
        }

        // Otvaranje pojedinacnog polja, na primer A1
        private string OtvoriPolje(string unos)
        {
            unos = unos.ToUpper();

            if (unos.Length != 2)
            {
                return "Neispravan format. Primer: A1";
            }

            // Prvi karakter predstavlja naziv kolone
            string nazivKolone = unos[0].ToString();

            int kolona = Array.IndexOf(naziviKolona, nazivKolone);

            if (kolona == -1)
            {
                return "Nepostojeca kolona.";
            }

            // Drugi karakter predstavlja broj polja
            int brojPolja;

            if (!int.TryParse(unos[1].ToString(), out brojPolja))
            {
                return "Neispravan broj polja.";
            }

            if (brojPolja < 1 || brojPolja > 4)
            {
                return "Broj polja mora biti od 1 do 4.";
            }

            // Indeksi niza pocinju od nule
            int indeksPolja = brojPolja - 1;

            if (otvoreno[kolona][indeksPolja])
            {
                return "Polje je vec otvoreno.";
            }

            otvoreno[kolona][indeksPolja] = true;

            return unos + ": " + polja[kolona][indeksPolja];
        }

        // Provera resenja jedne kolone
        private string ProveriKolonu(int kolona, string odgovor)
        {
            if (koloneResene[kolona])
            {
                return "Kolona je vec resena.";
            }

            // kolona se pogadja tek kad je otvoreno bar jedno njeno polje
            bool imaOtvorenoPolje = false;

            for (int j = 0; j < 4; j++)
            {
                if (otvoreno[kolona][j])
                    imaOtvorenoPolje = true;
            }

            if (!imaOtvorenoPolje)
                return "Prvo otvorite bar jedno polje kolone " + naziviKolona[kolona] + ".";

            // Resenje kolone nalazi se na indeksu 4
            if (string.Equals(odgovor, polja[kolona][4],
                StringComparison.OrdinalIgnoreCase))
            {
                int neotvorenaPolja = 0;

                // Brojimo neotvorena polja pre otvaranja kolone
                for (int j = 0; j < 4; j++)
                {
                    if (!otvoreno[kolona][j])
                    {
                        neotvorenaPolja++;
                    }

                    otvoreno[kolona][j] = true;
                }

                koloneResene[kolona] = true;

                // Broj neotvorenih polja uvecan za 2
                int osvojeniPoeni = neotvorenaPolja + BonusZaKolonu;

                ukupniPoeni += osvojeniPoeni;
                pogresniPokusajiZaredom = 0;

                return "Tacno resenje kolone " + naziviKolona[kolona]
                    + "! Osvojeno poena: " + osvojeniPoeni;
            }

            return RegistrujPogresanPokusaj(
                "Netacno resenje kolone.");
        }

        // Provera konacnog resenja asocijacije
        private string ProveriKonacnoResenje(string odgovor)
        {
            // konacno resenje tek kad je resena bar jedna kolona
            bool imaResenaKolona = false;

            for (int i = 0; i < 4; i++)
            {
                if (koloneResene[i])
                    imaResenaKolona = true;
            }

            if (!imaResenaKolona)
                return "Prvo resite bar jednu kolonu.";

            if (string.Equals(odgovor, konacnoResenje,
                StringComparison.OrdinalIgnoreCase))
            {
                ukupniPoeni += PoeniZaKonacnoResenje;
                pogresniPokusajiZaredom = 0;
                igraZavrsena = true;

                OtvoriSve();

                return "Bravo! Tacno konacno resenje. Osvojeno 10 poena.";
            }

            return RegistrujPogresanPokusaj(
                "Netacno konacno resenje.");
        }

        // Evidencija pogresnih odgovora
        private string RegistrujPogresanPokusaj(string poruka)
        {
            pogresniPokusajiZaredom++;

            // Igra se zavrsava nakon pet uzastopnih gresaka
            if (pogresniPokusajiZaredom >= MaxPogresnihPokusaja)
            {
                igraZavrsena = true;

                OtvoriSve();

                return poruka + " Pet pogresnih pokusaja zaredom. Kraj igre!";
            }

            return poruka + " Pogresnih pokusaja zaredom: "
                + pogresniPokusajiZaredom;
        }

        // Otvaranje svih polja nakon zavrsetka igre
        private void OtvoriSve()
        {
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 4; j++)
                {
                    otvoreno[i][j] = true;
                }
            }
        }

    }
}
