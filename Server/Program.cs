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
        const int udpPort = 51001;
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
            // Kreiranje i pokretanje polling servera
            PollingServer server = new PollingServer(udp, tcpListen);

            server.Pokreni();

            
        }

        
    }
}
