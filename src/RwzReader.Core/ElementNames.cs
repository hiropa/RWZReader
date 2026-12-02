namespace RwzReader.Core;

public static class ElementNames
{
    public const uint ItemEachMessage = 0x0064;
    public const uint EventAfterArrival = 0x0190;

    private static readonly Dictionary<uint, (string Label, ElementGroup Group)> Known = new()
    {
        [0x0064] = ("für jede Nachricht", ElementGroup.Mandatory),
        [0x0190] = ("nach Eingang der Nachricht", ElementGroup.Mandatory),

        [0x00C8] = ("Mein Name im An-Feld", ElementGroup.Condition),
        [0x00C9] = ("nur an mich gesendet", ElementGroup.Condition),
        [0x00CA] = ("Mein Name nicht im An-Feld", ElementGroup.Condition),
        [0x00CB] = ("von Personen oder Gruppen", ElementGroup.Condition),
        [0x00CC] = ("gesendet an Personen oder Gruppen", ElementGroup.Condition),
        [0x00CD] = ("mit Wörtern im Betreff", ElementGroup.Condition),
        [0x00CE] = ("mit Wörtern im Text", ElementGroup.Condition),
        [0x00CF] = ("mit Wörtern im Betreff oder Text", ElementGroup.Condition),
        [0x00D0] = ("gekennzeichnet für Aktion", ElementGroup.Condition),
        [0x00D2] = ("Wichtigkeit", ElementGroup.Condition),
        [0x00D3] = ("Vertraulichkeit", ElementGroup.Condition),
        [0x00D4] = ("Mein Name im An-Feld und Besprechung", ElementGroup.Condition),
        [0x00D5] = ("Mein Name nicht im An-Feld und Besprechung", ElementGroup.Condition),
        [0x00D7] = ("zugewiesene Kategorie", ElementGroup.Condition),
        [0x00DA] = ("gesendet an Personen als Cc", ElementGroup.Condition),
        [0x00DB] = ("gesendet an Personen", ElementGroup.Condition),
        [0x00DC] = ("automatische Antwort", ElementGroup.Condition),
        [0x00DE] = ("mit Anhang", ElementGroup.Condition),
        [0x00DF] = ("ausgewählte Eigenschaften von Dokumenten/Formularen", ElementGroup.Condition),
        [0x00E0] = ("Größe in einem Bereich", ElementGroup.Condition),
        [0x00E1] = ("empfangen in einem Zeitraum", ElementGroup.Condition),
        [0x00E2] = ("Mein Name im Cc-Feld", ElementGroup.Condition),
        [0x00E3] = ("Mein Name im An- oder Cc-Feld", ElementGroup.Condition),
        [0x00E4] = ("verwendet das Formular", ElementGroup.Condition),
        [0x00E5] = ("mit Wörtern in der Empfängeradresse", ElementGroup.Condition),
        [0x00E6] = ("mit Wörtern in der Absenderadresse", ElementGroup.Condition),
        [0x00E8] = ("mit Wörtern im Nachrichtenkopf", ElementGroup.Condition),
        [0x00E9] = ("Absender auf meiner Liste „Ausnahmen“", ElementGroup.Condition),
        [0x00EA] = ("Junk-E-Mail (alte Form)", ElementGroup.Condition),
        [0x00EB] = ("verdächtige Junk-E-Mail oder von Junk-Absendern", ElementGroup.Condition),
        [0x00EC] = ("unangemessener Inhalt oder Absender", ElementGroup.Condition),
        [0x00ED] = ("Relevanz in einem Bereich", ElementGroup.Condition),
        [0x00EE] = ("über das angegebene Konto", ElementGroup.Condition),
        [0x00EF] = ("nur auf diesem Computer", ElementGroup.Condition),
        [0x00F0] = ("Absender im angegebenen Adressbuch", ElementGroup.Condition),
        [0x00F1] = ("Besprechungseinladung oder -update", ElementGroup.Condition),
        [0x00F3] = ("Warn-E-Mail", ElementGroup.Condition),
        [0x00F4] = ("InfoPath-Formulartyp", ElementGroup.Condition),
        [0x00F5] = ("von RSS-Feeds mit Text im Titel", ElementGroup.Condition),
        [0x00F6] = ("beliebige Kategorie zugewiesen", ElementGroup.Condition),
        [0x00F7] = ("von beliebigem RSS-Feed", ElementGroup.Condition),

        [0x012C] = ("in Ordner verschieben", ElementGroup.Action),
        [0x012D] = ("löschen", ElementGroup.Action),
        [0x012E] = ("weiterleiten an Personen", ElementGroup.Action),
        [0x012F] = ("mit Vorlage antworten", ElementGroup.Action),
        [0x0130] = ("im Infowarndialog anzeigen", ElementGroup.Action),
        [0x0131] = ("für Aktion in n Tagen kennzeichnen", ElementGroup.Action),
        [0x0132] = ("Nachrichtenkennzeichnung löschen", ElementGroup.Action),
        [0x0133] = ("Kategorie zuweisen", ElementGroup.Action),
        [0x0136] = ("Sound abspielen", ElementGroup.Action),
        [0x0137] = ("Wichtigkeit festlegen", ElementGroup.Action),
        [0x0138] = ("Vertraulichkeit festlegen", ElementGroup.Action),
        [0x0139] = ("Kopie in Ordner verschieben", ElementGroup.Action),
        [0x013A] = ("bei Lesen benachrichtigen", ElementGroup.Action),
        [0x013B] = ("bei Zustellung benachrichtigen", ElementGroup.Action),
        [0x013C] = ("Nachricht in Cc an Personen", ElementGroup.Action),
        [0x013E] = ("Zustellung um Minuten verzögern", ElementGroup.Action),
        [0x013F] = ("benutzerdefinierte Aktion", ElementGroup.Action),
        [0x0140] = ("(keine)", ElementGroup.Action),
        [0x0141] = ("(Net Folders)", ElementGroup.Action),
        [0x0142] = ("weitere Regeln verarbeiten stoppen", ElementGroup.Action),
        [0x0143] = ("Inhalt nicht auf Unangemessenheit prüfen", ElementGroup.Action),
        [0x0144] = ("Umleitung an Personen", ElementGroup.Action),
        [0x0145] = ("Relevanz erhöhen", ElementGroup.Action),
        [0x0146] = ("Serverantwort mit Nachricht", ElementGroup.Action),
        [0x0147] = ("als Anhang weiterleiten an Personen", ElementGroup.Action),
        [0x0148] = ("drucken", ElementGroup.Action),
        [0x0149] = ("Anwendung starten", ElementGroup.Action),
        [0x014A] = ("endgültig löschen", ElementGroup.Action),
        [0x014B] = ("Skript ausführen", ElementGroup.Action),
        [0x014C] = ("als gelesen markieren", ElementGroup.Action),
        [0x014D] = ("Serverantwort mit Nachricht", ElementGroup.Action),
        [0x014E] = (".NET-Benachrichtigung", ElementGroup.Action),
        [0x014F] = ("Desktopwarnung anzeigen", ElementGroup.Action),
        [0x0150] = ("farbige Kennzeichnung", ElementGroup.Action),
        [0x0151] = ("Nachverfolgung zu Zeitpunkt", ElementGroup.Action),
        [0x0152] = ("Kategorien der Nachricht löschen", ElementGroup.Action),
        [0x0153] = ("Aufbewahrungsrichtlinie anwenden", ElementGroup.Action),

        [0x01F4] = ("außer: Mein Name im An-Feld", ElementGroup.Exception),
        [0x01F5] = ("außer: nur an mich gesendet", ElementGroup.Exception),
        [0x01F6] = ("außer: Mein Name nicht im An-Feld", ElementGroup.Exception),
        [0x01F7] = ("außer: von Personen oder Gruppen", ElementGroup.Exception),
        [0x01F8] = ("außer: gesendet an Personen oder Gruppen", ElementGroup.Exception),
        [0x01F9] = ("außer: Wörter im Betreff", ElementGroup.Exception),
        [0x01FA] = ("außer: Wörter im Text", ElementGroup.Exception),
        [0x01FB] = ("außer: Wörter im Betreff oder Text", ElementGroup.Exception),
        [0x01FC] = ("außer: gekennzeichnet für Aktion", ElementGroup.Exception),
        [0x01FE] = ("außer: Wichtigkeit", ElementGroup.Exception),
        [0x01FF] = ("außer: Vertraulichkeit", ElementGroup.Exception),
        [0x0203] = ("außer: zugewiesene Kategorie", ElementGroup.Exception),
        [0x0208] = ("außer: automatische Antwort", ElementGroup.Exception),
        [0x020A] = ("außer: mit Anhang", ElementGroup.Exception),
        [0x020B] = ("außer: ausgewählte Dokument-/Formulareigenschaften", ElementGroup.Exception),
        [0x020C] = ("außer: Größe in einem Bereich", ElementGroup.Exception),
        [0x020D] = ("außer: empfangen in einem Zeitraum", ElementGroup.Exception),
        [0x020E] = ("außer: Mein Name im Cc-Feld", ElementGroup.Exception),
        [0x020F] = ("außer: Mein Name im An- oder Cc-Feld", ElementGroup.Exception),
        [0x0210] = ("außer: verwendet das Formular", ElementGroup.Exception),
        [0x0211] = ("außer: Wörter in der Empfängeradresse", ElementGroup.Exception),
        [0x0212] = ("außer: Wörter in der Absenderadresse", ElementGroup.Exception),
        [0x0213] = ("außer: Wörter im Nachrichtenkopf", ElementGroup.Exception),
        [0x0214] = ("außer: über das angegebene Konto", ElementGroup.Exception),
        [0x0215] = ("außer: Absender im angegebenen Adressbuch", ElementGroup.Exception),
        [0x0216] = ("außer: Besprechungseinladung oder -update", ElementGroup.Exception),
        [0x0218] = ("außer: InfoPath-Formulartyp", ElementGroup.Exception),
        [0x0219] = ("außer: RSS-Feeds mit Text im Titel", ElementGroup.Exception),
        [0x021A] = ("außer: beliebige Kategorie", ElementGroup.Exception),
        [0x021B] = ("außer: beliebiger RSS-Feed", ElementGroup.Exception),
    };

    public static bool TryGet(uint identifier, out string label, out ElementGroup group)
    {
        if (Known.TryGetValue(identifier, out var entry))
        {
            label = entry.Label;
            group = entry.Group;
            return true;
        }

        label = $"Element 0x{identifier:X4}";
        group = ElementGroup.Unknown;
        return false;
    }

    public static (string Label, ElementGroup Group) Get(uint identifier)
    {
        TryGet(identifier, out var label, out var group);
        return (label, group);
    }
}
