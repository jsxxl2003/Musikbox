# Projektakte – Musikbox-Werkstatt Studio v0.65

Stand: 29.11.2026. Grundlage: vom Nutzer erneut hochgeladene `MW-mp3gain(1).zip` (428628290 Byte), Programm-DLL SHA256 `13c8c4723c9c14cb9b4378ce6fe15b49b2b7e3151ecf0465b2332d7ca246cf1b`. Das Archiv enthaelt keine C#-Quellen. Vollstaendige Quellbasis: `jsxxl2003/Musikbox`, `main`, Commit `41c75aafa38e7b58b076cae423a288ddd1531cd3`. Keine Neuentwicklung; bestehende Programmfunktionen und Anthrazit-Lila-Gestaltung erhalten.

## Auftrag und Umsetzung

- Album-Interpret und CD-Nummer: Datenmodell, Projektspeicherung, Dateilesen und -schreiben, anschliessendes Pruefen, Mehrfachbearbeitung, rechte Feldauswahl, Tag-Editor, Tabellenspalten, Platzhalter und Suche integriert. CD-Nummern unterstuetzen Nummer/Gesamtzahl sowie Leeren. Die sieben bisherigen Startfelder bleiben unveraendert; die beiden neuen Felder sind ueber das vereinbarte Kontextmenue und im Tag-Editor erreichbar.
- Video-Audio-Import verwendet beim Oeffnen den aktiven Bibliotheksordner als Speicherort, wenn dieser physisch zugeordnet werden kann. Die vorhandene Speicherortauswahl bleibt verfuegbar. Fertige Dateien werden zur bestehenden Bibliothek hinzugefuegt, nicht als ersetzender Ordnerimport eingelesen. Keine Dubletten; Player und vorhandene Titel bleiben erhalten.
- Aus Dateien eingelesene Album-Tags gelten als Originalwerte, auch wenn leer. Import/Sortierung darf diese nicht durch Ordnerthemen ersetzen. Das Ordnerfeld bezeichnet den wirklichen Dateisystemordner, nicht die fuer den Musikbox-Export nummerierte Projektgruppe.
- Windows-Build, bestehende Regressionen und zusaetzliche v0.65-Pruefungen ueber GitHub Actions. Anwendung, Werkzeuge, vollstaendige Quellen und Bericht gemeinsam als kurzes Paket `MW-065`.

Vorherige Entscheidungen und historische Nachweise: `PROJEKTAKTE-v0.64.md`. Ziel-PC-/Hardwarepruefungen bleiben von automatisierten Runnerpruefungen getrennt.
