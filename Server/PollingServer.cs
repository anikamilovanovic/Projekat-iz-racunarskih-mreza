using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Linq;
using System.Threading.Tasks;

namespace Server
{
    internal class PollingServer
    {
      
        private Socket udp;  //uticnica za UDP prijavu igraca
        private Socket tcpListen; //TCP uticnica za prihvatanje novih konekcija
        private List<Igrac> igraci; //lista igraca
        private byte[] bafer; //bafer za prijem podataka
        private int sledeciID = 1; // ID koji dodeljujemo igracu prilikom prijave
         private List<Socket> neidentifikovaniKlijenti; // Uticnice klijenata koji jos nisu poslali ID
        private Dictionary<Socket, List<byte>> deloviPoruka; // Cuvanje delova TCP poruka za svakog klijenta
        private List<Anagrami> rundeAnagrama = new List<Anagrami>(); // jedna rec po rundi
        private List<int> tacnihURundi = new List<int>();             // tacni odgovori po rundi
        private bool krajPoslat = false;

        private bool kvizPoceo = false;

        //konstruktor
        public PollingServer(Socket udp, Socket tcpListen)
        {
            this.udp = udp;
            this.tcpListen = tcpListen;

            igraci = new List<Igrac>();
            neidentifikovaniKlijenti = new List<Socket>();
            deloviPoruka = new Dictionary<Socket, List<byte>>();

            bafer = new byte[1024];

            // Postavljanje uticnica u neblokirajuci rezim
            this.udp.Blocking = false;  //sprecavamo da server blokira izvrsavanje dok ceka prijavu ili novu konekciju
            this.tcpListen.Blocking = false;
        }

        //metoda
        public void Pokreni()
        {
            while (true) 
            {
                // Privremena kopija - > lista uticnica koje proveravamo za citanje
                List<Socket> checkRead = new List<Socket>();

                checkRead.Add(udp);  //proveravamo da li je stigla nova udp prijava
                checkRead.Add(tcpListen); //provera da l neko zeli da uspostavi TCP konekciju

                // Dodavanje uticnica koje cekaju identifikaciju
                checkRead.AddRange(neidentifikovaniKlijenti);

                // Dodavanje uticnica povezanih igraca
                foreach (Igrac igrac in igraci)
                {
                    if (igrac.tcpSocket != null)  //proveravamo da li je  uspostavljena tcp konekcija
                    {
                        checkRead.Add(igrac.tcpSocket);
                    }
                }

                // Izdvajanje uticnica spremnih za citanje
                Socket.Select(checkRead, null, null, 1000000);

                // Taster K na serveru pokrece kviz
                if (!kvizPoceo && Console.KeyAvailable)
                {
                    if (Console.ReadKey(true).Key == ConsoleKey.K)
                        PokreniKviz();
                }

                // Prolazimo kroz spremne uticnice
                foreach (Socket s in checkRead)
                {
                    if (s == udp)
                    {
                        // Stigla je UDP prijava igraca
                        ObradiPrijavu();
                    }
                    else if (s == tcpListen)
                    {
                        // Novi igrac zeli da uspostavi TCP konekciju
                        PrihvatiKlijenta();
                    }
                    else
                    {
                        // Postojeci igrac je poslao podatke ili prekinuo vezu
                        PrimiPoruku(s);
                    }
                }
            }
        }

