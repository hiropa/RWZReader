# RWZReader

**Outlook-Regeln organisieren: RWZ-Dateien lesen, umsortieren, sichern und zurückschreiben.**

RWZReader ist der moderne Neubau des gleichnamigen CodePlex-Tools (2013/2016, Matthew Seitz /
anachostic). Es öffnet RWZ-Regel-Exporte von klassischem Outlook, zeigt Bedingungen und Aktionen
(soweit dekodiert), sortiert Regeln per Drag & Drop oder Knopfdruck und schreibt sie als RWZ
oder direkt zurück nach Outlook – **immer erst mit automatischem Backup**.

---

# English

**Organize Outlook rules: read, reorder, back up and write RWZ files.**

RWZReader is a modern rebuild of the CodePlex project of the same name (2013/2016, Matthew Seitz /
anachostic). It opens RWZ rule exports from classic Outlook, shows conditions and actions (as far as
decoded), reorders rules via drag & drop or buttons and saves them as RWZ or directly back into
Outlook – **always with an automatic backup first**.

## Systemvoraussetzungen / System requirements

- Windows 10 oder 11 (x64; ARM64 mit x64-Emulation bzw. eigenem Build)
- .NET-Laufzeit: **self-contained-Build benötigt keine Installation**; framework-dependent-Build
  benötigt .NET 10 Desktop Runtime
- Outlook-Modus (direkter Zugriff): **klassisches Outlook** (Microsoft 365 Apps, Outlook
  2019/2021/2024). Das **neue Outlook for Windows unterstützt keine COM-Automatisierung** – dort
  läuft RWZReader automatisch im reinen RWZ-Dateimodus mit deutlicher Warnung.

## Quick Start (Deutsch)

1. Regeln in klassischem Outlook exportieren: *Datei → Regeln und Warnungen verwalten → Optionen →
   Regeln exportieren* (`.rwz`) – das ist zugleich Ihre Sicherung.
2. `RwzReader.exe` starten → **RWZ öffnen…**
3. Regeln per Drag & Drop oder ▲/▼ umsortieren; mehrere Regeln markieren und **Markierte sortieren**.
4. **Speichern unter…** und die Datei in Outlook wieder importieren.

Direktmodus: **Aus Outlook laden** liest den Regelstrom aus einem laufenden (klassischen) Outlook;
**Nach Outlook schreiben** ersetzt den Regelstand – vorher Bestätigung + automatisches Zeitstempel-Backup
unter `%LOCALAPPDATA%\RWZReader\Backups`.

### CLI

```
rwzreader list   <datei.rwz>                 Regeln auflisten
rwzreader sort   <datei.rwz> [-o out.rwz] [--by name|enabled|type] [--range a-b]
rwzreader export [-o backup.rwz]             Regeln aus Outlook exportieren
rwzreader import <datei.rwz> [--yes]         Regeln nach Outlook (mit Backup + Bestätigung)
```

### Outlook-Regeln sichern und wiederherstellen

- **Sichern:** `rwzreader export -o Backup-2026-12-02.rwz` (oder manuell über Outlook exportieren).
- **Wiederherstellen:** `rwzreader import Backup-2026-12-02.rwz` – vor dem Überschreiben wird ein
  weiteres Backup des aktuellen Standes erzeugt und Pfad angezeigt; mit `--yes` entfällt die Rückfrage.

## Build

```
dotnet build RwzReader.slnx -c Release
dotnet test  RwzReader.slnx -c Release
dotnet publish src/RwzReader.App/RwzReader.App.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

## Bekannte Einschränkungen / Known limitations

- Direkter Outlook-Zugriff nur mit **klassischem Outlook** (COM); New Outlook → Dateimodus-Fallback.
- Es wird der Standardspeicher (Standard-Postfach) gelesen (wie im Original). Bestehende zweite
  `IPM.RuleOrganizer.ClientRules`-Nachricht (Outlook 2019+/M365) wird erkannt und gemeldet, aber
  nicht getrennt bearbeitet.
- Bedingungen/Aktionen werden best-effort dekodiert (gängige Elementtypen); unbekannte Blöcke werden
  **unverändert durchgereicht** – keine Datenverluste, aber auch keine Anzeige für Unbekanntes.
- Aktivieren/Deaktivieren/Umbenennen/Duplizieren/Löschen basiert auf dem dokumentierten Rule-Header
  (Enabled-Feld, Spezialverhalten beim Kopieren). Einzelne Bedingungen/Aktionen **editieren** ist
  bewusst noch nicht implementiert.
- Namenslimit 255 Zeichen, Regelblock-Limit wie im Format; Import in Outlook unterliegt den
  Exchange-Regel-Quotas (serverseitig).

## Architektur

| Projekt | Zweck |
|---|---|
| `RwzReader.Core` | RWZ-Parser/-Writer, Regelmodell, Backup, Logging – ohne UI/Outlook-Bezug, getestet |
| `RwzReader.Outlook` | Outlook-COM via späte Bindung (kein PIA, x86/x64-neutral), New-Outlook-Erkennung |
| `RwzReader.App` | WPF (MVVM), PerMonitorV2-High-DPI, Dark Mode |
| `RwzReader.Cli` | `rwzreader list|sort|export|import` |
| `RwzReader.Core.Tests` | xUnit: Round-Trip-Tests (byte-identisch) auf synthetischen und echten RWZ-Dateien |

Formatdetails: [docs/FORMAT.md](docs/FORMAT.md), Analyse des Altbestands: [docs/ANALYSIS.md](docs/ANALYSIS.md).

## Lizenz & Attribution / License & attribution

Neubau unter der **Microsoft Public License (MS-PL)** – siehe [LICENSE](LICENSE).
Copyright (c) 2020 Matthew Seitz; CodePlex-Archiv Copyright (c) 2018 anachostic@700cb.net.
Die RWZ-Beispieldateien in `tests/RwzReader.Core.Tests/TestData/` stammen aus
[hughbe/OutlookRulesReader](https://github.com/hughbe/OutlookRulesReader) (MIT License,
Copyright (c) 2021 Hugh Bellamy); die Format-Spezifikation-Referenz liegt als Kopie in
[docs/RWZ-SPEC-NOTES.md](docs/RWZ-SPEC-NOTES.md).

Rebuilt under the Microsoft Public License (MS-PL) — see LICENSE. RWZ sample files are from
hughbe/OutlookRulesReader (MIT). Original project: https://github.com/seitzme/RWZReader
(CodePlex archive rwzreader.codeplex.com).
