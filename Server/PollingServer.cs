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
        private Anagrami anagrami = new Anagrami(); // ista rec za sve igrace
        private List<Igrac> cekajuAnagram = new List<Igrac>(); // od kojih cekamo anagram
        private List<Igrac> cekajuKvisko = new List<Igrac>(); // cekamo da/ne za Kviska
        private List<Igrac> zavrsili = new List<Igrac>();     // ko je zavrsio
        private int brojTacnih = 0;                           // koliko je vec tacno odgovorilo
        private bool krajPoslat = false;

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
             
            // proverava da li je igrac poslao START
            if(poruka == "START")
            {
                Console.WriteLine($"Igrac {trenutniIgrac.Ime} je poslao START.\n");

                if (Array.IndexOf(trenutniIgrac.Igre, "an") >= 0)
                {
                    /*cekajuAnagram.Add(trenutniIgrac);
                    s.Send(Encoding.UTF8.GetBytes($"Napravite anagram od reci: {anagrami.Rec} \n"));*/
                    cekajuKvisko.Add(trenutniIgrac);
                    Posalji(trenutniIgrac, "Ulazete li Kviska? (da/ne)");
                }
                else
                    Posalji(trenutniIgrac, "Trenutno ne postoji ta igra.");
            }
            else if (cekajuKvisko.Contains(trenutniIgrac))
            {
                trenutniIgrac.Kvisko = poruka.ToLower() == "da";
                cekajuKvisko.Remove(trenutniIgrac);

                cekajuAnagram.Add(trenutniIgrac);
                Posalji(trenutniIgrac, "Napravite anagram od reci: " + anagrami.Rec);
            }
            else if(cekajuAnagram.Contains(trenutniIgrac))
            {
                ObradiAnagram(trenutniIgrac, poruka);
            }
            else
            {
                Console.WriteLine($"{trenutniIgrac.Ime}: {poruka}");
            }
        }

        // Provera anagrama i upisivanje poena
        private void ObradiAnagram(Igrac igrac, string odgovor)
        {
            int indeks = Array.IndexOf(igrac.Igre, "an");
            int poeni = 0;

            if (anagrami.ProveriAnagram(odgovor))
            {
                // svaki sledeci tacan odgovor nosi 15% manje, zaokruzeno nanize
                poeni = anagrami.Poeni * (100 - 15 * brojTacnih) / 100;
                if (poeni < 0)
                    poeni = 0;
                brojTacnih++;
            }

            // Kvisko duplira poene za ovu igru
            if (igrac.Kvisko)
            {
                poeni = poeni * 2;
                igrac.PoeniKvisko += poeni;
                igrac.Kvisko = false;
            }

            igrac.Poeni[indeks] = poeni;
            cekajuAnagram.Remove(igrac);
            zavrsili.Add(igrac);

            Posalji(igrac, "Osvojeni poeni: " + poeni);
            Console.WriteLine(igrac.Ime + " (" + odgovor + "): " + poeni + " poena");

            IspisiTabelu();
            ProveriKrajKviza();
        }

        private void Posalji(Igrac igrac, string tekst)
        {
            igrac.tcpSocket.Send(Encoding.UTF8.GetBytes(tekst + "\n"));
        }

        private int Ukupno(Igrac igrac)
        {
            int zbir = 0;
            foreach (int p in igrac.Poeni)
                zbir += p;
            return zbir;
        }

        private void IspisiTabelu()
        {
            Console.WriteLine("\n----- Tabela poena -----");
            foreach (Igrac igrac in igraci)
                Console.WriteLine($"{igrac.Ime} : {Ukupno(igrac)} (uz Kviska: {igrac.PoeniKvisko})");
            Console.WriteLine("------------------------\n");
        }

        // Kad svi prijavljeni igraci zavrse, javljamo ko je pobednik
        private void ProveriKrajKviza()
        {
            if (krajPoslat || igraci.Count == 0)
                return;

            foreach (Igrac igrac in igraci)
                if (!zavrsili.Contains(igrac))
                    return;

            // najvise poena, a kod istog zbira vise poena uz Kviska
            Igrac najbolji = igraci[0];
            foreach (Igrac igrac in igraci)
            {
                if (Ukupno(igrac) > Ukupno(najbolji) || (Ukupno(igrac) == Ukupno(najbolji) && igrac.PoeniKvisko > najbolji.PoeniKvisko))
                    najbolji = igrac;
            }

            foreach (Igrac igrac in igraci)
            {
                bool pobednik = false;

                if (Ukupno(igrac) == Ukupno(najbolji))
                {
                    if (igrac.PoeniKvisko == najbolji.PoeniKvisko)
                    {
                        pobednik = true;
                    }
                }

                if (igraci.Count == 1)
                    Posalji(igrac, "Kraj! Ukupno poena: " + Ukupno(igrac));
                else if (pobednik)
                    Posalji(igrac, "Pobedili ste! Ukupno poena: " + Ukupno(igrac));
                else
                    Posalji(igrac, "Izgubili ste. Ukupno poena: " + Ukupno(igrac));
            }

            krajPoslat = true;
        }


        // Slanje poruke dobrodoslice igracu
        private void PosaljiDobrodoslicu(Socket s)
        {
            Igrac trenutniIgrac = null;
            int brojIgraca = 0;

            foreach (Igrac igrac in igraci)
            {
                // Brojanje povezanih igraca
                if (igrac.tcpSocket != null)
                {
                    brojIgraca++;
                }

                // Pronalazenje trenutnog igraca
                if (igrac.tcpSocket == s)
                {
                    trenutniIgrac = igrac;
                }
            }

            if (trenutniIgrac == null)
            {
                return;
            }

            string poruka;

            if (brojIgraca == 1)
            {
                poruka = "Dobrodosli u trening igru kviza Kviskoteka, "
                    + "danasnji takmicar je " + trenutniIgrac.Ime;
            }
            else
            {
                poruka = "Dobrodosli u igru kviza Kviskoteka, "
                    + "danasnji takmicar je " + trenutniIgrac.Ime;
            }

            // Slanje poruke preko TCP uticnice
            s.Send(Encoding.UTF8.GetBytes(poruka + "\n"));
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
                Console.WriteLine("Diskonektovan igrac: "
                    + trenutniIgrac.Ime);

                igraci.Remove(trenutniIgrac);
            }

            // Uklanjanje preostalih podataka o konekciji
            neidentifikovaniKlijenti.Remove(s);
            deloviPoruka.Remove(s);

            // Zatvaranje uticnice
            s.Close();
        }

    }
}