        // Obrada UDP prijave igraca
        private void ObradiPrijavu()
        {
            EndPoint klijentEP = new IPEndPoint(IPAddress.Any, 0);

            // Primanje prijave od klijenta
            int n = udp.ReceiveFrom(bafer, ref klijentEP);
            string poruka = Encoding.UTF8.GetString(bafer, 0, n);

            Console.WriteLine("Primljena prijava: " + poruka);

            string ime;
            string[] igre;

            // Provera ispravnosti prijave
            if (!Prijava.TryParse(poruka, out ime, out igre))
            {
                string greska = "GRESKA: Neispravan format prijave.";
                udp.SendTo(Encoding.UTF8.GetBytes(greska), klijentEP);
                return;
            }

            if (kvizPoceo)
            {
                udp.SendTo(Encoding.UTF8.GetBytes("GRESKA: Kviz je vec poceo."), klijentEP);
                return;
            }

            // Kreiranje igraca i dodavanje u listu
            Igrac igrac = new Igrac(sledeciID++, ime, igre);
            igraci.Add(igrac);

            // Slanje TCP adrese i porta klijentu
            IPEndPoint tcpAdresa = (IPEndPoint)tcpListen.LocalEndPoint;


            // Slanje IP adrese, TCP porta i ID-a igraca npr 127.0.0.1:50002:1
            string odgovor = IPAddress.Loopback + ":" + tcpAdresa.Port + ":" + igrac.Id;
           

            udp.SendTo(Encoding.UTF8.GetBytes(odgovor), klijentEP);
        }

        // Prihvatanje nove TCP konekcije
        private void PrihvatiKlijenta()
        {
            Socket noviKlijent = tcpListen.Accept(); //prihvatanje nove konkecije i vracanje nove uticnice za tog klijenta

            // Postavljanje neblokirajuceg rezima
            noviKlijent.Blocking = false;

            neidentifikovaniKlijenti.Add(noviKlijent);
            deloviPoruka[noviKlijent] = new List<byte>();

            Console.WriteLine("Prihvacena nova TCP konekcija.");
        }


        // Povezivanje TCP uticnice sa odgovarajucim igracem
        private bool IdentifikujIgraca(Socket s, string poruka)
        {
            if (!poruka.StartsWith("ID:"))
            {
                return false;
            }

            // Izdvajanje ID-a iz poruke
            int id;

            if (!int.TryParse(poruka.Substring(3).Trim(), out id))
            {
                return false;
            }

            // Pronalazenje igraca sa odgovarajucim ID-em
            foreach (Igrac igrac in igraci)
            {
                if (igrac.Id == id && igrac.tcpSocket == null)
                {
                    igrac.tcpSocket = s;

                    neidentifikovaniKlijenti.Remove(s);

                    Console.WriteLine("Povezan igrac: " + igrac.Ime);

                    return true;
                }
            }

            return false;
        }


        // Primanje podataka od klijenta
        private void PrimiPoruku(Socket s)
        {
            try
            {
                int n = s.Receive(bafer);

                // Klijent je zatvorio konekciju
                if (n == 0)
                {
                    UkloniIgraca(s);
                    return;
                }

                // Obrada primljenih bajtova
                ObradiPodatke(s, n);
            }
            catch (SocketException ex)
            {
                // Trenutno nema dostupnih podataka
                if (ex.SocketErrorCode == SocketError.WouldBlock)
                {
                    return;
                }

                // Doslo je do mrezne greske
                UkloniIgraca(s);
            }
        }

        // Sastavljanje kompletne TCP poruke
        private void ObradiPodatke(Socket s, int n)
        {
            for (int i = 0; i < n; i++)
            {
                // Novi red oznacava kraj poruke
                if (bafer[i] == (byte)'\n')
                {
                    string poruka = Encoding.UTF8.GetString(
                        deloviPoruka[s].ToArray());

                    // Praznimo listu za sledecu poruku
                    deloviPoruka[s].Clear();

                    ObradiPoruku(s, poruka.Trim());

                    if (!deloviPoruka.ContainsKey(s))
                    {
                        return;
                    }
                }
                else
                {
                    // Ogranicavamo velicinu jedne poruke
                    if (deloviPoruka[s].Count >= 4096)
                    {
                        UkloniIgraca(s);
                        return;
                    }

                    deloviPoruka[s].Add(bafer[i]);
                }
            }
        }

