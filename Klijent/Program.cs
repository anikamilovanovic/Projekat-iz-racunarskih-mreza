using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Klijent
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Console.Write("Ime/nadimak: ");
            string ime = Console.ReadLine();
            Console.Write("Igre (an,po,as): ");
            string igre = Console.ReadLine();

            //UDP prijava
            Socket udp = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            IPEndPoint server = new IPEndPoint(IPAddress.Loopback, 51001);

            string prijava = "PRIJAVA: " + ime + ", " + igre;
            udp.SendTo(Encoding.UTF8.GetBytes(prijava), server);

            byte[] bafer = new byte[1024];
            EndPoint izvor = new IPEndPoint(IPAddress.Any, 0);
            int n = udp.ReceiveFrom(bafer, ref izvor);
            string odgovor = Encoding.UTF8.GetString(bafer, 0, n);
            udp.Close();

            if (odgovor.StartsWith("GRESKA"))
            {
                Console.WriteLine(odgovor);
                Console.ReadKey();
                return;
            }

            //TCP konekcija na dobijenu adresu ("ip:port")
            string[] delovi = odgovor.Split(':');  //delovi[0]=127.0.0.1 delovi[1]=500002  delovi[2]=1 (ID igraca)
            Socket tcp = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            tcp.Connect(new IPEndPoint(IPAddress.Parse(delovi[0]), int.Parse(delovi[1])));


            // Slanje ID-a serveru nakon TCP povezivanja
            if (delovi.Length == 3)
            {
                string identifikacija = "ID:" + delovi[2] + "\n";
                tcp.Send(Encoding.UTF8.GetBytes(identifikacija));
            }

            /*n = tcp.Receive(bafer);
            Console.WriteLine(Encoding.UTF8.GetString(bafer, 0, n));

            //START
            Console.Write("Ukucajte START: ");
            string start = Console.ReadLine();
            tcp.Send(Encoding.UTF8.GetBytes(start + "\n"));

            string poruka = PrimiLiniju(tcp);
            Console.WriteLine(poruka);

            if (poruka.StartsWith("Ulazete"))
            {
                Posalji(tcp, Console.ReadLine());      // da / ne
                Console.WriteLine(PrimiLiniju(tcp));   // rec

                Console.Write("Vas anagram: ");
                Posalji(tcp, Console.ReadLine());

                Console.WriteLine(PrimiLiniju(tcp));   // poeni
                Console.WriteLine("Cekamo ostale igrace...");
                Console.WriteLine(PrimiLiniju(tcp));   // pobednik
            }

            Console.ReadKey();*/

            while (true)
            {
                string poruka = PrimiLiniju(tcp).TrimEnd('\r');

                if (poruka == "KRAJ")
                    break;

                if (poruka == "?")
                {
                    Console.Write("> ");
                    Posalji(tcp, Console.ReadLine());
                }
                else
                    Console.WriteLine(poruka);
            }

            Console.ReadKey();

            tcp.Close();
        }

        static void Posalji(Socket tcp, string tekst)
        {
            tcp.Send(Encoding.UTF8.GetBytes(tekst + "\n"));
        }


        // cita bajt po bajt do '\n', da se dve poruke ne bi spojile
        static string PrimiLiniju(Socket tcp)
        {
            byte[] bajt = new byte[1];
            System.Collections.Generic.List<byte> linija = new System.Collections.Generic.List<byte>();

            while (true)
            {
                if (tcp.Receive(bajt) == 0)
                    return "KRAJ"; // server je zatvorio vezu

                if (bajt[0] == (byte)'\n')
                    break;

                linija.Add(bajt[0]);
            }

            return Encoding.UTF8.GetString(linija.ToArray());
        }
    }
}
