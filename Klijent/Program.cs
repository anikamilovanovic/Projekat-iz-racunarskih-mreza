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

            n = tcp.Receive(bafer);
            Console.WriteLine(Encoding.UTF8.GetString(bafer, 0, n));

            //START
            Console.Write("Ukucajte START: ");
            string start = Console.ReadLine();
            tcp.Send(Encoding.UTF8.GetBytes(start + "\n"));

            // Anagram: primamo rec, saljemo odgovor, primamo rezultat
            n = tcp.Receive(bafer);

            string zadatak = Encoding.UTF8.GetString(bafer, 0, n);
            Console.Write(zadatak);

            if (zadatak.StartsWith("Napravite anagram"))
            {
                Console.Write("Vas anagram: ");
                string anagram = Console.ReadLine();
                tcp.Send(Encoding.UTF8.GetBytes(anagram + "\n"));

                n = tcp.Receive(bafer);
                Console.Write(Encoding.UTF8.GetString(bafer, 0, n));
            }

            Console.ReadKey();
            tcp.Close();
        }
    }
}