        // Obrada kompletne poruke klijenta
        private void ObradiPoruku(Socket s, string poruka)
        {
            // Ako klijent jos nije identifikovan, ocekujemo ID
            if (neidentifikovaniKlijenti.Contains(s))
            {
                if (!IdentifikujIgraca(s, poruka))
                {
                    Console.WriteLine("Neispravna identifikacija.");
                    UkloniIgraca(s);
                    return;
                }

                PosaljiDobrodoslicu(s);
                return;
            }

            // Pronalazenje igraca na osnovu njegove uticnice
            Igrac trenutniIgrac = null;

            foreach (Igrac igrac in igraci)
            {
                if (igrac.tcpSocket == s)
                {
                    trenutniIgrac = igrac;
                    break;
                }
            }

            if (trenutniIgrac == null)
            {
                return;
            }

            // sta poruka znaci zavisi od toga dokle je igrac stigao
            if (trenutniIgrac.Stanje == "start")
            {
                if (poruka == "START")
                {
                    Console.WriteLine($"Igrac {trenutniIgrac.Ime} je poslao START.");
                    ZapocniIgru(trenutniIgrac);
                }
                else
                    Pitaj(trenutniIgrac, "Ukucajte START:");
            }
            else if (trenutniIgrac.Stanje == "kvisko")
                ObradiKvisko(trenutniIgrac, poruka);
            else if (trenutniIgrac.Stanje == "an")
                ObradiAnagram(trenutniIgrac, poruka);
            else if (trenutniIgrac.Stanje == "po")
                ObradiPitanje(trenutniIgrac, poruka);
            else if (trenutniIgrac.Stanje == "as")
                ObradiAsocijaciju(trenutniIgrac, poruka);
        }

        private void ObradiKvisko(Igrac igrac, string odgovor)
        {
            igrac.Kvisko = odgovor.ToLower() == "da";
            igrac.Stanje = igrac.Igre[igrac.TrenutnaIgra];

            if (igrac.Stanje == "an")
            {
                Anagrami anagrami = rundeAnagrama[RundaAnagrama(igrac)];
                Pitaj(igrac, "Napravite anagram od reci: " + anagrami.Rec);
            }
            else if (igrac.Stanje == "po")
            {
                igrac.Pitanja = new PitanjaOdgovori();
                igrac.Pitanja.SledecePitanje();
                Pitaj(igrac, igrac.Pitanja.FormatirajPitanje());
            }
            else
            {
                igrac.Asocijacija = new Asocijacije();
                Pitaj(igrac, igrac.Asocijacija.PrikaziPolja()
                    + "Unos: A1 (otvori polje), A:odgovor (kolona), K:odgovor (konacno)");
            }
        }

        // koja je ovo po redu igra anagrama za igraca (0, 1, ...)
        private int RundaAnagrama(Igrac igrac)
        {
            int runda = 0;
            for (int i = 0; i < igrac.TrenutnaIgra; i++)
                if (igrac.Igre[i] == "an")
                    runda++;

            while (rundeAnagrama.Count <= runda)
            {
                rundeAnagrama.Add(new Anagrami());
                tacnihURundi.Add(0);
            }

            return runda;
        }

        private void ObradiAnagram(Igrac igrac, string odgovor)
        {
            int runda = RundaAnagrama(igrac);
            Anagrami anagrami = rundeAnagrama[runda];
            int poeni = 0;

            if (anagrami.ProveriAnagram(odgovor))
            {
                // svaki sledeci tacan odgovor nosi 15% manje
                poeni = anagrami.Poeni * (100 - 15 * tacnihURundi[runda]) / 100;
                if (poeni < 0)
                    poeni = 0;
                tacnihURundi[runda]++;
            }

            igrac.PoeniIgre = poeni;
            ZavrsiIgru(igrac);
        }

        private void ObradiPitanje(Igrac igrac, string odgovor)
        {
            string slovo = odgovor.ToLower();

            if (slovo != "a" && slovo != "b")
            {
                Pitaj(igrac, "Unesite a ili b.");
                return;
            }

            int poeni = igrac.Pitanja.IzracunajPoeneZaOdgovor(slovo);
            igrac.PoeniIgre += poeni;
            Posalji(igrac, poeni > 0 ? "Tacno!" : "Netacno.");

            if (igrac.Pitanja.SledecePitanje())
                Pitaj(igrac, igrac.Pitanja.FormatirajPitanje());
            else
                ZavrsiIgru(igrac);
        }

