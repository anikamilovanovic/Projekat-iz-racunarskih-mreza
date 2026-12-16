using System;
using System.Collections.Generic;
using System.Diagnostics.Contracts;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Server
{
    internal class Program
    {
        const int udpPort = 50001;
        const int tcpPort = 50002;
        static void Main(string[] args)
        {
            //UDP uticnica za prijavu
            Socket udp = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            udp.Bind(new IPEndPoint(IPAddress.Any, udpPort));

            //TCP uticnica za kviz
            Socket tcpListen = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            tcpListen.Bind(new IPEndPoint(IPAddress.Any, tcpPort));
            tcpListen.Listen(10);

            Console.WriteLine("Server ceka prijavu ...\n");
            byte[] bafer = new byte[1024];
            EndPoint klijentEP = new IPEndPoint(IPAddress.Any, 0);
            int sledeciID = 1;

            while(true)
            {
                int n = udp.ReceiveFrom(bafer, ref klijentEP);  //duzina poruke
                string poruka = Encoding.UTF8.GetString(bafer, 0, n);
                Console.WriteLine($"Primljeno od {klijentEP}: {poruka}");

                string ime;
                string[] igre;
                if(!Prijava.TryParse(poruka, out ime, out igre))
                {
                    Posalji(udp, klijentEP, "GRESKA: format je 'PRIJAVA: ime, an,po,as'");
                    continue;
                }

                Igrac igrac = new Igrac(sledeciID++, ime, igre);

                //klijentu saljemo adresu tcp
                Posalji(udp, klijentEP, IPAddress.Loopback + ":" + tcpPort);

                //Cekamo TCP konekciju
                Socket tcp = tcpListen.Accept();
                igrac.tcpSocket = tcp;

                tcp.Send(Encoding.UTF8.GetBytes("Dobrodosli u trening igru kviza Kviskoteka, danasnji takmicar je " + igrac.Ime));

                int m = tcp.Receive(bafer);
                string start = Encoding.UTF8.GetString(bafer, 0, m).Trim();
                if (start == "START")
                    Console.WriteLine("Igrac " + igrac.Ime + " (id " + igrac.Id + ") je poslao START.");
                else
                    Console.WriteLine("Ocekivan START, a stiglo: " + start);
            }

        }
        static void Posalji(Socket udp, EndPoint ep, string tekst)
        {
            udp.SendTo(Encoding.UTF8.GetBytes(tekst), ep);
        }

        
    }
}
