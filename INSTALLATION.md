# Dataverse MCP installieren – in 5 Schritten

Textfassung der [Installationsanleitung.pdf](Installationsanleitung.pdf). Beide haben denselben Inhalt. Diese Datei kann Claude direkt lesen.

Mit diesem Werkzeug arbeitet Claude direkt in deiner Dataverse-Umgebung (Tabellen, Spalten, Formulare, Datensätze). Du musst nichts selbst installieren: Claude macht es für dich. Dauer: ca. 15 Minuten.

**Du brauchst:** einen Windows-Computer, ein Claude-Konto und eine **Test- oder Entwicklungsumgebung** (nie die Produktivumgebung), in der dein Benutzer die Rolle **System Customizer** oder **System Administrator** hat.

## 1. Projekt herunterladen

1. Öffne: https://github.com/davronbek-mavlonov-adesso/MCPDataverse
2. Klicke auf **Code** → **Download ZIP**.
3. Rechtsklick auf die ZIP-Datei → **Alle extrahieren**.
4. Verschiebe den Ordner an einen einfachen Ort, zum Beispiel `C:\Projekte\MCPDataverse` (nicht in OneDrive).

## 2. Visual Studio Code installieren

1. Lade es von https://code.visualstudio.com/download herunter (Windows, User Installer, 64 bit).
2. Starte die Datei, übernimm alle Vorgaben und starte **Visual Studio Code**.

## 3. Claude Code installieren und anmelden

1. Öffne https://marketplace.visualstudio.com/items?itemName=anthropic.claude-code und klicke auf **Install**. Oder in VS Code: Symbol **Erweiterungen** → **Claude Code** (Anthropic) suchen → **Installieren**.
2. Klicke auf das Claude-Symbol und **melde dich an** (Browserfenster).

## 4. Ordner öffnen

1. **Datei → Ordner öffnen…** und den Ordner aus Schritt 1 wählen.
2. Bei der Frage nach Vertrauen: **Ja, ich vertraue den Autoren**.

## 5. Claude alles einrichten lassen

Kopiere diesen Text in das Claude-Fenster und drücke **Enter**:

```
Richte bitte den Dataverse MCP-Server aus diesem Ordner für mich ein. Ich bin nicht technisch. Lies zuerst die Datei CLAUDE.md und halte dich daran. Erledige alles selbst und antworte auf Deutsch in einfachen, kurzen Sätzen.

Frag mich als Erstes im Chat nach der Adresse meiner Dataverse-Test- oder Entwicklungsumgebung (sie sieht aus wie https://name.crm4.dynamics.com) und warte auf meine Antwort. Mehr musst du mich nicht fragen, außer vor riskanten Dingen.

Dann: installiere .NET 8, falls es fehlt, baue das Projekt, trage den Server in die .mcp.json ein und sag mir einfach, wie es weitergeht (VS Code neu starten, mit /mcp den Server freigeben, im Browser anmelden). Wenn ich "neu gestartet" schreibe, teste die Verbindung nur lesend, ohne etwas zu ändern.
```