        private void ObradiAsocijaciju(Igrac igrac, string potez)
        {
            string rezultat = igrac.Asocijacija.ObradiPotez(potez);

            if (igrac.Asocijacija.IgraZavrsena)
            {
                igrac.PoeniIgre = igrac.Asocijacija.UkupniPoeni;
                Posalji(igrac, rezultat + "\n" + igrac.Asocijacija.PrikaziPolja());
                ZavrsiIgru(igrac);
            }
            else
                Pitaj(igrac, igrac.Asocijacija.PrikaziPolja() + rezultat);
        }

        private void ZavrsiIgru(Igrac igrac)
        {
            int poeni = igrac.PoeniIgre;

            if (igrac.Kvisko)
            {
                poeni = poeni * 2;
                igrac.PoeniKvisko += poeni;
                igrac.Kvisko = false;
            }

            igrac.Poeni[igrac.TrenutnaIgra] = poeni;
            Posalji(igrac, "Osvojeni poeni u igri: " + poeni);
            Console.WriteLine($"{igrac.Ime} - {NazivIgre(igrac.Igre[igrac.TrenutnaIgra])}: {poeni} poena");

            igrac.TrenutnaIgra++;

            if (SviZavrsiliIgru(igrac.TrenutnaIgra))
                IspisiTabelu();

            ZapocniIgru(igrac);
        }

        private void ZapocniIgru(Igrac igrac)
        {
            if (igrac.TrenutnaIgra == igrac.Igre.Length)
            {
                igrac.Stanje = "kraj";
                Posalji(igrac, "Zavrsili ste sve igre. Cekamo ostale igrace...");
                ProveriKrajKviza();
                return;
            }

            igrac.Stanje = "kvisko";
            igrac.PoeniIgre = 0;
            Pitaj(igrac, "\nIgra: " + NazivIgre(igrac.Igre[igrac.TrenutnaIgra])
                + "\nUlazete li Kviska? (da/ne)");
        }

        private string NazivIgre(string oznaka)
        {
            if (oznaka == "an")
                return "Anagrami";
            if (oznaka == "po")
                return "Pitanja i odgovori";
            return "Asocijacije";
        }

        // da li su svi odigrali prvih "broj" igara (ili sve svoje)
        private bool SviZavrsiliIgru(int broj)
        {
            foreach (Igrac igrac in igraci)
                if (igrac.TrenutnaIgra < broj && igrac.TrenutnaIgra < igrac.Igre.Length)
                    return false;

            return true;
        }


        private void Posalji(Igrac igrac, string tekst)
        {
            try
            {
                igrac.tcpSocket.Send(Encoding.UTF8.GetBytes(tekst + "\n"));
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"Slanje igracu {igrac.Ime} nije uspelo: {ex.Message}");
            }
        }

        private int Ukupno(Igrac igrac)
        {
            int zbir = 0;
            foreach (int p in igrac.Poeni)
                zbir += p;
            return zbir;
        }

        // poruka posle koje klijent treba da odgovori
        private void Pitaj(Igrac igrac, string tekst)
        {
            Posalji(igrac, tekst + "\n?");
        }

        private void IspisiTabelu()
        {
            Console.WriteLine("\n----- Tabela poena -----");
            foreach (Igrac igrac in igraci)
                Console.WriteLine($"{igrac.Ime} : {Ukupno(igrac)} (uz Kviska: {igrac.PoeniKvisko})");
            Console.WriteLine("------------------------\n");
        }

