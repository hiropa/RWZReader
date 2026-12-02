# RWZReader – Analyse (Phase 1)

> Stand: 2026-12-02 · analysierter Commit: `c38bd55` (master, 9 Commits) · Autor dieser Analyse: Vibe Code
> Basis-Repository: <https://github.com/seitzme/RWZReader> (Archiv von <https://rwzreader.codeplex.com>, 2013/2016)

---

## 1. Projektüberblick

RWZReader ist ein kleines Windows-Desktop-Werkzeug zum **Umsortieren von Outlook-Regeln**. Outlook selbst
sortiert Regeln nur einzeln ("Nach-oben/Nach-unten"-Pfeile im Regel-Assistenten); bei vielen Regeln ist das
unbrauchbar. Der Workflow des Originals:

1. Regeln aus Outlook exportieren (klassisches Outlook: *Regeln verwalten → Optionen → Regeln exportieren* → `.rwz`),
2. RWZ-Datei öffnen **oder** Regeln direkt aus einem laufenden Outlook lesen,
3. Reihenfolge per Drag & Drop, Up/Down-Buttons oder alphabetischer Sortierung ändern,
4. Als RWZ speichern **oder** direkt zurück nach Outlook schreiben.

Herkunft: Ursprünglich 2013 unveröffentlicht auf CodePlex gepostet, 2016 stabilisiert, erste Alpha-Release 1.0.1.0
(Quelle: `wiki/docs/Home.html`). Seitdem im Wesentlichen unbearbeitet; die migrierten `issues/`- und
`discussions/`-JSON-Dateien sind **leer** (`issues/issues.json` = `[]`, `discussions/discussions.json` = `[]`) –
es existieren also keine dokumentierten offenen Fehler aus der CodePlex-Ära. Damit muss Fehlverhalten beim
Neuaufbau aus eigener Prüfung abgeleitet werden.

## 2. Projektstruktur

```
azure-pipelines.yml / azure-pipelines-1.yml   # identische Azure-DevOps-Pipelines (2×)
LICENSE                                        # MS-PL
README.md                                      # HTML-Überrest der CodePlex-Wiki-"Documentation"-Seite
sourceCode/
├── RWZReader.sln                              # VS 16.x Solution (Format 12.00)
├── RulesObjects/                              # Klassenbibliothek: RWZ-Parser/Writer + Regelmodell (VB.NET)
│   ├── RulesExportFile.vb                     # Datei-Container: Parse/GetBytes/Save, Reihenfolge, Sortierung
│   ├── RuleItem.vb                            # ein Regel-Record (Header, Name, Padding, Datenblock)
│   ├── BaseRuleData.vb                        # opaker Datenblock + Extraktion des ersten Kriteriums
│   ├── RuleCriteria.vb                        # Enum der Regelbedingungen (29 Werte, revers-entwickelt)
│   ├── RuleAction.vb                          # Enum der Regelaktionen (20 Werte, revers-entwickelt)
│   ├── Actions/AssignCategory.vb              # einzige halb dekodierte Aktion (Kategorienname)
│   └── Layout Notes.txt                       # handschriftliche Reverse-Engineering-Notizen zum Binärformat
├── RWZReader/                                 # WinForms-Hauptanwendung (VB.NET)
│   ├── frmMain.vb / .Designer.vb / .resx      # Hauptfenster: DataGridView, Buttons, Drag & Drop
│   ├── frmDetails.vb                          # Detailfenster – Parse() ist LEER (nie implementiert)
│   └── DataGridViewEnhancements.vb            # Reflection-Helfer für verschachtelte Databinding-Pfade
├── RulesObjects Unit Tests/                   # MSTest-Projekt mit nur Dummy-Test `TestTrue()`
└── RWZReader Unit Tests/                      # MSTest-Projekt mit nur Dummy-Test `TestTrue()`
wiki/ (CodePlex-Wiki-Migration), issues/, discussions/, license/
```

## 3. Architektur

Zwei- und nicht drei-Schichtig, UI und Logik getrennt, aber die Trennung ist dünn:

