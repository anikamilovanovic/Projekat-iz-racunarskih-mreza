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

            // Provera da li je igrac poslao START
            /*if (poruka == "START")
            {
                Console.WriteLine("Igrac " + trenutniIgrac.Ime
                    + " je poslao START.");
            }
            else
            {
                // Kasnije ovde povezujemo logiku igara
                Console.WriteLine(trenutniIgrac.Ime + ": " + poruka);
            }*/
            if(poruka == "START")
            {
                Console.WriteLine($"Igrac {trenutniIgrac.Ime} je poslao START.\n");

                if (Array.IndexOf(trenutniIgrac.Igre, "an") >= 0)
                {
                    cekajuAnagram.Add(trenutniIgrac);
                    s.Send(Encoding.UTF8.GetBytes($"Napravite anagram od reci: {anagrami.Rec} \n"));
                }
                else
                    s.Send(Encoding.UTF8.GetBytes("Niste izabrali anagrame.\n"));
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
            string rezultat;

            if(anagrami.ProveriAnagram(odgovor))
            {
                igrac.Poeni[indeks] = anagrami.Poeni;
                rezultat = "Tacno!! Osvojeni poeni: " + igrac.Poeni[indeks];
            }
            else
            {
                igrac.Poeni[indeks] = 0;
                rezultat = "Netacno. Osvojeni poeni: 0";
            }
            cekajuAnagram.Remove(igrac);
            igrac.tcpSocket.Send(Encoding.UTF8.GetBytes(rezultat + "\n"));
            Console.WriteLine($"{igrac.Ime} ({odgovor}): {rezultat}");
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