Claude fragt dich nach der Adresse deiner Umgebung. Schreib sie in den Chat. Es muss eine **Test- oder Entwicklungsumgebung** sein. Du findest die Adresse in Power Apps (https://make.powerapps.com) unter *Einstellungen → Sitzungsdetails → Instanz-URL*. Bestätige danach die Rückfragen von Claude.

## Danach: neu starten und anmelden

1. **VS Code ganz schließen** und wieder öffnen (denselben Ordner).
2. Tippe im Claude-Fenster `/mcp`, wähle `dataverse-schema` und **gib den Server frei**.
3. Schreib Claude: **„Neu gestartet.“** Ein Browserfenster öffnet sich. Melde dich mit deinem **adesso-Konto** an (Rolle System Customizer oder System Administrator nötig).
4. Claude macht einen **Verbindungstest, der nur liest** und nichts ändert: Er zeigt die Formulare der Tabelle „account“. Wenn das klappt, ist alles fertig.

Den Text aus Schritt 5 brauchst du nie wieder.

## Wichtige Regeln

- **Löschen:** Claude nennt vorher genau, was gelöscht wird, und wartet auf dein ausdrückliches „Ja“. Gelöschtes lässt sich nicht wiederherstellen.
- **Auswahlfelder:** Nenn die **Bezeichnung** (zum Beispiel Always, Conditional, Never), nicht die Zahl. Zahlen können pro Umgebung abweichen. Claude schaut sie selbst nach.
- **Verknüpfungsfelder (Lookup):** Felder wie „Kategorie“ zeigen auf vorhandene Einträge (zum Beispiel einen Betreff). Fehlt der Eintrag, fragt Claude dich, ob es ihn zuerst anlegen soll.
- **Testdaten:** Erfundene Einträge heißen „Test Kunde …“ und haben E-Mail-Adressen mit der Endung `.example`.
- **Deine Zugangsdatei:** `.mcp.json` enthält deinen Pfad und die Adresse deiner Umgebung. Nicht weitergeben. Sie ist absichtlich nicht im Repository.
- **Wenn der Server-Code geändert wird:** Server vorher mit `/mcp` ausschalten und danach wieder einschalten.

## Beispiel: deine erste Aufgabe

Ändere Tabellen und Namen passend zu deiner Umgebung und füge den Text in den Claude-Chat ein:

```
Arbeite im Dataverse-Projekt und halte dich an die CLAUDE.md. Antworte auf Deutsch in kurzen, einfachen Sätzen. Ich bin nicht technisch.

Ziel: Lege Test-Daten in meiner Entwicklungsumgebung an.

1. Test-Kunden: Lege 5 erfundene Kunden in der Tabelle "account" an. Der Name beginnt mit "Test Kunde". Jeder bekommt Telefon, E-Mail (Endung .example), Adresse und Webseite.

2. Klassen: Lege in der Tabelle ad_caseclassificationdescription 10 Klassen für E-Mails der Degussa AG an: je 3 für Gold, Silber und Bronze (Preisanfrage, Kauf/Bestellung, Reklamation oder Ankauf) und 1 für Niederlassungs-Öffnungszeiten.
   - ad_name: Klassenname
   - ad_categoryid: Betreff (Tabelle "subject"). Prüfe zuerst, welche es gibt. Fehlt einer, frage mich, ob du ihn neu anlegen sollst.
   - ad_shortdescription: ein kurzer Satz
   - ad_detaileddescription: ausführlich, mit mehreren Details
   - ad_keywords und ad_negativekeywords: passende Wörter, die Verwechslungen zwischen den Klassen vermeiden
   - ad_fewshotmodechoice: Never, Conditional oder Always. Ich nenne dir die Bezeichnung. Prüfe die Zahlen selbst mit describe_table.

3. Regeln: Schau dir die Tabelle mit describe_table an, bevor du schreibst. Frag mich bei Unklarheiten, bevor du anlegst. Lösche nichts ohne mein ausdrückliches "Ja", und nenne mir vorher genau, was gelöscht wird.

4. Am Ende: Zeige mir eine Tabelle mit allem, was du angelegt hast.
```

Tipp: Nenn Claude immer das Ziel, die Tabelle, die Spalten und die Regeln. Dann braucht Claude kaum Rückfragen.

## Wenn etwas nicht klappt

Kopiere die Fehlermeldung in den Claude-Chat und schreib: **„Was bedeutet das? Bitte behebe es.“** Claude kennt die üblichen Probleme (zum Beispiel „Connection closed“, fehlende Rechte, falsche Adresse).

## Hintergrund und Quellen

- Das Werkzeug wurde nach der Übung „Create Dataverse Schema MCP“ aus dem Frontier Consultancy Kit aufgebaut: https://github.com/JW-Sthlm/frontier-consultancy-kit/blob/main/aibs/dynamics/exercise/Create%20Dataverse%20Schema%20MCP.md
- Folien zum Gesamtbild: `docs/D365-Frontier-Application-Consultancy.pdf` (teilweise „Microsoft Partner Confidential“, nur intern verwenden).
