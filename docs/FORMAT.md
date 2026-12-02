# RWZ-Format – Layout-Notizen für den Neuaufbau

Dieses Dokument fasst zusammen, wie `RwzReader.Core` das RWZ-Format liest und schreibt.
**Grundlage:** Reverse-Engineering-Spezifikation von Hugh Bellamy (hughbe/OutlookRulesReader, MIT-Lizenz,
<https://github.com/hughbe/OutlookRulesReader/blob/main/spec/Rules.md>) sowie des Original-Codes
(`sourceCode/RulesObjects/`, CodePlex-Archiv) und empirischer Abgleich mit echten RWZ-Beispieldateien.
Nichts davon stammt aus offizieller Microsoft-Dokumentation – RWZ ist von Microsoft nicht spezifiziert;
Microsoft behandelt den Stream serverseitig als *client-specific and opaque* ([MS-OXORULE]).

## Container („Stream")

Gleiches Format in `.rwz`-Exportdateien und in der Eigenschaft `PidTagRwRulesStream` (proptag `0x68020102`)
der versteckten Nachricht mit der Message-Class `IPM.RuleOrganizer` im Posteingang.

```
Stream := RulesHeader  Rule[NumberOfRules]  RulesFooter
```

- **RulesHeader** (44 Byte = 0x2C, vom Code opak bewahrt): VersionStamp (`0x00124F80` = Outlook 2007,
  `0x00140000` = Outlook 2010 bis Microsoft 365), WriterVersion, diverse Flags, `ExtraDataSize` (u32),
  danach **NumberOfRules** als MFC-Count (u16, `0xFFFF` + u32 als Sonderform).
- **RulesFooter** (beobachtet: 20 Byte, opak bewahrt): letztes Vorlagenverzeichnis + Sync-Zeitpunkt.
  Der Parser der Originals toleriert Füße ≤ 24 Byte.

## Rule-Record (Generation G2, alle modernen Outlook-Versionen)

| Feld | Größe | Bedeutung |
|---|---|---|
| VersionStamp | 4 | Versionswort der einzelnen Regel; Strings UTF-16 ab Version ≥ 1000000, davor ANSI |
| NameLength + Name | 1 (+2 optional) + 2·n | Länge in UTF-16-Zeichen (Outlook begrenzt Namen auf 255); Extended Length `0xFF` → u16 |
| Enabled | 4 | `1` = aktiv, `0` = inaktiv (nicht 0 = aktiv behandeln) |
| RunError | 4 | nicht 0 → Regel ist beim letzten Client-Lauf fehlgeschlagen |
| ServerRule | 4 | `1` = Regel liegt zusätzlich auf dem Exchange-Server |
| Flags | 4 | von Outlook selbst erzeugte Regeln (Junk, Download Options) markieren sich hier |
| ServerRuleId | 4 | ID der Server-Kopie (nicht 0 genau wenn ServerRule = 1) |
| DataSize | 4 | Byteanzahl der Elementliste (NumberOfElements + alle Elemente); `0` = keine Elementliste |
| Elementliste | DataSize | `NumberOfElements` (u16) + Elemente |

## Elemente

```
Element := ObjectTag(2)  Identifier(4)  NumberOfParameters(4)  Parameter[NumberOfParameters]
```

- ObjectTag: `0xFFFF` = „new class" + Klassendeskriptor (`00 00 0C 00` + `CRuleElement`, 16 Byte),
  **genau einmal pro Stream vor dem ersten Element der ersten Regel**; alle weiteren Elemente: `0x8001`.
  → Beim Umsortieren wird der Deskriptor in den neuen ersten Regel-Record mit Elementen verschoben
  (wie im Originalcode; Outlook toleriert nach Spezifikation beide Positionen, wir folgen dem Original).
- Identifier-Bereiche: `0x0064`/`0x0190` zwingend (jede Regel beginnt damit), `0x00C8–0x012B` Bedingungen,
  `0x012C–0x018F` Aktionen, `0x01F4–0x0257` Ausnahmen.
- Parameter folgen der 4-Byte-`Reserved`-Konvention; Layout ist identifierabhängig (Strings length-prefixed,
  Entry-IDs über u32-Länge gezählt, Adresslisten als MAPI-`ADRLIST`).
  `RwzReader.Core` dekodiert die gängigen Parameter (Event, ItemType, Word, Category, Path, Size, Importance,
  Sensitivity, Defer, Folder, Address) für die **Anzeige**; bei unbekannten Layouts stoppt der Dekoder
  kontrolliert. Die Datenbytes werden **nie verändert** – der Writer gibt unbekannte Blöcke unverändert zurück.

## Konsistenzregeln im Writer

- `DataSize` wird beim Schreiben neu berechnet (Elementlänge inkl. ggf. Klassendeskriptor).
- Namenslänge ≤ 255 Zeichen, Elementliste ≤ 0x7FFFFFFF (realistisch ≤ 32 KB); Verletzungen = Ausnahme, kein Schreiben.
- Duplikate: `Flags`, `ServerRule`, `ServerRuleId`, `RunError` werden gemäß Outlook-Verhalten genullt
  („Copying a rule in the Rules Wizard clears all flags on the copy", „Importing a rules file clears ServerRuleId").
- Der RulesHeader (44 Byte) und der Footer werden byte-genau bewahrt; NumberOfRules wird nur bei
  strukturellen Änderungen neu geschrieben.
