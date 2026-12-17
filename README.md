# Licence Notifier

Windows tray aplikacija koja obaveštava o licencama kojima **danas ističe važnost**.
Repo sadrži i mali **mock API** koji simulira `GET /api/notifications/licence` da sve može da se razvija i testira bez pravog servera.

> Deo timskog zadatka (YuTeam). Ovaj repo pokriva **samo aplikaciju Licence** i njen mock endpoint; MiniBiz i ZK aplikacije rade kolege u svojim delovima.

---

## Zahtevi → kako su rešeni

| Zahtev | Kako je urađeno |
|---|---|
| Rad u Windows system tray-u | `NotifyIcon` u `Tray/TrayApplicationContext.cs`, bez glavnog prozora |
| Periodična provera licenci koje danas ističu | Polling loop na `IntervalSeconds` (podešavanje), poziva `/api/notifications/licence` |
| Prikaz trenutnog broja licenci | Broj u tray ikonici + „Broj licenci: N“ u meniju |
| Obaveštenje o novim stavkama | Balloon notifikacija samo za nove `itemIds` (ne za isti skup svaki put) |
| Otvaranje stranice Licence | Klik na notifikaciju (ili meni/double-click) otvara `targetUrl` u browseru |
| Obrada promene datuma preko noći | `DateRolloverWatcher`: prva provera novog dana je tiha (reset baseline-a) |
| Obrada nedostupnosti servera | Status „Server nedostupan“, siva ikonica sa `!`, bez lažnih notifikacija, prethodno stanje se čuva |
| Podešavanje intervala i URL-a | WPF prozor „Podešavanja...“, čuva se u `%AppData%\LicenceNotifier\settings.json`, primenjuje se odmah |
| Osvežavanje / provera po zahtevu | Meni „Osveži sada“ |
| Automatski start sa Windows-om | Checkbox u Podešavanjima → `HKCU\...\Run` (ne traži admin prava) |
| Pauza provera | Meni „Pauziraj provere“ / „Nastavi provere“ (ikona siva `II`, status „Provere pauzirane“) |
| Test notifikacije | Meni „Test notifikacije“ odmah prikaže probni toast |
| Sledeća provera | Meni „Sledeća provera: HH:mm:ss“ |
| Boje ikonice | 0 = zelena, 1-10 = plava, >10 = crvena; greška siva `!`; pauza siva `II` |
| Lokalni log | `%AppData%\LicenceNotifier\logs\licence-notifier.log` + meni „Otvori log“ |
| Utišaj notifikacije | Meni „Utišaj notifikacije“ → 15 min / 30 min / 1 / 2 / 4 / 8 sati + „Prilagođeno...“ (minuta ili sati) + Uključi (bez toastova, broj se ažurira) |
| Jutarnji pregled (opciono) | Checkbox u Podešavanjima; najviše jednom dnevno posle 08:00: „Danas ističe licenci: N.“ |

---

## Struktura

```
Notifier.sln
├─ src/
│  ├─ Notifier.Licence/            # Windows tray aplikacija (WPF + NotifyIcon)
│  │  ├─ Program.cs                # ulaz, single-instance mutex, pokretanje tray loop-a
│  │  ├─ Models/
│  │  │  ├─ NotificationPayload.cs # JSON model: count, itemIds, targetUrl
│  │  │  └─ PollResult.cs          # rezultat jedne provere (Ok / ServerUnavailable / Error)
│  │  ├─ Api/
│  │  │  ├─ NotificationApiClient.cs
│  │  │  └─ NotificationApiException.cs
│  │  ├─ Logic/
│  │  │  ├─ ChangeDetector.cs      # HashSet diff nad itemIds; baseline; Reset()
│  │  │  └─ DateRolloverWatcher.cs # detekcija prelaska na novi dan
│  │  ├─ Logging/
│  │  │  └─ AppLog.cs              # lokalni log (rotacija na 1 MB)
│  │  ├─ Settings/
│  │  │  ├─ AppSettings.cs
│  │  │  ├─ SettingsStore.cs       # load/save JSON + validacija
│  │  │  └─ AutoStartManager.cs    # HKCU Run key za start sa Windows-om
│  │  └─ Tray/
│  │     ├─ TrayApplicationContext.cs  # polling loop, meni, notifikacije, status
│  │     ├─ TrayIconFactory.cs         # crta ikonicu (boje po broju, !, II)
│  │     ├─ SettingsWindow.cs          # WPF prozor za URL, interval, auto-start, jutarnji pregled
│  │     └─ MuteDialog.cs              # WPF dijalog za prilagođeno utišavanje
│  └─ Notifier.MockApi/            # mock server (ASP.NET Core minimal API)
│     ├─ Program.cs                # endpointi + dev rute
│     ├─ LicenceState.cs           # thread-safe stanje u memoriji
│     └─ Properties/launchSettings.json
├─ Directory.Build.props
└─ README.md
```

