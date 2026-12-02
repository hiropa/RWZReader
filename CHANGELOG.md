# Changelog

## 2.0.0-alpha.1 (2026-12-02)

Kompletter Neuaufbau des CodePlex-Projekts RWZReader (2013/2016).

### Neu / New
- .NET 10 (LTS), SDK-Style-Projekte, Nullable, Deterministic Build
- Architektur: RwzReader.Core (Parser/Writer, testbar), RwzReader.Outlook (COM via späte Bindung,
  kein PIA), RwzReader.App (WPF, High-DPI, Dark Mode), RwzReader.Cli
- RWZ-Parser nach Reverse-Engineering-Spezifikation: Rule-Header mit Enabled/RunError/ServerRule/
  Flags/ServerRuleId, Elementliste opak; Klassendeskriptor-Handling wie im Original
- Regeln aktivieren/deaktivieren, umbenennen, duplizieren, löschen
- Suche/Filter, Detailbereich mit dekodierten Bedingungen/Aktionen + Hex-Vorschau
- Problemregeln: doppelte Namen, RunError, inkonsistente Serverkennzeichnung, leere Regeln
- Automatisches Zeitstempel-Backup vor jedem Schreibzugriff auf Outlook
- New-Outlook-/COM-Erkennung mit Fallback auf RWZ-Dateimodus
- CLI: list | sort | export | import
- xUnit-Tests inkl. byte-identischem Round-Trip gegen echte RWZ-Beispieldateien
- GitHub Actions (Build/Test/Release-ZIPs), Azure-Pipelines entfernt
- README (DE/EN), Formatdokumentation (docs/FORMAT.md), Analyse des Altbestands (docs/ANALYSIS.md)
