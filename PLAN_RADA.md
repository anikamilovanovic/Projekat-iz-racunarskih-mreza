# Plan rada – Kviskoteka (tema 33)

**Tim:** Anika Milovanović (PR 1/2024), Ivana Jošić (PR 32/2024)
**Ukupno:** 8 zadataka, 15 poena

Podela je takva da **obe radimo i mrežu i logiku igara**.

---

## 1. Ko šta radi

| | **Anika** | **Ivana** |
|---|---|---|
| **Mreža** | **Zad. 2** – UDP prijava, TCP konekcija, `Dobrodosli...`, `START` (2 p) | **Zad. 7** – polling model (`Socket.Select`), više igrača istovremeno (3 p) |
| **Igre** | **Zad. 4** – Anagrami (2 p) | **Zad. 5** – Pitanja i odgovori (2 p)<br>**Zad. 6** – Asocijacije + `asocijacija.txt` (2 p) |
| **Ostalo** | **Zad. 3** – klasa `Igrac` (1 p)<br>**Zad. 8** – bodovanje, −15%, Kvisko, pobednik (1 p) | |
| **Klijent** | prijava + klijentski deo Anagrama | klijentski deo Pitanja i odgovora i Asocijacija |
| **Poeni** | **6** | **7** |

**Zajedno:** zadatak **1** – blok-dijagram (2 p), dogovor o porukama i testiranje na kraju.

### Fajlovi (da ne diramo iste)

| Anika | Ivana |
|---|---|
| `Server/Igrac.cs` | `Server/PitanjaOdgovori.cs` |
| `Server/Prijava.cs` (UDP deo) | `Server/Asocijacije.cs`, `Server/asocijacija.txt` |
| `Server/Anagrami.cs` | `Server/PollingServer.cs` (petlja sa `Select`) |
| `Klijent/Program.cs` (prijava, Anagrami) | `Klijent/` – klase za svoje igre |

`Server/Program.cs` samo poziva ostale klase, pa ga menjamo retko i dogovorimo se unapred.

---

## 2. Redosled rada i zavisnosti

| Faza | Anika | Ivana | Čekanje? |
|---|---|---|---|
| **0 – zajedno** | Dijagram (zad. 1) i dogovor o porukama i potpisima metoda | | – |
| **1** | `Igrac` → UDP prijava → TCP → `START` (jedan igrač) | Pitanja i odgovori → Asocijacije (bez mreže, test iz `Main`-a) | ❌ nezavisno |
| **2** | Anagrami | Polling (`Select`) – prvo kao samostalan primer po vežbi 9, pa ubaciti u server | ⚠️ na kraju faze treba Anin server iz faze 1 |
| **3** | Bodovanje, Kvisko, pobednik (zad. 8) | Klijentski deo svojih igara | ✅ skoro nezavisno |
| **4 – zajedno** | Test sa 2–3 klijenta, ispravke, odbrana | | |

**Pravilo:** spajanje mreže i igara ne ostavljamo za kraj. Čim faza 1 bude gotova, povezujemo jednu igru sa serverom, pa dodajemo ostale.

**Prvo se piše `Igrac`** (Anika, ~10 min), jer koriste obe.

---

## 3. Rad sa gitom

**Na `main` ide samo kod koji se kompajlira i radi.** Za svaki zadatak pravimo novu, kratku granu.

```powershell
git checkout main
git pull
git checkout -b anagrami          # ime grane = zadatak
# ... radimo, commit-ujemo često ...
git add .
git commit -m "Anagrami: provera anagrama"
git push -u origin anagrami
```

Zatim na GitHub-u: **Compare & pull request** → druga pregleda kod → **Merge**. Posle toga:

```powershell
git checkout main
git pull
```

**Predlog imena grana**

| Anika | Ivana |
|---|---|
| `igrac`, `udp-prijava`, `tcp-start`, `anagrami`, `bodovanje` | `pitanja-odgovori`, `asocijacije`, `polling`, `klijent-igre` |

**Pravila**
- Uvek `git pull` na `main` pre pravljenja nove grane.
- Grana traje dan-dva, ne nedeljama.
- Ne push-ujemo na `main` direktno.
- Pre merge-a druga pročita kod – na odbrani profesor može svaku od nas da pita **bilo koji deo** projekta.

---

## 4. Format poruka (predlog – dogovoriti)

| Smer | Protokol | Poruka |
|---|---|---|
| klijent → server | UDP | `PRIJAVA: Anika, an,po,as` (`an` = anagrami, `po` = pitanja/odgovori, `as` = asocijacije) |
| server → klijent | UDP | IP adresa i port TCP utičnice |
| server → klijent | TCP | `Dobrodosli u trening igru kviza Kviskoteka, danasnji takmicar je Anika` (bez reči „trening“ ako igra više igrača) |
| klijent → server | TCP | `START` |
| klijent → server | TCP | odgovori: anagram (reč), `a`/`b`, `A1`, `A:odgovor`, `K:odgovor` |

U treningu igrač može istu igru da igra više puta (npr. `an,an,po`).

---

## 5. Pravila igara (iz zadatka)

**Igrac** – `int Id`, `string Ime`, `int[] Poeni` (po jedan za svaku izabranu igru), `bool Kvisko` (pre igre `true` → poeni te igre ×2, posle igre nazad `false`).

**Anagrami**
- Reč od najmanje 7 slova.
- `ProveriAnagram(string)` – ista slova, svako isti broj puta.
- Poeni = broj slova u reči.
- Više igrača: prvi tačan dobija sve, svaki sledeći po 15% manje (zaokruženo naniže, najmanje 0).

**Pitanja i odgovori**
- `Dictionary<string, bool>` sa pitanjima, popunjen u kodu.
- 10 pitanja, igrač šalje `a` (DA) ili `b` (NE).
- 4 poena po tačnom odgovoru.

**Asocijacije**
- Učitava se iz `.txt` fajla (format biramo same). U Properties fajla: *Copy to Output Directory → Copy if newer*.
- Komande: `A1` (otvori polje), `A:odgovor` (rešenje kolone), `K:odgovor` (konačno rešenje).
- Rešena kolona = broj neotvorenih polja u njoj + 2 poena. Konačno rešenje = 10 poena.
- Kraj: 5 pogrešnih pokušaja zaredom ili rešena cela asocijacija.

**Kraj igre (zadatak 8)**
- Server ispisuje poene posle svake igre i konačnu tabelu.
- Klijentima šalje ko je pobednik, a ko gubitnik.
- Nerešeno: pobeđuje onaj ko je više poena osvojio uz Kviska.

---

## 6. Vežbe koje koristimo

- **v6** – UDP utičnice (prijava)
- **v7** – TCP utičnice (`Listen`, `Accept`, `Connect`)
- **v8** – blokirajuće i neblokirajuće utičnice (`Blocking = false`)
- **v9** – `Socket.Select`, programsko pokretanje više klijenata (polling, zadatak 7)

---

## 7. Otvorena pitanja za asistenta

- U opštem opisu teme piše jednom „tri igre“, a jednom „četiri igre“ – verovatno greška, proveriti.
- Kome dati pristup GitHub repou (profesor ili asistent)?