---

## Kako radi (tok)

1. **Start**: `Program.Main` uzima mutex (sprečava duplo pokretanje), učitava podešavanja i pravi tray ikonicu (u početku neutralna `•`).
2. **Polling loop** (`TrayApplicationContext.PollingLoopAsync`): odmah radi prvu proveru, pa čeka `IntervalSeconds`, pa ponovo. Kad se sačuvaju nova podešavanja, čekanje se prekida (`_delayCts.Cancel()`), pa nova provera kreće odmah.
3. **Provera** (`RefreshAsync`): prvo `DateRolloverWatcher`: ako je novi dan, `ChangeDetector.Reset()`. Zatim `NotificationApiClient` radi `GET {BaseUrl}/api/notifications/licence`.
4. **Detekcija novih stavki** (`ChangeDetector`):
   - prva provera = **baseline** → ništa se ne prijavljuje;
   - svaka sledeća: `newIds = currentIds − previousIds` (HashSet diff);
   - zato radi i scenario `3 → 3` (npr. `#301` otišao, `#302` došao → javlja se `#302`), a iste stavke se ne ponavljaju.
5. **Notifikacija**: ako ima novih ID-jeva, `NotifyIcon.ShowBalloonTip` prikazuje „Novih licenci kojima danas ističe važnost: N (ukupno M).“. Klik (`BalloonTipClicked`) otvara `targetUrl` preko `Process.Start`.
6. **Prelazak datuma**: u ponoć se kriterijum „danas ističe“ promeni, pa bi običan diff prijavio lažne „nove“ stavke. Zato prva provera novog dana samo postavi novi baseline bez notifikacije; sve što stvarno dođe kasnije tokom dana se normalno javlja.
7. **Server nedostupan / greška**: `HttpRequestException`, timeout, `5xx`/`408`/`429` → `ServerUnavailable`; `4xx` i neispravan JSON → `Error`. U oba slučaja: nema notifikacije, ne briše se prethodni skup, meni pokazuje status, ikonica je siva sa `!`; kad se server vrati, detekcija nastavlja od poslednjeg uspešnog stanja.
8. **Podešavanja**: URL, interval (5-86400 s) i auto-start. Čuvaju se u `%AppData%\LicenceNotifier\settings.json`; interval i URL nisu deo odgovora servera.
9. **Pouzdanost i optimizacije**: odgovor je ograničen na 1 MB i validira se (`count < 0`, previše ID-jeva, `count > 0` bez `itemIds`); tray ikonica se ponovo crta samo kad se broj/stanje promeni; posle sleep/resume i vraćanja mreže provera ide odmah; kad je server nedostupan interval se backoff-uje (2×, 4×, 8×) uz ±10% jitter; *Izlaz* sačeka polling loop uz timeout; rezultat za stari URL se ignoriše ako se URL promenio u toku provere.
10. **Auto-start**: checkbox „Pokreni automatski sa Windows-om“ upisuje/briše vrednost `LicenceNotifier` u `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (putanja do `LicenceNotifier.exe`).
11. **Pauza i utišavanje**: *Pauziraj provere* zaustavlja automatski polling (ručno *Osveži sada* i dalje radi); *Utišaj notifikacije* (15/30 min, 1/2/4/8 sati ili *Prilagođeno...* sa unosom minuta/sati, do 7 dana) samo preskače toastove (i jutarnji pregled), a provere, broj i ikonica rade normalno.
12. **Jutarnji pregled**: ako je uključen, najviše jednom dnevno na prvoj uspešnoj proveri posle 08:00 prikaže „Danas ističe licenci: N.“; ako ta provera već ima novih stavki, ide normalna notifikacija umesto pregleda.
13. **Log i boje ikonice**: svaka provera se upisuje u lokalni log (status, count, new, error); ikonica menja boju po broju (zelena 0, plava 1-10, crvena >10), a siva `!`/`II` za grešku/pauzu.

---

## API ugovor (Licence)

```
GET /api/notifications/licence
```

```json
{
  "count": 3,
  "itemIds": [301, 302, 303],
  "targetUrl": "https://example.com/licence"
}
```

| Polje | Namena |
|---|---|
| `count` | trenutni broj licenci koje ističu danas |
| `itemIds` | identifikatori pojedinačnih licenci |
| `targetUrl` | stranica koja se otvara klikom |

Kriterijum „danas ističe“ računa server (mock vraća zadati skup); aplikacija veruje podacima i prati šta je novo po `itemIds`.

---

## Mock API: dev rute

Mock podrazumevano vraća `itemIds: [301]`, `targetUrl: https://example.com/licence`.
Dev rute (nisu deo ugovora) služe za simulaciju:

