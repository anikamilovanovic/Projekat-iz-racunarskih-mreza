using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Net.Sockets;

namespace Server
{
    internal class Igrac
    {
        private int id;
        private string ime;
        //hm
        private string[] igre;
        private int[] poeni;    //duzina je broj igara koje je igrac izabrao
        private bool kvisko;
        private int poeniKvisko;
        private Socket TCPsocket;

        //poeni se prave sami, a igre cuva redosled igara
        public Igrac(int id, string ime, string[] igre) {
            this.id = id;
            this.ime = ime;
            this.igre = igre;
            poeni = new int[igre.Length];
            kvisko = false;
        }

        //properties
        public int Id
        {
            get { return id; }
            set { id = value; }
        }

        public string Ime
        {
            get { return ime; }
            set { ime = value; }
        }

        public string[] Igre
        {
            get { return igre; }
            set { igre = value; }
        }

        public int[] Poeni
        {
            get { return poeni; }
            set { poeni = value; }
        }

        public bool Kvisko
        {
            get { return kvisko; }
            set { kvisko = value; }
        }

        public Socket tcpSocket
        {
            get { return TCPsocket; }
            set { TCPsocket = value; }
        }

        // poeni osvojeni uz Kviska (za neresen rezultat)
        public int PoeniKvisko
        {
            get { return poeniKvisko; }
            set { poeniKvisko = value; }
        }
    }
}
