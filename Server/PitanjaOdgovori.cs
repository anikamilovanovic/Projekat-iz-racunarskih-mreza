using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Server
{
    internal class PitanjaOdgovori
    {
        public const int PoeniZaTacanOdgovor = 4;

        private string tekucePitanje;
        private bool tacanOdgovor;
        private Dictionary<string, bool> SvaPitanja;

        //Pomocna polja za pracenje redosleda pitanja
        private List<KeyValuePair<string, bool>> listaPitanja;
        private int indeksTrenutnogPitanja;

        public string TekucePitanje => tekucePitanje;
        public int TrenutniBrojPitanja => indeksTrenutnogPitanja + 1;
        public int UkupnoPitanja => listaPitanja?.Count ?? 0;

        public PitanjaOdgovori()
        {
            tekucePitanje = string.Empty;
            tacanOdgovor = false;
            SvaPitanja = new Dictionary<string, bool>();
            listaPitanja = new List<KeyValuePair<string, bool>>();
            indeksTrenutnogPitanja = -1;

            UcitajPitanja();
        }

        public void UcitajPitanja() {
            SvaPitanja = new Dictionary<string, bool>
            {
                { "Čovjek ima tri bubrega.", false },
                { "Svetlost putuje brže od zvuka.", true },
                { "Voda na normalnom pritisku ključa na 100 stepeni Celzijusa.", true },
                { "Pingvini žive na Severnom polu.", false },
                { "Kvadrat ima četiri jednake stranice.", true },
                { "Zemlja je treća planeta od Sunca.", true },
                { "Nula je neparan broj.", false },
                { "Ljudsko telo u proseku ima 206 kostiju kod odraslih.", true },
                { "Kit je riba, a ne sisar.", false },
                { "Godina uobičajeno ima 365 dana.", true }
            };

            listaPitanja = SvaPitanja.ToList();
            indeksTrenutnogPitanja = -1;
            tekucePitanje = string.Empty;
            tacanOdgovor = false;
        }

        // Postavlja sledeće pitanje kao tekuće; vraća false kada više nema pitanja
        public bool SledecePitanje()
        {
            if (indeksTrenutnogPitanja + 1 >= listaPitanja.Count)
            {
                return false;
            }

            indeksTrenutnogPitanja++;
            tekucePitanje = listaPitanja[indeksTrenutnogPitanja].Key;
            tacanOdgovor = listaPitanja[indeksTrenutnogPitanja].Value;
            return true;
        }

        // Formatira tekuće pitanje sa opcijama a) DA i b) NE
        public string FormatirajPitanje()
        {
            return $"{tekucePitanje}\na) DA\nb) NE";
        }

        // Proverava odgovor klijenta ('a' -> DA/true, 'b' -> NE/false) i vraća true ako je tačan
        public bool ProveriOdgovor(string odgovor)
        {
            if (string.IsNullOrWhiteSpace(odgovor) || string.IsNullOrEmpty(tekucePitanje))
            {
                return false;
            }

            string ociscenOdgovor = odgovor.Trim().ToLowerInvariant();

            if (ociscenOdgovor == "a")
            {
                return tacanOdgovor == true;
            }

            if (ociscenOdgovor == "b")
            {
                return tacanOdgovor == false;
            }

            return false;
        }

        // Pomoćna metoda koja odmah vraća osvojene poene za dati odgovor (4 ili 0)
        public int IzracunajPoeneZaOdgovor(string odgovor)
        {
            return ProveriOdgovor(odgovor) ? PoeniZaTacanOdgovor : 0;
        }

    }
}