- **`RulesObjects`** (Klassenbibliothek, VB.NET, ohne UI-Referenzen): `RulesExportFile` erbt von
  `BindingList(Of RuleItem)` – d. h. das **Domänenmodell ist direkt an WinForms-Databinding gekoppelt**
  (`System.ComponentModel`), inklusive manuell gefeuerter `OnListChanged`-Events in den Sortier-/Verschiebe-Methoden.
- **`RWZReader`** (WinForms-EXE): `frmMain` hält Parsing, Outlook-COM-Zugriff, Drag-&-Drop-Logik und UI in einer
  Datei; `DataGridViewEnhancements` löst Databinding-Pfade per Reflection auf.
- **Outlook-Zugriff** liegt in der UI-Schicht (`frmMain`), nicht in der Bibliothek → nicht testbar, nicht wiederverwendbar.

Datenfluss: `RWZ-Bytes → RulesExportFile.Parse(bytes) → BindingList → DataGridView`; umgekehrt
`Grid → RulesExportFile.GetBytes() → Datei/Outlook-PropertyAccessor`.

## 4. Zielframework, Build-System, Projektformat

| Aspekt | Befund | Fundstelle |
|---|---|---|
| Sprache | VB.NET (`Option Strict On`) | alle `.vb` |
| Zielframework | **.NET Framework 4.0** (`v4.0`) | `RulesObjects.vbproj`, `RWZReader.vbproj` |
| Projektformat | Non-SDK-Style (`ToolsVersion="4.0"`, MSBuild 2003-Schema, GUIDs, `Scc*`-Source-Control-Leichen) | beide `.vbproj` |
| Solution | VS 16.x Solution-Format, 4 Projekte | `RWZReader.sln` |
| Testprojekte | SDK-Style mit **`netcoreapp3.1`** + MSTest 2.1.0 – verweisen auf .NET-Framework-4.0-Projekte (Mischbetrieb, `netcoreapp3.1` ist seit Ende 2022 abgelaufen) | beide Unit-Test-`.vbproj` |
| NuGet | Nur in Testprojekten (Microsoft.NET.Test.Sdk 16.5.0, MSTest 2.1.0, coverlet 1.2.0 – alles veraltet). Desktop-/Bibliotheksprojekte nutzen **keine** NuGet-Pakete, sondern Framework-Assemblys + COM-Referenzen. | `.vbproj` |
| CI | Zwei **identische** `azure-pipelines*.yml` (Windows-latest, NuGet + VSBuild + VSTest). Azure-Pipelines auf GitHub funktioniert nur mit Azure-DevOps-Anbindung und kann die COM-Referenzen ohne installiertes Office/PIA ohnehin nicht auflösen → **CI praktisch tot**. | `azure-pipelines*.yml` |

**Build-Fähigkeit heute:** Die Desktop-Projekte sind mit modernem `dotnet build` nicht baubar (non-SDK-Format,
.NET-Framework-4.0-Targeting-Pack, nicht eingebettete Office-PIA). Auf GitHub-Hosted-Windows-Agenten scheitert der
Build an der fehlenden `Microsoft.Office.Interop.Outlook`-PIA.

## 5. Abhängigkeiten und Referenzen (COM/PIA)

`RWZReader.vbproj` (COMReference-Block):

| Referenz | Typbibliothek | Version | `EmbedInteropTypes` | Auswirkung |
|---|---|---|---|---|
| `Microsoft.Office.Interop.Outlook` | `{00062FFF-…}` | **9.6** (= Outlook-14-Typelib, Outlook 2010) | **False** | Nicht eingebettet → auf jedem Zielgerät muss eine zur 9.6er-Signatur kompatible Outlook-PIA installiert sein. Versionssignatur bindet den Build an Outlook 2010; neuere Office-Versionen liefern neuere PIAs (9.7/9.8/9.9) – der Referenzauflösung gelingt das meist, ist aber genau das bekannte **PIA-Versionsbindungsproblem**. |
| `Microsoft.Office.Core` | `{2DF8D04C-…}` | 2.8 (Office 14) | True | eingebettet, unkritisch für den Build |
| `stdole` | `{00020430-…}` | 2.0 | True | eingebettet |