```powershell
# trenutno stanje
Invoke-RestMethod http://localhost:5170/dev/licence/state

# scenario 3 -> 3: #301 zamenjen sa #302
Invoke-RestMethod -Method Post "http://localhost:5170/dev/licence/replace?remove=301&add=302"

# ručno postavljanje skupa i targetUrl
Invoke-RestMethod -Method Post http://localhost:5170/dev/licence/set `
  -ContentType "application/json" `
  -Body '{"itemIds":[301,302,303],"targetUrl":"https://example.com/licence"}'

# simulacija nedostupnog servera (endpoint vraća 503)
Invoke-RestMethod -Method Post "http://localhost:5170/dev/licence/availability?available=false"
Invoke-RestMethod -Method Post "http://localhost:5170/dev/licence/availability?available=true"

# reset na početno stanje
Invoke-RestMethod -Method Post http://localhost:5170/dev/reset
```

---

## Pokretanje

Preduslov: Windows + .NET 8 SDK (radi i sa novijim SDK-om uz .NET 8 runtime).

```powershell
# 1) mock server (mora da radi)
dotnet run --project src/Notifier.MockApi

# 2) aplikacija (novi terminal)
dotnet run --project src/Notifier.Licence
```

Ili direktno izgrađen `.exe` (bez konzole):

```
src\Notifier.Licence\bin\Debug\net8.0-windows\LicenceNotifier.exe
```

Build:

```powershell
dotnet build Notifier.sln
```

---

## Ručno testiranje

1. Pokreni mock i aplikaciju → u tray-u (strelica pored sata) pojavi se plava ikonica sa `1`, meni kaže „Broj licenci: 1“.
2. **Nova stavka, isti broj:** `POST /dev/licence/replace?remove=301&add=302` → sačekaj proveru ili *Osveži sada* → toast „Novih licenci… 1 (ukupno 1)“. Klik otvara `targetUrl`. Ponovi *Osveži sada* → nema nove notifikacije.
3. **Dodavanje:** `POST /dev/licence/set` sa `[302,303]` → toast za 1 novu, broj u tray-u postaje 2.
4. **Podešavanja:** meni → *Podešavanja...*; probaj nevalidan URL/interval (mora da odbije), pa promeni interval na 10 i URL na `http://localhost:5999` → ikonica siva sa `!`, „Server nedostupan“; vrati URL na `http://localhost:5170` → oporavak.
5. **Server down:** `POST /dev/licence/availability?available=false` → „Server nedostupan“ bez lažnih notifikacija; `?available=true` → nastavlja.
6. **Promena datuma:** ne treba čekati ponoć: logika je u `DateRolloverWatcher` + `ChangeDetector.Reset()` (prva provera novog dana je tiha). Za pravi test ostavi aplikaciju preko noći ili privremeno pomeri sistemski datum.
7. **Perzistencija:** *Izlaz* pa ponovo pokreni → podešavanja su zapamćena.
8. **Auto-start:** *Podešavanja...* → štikliraj „Pokreni automatski sa Windows-om“ → u Registry Editoru (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`) pojavi se `LicenceNotifier` = `"C:\...\LicenceNotifier.exe"`; isključi → nestane.
9. **Pauza / test / sledeća provera:** u meniju uključi *Pauziraj provere* → ikonica postaje siva `II`, „Sledeća provera: pauzirano“; *Test notifikacije* odmah prikaže toast; *Nastavi provere* odmah radi proveru.
10. **Utišavanje:** *Utišaj notifikacije → 30 minuta* (ili *Prilagođeno...* → npr. 2 sata) → u meniju piše „Notifikacije utišane do HH:mm“; novi ID ne pravi toast, ali broj/ikona se ažuriraju; *Uključi notifikacije* vraća toastove.
11. **Boje ikonice:** sa mock-om postavi 0 stavki (`/dev/licence/set` sa `{"itemIds":[]}`) → zelena; 1-10 → plava; 11+ → crvena.
12. **Jutarnji pregled:** uključi checkbox u Podešavanjima, sačekaj proveru posle 08:00 (ili pomeri sistemski sat) → toast „Danas ističe licenci: N.“ jednom dnevno.
13. **Log:** meni → *Otvori log* → `%AppData%\LicenceNotifier\logs\licence-notifier.log` sadrži linije tipa `OK count=1 new=0`.

---

## GitHub / tim

- `src/Notifier.Licence/` i `src/Notifier.MockApi/` su ovaj (Dušanov) deo.
- MiniBiz i ZK kolege dodaju kao svoje projekte; ugovor iz mejla za njih je isti, sa svojim endpointima (`/api/notifications/minibiz`, `/api/notifications/zk`).
- `.github/CODEOWNERS` za sada pokriva samo foldere u ovom repou.