        // Kad svi igraci zavrse, javljamo ko je pobednik
        private void ProveriKrajKviza()
        {
            if (krajPoslat || igraci.Count == 0)
                return;

            foreach (Igrac igrac in igraci)
                if (igrac.Stanje != "kraj")
                    return;

            krajPoslat = true;

            Console.WriteLine("KONACNI REZULTATI");
            IspisiTabelu();

            Igrac najbolji = igraci[0];
            foreach (Igrac igrac in igraci)
            {
                if (Ukupno(igrac) > Ukupno(najbolji) || (Ukupno(igrac) == Ukupno(najbolji) && igrac.PoeniKvisko > najbolji.PoeniKvisko))
                    najbolji = igrac;
            }

            // koliko igraca ima isti najbolji rezultat (i poene i Kviska)
            int brojNajboljih = 0;
            foreach (Igrac igrac in igraci)
            {
                if (Ukupno(igrac) == Ukupno(najbolji) && igrac.PoeniKvisko == najbolji.PoeniKvisko)
                    brojNajboljih++;
            }

            foreach (Igrac igrac in igraci)
            {
                bool medjuNajboljima = false;

                if (Ukupno(igrac) == Ukupno(najbolji))
                {
                    if (igrac.PoeniKvisko == najbolji.PoeniKvisko)
                        medjuNajboljima = true;
                }

                if (igraci.Count == 1)
                    Posalji(igrac, "Kraj! Ukupno poena: " + Ukupno(igrac));
                else if (medjuNajboljima && brojNajboljih > 1)
                    Posalji(igrac, "Nereseno! Ukupno poena: " + Ukupno(igrac));
                else if (medjuNajboljima)
                    Posalji(igrac, "Pobedili ste! Ukupno poena: " + Ukupno(igrac));
                else
                    Posalji(igrac, "Izgubili ste. Ukupno poena: " + Ukupno(igrac));

                Posalji(igrac, "KRAJ");
            }
        }

        // Igrac se povezao i ceka da na serveru pritisnemo K
        private void PosaljiDobrodoslicu(Socket s)
        {
            foreach (Igrac igrac in igraci)
            {
                if (igrac.tcpSocket == s)
                    Posalji(igrac, "Cekamo pocetak kviza...");
            }

            Console.WriteLine("Pritisnite K kada se svi igraci prijave.");
        }

        private void PokreniKviz()
        {
            if (igraci.Count == 0)
            {
                Console.WriteLine("Nema prijavljenih igraca.");
                return;
            }

            foreach (Igrac igrac in igraci)
            {
                if (igrac.tcpSocket == null)
                {
                    Console.WriteLine($"Igrac {igrac.Ime} se jos nije povezao.");
                    return;
                }
            }

            kvizPoceo = true;

            foreach (Igrac igrac in igraci)
            {
                string poruka;

                if (igraci.Count == 1)
                    poruka = "Dobrodosli u trening igru kviza Kviskoteka, danasnji takmicar je " + igrac.Ime;
                else
                    poruka = "Dobrodosli u igru kviza Kviskoteka, danasnji takmicar je " + igrac.Ime;

                Pitaj(igrac, poruka + "\nUkucajte START:");
            }
        }

        // Uklanjanje igraca koji je prekinuo konekciju
        private void UkloniIgraca(Socket s)
        {
            Igrac trenutniIgrac = null;

            // Pronalazenje igraca na osnovu uticnice
            foreach (Igrac igrac in igraci)
            {
                if (igrac.tcpSocket == s)
                {
                    trenutniIgrac = igrac;
                    break;
                }
            }

            // Uklanjanje iz liste aktivnih igraca
            if (trenutniIgrac != null)
            {
                Console.WriteLine("Diskonektovan igrac: " + trenutniIgrac.Ime);

                igraci.Remove(trenutniIgrac);
            }

            // Uklanjanje preostalih podataka o konekciji
            neidentifikovaniKlijenti.Remove(s);
            deloviPoruka.Remove(s);

            // Zatvaranje uticnice
            s.Close();

            if (igraci.Count == 0)
            {
                // svi su izasli, spremni smo za novi kviz
                krajPoslat = false;
                kvizPoceo = false;
                rundeAnagrama.Clear();
                tacnihURundi.Clear();
            }
            else
                ProveriKrajKviza();

        }

    }
}