Der Code castet zudem hart auf `Outlook.ApplicationClass` (`frmMain.vb`, `cmdReadFromOutlook_Click` /
`cmdSaveToOutlook_Click`) – das erfordert den PIA-Typ zur Compilezeit und erzwingt die Versionssignatur.

## 6. RWZ-Format: wie es hier geparst und geschrieben wird

Der Parser ist ein **ByteArray-Round-Trip-Parser**: der Inhalt eines Regel-Datenblocks wird **nie dekodiert**,
sondern opak als `byte[]` durchgereicht; nur Name und das erste Kriterium werden extrahiert. Das ist der Grund,
warum die Sortierfunktion verlustfrei funktioniert – und auch die Begrenzung: Bearbeiten (Bedingungen/Aktionen)
ist nicht implementiert.

### 6.1 Container-Layout (nach `Layout Notes.txt` + `RulesExportFile.Parse`)

```
Offset  Größe  Inhalt
0x00    0x2C   Dateiheader (44 Byte; beginnt/endet laut Notes mit 3-Byte-Sequenz, pro Datei unterschiedlich)
0x2C    2      Anzahl der Regel-Records (Int16 LE, "x002c = # of entries in file")
danach         N × Regel-Record, jeweils gefolgt von 2 Byte Delimiter (0x00 0x00)
Ende           Trailer (Restbytes; parse-Lesebedingung: solange > 24 Byte übrig sind)
```

Regel-Record (`RuleItem.ToBytes`):

```
4 Byte    Record-Header (0x00–0x04 laut Notes, im Code 4 Byte gelesen)
1 Byte    NAMELEN (Länge des Namens in Zeichen → Namenslänge max. 255 Zeichen)
NAMELEN*2 Name als UTF-16LE
0x14 Byte Padding
2 Byte    Länge des Datenblocks (Int16 LE → Datenblock max. 32 KB)
LEN Byte  Datenblock (RulesData)
```

### 6.2 Sonderbehandlung „erste Regel"

`BaseRuleData.Parse`: Wenn Byte 4 und 5 des Datenblocks `0xFF 0xFF` sind, enthält die **erste** Regel in der Datei
einen zusätzlichen 16-Byte-Block: `00 00 0C 00 + "CRuleElement"` (11 ASCII-Zeichen + Nullterminator?), der bei
Offset 6 eingeschoben ist. Der Parser entfernt ihn und normalisiert die Flags; beim Schreiben wird er in
`ToBytes(isFirstRule:=True)` **für die Regel, die jetzt an Position 1 steht**, wieder eingefügt.

> **Ungeprüfte Annahme im Original:** Outlook akzeptiert es offenbar, dass der `CRuleElement`-Marker der
> (ursprünglich) ersten Regel beim Umsortieren auf eine andere Regel „wandert". Das Original funktioniert
> laut Wiki damit, aber es existiert keine Spezifikation, die das belegt. Der Neuaufbau muss dieses Verhalten
> 1:1 übernehmen und per Round-Trip-Test absichern.

### 6.3 Kodiertes Wissen (Enums, reversentwickelt, nicht aus Spezifikation)

- **Kriterien** (`RuleCriteria.CriteriaEnum`, 1 Byte an Datenblock-Offset `0x2A`): 29 bekannte Bedingungstypen,
  z. B. `0xC2` „Mein Name im An", `0xCB` „Von Personen", `0xCD` „Wörter im Betreff", `0xDE` „mit Anhang",
  `0xE1` „empfangen zwischen", `0xEE` „über bestimmtes Konto", `0xF7` „von RSS-Feed".
- **Aktionen** (`RuleAction.ActionEnum`, Aktionstyp-Byte): 20 bekannte Aktionen, z. B. `0x2C` „in Ordner
  verschieben", `0x2D` „löschen", `0x33` „Kategorie zuweisen", `0x42` „weitere Regeln verarbeiten stoppen",
  `0x49` „Anwendung starten", `0x4A` „endgültig löschen".
- **`AssignCategory`** ist die einzige teilweise dekodierte Aktion: 8-Byte-Header, dann 1-Byte-Länge + UTF-16LE
  Kategoriename. Sie wird im Code **nirgends verwendet** (toter Code – `frmDetails.Parse()` ist leer).
- Es gibt **keine** Dekodierung von Ausnahmen („except if"), Ordner-IDs (EntryIDs), Empfängern, Konten, Größen- oder
  Datumsbereichen. Der Doku-Wunsch im Wiki („reverse-engineering all the rule criteria (about 30) and rule actions
  (about 25)") wurde nie umgesetzt.

### 6.4 Encoding, Checksummen, Grenzwerte

- Namen: UTF-16LE, Länge als **ein Byte** (max. 255 Zeichen).
- `"CRuleElement"` wird mit **`Text.Encoding.Default`** kodiert (`BaseRuleData.FirstRuleData`) – in .NET Framework
  das ANSI-Codepage-abhängige Encoding. Bei reiner ASCII-Zeichenkette zufällig unkritisch, aber ein
  Lokalisierungs-Bug; im Neuaufbau fest als ASCII-Bytes kodieren.
- **Keine Checksummen-Prüfung**: Es wird weder die Länge im Header gegen die tatsächliche Anzahl geprüft noch eine
  Prüfsumme verifiziert (ob das RWZ-Format überhaupt eine Prüfsumme besitzt, ist im Original nicht belegt –
  nicht erfinden, nur belegen oder markieren).
- Parse-Fehlertoleranz: unvollständiger letzter Record wird per Rückspulen in `Trailer` verbannt; Reste < 24 Byte
  werden still als Trailer akzeptiert. Kein Diagnose-Reporting für korrumpierte Dateien.

## 7. Outlook-Zugriff

**Wichtig:** Das Original nutzt **nicht** `Application.Session.DefaultStore.GetRules()` (Rules-Objektmodell),
sondern einen deutlich riskanteren Weg (`frmMain.vb`):

```vb
instance = GetObject([Class]:="Outlook.Application")   ' nur laufende Instanz, startet Outlook NICHT
app = DirectCast(instance, Outlook.ApplicationClass)   ' PIA-Abhängigkeit (EmbedInteropTypes=False!)
fl = app.Session.GetDefaultFolder(olFolderInbox)
st = fl.GetStorage("IPM.RuleOrganizer", olIdentifyByMessageClass)
pa = st.PropertyAccessor
bytes = pa.GetProperty("http://schemas.microsoft.com/mapi/proptag/0x68020102")  ' lesen
pa.SetProperty("http://schemas.microsoft.com/mapi/proptag/0x68020102", f.GetBytes)
st.Save()                                              ' schreiben
```

Interpretation und Risiken dieses Weges:

- `0x68020102` ist das binäre Property auf der versteckten Regel-Nachricht (MessageClass `IPM.RuleOrganizer`) im
  Posteingangsordner – dort hält Outlook die RWZ-artigen Regelbytes für den Standardspeicher. Das ist **kein
  dokumentierter** Microsoft-Weg; der dokumentierte Weg wäre das Rules-Objektmodell (`Store.GetRules()` /
  `Rules.Save()`, semantisch in `[MS-OXORULE]` für serverseitige Regeln).
- **Kein Backup vor dem Schreiben.** `cmdSaveToOutlook_Click` überschreibt das Property sofort; ein zweiter
  Klick mit unsortierten/geänderten Daten zerstört die bisherige Reihenfolge dauerhaft (es gibt auch kein Undo).
- `GetObject` funktioniert nur, wenn Outlook **bereits läuft** („Outlook is not running,"-Dialog), und findet
  ausschließlich die Standardinstanz; mehrere Profile/Stores werden nicht unterschieden.
- Die harte `DirectCast`-Bindung an `ApplicationClass` + nicht eingebettete PIA (Abschnitt 5) macht den Build
 Office-versionabhängig. Da der Zugriff aus einem **externen Prozess** via COM-Automation läuft, ist das
  klassische 32/64-Bit-Mismatch-In-Proc-Problem hier entschärft (Out-of-Proc-COM marshallt zwischen x86-Outlook
  und x64-Client); verbleibendes Risiko ist die PIA-Signatur, nicht die Bitness.
- Nicht behandelt: mehrere Stores/Konten (nur Standard-Posteingang), serverseitige vs. clientseitige Regeln
  (keine Unterscheidung möglich), Exchange-Regelgrößenlimits, und ob das Property von Exchange/Microsoft 365
  übernommen oder beim nächsten Sync überschrieben wird.

## 8. UI

- WinForms, ein einziges Hauptformular mit `DataGridView` (Spalten über Databinding, verschachtelte Properties per
  Reflection aufgelöst) und sechs Buttons (Open/Save/Read from Outlook/Save to Outlook/Up/Down/Sort).
- **`frmDetails` ist ein Stub**: `Parse()` ist leer – Details zu Bedingungen/Aktionen einer Regel werden nicht
  angezeigt; angezeigt wird nur der Name und das erste Kriterium als Enum-Zahl bzw. String.
- Kein DPI-Awareness-Manifest-Hinweis im Projekt (WinForms-Standard von ~2014: nicht `PerMonitorV2`), kein Dark
  Mode, keine Lokalisierung, `MsgBox`-Rückmeldungen, leere `Catch`-Blöcke im DataGridView-Helfer.

## 9. Tests

Beide Unit-Test-Projekte enthalten ausschließlich `Sub TestTrue() ... Assert.IsTrue(True)`. Es existiert
**kein** einziger Inhalts-Test; auch keine Beispiel-RWZ-Dateien im Repo. Round-Trip-Verhalten ist daher
rein ungeprüft.

## 10. Lizenz & Attribution

- Lizenz: **Microsoft Public License (MS-PL)** –
  Copyright (c) 2020 Matthew Seitz; CodePlex-Archiv-Copyright (c) 2018 anachostic@700cb.net (`LICENSE`).
- MS-PL erlaubt Reproduktion, **Derivate** und Weitergabe (auch kommerziell); Pflichten:
  - alle Copyright-/Attribution-Hinweise erhalten (Abschnitt 3C),
  - bei Source-Vertrieb vollständige Kopie dieser Lizenz beilegen; bei Binärvertrieb unter einer
    MS-PL-konformen Lizenz ausliefern (3D),
  - keine Nutzung der Namen/Marken der Urheber (3A).
- **Konsequenz für den Neuaufbau:** Ein Rebuild unter MS-PL (oder kompatibel, z. B. MIT mit
  Notiz-Attribution) ist zulässig. Umsetzung: Original-`LICENSE` unverändert im Repo belassen (oder in
  `THIRD-PARTY-NOTICES` referenziert), Copyright-Zeilen für das neue Werk ergänzen, Hinweis auf
  Original-Repo und CodePlex-Herkunft in `README.md` (DE/EN) und `NOTICE`-Abschnitt aufnehmen. Es ist
  **keine** Entscheidung nötig, die den Weiterbau blockiert.

## 11. Veraltetes und Risiken (priorisiert)

| # | Fundstelle | Problem | Auswirkung | Lösungsvorschlag (Phase 2) |
|---|---|---|---|---|
| 1 | `RulesObjects.vbproj`, `RWZReader.vbproj` | .NET Framework **4.0** (EOL-Jan. 2022), non-SDK-`csproj`, VB.NET | Nicht mit modernem SDK bautbar; keine Analyzer/Nullable; VS-2026-kompatibel nur mühsam | Neuaufbau als SDK-style, `net10.0-windows` (aktuelle LTS, s. Abs. 12), C# oder VB? → **C#** (Ökosystem, Analyzer, Tests) |
| 2 | `RWZReader.vbproj` COMReference Outlook 9.6, `EmbedInteropTypes=False` | PIA-Versionssignatur bindet Build an Outlook-14-PIA; PIA muss auf jedem Zielgerät/Bauagenten vorhanden sein | Build bricht auf CI ohne Office; Versionssignatur-Konflikte mit Microsoft 365 Apps (neuere PIAs) | Outlook-Zugriff über **späte Bindung (`dynamic`/`Type.GetTypeFromProgID("Outlook.Application")`)** oder embedded Interop-Typen; kein PIA-Paketreferenz |
| 3 | `frmMain.vb` `GetObject`/`ApplicationClass`-Cast | Nur laufende Outlook-Instanz; harte Typbindung; keine Mehr-Store-Unterstützung | Abbrüche wenn Outlook zu ist; nur Standardstore | Outlook-Service-Klasse: `Marshal.GetActiveObject`-Fallback **und** Neustart per `Activator.CreateInstance`; Store-Auswahl; saubere Fehlermeldung wenn COM fehlt (New Outlook) |
| 4 | `frmMain.vb` `cmdSaveToOutlook_Click` | Schreiben in `0x68020102` ohne Backup, ohne Bestätigung, ohne Undo | **Datenverlust-Risiko** (Regelreihenfolge/Inhalt) | Automatischer RWZ-Export mit Zeitstempel vor jedem Schreibzugriff + explizite Bestätigung; RWZ vor Schreiben zur Verifikation zurücklesen |
| 5 | `frmMain.vb` Property-Pfad `IPM.RuleOrganizer`/`0x68020102` | Undokumentierter Speicherpfad; nur Standard-Posteingang; kein Mehr-Store | Funktion unklar bei mehreren Konten; kein Server-/Client-Regel-Unterschied erkennbar | Zusätzlich/alternativ dokumentierten Weg `Session.DefaultStore.GetRules()`/`Rules.Save()` evaluieren; Store-Auswahl im UI; Unterscheidung server-/clientseitig anzeigen, wo erkennbar |
| 6 | Neuer Outlook-Kontext (Umgebung) | **New Outlook for Windows unterstützt weder COM/VSTO noch RWZ-Import/Export** (s. Abs. 12) | Tool funktioniert dort gar nicht | Laufzeiterkennung + klarer Warn-Dialog + automatischer Fallback in reinen RWZ-Dateimodus |
| 7 | `BaseRuleData.vb` (`Encoding.Default`) | Codepage-abhängiges Encoding für festen ASCII-String | Latenter Lokalisierungs-Bug | Festes ASCII-Encoding; Unit-Test gegen Byte-Referenz |
| 8 | `RuleItem.ToBytes` | `Name.Length` als 1 Byte; Datenblocklänge als Int16 | Namen > 255 Zeichen/Blöcke > 32 KB korrumpieren Datei | Validierung beim Schreiben mit klaren Fehlermeldungen; Import-Validierung beim Lesen |
| 9 | `RulesExportFile.Parse` | Stille Toleranz (Rest < 24 Byte → Trailer), keine Diagnose, keine Prüfsumme | Korrumpierte Dateien werden "erfolgreich" geladen | Parse-Ergebnis mit Warnliste; unbekannte Blöcke unverändert durchreichen (bleibt erhalten), Diagnose-Log |
| 10 | `azure-pipelines.yml`, `azure-pipelines-1.yml` | Doppelte, tote Azure-Pipelines; Build scheitert an PIA/Framework-4.0 | Kein CI | GitHub Actions: `windows-latest`, `dotnet build/test`, Release-Job mit ZIP-Artefakt; Pipelines entfernen |
| 11 | Testprojekte (`netcoreapp3.1`, MSTest 2.1, Dummy-Tests) | Abgelaufene Runtime, kein echter Test | Keine Regressionssicherheit | xUnit auf `net10.0-windows`, synthetische RWZ-Beispieldateien (Generator), Round-Trip-Tests (binär identisch) |
| 12 | WinForms 2010er-Optik, kein HiDPI/Dark-Mode, `MsgBox` | Veraltetes Erscheinungsbild, Skalierungsfehler auf 4K/150 % | Benutzerfreundlichkeit | WPF mit `PerMonitorV2`-Manifest, High-DPI, Dark-Mode (Systemeinstellung + Umschalter) |
| 13 | `frmDetails.Parse()` leer; nur erstes Kriterium sichtbar | Kein Nutzwert der Detailansicht | Funktion fehlt gegenüber Wiki-Roadmap | Detailbereich mit Bedingungen/Aktionen (soweit dekodiert) + „unbekannter Block"-Anzeige; klare Grenze dekodierten Wissens |
| 14 | `issues/`, `discussions/` leer | Kein historischer Fehlerbestand | – | Fehler beim Neuaufbau selbst durch Tests/Analyse decken (keine Imaginär-Issues) |
| 15 | Kein Logging/keine Fehlerbehandlung | `MsgBox`/leere Catch-Blöcke | Diagnose unmöglich | Strukturiertes Datei-Logging (keine Mailinhalte, keine Empfänger loggen!) |
| 16 | `README.md` ist rohes CodePlex-HTML | Keine brauchbare Anleitung | Onboarding | Neues README (DE+EN), Quick Start, Voraussetzungen, Einschränkungen, Attribution |

## 12. Aktuelle Fakten (Web-Recherche, Stand 2026-12-02)

1. **New Outlook for Windows: kein COM/VSTO.** Microsoft dokumentiert: „VSTO and COM add-ins aren't supported in
   the new Outlook on Windows. However, these add-ins are still supported in the classic Outlook on Windows
   desktop client." (`learn.microsoft.com/en-us/office/dev/add-ins/outlook/one-outlook`,
   `.../office/dev/add-ins/outlook/outlook-add-ins-overview`). Daraus folgt: Ein COM-Automatisierungstool wie
   RWZReader funktioniert **nur** gegen klassisches Outlook; die App muss das erkennen und melden.
2. **RWZ-Import/Export nur im klassischen Outlook.** „This feature is only available for classic Outlook";
   New Outlook/Web haben weder Import noch Export (Microsoft Support: „Import or export a set of rules in
   classic Outlook"; Microsoft Q&A-Threads dazu, z. B.
   `learn.microsoft.com/en-us/answers/questions/6050109/...`). Migration in 3 Phasen (Opt-In → Opt-Out
   seit Q2/2026 → Cutover angestrebt 2028); klassisches Outlook wird laut Microsoft **„until at least 2029"**
   unterstützt (LTSC 2024: Support bis 2029-10-09). Fazit: Der Use-Case bleibt bis mind. 2029 gültig,
   mit klarem Ablaufhorizont.
3. **Serverseitige Regeln sind in `[MS-OXORULE]` spezifiziert** (E-Mail Rules Protocol, ROP-basiert;
   aktuell gepflegt auf `learn.microsoft.com/en-us/openspecs/exchange_server_protocols/ms-oxorule/...`),
   Regeln über EWS in `[MS-OXWSRULES]`. **Beide spezifizieren nicht das RWZ-Container-Dateiformat** – das
   ist von Microsoft undokumentiert und nur reversentwickelt. Wichtigster externer Referenz-Code:
   `github.com/hughbe/OutlookRulesReader` (detaillierte RWZ-Spezifikation inkl. Outlook-Version-Bezug,
   `spec/Rules.md`) – für Phase 2 als Vergleichsquelle heranziehen, nicht als Kopie (Lizenz prüfen).
4. **.NET-LTS-Stand (Dez. 2026):** .NET 8 (LTS) und .NET 9 (STS) haben den Support am 10.11.2026 beendet;
   aktuelle LTS ist **.NET 10** (Support bis 14.11.2028; Quelle: `dotnet.microsoft.com/platform/support/policy`,
   `endoflife.date/dotnet`, `learn.microsoft.com/en-us/dotnet/core/releases-and-support`). →
   Zielframework-Empfehlung: `net10.0-windows` (erfüllt „net8.0-windows oder neuer"; net8.0 wäre bereits EOL).
5. **Konsequenz für die Architektur:** Da COM-Automation nur gegen klassisches Outlook funktioniert und das
   New Outlook RWZ weder liest noch schreibt, ist der **RWZ-Dateimodus der primäre, dauerhaft stabile Pfad**
   und der Outlook-COM-Pfad der optionale Komfort-Pfad – genau die Trennung, die in Phase 2 vorgesehen ist.

## 13. Zielarchitektur (Vorschlag für Phase 2)

```
RWZReader.sln                          (SDK-style, Directory.Build.props: Nullable=enable, TreatWarningsAsErrors,
|                                       AnalysisLevel latest-all, Deterministic, LangVersion latest)
├── src/RwzReader.Core/                RWZ-Parser/Writer (Port der RulesObjects-Logik, byte-exakt),
|                                     RuleModel (Name, Kriterien[], Aktionen[], Ausnahmen als opake Blöcke),
|                                     Diagnostics (Parse-Warnungen), Backup-Erzeugung, kein UI/Outlook-Bezug
├── src/RwzReader.Outlook/             OutlookGateway via späte Bindung (dynamic / Type.GetTypeFromProgID),
|                                     kein PIA-Referenz, x86/x64-neutral, Store-Erkennung,
|                                     New-Outlook-/COM-Fehl-Erkennung + klare Fehlermeldungen
├── src/RwzReader.App/                 WPF (MVVM, CommunityToolkit.Mvvm), PerMonitorV2-HiDPI,
|                                     Dark-Mode (Systemeinstellung + Toggle), Drag&Drop + Up/Down + Sortieren,
|                                     Suche/Filter, Regeln aktivieren/deaktivieren/umbenennen/duplizieren/löschen,
|                                     Backup-vor-Schreiben-Dialog, Problemregeln-Panel
├── src/RwzReader.Cli/                 rwzreader list|sort|export (System.CommandLine), selbe Core-Bibliothek
├── tests/RwzReader.Core.Tests/        xUnit; synthetische RWZ-Dateien über Generator (keine echten Regeln),
|                                     Round-Trip: lesen → schreiben → binär identisch; Reihenfolge-/Sortier-Tests;
|                                     First-Rule-CRuleElement-Sonderfall; Encoding-Grenzzeichen; defekte Dateien
└── .github/workflows/build.yml        windows-latest: build + test; Release-Job: publish single-file
                                        (self-contained x64, framework-dependent-ZIP zusätzlich), ZIP-Anhang
```

Begründungen: `net10.0-windows` = aktuelle LTS; WPF statt WinForms wegen High-DPI/Dark-Mode/Automatisierbarkeit;
späte Bindung statt PIA beseitigt Fundstelle #2/#3; Core bleibt byte-opak für unbekannte Blöcke (kein Datenverlust).

## 14. Offene Punkte / Annahmen

- **Annahme A (belegt durch Code, nicht durch Spezifikation):** Der `0xFF 0xFF`-`CRuleElement`-Marker wandert mit
  der ersten Regel mit; Outlook akzeptiert das (Original tut genau das). Muss im Neuaufbau unverändert übernommen
  und per Round-Trip-Test geschützt werden.
- **Annahme B:** Das RWZ-Format besitzt keine bekannte Prüfsumme im hier dekodierten Bereich; Header/Trailer werden
  unverändert kopiert. Es wird **kein** Formatdetail erfunden; alles Weitere nur durch Reverse-Engineering echter
  Exportdateien oder Abgleich mit `hughbe/OutlookRulesReader`.
- **Offen (nicht blockierend):** Ob neben dem `IPM.RuleOrganizer`/`0x68020102`-Pfad in Phase 2 zusätzlich der
  dokumentierte `Store.GetRules()`/`Rules.Save()`-Weg implementiert wird (empfohlen, aber größerer Aufwand, da
  das Rules-Objektmodell ein anderes Objektmodell als RWZ-Records ist).
- **Offen (Umgebung):** Auf ARM64 ist klassisches Outlook nur x86-emuliert; x64-/ARM64-Build der App ist
  unproblematisch (COM out-of-proc), aber Getestet werden kann das nur auf ARM64-Geräten.
