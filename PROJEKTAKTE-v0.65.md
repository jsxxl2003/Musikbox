# Projektakte – Musikbox-Werkstatt Studio v0.65

Stand: 29.11.2026. Grundlage: vom Nutzer erneut hochgeladene `MW-mp3gain(1).zip` (428628290 Byte), Programm-DLL SHA256 `13c8c4723c9c14cb9b4378ce6fe15b49b2b7e3151ecf0465b2332d7ca246cf1b`. Das Archiv enthaelt keine C#-Quellen. Vollstaendige Quellbasis: `jsxxl2003/Musikbox`, `main`, Commit `41c75aafa38e7b58b076cae423a288ddd1531cd3`. Keine Neuentwicklung; bestehende Programmfunktionen und Anthrazit-Lila-Gestaltung erhalten.

## Auftrag und Umsetzung

- Album-Interpret und CD-Nummer: Datenmodell, Projektspeicherung, Dateilesen und -schreiben, anschliessendes Pruefen, Mehrfachbearbeitung, rechte Feldauswahl, Tag-Editor, Tabellenspalten, Platzhalter und Suche integriert. CD-Nummern unterstuetzen Nummer/Gesamtzahl sowie Leeren. Die sieben bisherigen Startfelder bleiben unveraendert; die beiden neuen Felder sind ueber das vereinbarte Kontextmenue und im Tag-Editor erreichbar.
- Video-Audio-Import verwendet beim Oeffnen den aktiven Bibliotheksordner als Speicherort, wenn dieser physisch zugeordnet werden kann. Die vorhandene Speicherortauswahl bleibt verfuegbar. Fertige Dateien werden zur bestehenden Bibliothek hinzugefuegt, nicht als ersetzender Ordnerimport eingelesen. Keine Dubletten; Player und vorhandene Titel bleiben erhalten.
- Aus Dateien eingelesene Album-Tags gelten als Originalwerte, auch wenn leer. Import/Sortierung darf diese nicht durch Ordnerthemen ersetzen. Das Ordnerfeld bezeichnet den wirklichen Dateisystemordner, nicht die fuer den Musikbox-Export nummerierte Projektgruppe.
- Windows-Build, bestehende Regressionen und zusaetzliche v0.65-Pruefungen ueber GitHub Actions. Anwendung, Werkzeuge, vollstaendige Quellen und Bericht gemeinsam als kurzes Paket `MW-065`.

Vorherige Entscheidungen und historische Nachweise: `PROJEKTAKTE-v0.64.md`. Ziel-PC-/Hardwarepruefungen bleiben von automatisierten Runnerpruefungen getrennt.

## Nachkorrektur v0.65.1 – Richtungsabhaengige Tag-Ansichten

Aktuelle Nutzervorgabe ersetzt die fruehere feste Sieben-Felder-Startansicht: Tag → Dateiname startet mit Interpret und Titel; Dateiname → Tag mit Interpret, Titel, Album, Album Interpret, CD-Nummer, Genre, Track und Jahr. Jede Richtung speichert ihr eigenes Muster; eigene gespeicherte Aenderungen gehen den Standards vor. Die letzte Richtung und bei Dateiname → Dateiname auch das Eingabemuster werden gespeichert. Speichern der Einstellungen funktioniert auch ohne ausgewaehlte Titel. Der Button heisst „Tags auswählen“. Die Beschriftung „Album Interpret“ hat einen ausdruecklichen Zeilenumbruch zwischen den beiden ganzen Woertern. Windows-QS prueft Umschalten, Speichern, erneutes Oeffnen und die Beschriftungen; die Dateipruefungen pruefen die unabhaengigen gespeicherten Muster. Der zugehoerige Actions-Lauf und Logs liefern den Ausfuehrungsstatus.

## Nachkorrektur v0.65.2 – Metadaten nach Download und Umbenennen

Eine Aktualisierung der rechten Metadatenleiste uebernimmt jetzt ausstehende Eingaben der vorherigen Auswahl, bevor sie die Felder neu befuellt. Aufgeschobene Auswahlereignisse werden waehrend Dateivorgaengen nicht verarbeitet. Beim ausdruecklichen Speichern eines umbenannten Dateinamens werden vorgemerkte Tag-Aenderungen mitgeschrieben und durch erneutes Oeffnen der Datei bestaetigt. Die rechte Speichertaste erhaelt anschliessend die Titelauswahl und aktualisiert gegebenenfalls das Playercover.

Windows-QS prueft einen vollstaendigen Ablauf mit einer frisch angelegten MP3 ohne Interpret: zur Bibliothek hinzufuegen, Datei umbenennen, Interpret/Titel rechts eingeben, dazwischen Listenaktualisierungen ausloesen, echte Speichertaste betaetigen, MP3 separat erneut oeffnen und den TPE1-Frame sowie Album/Genre pruefen. Danach wird die Datei erneut in die Anwendung eingelesen. Eine Windows-Explorer-Abnahme auf Jens PC wird dadurch nicht behauptet. Ausfuehrungsstatus: zugehoeriger Actions-Lauf und aktuelle QS-Protokolle.

## Nachkorrektur v0.65.3 – Dateiname ist noch kein MP3-Tag

Nutzertest: Der angezeigte Interpret war aus dem Dateinamen abgeleitet. Ohne Texteingabe entstanden keine Aenderungsflags; der erste Speicherklick schrieb deshalb nichts. Nach Speichern nur des Titels entfiel die bisherige Dateinamen-Ableitung und der wirkliche, leere Interpret wurde sichtbar.

Ein ausdruecklicher Speicherklick schreibt nun auch angezeigte Interpret-/Titelwerte, wenn die entsprechenden wirklichen Datei-Tags leer sind. Bereits vorhandene nichtleere Tags werden ohne ausdrueckliche Aenderung nicht ueberschrieben. Ausdrueckliches Leeren bleibt moeglich. Der Tag-Leser unterscheidet rohe Datei-Tags von der Anzeige-Ableitung; auch Ruecknahmeaktionen erhalten damit die wirklichen Vorwerte.

Windows-QS prueft MP3s mit Dateinamen „Vada Hollis - Better in the Rearview …“ und leeren Interpret-/Titel-Tags: Speichern ohne Neueingabe, danach nur Titel kuerzen und erneut speichern; zusaetzlich nur Titel kuerzen ohne ersten Speicherklick. Alle Tags werden durch separates Oeffnen der MP3 kontrolliert. Der vorherige Test mit neu eingegebenem Interpreten deckte diesen Fall nicht ab. Eine persoenliche Windows-Explorer-Abnahme bleibt davon getrennt.

## Nachkorrektur v0.65.4 – Kopierte Browser-Cover einfuegen

Im Cover-Suchfenster koennen kopierte Bilder per Rechtsklick „Bild einfügen“ auf Vorschau/Ergebnisflaeche sowie per Strg+V ausserhalb der Textfelder eingefuegt werden. Standard-Bildformate und Browser-PNG-Daten werden verarbeitet. Das Bild erscheint als Vorschau; erst „Cover übernehmen“ bestaetigt die Auswahl, Abbruch uebernimmt nichts. Reiner Text wird nicht als Bild verarbeitet. Windows-QS prueft echte Windows-Zwischenablage, Vorschau, Bestaetigung, Abbruch und PNG-Daten.

Weitere Nutzermeldung: Eine Originaldatei war nach dem Ziehen zur Shazam-Erkennung nicht mehr am bisherigen Ort. Quellcodepruefung: Der bestehende ausgehende Dateidrag verwendet ausschliesslich Copy, nie Move, und hat keinen Loesch-/Verschiebepfad. Eine automatische Pruefung sichert diese Effektvorgabe ab. Das gemeldete reale Verschwinden ist damit nicht reproduziert oder als behoben bezeichnet; Quellfenster und konkreter Browser/Erkennungsdienst sind noch zu klaeren.

Abschluss der Shazam-Nutzermeldung am 29.11.2026: Jen hat eine andere Loesung fuer die Titel-/Interpretensuche ueber Shazam gefunden und den Punkt ausdruecklich als geklaert geschlossen. Keine weiteren Drag-and-drop-Aenderungen beauftragt. Der ausgelieferte Programmstand bleibt unveraendert.

## Nachkorrektur v0.65.5 – Auswahl vorhandener Metadatenwerte

Album, Album Interpret und Genre behalten ihre frei bearbeitbaren Textfelder und erhalten einen Auswahlpfeil im bestehenden Feld. Die dunkle Auswahlliste bietet alphabetisch geordnete, nichtleere Werte aus der gesamten geladenen Bibliothek ohne Dopplungen an. Alt+Pfeil abwaerts/F4 oeffnet die Auswahl ebenfalls. Oeffnen oder Abbrechen allein aendert keine Daten; die bewusste Auswahl markiert das betreffende Feld zur Speicherung. Neue freie Eingaben bleiben moeglich und werden nach dem Speichern ebenfalls angeboten.

Die Auswahllisten funktionieren fuer eine einzelne oder mehrere markierte Dateien. Beim Speichern wird die Mehrfachauswahl erhalten. Windows-QS prueft echte Auswahllisten mit vorhandenen Werten, mehrere unterschiedliche Titel, Schreiben der Auswahl in die Original-MP3s, unveraenderte nicht markierte Dateien und einen neuen frei eingegebenen Genre-Wert.

## Nachkorrektur v0.65.7 – Mehrfachauswahl je Richtung

Tag → Dateiname: Bei mehreren markierten Titeln sind gemeinsame Metadaten-Eingaben gesperrt. Speichern im rechten Bereich benennt die markierten Dateien mit dem gewaehlten Muster anhand ihrer jeweils eigenen Tags um. Einzelne Titel bleiben bearbeitbar. Der vorhandene Umbenennungsweg in der Werkzeugleiste verwendet ebenfalls die eigenen Tags je Datei.

Dateiname → Tag: Gemeinsame Eingaben und Auswahllisten fuer mehrere Titel bleiben erhalten, einschliesslich Album Interpret „Various Artists“ und Genre. Der Richtungswechsel uebernimmt ausstehende Eingaben noch in der bisherigen Richtung. Bestehende Rueckgaengig-Sicherungen bleiben aktiv; die Vorgaengerversion wird nicht geloescht.

Windows-QS erweitert: zwei verschiedene Interpreten/Titel umbenennen, echte MP3-Tags erneut lesen, unmarkierte Datei und Mehrfachauswahl erhalten, zurueckschalten und Various Artists/Genre gemeinsam speichern. Ausfuehrungsstatus steht im zugehoerigen Actions-Lauf; lokal ist keine .NET-/Windows-Laufzeit vorhanden.

## Nachkorrektur v0.65.8 – Dateiname bearbeiten und Ansicht erhalten

Ausgangsstand: vollstaendig unter Windows gepruefte v0.65.7, GitHub-Commit 1f668d5aa6e4e5542e016a00568938e16d49ebab. Dateiname ist in der Titeltabelle direkt per Doppelklick oder F2 bearbeitbar. Bestaetigen benennt nur diese Datei um und aktualisiert Dateiname und Pfad; Original-Tags und Audiodaten werden nicht umgeschrieben. Fehlende Dateiendung wird ergaenzt, abweichende Dateiendung, ungueltiger Name und vorhandene Zieldatei werden abgefangen. Escape verwirft die Eingabe. Bestehende Datei-Ruecknahme wird weiterverwendet.

Horizontaler Bildlauf bleibt bei Links-/Rechtsklick, Sortierung und nach der Dateiumbenennung erhalten. Aktive Zelle bleibt in der angeklickten Spalte statt auf die erste Spalte zu springen. Eine verschobene Dateiname-Spalte behaelt ihren DisplayIndex. Richtungsabhaengige Mehrfachbearbeitung aus v0.65.7 bleibt bestehen.

Windows-QS prueft echte Mausnachrichten fuer Sortieren/Zeilenauswahl/Rechtsklick, beide Sortierrichtungen, direkten Dateinamen-Edit, Bytegleichheit der umbenannten MP3, Pfadaktualisierung, Kollisionsschutz, Escape/Cancel und erhaltenen Bildlauf. Ausfuehrungsstatus: zugehoeriger Actions-Lauf und QS-Protokolle; lokale Umgebung ohne Windows/.NET.

## Nachkorrektur v0.65.9 – Dateiname ohne Endung markieren

Beim Start der Dateinamenbearbeitung wird nur der Name vor der letzten Dateiendung markiert. Die Endung (z. B. .mp3) bleibt im Eingabefeld unmarkiert erhalten. Die einmalige Korrektur nach der WinForms-Editorinitialisierung ist an die konkrete Bearbeitung gebunden; andere Spalten und spaetere Eingaben bleiben unbeeinflusst. Windows-QS prueft die tatsaechliche Auswahl nach Doppelklick und erneutem Bearbeitungsstart sowie das Ersetzen der Auswahl mit erhaltener .mp3-Endung. Grundlage: gepruefte v0.65.8, GitHub eec6bed0521cb5e63a364341f15b5184ae73116b.

## Nachkorrektur v0.65.10 – Klare Trennung der Speicherbuttons

Letzte ausdrueckliche Nutzervorgabe ersetzt die zwischenzeitlich gewuenschte Vereinheitlichung und die fruehere Richtungskonvertierung beim rechten Speichern. Oben „Änderungen speichern“ speichert ausschliesslich Tag-Einstellungen/Muster. Keine Datei-Tags und keine Dateinamen werden dadurch geschrieben, auch wenn Titel markiert oder Metadaten bearbeitet sind. Eine blosse Feldvalidierung speichert die Muster nicht mehr.

Rechts „Speichern“ ist der endgueltige Dateispeicher fuer bearbeitete Metadaten und Dateinamen. Tabellen- und rechte Eingaben werden in die Originaldateien geschrieben, separat erneut gelesen und verifiziert. Es gibt dabei keine automatische Rueckuebernahme aus dem Dateinamen und keine automatische Dateinamenbildung aus dem Muster. Ein gekuerzter Titel wird deshalb nicht durch den alten Dateinamen ueberschrieben. Jede Datei behaelt ihre eigenen Eingaben; gemeinsame bewusst gesetzte Metadaten bleiben moeglich. Dateinamen-Eingaben bleiben bis zum rechten Speichern vorgemerkt und werden zusammen mit den Tags geschrieben. .mp3-Markierung und horizontaler Bildlauf bleiben erhalten.

Windows-QS bildet Goldie Boone/Grace Callwen/Mackenzie Carpenter mit altem Video-Zusatz in echten MP3-Tags nach. Geprueft werden beide Richtungsansichten, oberer Button mit aktiven Entwuerfen ohne Dateiaenderung, rechtes endgueltiges Speichern, exakter Inhalt per separatem TagLib-Dateilesen, erhaltene Interpreten/Album/Genre/Jahr/Track/Kommentar, erhaltene sinnvolle Titelklammern und das gemeinsame Bestaetigen eines Dateinamen-Entwurfs ohne Titelueberschreibung. Ausfuehrungsstatus: zugehoeriger Actions-Lauf. Grundlage: v0.65.9, Commit 33f4c82fd846dda441173b7169129434a949d9d0.

## Nachkorrektur v0.65.11 – Dateiname zu Tag ohne Neueingabe

Nutzertest v0.65.10: Alle Dateien markiert, Dateinamen bereits richtig, rechte Eingabefelder leer wegen gemischter Werte, keine Aenderungsflags. Rechtes Speichern erkannte deshalb keine zu schreibenden Metadaten. Korrektur: In Richtung Dateiname → Tag uebernimmt der rechte endgueltige Speichervorgang Interpret/Titel aus jedem eigenen Dateinamen, auch ohne Neueingabe. Die Feldliste fuer sichtbare Metadaten verlangt keine Album-/Genre-/Jahresangaben im Dateinamen. Nur Titel als Feldauswahl uebernimmt den Titel ohne Interpretenpraefix. Sonstige benutzerdefinierte Eingabemuster werden weiterhin ausgewertet.

Ausdruecklich bearbeitete Tabellen-/Seitenwerte haben Vorrang vor abgeleiteten Werten. Album, Album Interpret, Genre, Jahr und Track bleiben unveraendert, soweit nicht bewusst bearbeitet oder durch ein explizites Eingabemuster gesetzt. Oben werden weiterhin nur Einstellungen gespeichert; erst rechts werden Musikdateien geschrieben und durch separates erneutes Lesen verifiziert. Dateinamenentwuerfe, .mp3-Markierung und Bildlauf bleiben erhalten.

Windows-QS bildet jetzt zusaetzlich genau den gemeldeten Fall ab: mehrere unterschiedliche Dateien mit sauberen Dateinamen, schmutzigen echten Tags und keinerlei Aenderungsflags; oberer Button ohne Dateiaenderung, anschliessend rechter Button mit korrigierten Standard-Titel-/Interpreten-Tags. Keine manuelle Titelkorrektur vor diesem Regressionstest. Ausfuehrungsstatus steht im zugehoerigen Actions-Lauf. Basis v0.65.10, GitHub 72c682c68b68b400be86f837d649d61552891910.

## Nachkorrektur v0.65.12 – Dateiname ohne Dateiendung

Vom Nutzer bestaetigte v0.65.11 als Grundlage. Die Dateiname-Spalte zeigt und bearbeitet ausschliesslich den Namen ohne die letzte Dateiendung. Die wirkliche Dateiendung wird intern aus der Originaldatei beibehalten und beim endgueltigen rechten Speichern automatisch angehaengt. Punkte innerhalb des Namens bleiben erlaubt. Ein eingefuegter kompletter Dateiname mit derselben Endung wird ohne doppelte Endung verarbeitet; die Endung verschwindet auch dann aus der Anzeige. Pfad und Dateisystem behalten den vollstaendigen Dateinamen. Dateiname → Tag verwendet weiterhin die wirklichen vollstaendigen Pfade.

Vorhandene Windows-QS prueft endungslose Anzeige aller Zeilen, endungslosen Editor, vollstaendige Namensmarkierung, Umbenennen mit einem Punkt im Namen, erhaltene .mp3-Datei und Daten, Kollisionsschutz sowie endgueltiges Speichern und Dateiname-zu-Tag-Regression. Ausfuehrungsstatus: zugehoeriger Actions-Lauf.

## Zusaetzlicher Auftrag v0.65.12 – Spaltenanordnung dauerhaft erhalten

Sichtbarkeit, DisplayIndex und Breite der Titellistenspalten werden automatisch gespeichert und beim Neustart nach der Standardkonfiguration geladen. Ursache des bisherigen Verlusts: TagColumns.Standard lief nach LoadStudioColumns und ueberschrieb die gespeicherte Auswahl/Reihenfolge erneut. Initialisierungsereignisse duerfen noch keine gespeicherte Anordnung ueberschreiben.

Die normale Anwendung schreibt die Spalteneinstellungen sowohl portabel in Daten/Spalten-Studio.tsv als auch benutzerbezogen unter LocalApplicationData/Musikbox-Werkstatt. Die neueste gueltige gespeicherte Anordnung gilt; dadurch uebernehmen neue Versionsordner die persoenliche Auswahl desselben Windows-Benutzers. Bekannte alte TSV-Dateien werden weiter gelesen. Defekte Zeilen werden uebersprungen, neue Spalten bleiben bei vorhandener persoenlicher Auswahl zunaechst ausgeblendet. Ausdruecklich benannte Fensterlayouts haben ihre eigenen Spalteneinstellungen.

Windows-QS prueft automatische Speicherung, Schliessen und echtes neues Hauptfenster mit nur Dateiname/Interpret/Titel in geaenderter Reihenfolge und eigenen Breiten, Uebernahme in einen frischen Versionsordner, zusaetzliche neue Spalte und Rueckgriff auf gueltige Einstellungen bei beschaedigter lokaler Datei. Dieser Auftrag wird zusammen mit der endungslosen Dateinamenanzeige in v0.65.12 ausgeliefert.

## Nachkorrektur v0.65.13 – MP3Gain sichtbar verarbeiten

Ursache der fehlenden Rueckmeldung: Der vorhandene Fortschrittsbalken wurde weder dem Modul hinzugefuegt noch eingeblendet. Trackverarbeitung meldete erst nach Gruppen von bis zu 32 Dateien Fortschritt. Jetzt werden Trackanalyse, Track-Gain und Undo je Datei verarbeitet; Albumverarbeitung behaelt die gemeinsame Albumgruppe. Sichtbarer Gesamtbalken, Dateizaehler, aktueller Titel/Aktion und Laufzeit sind ab Start vorhanden. Echte Prozentmeldungen der Engine werden aus stdout/stderr einschliesslich Wagenruecklauf live gelesen; solange die Engine noch nichts ausgibt, aktualisiert eine Lebensmeldung die Laufzeit. Kein erfundener Dateifortschritt. stdin wird geschlossen, damit der unsichtbare Prozess nicht auf Eingabe wartet. Doppelstarts sind gesperrt; Abbrechen bleibt bedienbar. Abschluss, Abbruch und Fehler bleiben im Modul sichtbar. Eine gegebenenfalls laufende ausgewaehlte Datei wird fuer Schreibaktionen im Player freigegeben und danach fortgesetzt.

Neue Windows-Pruefung mit dem tatsaechlich ausgelieferten mp3gain.exe und durch FFmpeg erzeugten MP3-Testtoenen: 47 Dateien mit sichtbarem Zwischenfortschritt, Bytegleichheit nach Analyse, Abbruch, Werkzeugfehler, Track-Gain bei 97 dB, echte Pegelaenderung per Nachmessung, Undo des gemessenen Pegels und gemeinsame Albumverarbeitung. Keine persoenlichen Musikdateien werden als Testdaten verwendet. Ausfuehrungsstatus: zugehoeriger Actions-Lauf und GainProgress13-Protokoll. Grundlage v0.65.12, GitHub 7329b449ba3acb055ea19f861aaea2a0af2710f6.

## Nachkorrektur v0.65.14 – CopyTrans oeffnet den Arbeitsordner

Der USB-Export verwendet die tatsaechlichen Quellordner der aktuellen Titelauswahl. Ohne markierte Titel werden die Titel der aktuell angezeigten Arbeitsliste verwendet, nicht ein alter Standard-Musikordner. Ordner werden direkt ueber Windows ShellExecute geoeffnet; die fehlerhaften Backslash-Anfuehrungszeichen in den bisherigen explorer.exe-Argumenten entfallen. Dadurch wird der vorhandene Musikordner direkt adressiert, auch bei Leerzeichen und Sonderzeichen. Bei mehreren Quellordnern werden diese jeweils einmal geoeffnet; die fruehere Fuenf-Ordner-Begrenzung mit manueller Nachsuche entfaellt. Der Dialog zeigt die konkreten Pfade. Die Export-Schaltflaeche heisst passend zum vorhandenen Weg „iPhone (CopyTrans)“. Die bestehende CopyTrans-Startsuche bleibt erhalten.

Die bisherige Windows-/Datei-/MP3Gain-Pruefkette wird erneut ausgefuehrt. Die reale CopyTrans-Installation und iPhone-Verbindung auf Jens PC sind hier nicht verfuegbar und damit nicht als End-to-End-abgenommen bezeichnet. Basis v0.65.13, GitHub fd36d9c3decf9aaf706e8fbb354493dc91fdb35a.

Weiter offener separater Wunsch: Favoritenstern in der Werkstatt mit Uebernahme als echter Apple-Music-Favorit fuer eigene, mit CopyTrans uebertragene MP3s. CopyTrans dokumentiert Wertungen; eine verifizierte Uebertragung des Apple-Favoritenstatus ist bislang nicht belegt. Nicht als implementiert oder automatisch kompatibel darstellen.

## Apple-Favoriten – separater Leseversuch 0.1 (29.11.2026)

Basis bleibt v0.65.14 (GitHub 84589f7134b66a2b73ca6461155fd834fe20bc92). Nutzer hat vier/fuenf eigene MP3-Titel auf dem iPhone neu favorisiert. Favoriten sollen ausschliesslich in der Werkstatt bearbeitet werden und als echte Apple-Music-Favoriten erscheinen; CopyTrans bleibt nur Transport. Keine Gleichsetzung mit 1–5-Sterne-Wertungen.

Separates Windows-x64-Diagnoseprogramm unter Diagnostics/AppleFavorites, eigener Actions-Workflow apple-favorites.yml. Liest per bestehender Apple-USB-Verbindung ausschliesslich MediaLibrary.sqlitedb und gegebenenfalls WAL, zwei identische Lesevorgaenge und lokale SQLite-Konsistenzpruefung. Kein Schreibzugriff auf iPhone-Dateien, kein Favoritenwechsel. Keine Integration in die Haupt-App, keine neue Studio-Version. Zeitlimit und Abbruch beenden den separaten Leseprozess.

Ergebnis-ZIP enthaelt Schema, ausgewaehlte Musikidentitaeten und benannte Statuskandidaten, keine Rohdatenbank/MP3s; keine automatische Uebertragung. Zweite Messung vergleicht den letzten erfolgreichen Stand desselben Geraets. Lesbarkeit auf aktuellem iOS, Interpretation der Kandidaten und insbesondere Schreibbarkeit echter Apple-Favoriten bleiben bis zum Geraeteversuch offen. Automatisierte Windows-Pruefung: SQLite/WAL, gezielte Statusaenderung, Wertung bleibt getrennt, Geraetetrennung, JSON-Roundtrip, ZIP-Ausschluss Rohdatenbank, Laden der echten nativen USB-Bibliotheken ohne iPhone.

## Apple-Favoriten – Geraetebericht und Schreibvorpruefung 0.2

Zwei Nutzerberichte vom 29.11.2026 bestaetigen stabilen USB-Lesezugriff auf 507 Titel. Nach manueller Sternentfernung wechselten Wildfire Heart, 4x4xU und Hell on High Heels in item_stats und item_state von liked_state 2 auf 1. Cowboy Up und Road Less Traveled blieben 2. Damit fuer diese Bibliothek empirisch zugeordnet: 2 favorisiert, 1 ausdruecklich entfernt. 0 ist unberuehrter/neutraler Zustand; keine pauschale Gleichsetzung mit 1 ohne weiteren Befund. Rohberichte und persoenliche Titeldaten werden nicht ins Repository aufgenommen.

Diagnose 0.2 prueft Schreiben/Zuruecklesen/Entfernen ausschliesslich an einer frischen GUID-Testdatei im Medien-Datenbankordner. Fest codierte Pfadpruefung schliesst die aktive Datenbank als Schreibziel aus. Lokale Testtransaktion setzt bei einem neutralen Titel der PC-Kopie liked_state auf 2 und prueft automatische Spiegelung in item_state; Transaktion wird immer zurueckgenommen. Bericht erfasst jetzt Trigger, Indizes und Datenbankmodus, um iOS-eigene Funktionsabhaengigkeiten zu erkennen. Keine aktive Datenbank wird ersetzt; Schreibbarkeit einer Testdatei ist nicht gleichbedeutend mit sicherer Favoritenaktualisierung.

Aktuelle technische Untersuchung: AirTraffic-Synchronisationsprotokoll wird als Alternative zur direkten Datenbankersetzung geprueft (Primaerquellen fbiba/rustunes und Lumid-Off/AirCard-Windows). Favoritenfeld-Akzeptanz bei Track-Updates ist dort nicht bestaetigt; Metadaten-Sessions koennen laut Receiver-Untersuchung zaehlerbezogene Nebenwirkungen haben. Deshalb noch kein ungesicherter Sync-Versuch gegen die komplette persoenliche Bibliothek. Endziel bleibt echte Apple-Favoritenbearbeitung aus der Werkstatt, CopyTrans nur Transport.

## Apple-Favoriten – kontrollierter ATC-Einzeltitelversuch 0.3

Nutzerbericht 0.2 bestaetigt separate Dateischreibprobe und lokale Transaktion mit Trigger-Spiegelung bei Wildfire Heart, SQLite WAL, Datenbankversion 2410000. Sichere aktive Datenbankersetzung ist damit nicht bewiesen.

0.3 verwendet stattdessen den Synchronisationsdienst com.apple.atc: eng begrenzter Delta-Versuch fuer Amber Phoenix / Wildfire Heart, bestehende Prefs-Bibliotheksidentitaet, persistierter und frisch verglichener Media-Anchor, kein Reset, keine Track-Inserts/-Deletes. Signatur-/Framing-/Identity-Regeln unabhaengig aus MIT-Protokollnachweis fbiba/rustunes Commit 70f7da82c0dc6c457d24e104a37ebae380c2e697 umgesetzt. Media-only-Anforderung und Favoriten-Akzeptanz sind gegen Jens iPhone noch unbestaetigt; ein Dienstabschluss allein ist kein Erfolg.

Vorher-Sicherung lokal, Zuruecklesen nach jedem begonnenen Sync-Versuch, Vergleich saemtlicher Datenbanktabellen ausser erwarteten Revision-/Sync-Property-Aenderungen und genau den Favoritenfeldern des Testtitels. Alle anderen Titel, Tags, Bewertungen, Zaehler, Playlists muessen gleich bleiben. Zur Vermeidung der dokumentierten Zaehler-Nebenwirkung kein Start, wenn irgendein recent-play/skip-Zaehler ungleich 0 ist. Kein vollstaendiger Datenbankupload. Buttons setzen/entfernen nur den einen bezeichneten Teststern. Neue Windows-QS prueft vier unabhaengige Signaturvektoren, native Binaer-Plists, Identity, Operationen, Nachkontrolle und Sperre bei offenen Wiedergabezaehlern. Geraeteannahme und Anzeige im erneut geoeffneten Apple Music bleiben offen.

## Favoritentest 0.4 – ausdrueckliche Freigabe temporaerer Sync-Zaehler

Jens 0.3-Bericht vom 22:33 zeigt keinen ATC-Versuch: vorab wegen vorhandener play_count_recent/skip_count_recent gestoppt. Stern fehlte deshalb erwartungsgemaess. 0.4 behaelt die Sperre standardmaessig bei und bietet ein explizites, standardmaessig deaktiviertes Kaestchen zur Freigabe des normalen vollstaendigen Resets dieser temporaeren PC-Sync-Zaehler. Gesamte Abspiel-/Skipzahlen bleiben unveraendert verlangt. Nachkontrolle akzeptiert nur alle Recent-Zaehler unveraendert oder global vollstaendig 0 mit exakt gleichen Track-IDs; teilweise Resets/Inkremente werden abgewiesen. Kein stillschweigendes Umgehen der Datenbewahrung. Signatur/ATC-/Favoritenpfad unveraendert und auf Jens Geraet noch ungetestet.

## Favoritentest 0.5 – Zaehlerhuerde entfaellt auf Nutzervorgabe

Jen erklaert Abspielzahlen ausdruecklich fuer ihren Favoritenwunsch als unwichtig. Der 0.4-Bericht um 22:40 blieb vor der Uebertragung an derselben Sperre stehen (Freigabe nicht aktiv). 0.5 entfernt das zusaetzliche Freigabekaestchen und startet den Einzeltitelversuch aus der Oberflaeche immer mit zugelassenem temporaerem PC-Sync-Zaehlerreset. Keine erneute Nachfrage. Musikdaten-/Fremdfavoriten-/Gesamtstatistik-Nachkontrolle und begrenzter Einzeltitel-ATC-Pfad bleiben bestehen.

Weiterer 0.4-Bericht um 22:41: mit Freigabe kompletter ATC-Handshake bis ReadyForSync erfolgreich. Kein Favoritenpaket uebertragen, weil die bisherige pauschale Sync_*-Pruefung auch verwaiste .cig-Dateien blockierte. Unveroeffentlichte 0.5 ergaenzt: aktive .plist weiterhin gesperrt; reine verwaiste Signaturen bleiben unveraendert erhalten, fuer das eine Paket wird ein freier Sync_XXXXXXXX.plist/.cig-Name gewaehlt. Keine Fremddatei wird geloescht oder ueberschrieben. Genaue Staging-Dateinamen werden kuenftig protokolliert. Native Signaturannahme und Favoritenuebernahme bleiben bis zum eigentlichen Paketversand offen.

## v0.65.15 – Favoriten in die Werkstatt integriert (30.11.2026)

Nutzerbericht Diagnose 0.5 vom 30.11. 01:52 bestaetigt die echte Sternuebernahme: Amber Phoenix / Wildfire Heart in item_stats und item_state Status 2, restliche gepruefte Musikdaten erhalten. Nutzer bestaetigt Anzeige. ATC-Sitzung brach noch bei AssetManifest ab.

Nun bekannte Musik-Cover-/Genius-Anfragen (Teile 2/4, vorhandene Sync-ID) vollstaendig pruefen und mit FileError 16 Unavailable beantworten; keine Audio-Dateien nachladen, keine unbekannten IDs beantworten. Danach auf SyncFinished warten. Batch-Werkzeug mit 1–499 Titeln, eindeutiger individueller Zuordnung aus Interpret/Titel/Album/Dauer und Nachkontrolle der gesamten Bibliothek. Keine fremden Favoritenveraenderungen.

Sichtbare persistente Sternspalte in gemeinsamer Tabelle, Einzelklick und Rechtsklick-Mehrfachwahl; ohne ausdrueckliche Wahl kein Entfernen. Button rechts und im Tag-Editor/Export zum Start des mitgelieferten USB-Werkzeugs. Getrennt von ID3-Wertungen und bestehenden Metadaten-Speicherbuttons. CopyTrans bleibt Musiktransport, aktueller Arbeitsordner unveraendert. Lokale Wahl in Daten/Favoriten.json plus Benutzerprofil und Song-Datenvertrag. Neue Spalte wird bei alten Spaltenlayouts sichtbar; spaetere Anordnung/Ausblendung werden normal gespeichert.

Basis GitHub 383f4e1790e22924a49c70c5eff510cf4c933a11 (Diagnosebranch auf Studio 0.65.14). Vollstaendige bisherige Windows-QS plus Favoriten-Persistenz, Spaltenposition, Metadatenknopf, sichere Manifestantwort, Mehrtitel-Paket und fehlende Zuordnungen. Physische Abnahme des neuen integrierten Batch-/Sitzungsabschlusses steht noch aus; nicht mit dem bestaetigten Einzeltitelstern gleichsetzen.

## v0.65.16 – erster iPhone-Coverversuch (30.11.2026)

Jen bestaetigt die integrierte Favoritenuebernahme in 0.65.15 als wunderbar funktionierend. Neuer ausdruecklicher Auftrag: fehlendes Cover eines vorhandenen eigenen MP3-Titels auf demselben USB-Weg ergaenzen. Basis ist der vollstaendig gepruefte Studio-Commit add18896440112c4c5d180bb0d3e8aebfcbe4669, Branch entwicklung/apple-favoriten-06515.

Cover-Studio/Rechtsklick: genau ein ausgewaehlter MP3-Titel, vorhandenes lokales/embedded Bild oder Dateiauswahl, konkrete RGB-JPEG-Vorschau. Eigener --cover-Modus im vorhandenen USB-Werkzeug. Gleiche eindeutige Titelzuordnung, bestehende Bibliotheksidentitaet und Delta-Anker. Nur artwork_cache_id und artwork_checksum (MP3 JPEG-Laenge+1); Manifest muss eigenes Cover mit Teilen 2 oder 6 anfordern. Vor jeder Dateiantwort gesamte Anforderung pruefen; Audiodaten oder unbekannte Fremdanforderungen sperren den Versuch. JPEG nach Airlock/Media/Artwork/<exakte Sync-ID>, bytegenau zuruecklesen, FileComplete mit leerem AssetPath. Bekannte fremde Cover/Genius-Anfragen wie im Favoritenweg beantworten, auf SyncFinished warten.

Neuer freier hoher Cover-Cache-ID-Bereich unter int.MaxValue, oberhalb aller source300-Live-IDs und des gespeicherten ArtworkDB-Inventars; ArtworkDB wird nur gelesen, nicht ersetzt. Vorher-Datenbank sichern. Nachher: allgemeine Musikdaten/Favoriten unveraendert, andere Coverzuordnungen unveraendert, alle alten Coverobjekte erhalten und genau ein neues Objekt; Titeltoken/bestes Cover muessen neue Kennung tragen. Gespeichertes Original ueber kanonischen schreibgeschuetzten Pfad erneut lesen und SHA256 vergleichen. Natives Albumcover darf bei diesem Vorgang die neue Abbildung uebernehmen; wird vor Start im Dialog benannt. Keine lokale MP3-Schreibaktion und keine Musik-Neuuebertragung.

Automatisierte Pruefungen: JPEG/RGB/Transparenz/Seitenverhaeltnis, ArtworkDB in beiden Bytefolgen inklusive belegter Record-IDs, reine Cover-Operationen, Parts 2/6, Audioabwehr, leeres FileComplete-Ziel, Coverzuordnung und geschuetzter Favoritenstatus. Bestehende komplette Regression/Windows-/MP3Gain-/Sicherheits-/Entpackpruefung beibehalten. Der reale Coverversuch auf Jens iPhone bleibt bis zur Rueckmeldung offen.


## v0.65.17 – gemeinsamer iPhone-Versand und lesbarer Dialog (30.11.2026)

Jen bestaetigt die echte Coveruebernahme mit v0.65.16. Favoriten und Cover werden jetzt ueber einen gemeinsamen Button „an iPhone senden“ rechts im Metadatenbereich, im Tag-Editor, Cover-Studio, Export und Kontextmenue erreicht. Der gemeinsame Dialog zeigt Anzahl und getrennte Auswahl fuer Favoriten/Cover. Nur markierte eigene MP3-Titel werden verwendet, keine stille Uebertragung der gesamten Bibliothek. Unberuehrte Favoriten bleiben unveraendert. Vorhandene Cover werden je Titel vorbereitet; bei einem einzelnen Titel kann ein Bild ausgewaehlt und in der Vorschau geprueft werden. Fehlende Cover werden bei Mehrfachauswahl mit sichtbarem Zaehler ausgelassen. Albumcover koennen wie im bestaetigten Coverweg mitaktualisiert werden.

Ein Start uebertraegt die gewaehlten Favoriten und anschliessend jedes eigene Titelcover in getrennt verifizierten USB-Sitzungen. Der bestaetigte native Favoriten-/Coverpfad bleibt unveraendert. Bei unvollstaendiger Sitzung, fehlender Nachkontrolle oder Fehler stoppt die Folge ohne automatische Wiederholung; Meldung und Berichtordner bleiben sichtbar. Nur nach Erfolg und abgeschlossenem Sync aller ausgewaehlten Schritte schliesst der Dialog automatisch. Hinweistext und Buttonzeile erhalten inhaltsabhaengige Hoehe mit Zeilenumbruch anstelle der bisherigen festen 85/60 Pixel.

Neue Windows-Pruefung: lange Anleitung bei mehreren Fensterbreiten/grosser Schrift vollstaendig im Layout, Protokollflaeche und umgebrochene Buttons erreichbar, automatische Schliessbedingung nur bei vollstaendig bestaetigten Ergebnissen. Gesamte bisherige Pruefkette bleibt erhalten. Der gemeinsame Mehrschritt-Ablauf ist bis Jens Test auf dem iPhone noch nicht physisch bestaetigt. Direkte Neuuebertragung von MP3-Audiodateien bleibt offen; diese Version sendet Sterne und Cover fuer bereits auf dem iPhone vorhandene Titel.


## v0.65.18 – Ergebnisbericht lesen und ein Uebernahmeweg (30.11.2026)

Jen bestaetigt Mehrtitel-Favoriten in 0.65.17, aber Cover bleiben aus. Screenshot: 0/3 Schritte bestaetigt und Deserialisierungsfehler vor dem ersten Cover. Ursache: das USB-Werkzeug schreibt Ergebnis.json mit UTF-8-BOM; DataContractJsonSerializer liest dieses Bytepraefix aus einem direkten FileStream nicht korrekt. Die Sterne waren bereits am iPhone geschrieben, aber der Programmablauf brach beim anschliessenden Ergebnislesen ab. Der gemeinsame Leser entfernt die BOM durch Textdekodierung, liest alte/neue Berichte unveraendert und behaelt alle Erfolgs-/Sitzungspruefungen bei. Kein erneuter Versand bei Lesefehler.

Explizite Nutzervorgabe: nur Button rechts unten als Uebernahmeweg. Der Versandaufruf entfaellt im Rechtsklick-Menue und in den zusaetzlichen Modulwerkzeugleisten. Die lokalen Stern-setzen/-entfernen-Eintraege bleiben erhalten. Gemeinsamer Dialog mit Auswahl Favoriten/Cover und automatischem Schliessen erst nach verifiziertem Abschluss bleibt bestehen.

Neuer Integrationstest verwendet den echten Berichtschreiber und die tatsaechlichen Ergebnistypen des USB-Werkzeugs sowie den produktiven Leser/Ablauf der Haupt-App. Er reproduziert den alten BOM-Fehler, liest zwei individuelle Favoriten und anschliessend zwei Coverberichte, prueft Umlaute/Windows-Pfade, BOM/ohne BOM, Defektabweisung und Stopp bei unvollstaendiger Sitzung. Gesamte bestehende Windows-/Protokoll-/MP3Gain-/Sicherheits-/Entpackpruefung bleibt erhalten. Das ersetzt keinen neuen realen iPhone-Mehrcoverversuch.


## v0.65.19 – Bibliotheksauswahl, Hintergrundpruefung und MP3-Direktimport (30.11.2026)

Jen bestaetigt Favoriten und Cover mit 0.65.18 als wunderbar funktionierend. Neue Auftraege: Fenster nach erfolgter Uebertragung schneller freigeben, versehentlich auf einen Titel schrumpfende Bibliothek beheben, neue MP3s ueber denselben rechten unteren Button ohne CopyTrans importieren.

Ursache der schrumpfenden Bibliothek: minimale Mausbewegung beim Markieren konnte FileDrop mit der eigenen Auswahl starten; ein Drop auf die eigene Haupttabelle wurde als neuer ersetzender Import behandelt. Interner Dragzustand sperrt jetzt DragEnter/DragOver/DragDrop und ReceiveFileDrop fuer die eigene Anwendung. Externes Ziehen in andere Programme bleibt Kopieren; echte externe Imports bleiben unveraendert. Strg-/Shift-Markierung startet keinen Dateidrag. Windows-QS prueft Selbstdrop ohne Bibliotheksersatz und danach echten externen Import.

Der iPhone-Dialog wird modeless gefuehrt. Nach dem SyncFinished des letzten ausgewaehlten Schritts verschwindet er sofort; die bisherige vollstaendige Daten-/Bytepruefung laeuft im Hintergrund weiter. Statusleiste benennt die offene Nachpruefung. Kein vorzeitiger Gesamterfolg. Bei Fehler wird der Dialog mit Bericht wieder sichtbar, bei verifiziertem Gesamterfolg endgueltig geschlossen/disponiert. Doppelte Dialoge und paralleler Versand bleiben gesperrt. Windows-Pruefung bildet Ausblenden ohne Abbruch und Wiederanzeigen ab.

Option „MP3-Dateien“ im selben Dialog (zunaechst nicht vorausgewaehlt). Reihenfolge: neue Audiodateien, ausgewaehlte Sterne, ausgewaehlte eigene Cover. Native Media-Delta-Operation update_db_info + insert_track, bestehende Bibliotheksidentitaet/Anker, neue kollisionsgepruefte Titelkennung. Keine Reset-/Delete-Operationen. Vorhandene eindeutig zugeordnete verfuegbare Titel werden uebersprungen, mehrdeutige/unvollstaendige Zuordnungen stoppen den Vorgang. Interpret/Titel/Album muessen ausgefuellt sein. Quelldatei bleibt geoeffnet und gegen Schreiben gesperrt; MP3-Eigenschaften und Metadaten werden per TagLib gelesen. Audioformat MPEG-1/2/2.5, Bitrate, Rate, Kanaele, Dauer sowie Albuminterpret, Genre, Jahr, Track/CD und Kommentar werden individuell registriert.

Nur eigene angeforderte Audio-Teile 1/5, keine fremden Audioanforderungen: gesamte Manifestpruefung vor Upload. Exakte kollisionsgepruefte Airlock-Pfade, stueckweises AFC-Schreiben mit echten Bytezaehlern, SHA256-Ruecklesen, Umbenennen auf Asset-ID, FileComplete mit zufaelligem Music/F00–F49-MP3-Ziel. Nach SyncFinished erneute Datenbankaufnahme: neuer Titel/Verfuegbarkeit/Pfad/Groesse, Erhalt alter Musik-/Favoriten-/Playlistdaten und bestehender Gruppennamen. Danach dauerhaft gespeicherte MP3 erneut lesen und SHA256 vergleichen. Lokale Vorher-Sicherung/Fehlerbericht bleiben erhalten; keine automatische Wiederholung oder Fremddateiloeschung.

Neue Protokoll-/Dateitests mit synthetischer echter MP3 und SQLite-Fixture: Original unveraendert, native MPEG-Metadaten, eigene Kennungen, exakte Manifestpfade, Abwehr von Fremd-/Cover-/Pfadzugriffen, neue Bibliothekszuordnung, Dublettenvermeidung und Erkennung fremder Favoritenaenderungen. Gesamte bestehende Windows-/USB-Protokoll-/MP3Gain-/Defender-/Entpackpruefkette wird ausgefuehrt. Der neue echte MP3-Import ist noch nicht am Nutzer-iPhone bestaetigt; fuer den ersten Versuch genau einen noch nicht vorhandenen Titel verwenden.


## v0.65.20 – Fortschrittsprotokoll darf USB-Uebertragung nicht blockieren (30.11.2026)

Nutzer-Screenshot 0.65.19: erster MP3-Schritt bricht wegen anderweitig verwendeter MP3-001/Protokoll.txt ab. Die eigene Fortschrittsanzeige verwendete File.ReadAllLines mit FileShare.Read und konnte dadurch das gleichzeitig schreibende USB-Werkzeug aussperren. Korrektur: Leser und Schreiber oeffnen das Protokoll mit FileShare.ReadWrite | FileShare.Delete. Die gemeinsame Schreiberfunktion gilt fuer MP3-, Cover-, Favoriten- und Diagnoseweg; auch das alte Diagnosefenster liest geteilt. Externe exklusive Sperren oder nicht schreibbare Protokolle duerfen keine Ausnahme in eine bereits laufende Geraetetransaktion werfen. Nur die Fortschrittszeile kann dann fehlen; Daten-/Ergebnispruefungen bleiben unveraendert verbindlich.

Windows-Integrationstest reproduziert zuerst die bisherige Sperre, haelt den produktiven Leser beim Schreiben offen, prueft eine externe Exklusivsperre ohne Abbruch und startet einen getrennten Windows-Prozess mit dem echten USB-Protokollschreiber. Waehrend 500 Unicode-Zeilen geschrieben werden, liest die produktive Fortschrittsanzeige laufend; abschliessend muessen alle Zeilen eindeutig und vollstaendig vorhanden sein. Bestehende MP3-/Cover-/Favoriten-/Selbstdrop-/Hintergrunddialogtests sowie komplette Build-/Windows-/MP3Gain-/Defender-/Entpackpruefkette bleiben erhalten. Reale MP3-Geraeteabnahme nach dieser Korrektur steht noch aus; Screenshot belegt nur den Protokollzugriffsfehler, keinen erfolgreichen Audioimport.


## v0.65.21 – alte Titelcover ersetzen und Frontcover richtig anzeigen (01.12.2026)

Jen bestaetigt MP3-/Favoriten-/Cover-Direktuebernahme in 0.65.20 am iPhone. Neuer lokaler Coverfehler untersucht: bereitgestellte MP3 enthaelt bereits korrekt das gewuenschte neue Frontcover, davor aber ein altes kleines Bild vom Typ Other. MediaMetadata.Artwork las bisher nur das erste Bild, und EmbeddedArtwork.Write entfernte nur alte FrontCover-Bilder. Dadurch blieb das alte Other-Bild sichtbar und erfolgreiches neues Einbetten wirkte erfolglos. Titellaenge ist fuer diesen Befund nicht die Ursache. Keine persoenliche Musikdatei oder deren Bild-/Metadaten wird ins Repository aufgenommen.

Nutzervorgabe: normales Uebernehmen eines neuen Titelcovers entfernt alle alten eingebetteten Bilder unabhaengig vom Bildtyp. Nur ausdrueckliches „Vorhandene Cover ergaenzen“ behaelt diese bei; dabei steht das neu gewaehlte Frontcover zuerst. Der gemeinsame Coverleser bevorzugt FrontCover vor anderen Bildern, sodass bereits erfolgreich bearbeitete Dateien ohne erneutes Schreiben korrekt angezeigt werden. Das gilt fuer aktuellen Titel, Player, Coverexport und iPhone-Bildquelle. Separate Themenordner-Bilddateien bleiben erhalten.

Neue synthetische Windows-Dateiregression bildet die gefundene APIC-Reihenfolge Other(100 Pixel)/FrontCover(512 Pixel) bei ID3v2.3 und 2.4 nach. Geprueft werden neuer Titelcover-Plan bis zum echten Schreiben und separaten Zuruecklesen, genau ein Bild nach Ersetzen/Wiederholen, explizites Ergaenzen, Prioritaet des neuen Frontcovers, Rueckfall auf Other wenn kein Frontcover besteht, lange Titel mit Remix-Zusaetzen, erhaltene Tags inkl. unbekanntem Feld und bytegleiche Audiodaten. Gesamte bisherige Pruefkette bleibt erhalten. Der bereitgestellte Originalupload wird nur gelesen.

## v0.65.22 – Sampleralben zuordnen und Nachprüfung bedienbar halten (01.12.2026)

Nutzerbericht 0.65.21: MP3-Import stoppt vor der Übertragung mit „Gruppenname nicht eindeutig“ für ein Sampleralbum; nach zwei Titelübertragungen wirkt die App bis zur späteren Fortsetzung eingefroren. Basis vollständiger getesteter Commit 30dc7e765e313c92f67b4fa208cf52d5a7f25639.

Albumzuordnung berücksichtigt jetzt Albumname und Albuminterpret; fehlt der lokale Albuminterpret, gilt der Titelinterpret als nativer Gruppierungskontext. Bei gleichnamigen kompatiblen Gruppen wird nur eine eindeutig belegte Gruppe bevorzugt, leere Altgruppen dürfen diese nicht blockieren. Bleibt die Gruppe mehrdeutig oder gehört der Albumname zu anderen Albuminterpreten, wird eine freie neue Kennung vorgeschlagen; die native insert_track-Gruppierung arbeitet anhand der übertragenen Namen. Keine pauschale Wahl des ersten gleichnamigen Albums, kein Umbenennen/Zusammenlegen/Löschen bestehender Gruppen. Bereits eindeutig identifizierte installierte MP3-Titel überspringen die unnötige Gruppenauflösung vollständig. Native Zuordnungs-/Datei-/Bestandsprüfungen bleiben erhalten.

Die bisherige SetBusy-Sperre deaktivierte auch nach ausgeblendeter Übertragungsanzeige die ganze Titelliste bis zum vollständigen Nachlesen. Während des iPhone-Vorgangs bleibt die Liste jetzt zum Blättern/Markieren aktiviert, aber schreibgeschützt. Neue Dateiaktionen bleiben gesperrt. Die Statusleiste zeigt Übertragung/Nachprüfung, Schrittzähler und fortlaufende Laufzeit statt eines unklaren Wartezustands. Der vorherige Bearbeitungszustand wird nach Abschluss/Fehler wiederhergestellt. Die vollständige USB-/Daten-/Dateiprüfung läuft weiter und wird nicht vorzeitig als Erfolg ausgegeben; die tatsächliche USB-Lesezeit kann weiterhin dauern.

Tests: unterschiedliche Albuminterpreten bei identischem Albumtitel, verwaiste leere Gruppen, mehrdeutige belegte Gruppen, echter MP3-Plan mit zwei gleichnamigen Samplern, vorhandener Titel trotz zusätzlicher Albumgruppen, aktivierte schreibgeschützte Windows-Titelliste und Zustandswiederherstellung. Bestehende komplette Regression inklusive Coverersatz, MP3-Protokoll, parallelem Logzugriff, MP3Gain, Defender und Entpackprüfung bleibt erhalten. Physische Abnahme dieser Gruppierungsfälle/Nachprüfungsbedienung auf Jens iPhone steht noch aus.


## v0.65.23 – echte Hintergrunduebertragung und Zeilenkopf-Indexfehler (01.12.2026)

Nutzertest 0.65.22: Kategorien/Mehrfachauswahl bleiben waehrend mehrminuetiger iPhone-Pruefung gesperrt. Bereitgestelltes Programmfehlerprotokoll nennt InitializeFavorites/CellFormatting bei RowHeaderCell.GetErrorIconBounds und Mausbewegung. Die Favoritenformatierung griff mit e.ColumnIndex=-1 auf die Spaltenliste zu. Jetzt werden Zeilenkopf, ungueltige Zeilen und Spalten vor jedem Tabellenzugriff ausgeschieden; kein pauschales Verschlucken von Indexfehlern.

Der iPhone-Ablauf verwendet jetzt eine eigene Sitzungsvariable statt SetBusy und hebt die globale Sperre von 0.65.22 nicht nur teilweise auf. Navigation, echte Strg-Mehrfachmarkierung, Suche und sonstige App-Bedienung bleiben erhalten. Ein gestarteter Auftrag behaelt seine bereits vorbereiteten Titel-/Cover-/JSON-Snapshots. Wiederholtes „an iPhone senden“ zeigt den bestehenden Auftrag statt parallele Geraetezugriffe zu starten. Beenden der App bleibt bis zum Sitzungsende geschuetzt. Die normale lokale Dateisperre schuetzt Musikdateien, die das USB-Werkzeug gerade liest; andere lokale Dateivorgaenge behalten ihre eigenen Fehler-/Transaktionsregeln.

Nativer Prozessstart, Warten und Ergebnislesen sind in einen austauschbaren Transferworker ausgegliedert und laufen zusammen auf einem Hintergrundtask. Vollstaendige echte Geraete-, Datenbank- und Bytepruefungen bleiben unveraendert. Ein Nachlesen darf weiterhin Zeit benoetigen, es darf dabei aber nicht die App-Navigation oder Markierung sperren. Der Abschluss schaltet keine inzwischen anderweitig verwendeten Controls oder Auswahlen mehr global zurueck.

Neuer echter Windows-Hauptfenstertest mit absichtlich wartendem Transferworker: produktiven Uebernahmebutton starten, Statusfenster nach simuliertem SyncFinished ausblenden lassen, Kategorien Statistiken/Export/Bibliothek tatsaechlich per Button oeffnen, native Strg-Mausklicks zur Mehrfachwahl, Formatter-Aufruf mit Index -1 und native Mausbewegung ueber Zeilenkopf-Fehlersymbol, Doppelsendeschutz, spaeteren Abschluss und erhaltene geaenderte Auswahl/Bibliothek/Originaldateien pruefen. Kein echtes iPhone im automatisierten Test. Gesamte bisherige Pruefkette bleibt erhalten. Basis: vollstaendige 0.65.22, Remote 9a6eb844de213053b229a75b8dd3caa48f7e78e5.


## v0.65.24 · Favoriten sortieren

Klick auf den Spaltenkopf Favorit sortiert zunächst die markierten Sterne nach vorne; erneuter Klick kehrt die Reihenfolge um. Ausgewertet wird die gespeicherte Favoritenwahl pro Titel. Die Auswahl und die Favoritenwerte bleiben erhalten. Windows-Regression prüft beide Richtungen mit echten Kopf-Mausklicks sowie Auswahl und unveränderte Statuswerte.


## v0.65.25 · Gebündelter neuer iPhone-Titel und sichtbarer Dateifortschritt

Basis: vollständige v0.65.24, Remote df54f54ec46472d0eff239310c78b9ab2d15a55f. Beim Versand mit aktivierter MP3-Option werden Aufträge je Titel zusammengefasst. Ein neuer Titel erhält MP3, optionalen Favoritenstatus und Coverkennung in einem nativen insert_track-Auftrag. Audio und Bild werden entsprechend den angeforderten AssetParts innerhalb derselben Sitzung geschrieben; auch getrennte Nachforderungen werden unterstützt. Eine gemeinsame Datenbanknachkontrolle plus Audio-/Cover-Byteprüfung bleibt zwingend. Keine parallelen Datenbankschreiber und keine automatische Wiederholung bei Fehlern. Bereits installierte Titel werden nicht dupliziert und verwenden vorerst die vorhandenen getrennten Favoriten-/Coveraktualisierungen. Der neue kombinierte Gerätepfad benötigt den realen iPhone-Test; automatisierte Protokolltests ersetzen diesen nicht. Keine gemessene Geschwindigkeitszusage.

Die bisher versteckte allgemeine Fortschrittsleiste samt Status wird während lokaler Vorgänge unabhängig vom Modul sichtbar. Tag-Schreiben zeigt Dateiname, Datei X/Y und Gesamtfortschritt einschließlich Sicherung/Prüfung; Import zeigt eingelesene Titel und bleibt auch im Tag-Editor sichtbar. Die vor dem Schreiben erforderliche Tagplanung läuft jetzt im Hintergrund. Sicherung und Rückabwicklung bleiben erhalten.


## v0.65.26 · Gemeinsame iPhone-Serie statt Datenbankkopien je Titel

Nutzer meldet mehr als 30 Minuten für 78 Titel unter 0.65.25. Der vorherige Ablauf verband MP3/Stern/Cover nur je Titel, startete aber weiterhin je Titel eine Sitzung und las die vollständige Musikdatenbank davor/danach. Jetzt Serienblöcke von bis zu zwölf MP3s mit jeweils einer Datenbankrevision, einer Sitzung und gemeinsamen Vorher-/Nachher-Datenbankkopien. Bei 78 neuen Titeln sind es sieben statt 78 solcher Sitzungen. Datei-/Status-/Coverkontrollen bleiben Bestandteil derselben Abschlussprüfung. Dateianforderungen können mehrere Titel oder einzelne Audio-/Coverteile enthalten. Jeder Manifestblock wird vollständig vor dem ersten Dateischreiben validiert, doppelte/unbekannte Anfragen werden abgewiesen. Künstler-/Albumkennungen werden innerhalb der Serie wiederverwendet; Coverkennungen sind eindeutig.

Bei MP3-Versand werden verfügbare lokale Cover neuer Titel automatisch mitgegeben. Schon installierte MP3s und deren Cover werden bei diesem Weg übersprungen; bekannte Favoritenwünsche vorhandener Titel werden gesammelt aktualisiert. Nachträgliche Coveraktualisierung bleibt über denselben Übernahmebutton bei deaktivierter MP3-Option erhalten. Diese getrennte Option ist während MP3-Serien deaktiviert und entsprechend beschriftet. Keine parallelen Datenbankschreiber, kein ungeprüfter Erfolgsstatus, keine automatische Wiederholung bei Teilfehlern. Neuer echter iPhone-Test und Zeitmessung erforderlich.

Eigener Abbrechen-Button bei „an iPhone senden“: nach Anforderung wird der bereits laufende Block geordnet beendet und geprüft, danach startet kein weiterer Block. Bereits bestätigte Titel bleiben erhalten. Schließen blendet weiterhin lediglich den Status aus; Abbrechen ist eine getrennte Aktion. Kein Prozessabbruch mitten im Datenbankschreiben. Windows-Tests prüfen sichtbaren Button und Abbruch während eines absichtlich wartenden Workers samt ausbleibendem Folgeblock.


## v0.65.27 · Cover-Nachkontrolle, vollständige Auswahl und Berichtsablage

Nutzer bestätigt erheblich beschleunigte Übertragung unter 0.65.26, meldet aber Stopp nach zwölf von 96 Titeln und offenes Fenster. Tatsächlicher Status: „0 / 8 Übertragungsschritte bestätigt. MP3-Serie nicht vollständig bestätigt: Nachkontrolle: Coverzuordnung eines anderen Titels wurde verändert.“ Kein Auswahl-Limit: Prüfung des ersten Blocks stoppte die Serie. Die Coverprüfung berücksichtigt jetzt abgeleitete Titelanzeige-Zuordnungen aus den bestätigten gemeinsamen Albumcovern; zusätzlich entstandene lokale Quellenzuordnungen sind nur für tatsächlich neue Titel desselben betroffenen Albums und bestätigte Coverkennungen erlaubt. Bestehende explizite Titelcover-Quellen und fremde Alben bleiben geschützt. Abweichungen nennen künftig Tabelle und konkrete abweichende Zeile im Bericht. Die tatsächliche konkrete iPhone-Tabellenänderung wurde hier nicht aus dem Nutzerbericht eingelesen; der neue Geräteversuch bleibt erforderlich.

Echter Windows-Hauptfenstertest mit austauschbarem Transferworker wählt 96 Titel, betätigt den produktiven Übernahmebutton und prüft acht vollständige Aufträge, jeden Titel genau einmal sowie automatisches Schließen nach Gesamterfolg. Native Prüfungen testen erlaubte Albumableitung, Schutz fremder expliziter Cover und fremder Alben. Kein echter USB-Gerätetest im automatisierten Lauf.

Nach vollständig bestätigter Übertragung ersetzt ein fester Ordner „Letzte-erfolgreiche-Uebertragung“ die bisherigen generierten Berichte. Vor Abbruch/Fehler bleibt der bisherige Bericht erhalten; erst ein neuer vollständiger Erfolg räumt ältere generierte Zeitstempelordner auf. Fremde Ordner werden nicht gelöscht. Berichtstausch und Bereinigung sind geprüft; Dateisystemfehler bei Bereinigung ändern keinen bestätigten Übertragungserfolg.


## v0.65.28 · Apple-Künstlerbilder bei der Nachprüfung unterscheiden

Nutzerbericht 0.65.27 nennt erstmals die konkrete abweichende artwork_token-Zeile: source 500, entity_type 2, artwork_type 4, HTTPS-URL unter is1-ssl.mzstatic.com/image/thumb/AMCArtistImages211. Dieses unabhängig geladene Künstlerportrait wurde als fremde Titelcoveränderung behandelt und stoppte die Serie nach dem ersten übertragenen Block. Die Prüfungen unterscheiden jetzt genau diese Apple-Portraitklasse einschließlich passender Objekt-/Anzeigezeilen von lokalen Titel-/Albumcovern. Source 300, andere Entitätstypen, fremde Domains und nicht passende Bildpfade werden weiterhin geprüft. Der bestehende Schutz für andere Titel, Favoriten und Musikdaten bleibt erhalten. Der Originalfall aus dem Nutzertext ist im nativen Datenbanktest reproduziert; negative Tests sichern die enge Ausnahme ab. 96-Titel-/Fensterabschluss- und Berichtsbereinigungstests bleiben erhalten. Reale erneute iPhone-Übertragung steht als Geräteprüfung aus.


## v0.65.29 · Künstlerbildklasse unabhängig vom URL-Unterordner erkennen

Erneuter Nutzerbericht unter 0.65.28: erster Block bestätigt, Stopp im zweiten Block bei artwork_token source 500, entity_type 2, artwork_type 4; HTTPS-URL unter is1-ssl.mzstatic.com/image/thumb/Features115. 0.65.28 grenzte zusätzlich auf AMCArtistImages-Pfade ein und war damit zu eng. Jetzt bestimmt die Kombination aus Portrait-Datenklasse und HTTPS-Apple-Bildserver die Ausnahme, nicht der wechselnde Unterordner einer URL. Andere Entitätstypen, lokale source-300-Cover und fremde Server bleiben unverändert geschützt. Beide tatsächlich gemeldeten URL-Varianten und ein anderer Apple-Unterordner sind im nativen Datenbank-/Covertest enthalten; bisherige Negativtests bleiben erhalten. Keine Umgehung ungeprüfter Übertragungsfehler. Erneute Geräteprüfung ausstehend.


## v0.65.30 · Titelcover erst nach MP3-Registrierung zuordnen

Nutzerbericht 0.65.29: zwölf MP3s und Sterne kommen schnell an, aber keine Titelcover; ein Alan-Jackson-Bild ist nur als Albumcover sichtbar. Status: „Das neue Cover ist noch nicht als Titelcover verfügbar.“ Die bisherige Coveranforderung innerhalb insert_track reicht auf dem Testgerät nicht für Titelzuordnungen. Der produktive Serienweg registriert deshalb zunächst MP3s/Sterne und bestätigt die Audiodateien. Anschließend werden die Titelcover automatisch über den bestehenden update_track-Mechanismus in einer gemeinsamen Coversitzung je Gruppe zugeordnet und geprüft. Ein Button, keine zusätzlichen Nutzeraktionen. Keine Rückkehr zu vollständigen Datenbankkopien je einzelnem Titel.

Auch bereits vorhandene ausgewählte MP3s erhalten bei erneuter Auswahl die lokalen Titelcover; sie werden nicht erneut als Audiodateien importiert. Dadurch können die bisherigen zwölf Titel ohne Dubletten vervollständigt werden. Gemeinsames Albumcover und individuelle Titelcover werden getrennt geprüft. Die nachträgliche Coveroption bleibt erhalten. Der MP3-Dialog wird nicht bereits nach dem ersten SyncFinished während der internen Coverphase ausgeblendet, sondern schließt nach Gesamterfolg. Bei Fehlern bleiben lokale Nachher-Snapshots für die Diagnose erhalten; fehlende Titelzuordnungen nennen Ziel-ID, erwartete Kennung und tatsächliche Titel-/Albumzeilen.

Tests prüfen reine Cover-Updates für zwei bereits registrierte MP3s, zwei Bildanforderungen in einer Sitzung, Zurückweisung von Audioanforderungen und verschiedene Titelcover innerhalb desselben Albums. 96-Titel-/Abbruch-/Berichtsprüfungen bleiben erhalten. Die echte Wirkung des geänderten Zweiphasenwegs muss am iPhone geprüft werden; keine pauschale Erfolgsgarantie aus simulierten Datenbanktests.


## v0.65.31 · Geführte Vorbereitung und durchgängiger Mehrtitel-Export

Basis ist vollständige 0.65.30. Nutzer fordert Prüfung von Lautstärke, gewünschten Favoriten und Covern vor dem Versand mit direkter Weiterleitung zu den Bearbeitungsbereichen. Neuer dunkler Vorbereitungsdialog: drei bewusst bestätigte Punkte; Bearbeiten öffnet Lautstärkeanpassung, Favoritenspalte im Tag-Editor oder Coverzuweisung. Die Titelauswahl und bereits gegebenen Antworten bleiben beim Weg zur Bearbeitung erhalten. Neue Auswahl setzt die Antworten zurück. Kein automatisches Normalisieren oder Setzen von Sternen durch die Abfrage.

Bisher wartete jede Zwölfergruppe auch auf ihre Coverprüfung, bevor weitere MP3s starteten. Der neue produktive Serienablauf erhält die gesamte Auswahl in einem Auftrag/einer USB-Verbindung und sendet zuerst sämtliche MP3s und Sterne; die Coverphase folgt danach. Sicherheitsgrenzen für geordnetes Abbrechen bleiben intern zwischen Schreibgruppen bestehen. Jeder bestätigte Datenbankstand wird als Ausgangspunkt der nächsten Gruppe wiederverwendet; keine erneute Vorher-Kopie pro Gruppe. Bei 96 neuen Titeln mit 96 Covern: 17 statt zuvor 24 Datenbankaufnahmen. Die reale Dauer hängt vom Gerät ab und ist hier nicht gemessen. Coverfehler stoppen dadurch keine noch ausstehenden MP3s mehr. Sie bleiben echte Fehler und werden mit getrennten bestätigten MP3-/Coverzahlen angezeigt.

Abbrechen setzt einen lokalen Auftragshinweis; der Helfer stoppt vor der nächsten Audio-/Covergruppe, ohne einen laufenden Schreibvorgang abzuschießen. Fortschrittsbalken zeigt getrennte bestätigte MP3-/Coverzahlen. Gesamterfolg erfordert die angeforderte Titelanzahl und alle vorgesehenen Cover, auch wenn ein Helfer irrtümlich nur zwölf Titel als Erfolg melden sollte.

Neuer Test führt den tatsächlichen nativen Serienprozess mit einem austauschbaren SQLite-/USB-Transport für 96 MP3s mit 96 unterschiedlichen eingebetteten Covern unter einem gemeinsamen Albumnamen sowie individuellen Sternen aus. Interne Titelkennungen unterscheiden sich absichtlich von Sync-IDs. Geprüft werden durchgängige Audio-vor-Cover-Reihenfolge, acht Audio-/acht Cover-Schreibgruppen, 17 Aufnahmen, unveränderte lokale Dateien, Abbruch nach 24 bestätigten Titeln und ein simulierter Gerätefehler während der Coverphase nach bereits vollständig übertragenen 96 MP3s. Windows-Hauptfenstertest prüft Vorbereitung, alle drei Weiterleitungen und erhaltene 96er-Auswahl; echte iPhone-Prüfung bleibt offen. Der zuletzt konkrete Nutzerfehlerstand 0.65.30 ist angefragt und noch nicht geliefert; kein erfundener Hardware-Erfolgsnachweis.


## v0.65.32 – vollständige iPhone-Auswahl ohne Zwölferteilung

Die komplette Auswahl (1–499 Titel) wird in einer Audiositzung und anschließend einer Coversitzung verarbeitet. Gemeinsame Cover-Invarianten werden einmal je Prüfstand kontrolliert; vorhandene Coverobjekte werden über eine einmal erstellte kanonische Menge verglichen. Individuelle Titelzuordnung und permanente JPEG-Daten bleiben je Titel geprüft. Die drei gewünschten Vorfragen mit Modulweiterleitung bleiben erhalten.

Regression: 96 unterschiedliche eingebettete Cover bei gemeinsamem Album, individuelle Favoriten, nur drei Datenbank-Prüfstände, keine Audio-Dubletten bei Wiederholung und sicherer Abbruch zwischen Audio- und Coverphase. Windows-Build und Tests werden über GitHub Actions ausgeführt; reale USB-Geschwindigkeit und Country-Dateien sind hier nicht abgenommen.


## v0.65.33 – gemeinsame Zählerzeile

Titel, Alben und Interpreten stehen kompakt nebeneinander; daneben Markiert (aktuelle Titelauswahl) und Favoriten (gesamte importierte Bibliothek). Dieselbe Zeile bleibt in Bibliothek und Werkzeugansichten sichtbar. Auswahlereignisse werden zusammengefasst; Favoriten werden nur bei Bibliotheks-/Sternänderungen neu gezählt. Windows-Steuerelementtest prüft Auswahlwechsel, Favoritenbestand und Sichtbarkeit in Bibliothek, Tag-Editor und MP3Gain.


## v0.65.34 – Übertragungsweg wieder auf 2ff7d90

Auf ausdrückliche Anweisung wird der iPhone-Übertragungscode einschließlich Protokollwerkzeug und zugehöriger Tests auf den ersten gemeinsamen Serienstand von v0.65.26 (2ff7d90) zurückgenommen. Dieser Stand übergibt bereits die ganze Auswahl ohne Zwölferteilung, MP3/Stern/eingebettetes Cover gemeinsam. Spätere separate Coverphasen und Serienumbauten werden entfernt. Übrige Oberfläche einschließlich Zähler bleibt erhalten. Das beanstandete absolute 60-Sekunden-Limit entfällt; das ATC-Rahmenlimit wird an die vorhandene Serienverarbeitung mit 8192 Nachrichten angeglichen. Kein direkter Schreibzugriff auf die iPhone-Datenbank. Reale Geräteabnahme bleibt offen.


## v0.65.35 – ruhende Geometrie bei Zähleraktualisierung

Import-/Auswahlzähler aktualisieren nur ihren Text. Kein LayoutStudio-Aufruf mehr pro Zählerrückmeldung. Zählerpositionen werden ausschließlich bei regulärem Layout mit reservierten sechsstelligen Zahlbreiten berechnet. Windows-Test aktualisiert alle Zähler wiederholt in Bibliothek, Tag-Editor und MP3Gain und prüft unveränderte Control-Grenzen sowie null Tabellen-Layoutaufrufe. iPhone-Übertragungscode gegenüber 0.65.34 unverändert.


## v0.65.36 – Markieren über den Listenrand

Aufgezogene Zeilenauswahl hält den Starttitel als Zeilenindex fest. Ein 70-ms-UI-Timer scrollt weiter, auch wenn der Mauszeiger außerhalb der Liste ruht. Scrollschritte invalidieren die gesamte Tabelle gegen wiederholte Zeilenfragmente. Loslassen, Capture-Verlust und Dispose beenden den Timer. Windows-Test mit 200 Zeilen prüft beide Richtungen, erhaltenen Starttitel und Stopp beim Loslassen. Keine Änderung des iPhone-Transfers.


## v0.65.37 – Nachprüfung gemischter Auswahl

Nutzer bestätigt 1/5/10/15 und ganzen Ordner unter .35; Fehler beim Favoritenversand aus Gesamtbibliothek. Gelieferter Bericht 05-37-27: 13 gewählt, Amber Phoenix bereits vorhanden, 12 neue MP3s samt JPEG bytegenau im Staging gelesen; SyncFinished, erste Titel-/Audioprüfung passiert, Abbruch beim globalen Coververgleich. Daher keine Zwölferbegrenzung in diesem Bericht. Nachher-Prüfstand war vom Helfer gelöscht; genaue Tabellenabweichung aus diesem Bericht nicht rekonstruierbar.

Fehlerhafte Gleichsetzung der Sync-ID mit interner Titelkennung wird in der Nachprüfung entfernt: einmal nach Registrierung die tatsächliche Titel- und Albumkennung lesen und für sämtliche Coverprüfungen verwenden. Keine Änderung der übertragenen Daten, keine neue Sitzung, keine getrennte Coverphase. Globale Cover-Invarianten einmal pro Serie; Titelcoverobjekt und Bildbytes weiterhin pro Titel. Bei Fehlern lokale Nachher-Prüfstände behalten. Regression mit abweichenden internen IDs und Zurückweisung mehrdeutiger Zuordnung. Tatsächliche Geräteabnahme bleibt offen. Bericht-ZIP-Vereinfachung weiterhin offen.


## v0.65.38 – unmittelbarer Dateiabschluss und eine Berichts-ZIP

Neuer Bericht .37: 443 neue Titel, keine übersprungenen; alle Staging-Schreibvorgänge bytegenau, aber keine FileComplete-Meldung gesendet, Sitzung nach vier Minuten mit Gerätefehler -6 gescheitert. Serienmanifest wurde vollständig vorab validiert, danach jedoch erst alle Dateien gesendet und erst ganz am Ende alle Antworten ausgegeben. Antworten werden nun je Titel unmittelbar nach dessen Schreiben ausgegeben; vollständige Manifestvalidierung vor erster Mutation bleibt erhalten. Keine Zwölferteilung, keine Favoritenpflicht. Test prüft erste Antwort vor zweitem Dateischreiben. Reale Abspielbarkeit bleibt Geräteprüfung.

Nach jedem Versuch erzeugt die Anwendung im Hintergrund Letzter-Export.zip mit allen Bericht-Unterdateien ohne verschachtelte ZIP-Duplikate. Erst vollständiges Archiv erstellen und lesen, dann altes ZIP ersetzen und generierte lose Berichtsordner entfernen. Fehler beim Packen erhält Rohdaten und alten Bericht. Bericht öffnen führt zum ZIP. Tests prüfen Inhalt, Ersatz und genau eine ZIP ohne lose Ordner.


## v0.65.39 – flache Berichts-ZIP und erneute Übernahme defekter Einträge

ZIP-Einträge enthalten keine Verzeichnisse; alle Dateien liegen direkt im Archiv, mit eindeutiger Nummer und Herkunft im Dateinamen. Vorherigen Bericht weiterhin erst nach validierter neuer ZIP ersetzen.

Eindeutig ausgewählte, bereits registrierte MP3-Titel ohne verfügbares Audio blockieren nicht mehr pauschal. Nach Prüfung aller lokalen Quellen werden genau diese unvollständigen Einträge über native delete_track-Synchronisation entfernt, Entfernung und übrige Titel geprüft, anschließend dieselben lokalen Quellen normal neu übertragen. Keine direkten Datenbankschreibzugriffe oder AFC-Überschreibung vorhandener Audiodateien. Gesunde vorhandene Titel werden weiterhin erhalten; dies ist keine allgemeine Ersetzung gesunder Titel. Wiederhergestellte Einträge erhalten neue Kennungen; Verweise auf die alten defekten Einträge können entfallen. Grundlage: gepinnter rustunes-MIT-Code/Receiver-Dokumentation 70f7da8, replacement/removal. Geräteabnahme bleibt offen.

Zusätzliche Nutzerrückmeldung: schwarze Zählerhintergründe an Studio-Hintergrund angepasst; explizite stabile Bereichsauswahl für Umschalt+Pfeil hoch/runter mit Windows-Test für Erweitern und Verkleinern. Übernahmedialog zeigt Zählwerk und Fortschrittsbalken für bereitgestellte neue MP3s; protokolliert nach gesendetem FileComplete und erst wenn Audio sowie vorgesehenes Cover bereitgestellt sind. Bereitstellung wird klar von Abschlussprüfung unterschieden.


## v0.65.40 – Auswahl, Dialog und Berichtsordner

Bericht öffnen öffnet ausschließlich das Verzeichnis mit Letzter-Export.zip, nicht das Archiv. ZIP enthält weiterhin die vollständigen flachen Berichtsdateien. Frühere Ankündigung einer Reduktion der Inhalte wird durch Nutzerpräzisierung ersetzt.

Fortschritt ist ein eigener Control ohne natives ProgressBar-Fenster; Protokoll verwendet StudioTextBox samt bestehender Scrollverwaltung. Umschalt+Mausklick bekommt einen expliziten Starttitel, konsistent zur Tastaturauswahl.

Bei Bereinigung mehrerer unvollständiger Titel bestand ein zusätzliches 128-Nachrichtenlimit gegenüber 8192 für MP3-Serien. Alle Synchronisationsaufträge verwenden nun dieselbe Nachrichtenkapazität, ohne Titelaufteilung oder absolutes Zeitlimit. Fehler im Nutzerbericht .39 ohne neues Protokoll nicht abschließend zugeordnet. Reale Geräteabnahme bleibt offen.


## v0.65.41 – belegten Fehlalarm bei wiederverwendeten Restzeilen korrigieren

Nutzer bestätigt schnelle, abspielbare Übernahme zweier Ordner mit .40. Neuer Bericht Letzter-Export(1): 177 zuvor vorhandene Titel; item, item_extra, item_state, item_store und item_stats dieser Titel unverändert. 22 verwaiste Zeilen in item_extra/item_state ohne vorherigen item-Eintrag wurden unter Kennungen neuer importierter Titel wiederverwendet. Vorgängerbericht: 78 vorhandene Titel unverändert, 30 solche Restzeilen.

Nur Nachprüfung geändert: Extra-/Status-Restzeilen werden aus dem Bestandsschutz ausgenommen, wenn vorab kein Titel unter der Kennung existierte und nachher dort ein Titel mit einer Sync-ID des aktuellen Importauftrags registriert ist. Alle zuvor vorhandenen Titel bleiben geschützt; jede neue MP3 wird weiterhin individuell geprüft. Regression für genau diese Restzeilen plus vorhandene Schutztests. Versand-/USB-/Coveroperationen unverändert. Erneute Geräteprüfung steht aus.


## v0.65.42 – Werkzeugwechsel mit vollständig markierter Liste

Nutzervideo: überlagerte, versetzte Dropdown-/Buttonfragmente beim Seitenwechsel und Hover, besonders bei Auswahl aller 262 Titel. Export ausdrücklich erfolgreich und unverändert zu lassen.

Globale native WM_SETREDRAW-Sperre des Mittelbereichs entfernt. Seitenwechsel nutzt verwaltete Layoutsperre; alte Modulbäume werden verborgen und entsorgt, bevor neuer unsichtbarer Modulbaum hinzugefügt wird. Sichtbarkeit der neuen Ansicht erst nach abschließendem Seitenlayout. Keine Übermal-Timer, keine Theme-Umschaltungen, keine Exportänderung.

Windows-Regression wechselt mit 262 vollständig markierten Titeln wiederholt zwischen Tag-Editor, MP3Gain, fre:ac, FFmpeg und Coveransichten; prüft verborgenen Vorbereitungszustand, entsorgte Altansicht, erhaltene Auswahl und stabile Geometrie bei Mausmeldungen. Echte Bildschirmaufnahmen der Windows-Testfenster werden zur Sichtprüfung ausgegeben. Endgültige Bestätigung auf Nutzerrechner bleibt offen.


## v0.65.43 – einheitliche Listenhöhe und Startansicht

Auftrag aus Nutzervideo: Titelliste beim Werkzeugwechsel auf Bibliothekshöhe halten; zusätzliche 38 Pixel Innenabstand der Werkzeuglisten entfernen. Werkzeugbereich hat dieselbe feste verfügbare Höhe wie der Bibliothekskopf abzüglich der Zählerzeile; umfangreiche Werkzeuge verwenden den bestehenden eigenen Bildlauf. Start über Controller in MP3-Tag-Editierung. Exportcode unverändert. Windows-Test prüft Listenoberkante gegen Bibliothek mit 262 markierten Titeln bei jedem Werkzeugwechsel; Bildschirmaufnahmen zur Sichtkontrolle. Gerätebestätigung offen.


## v0.65.44 – ziehbare Listenhöhe pro Ansicht; YouTube

Trennkante per linker Maustaste vertikal ziehen. Eigene Höhen für Bibliothek und jedes Werkzeug; logische Pixel, begrenzt auf verbleibende sichtbare Listenhöhe. Speicherung nach Loslassen und beim Schließen in Fensterlayout.json; Start lädt Werte. Ohne gespeicherten Wert natürliche Werkzeughöhe. YouTube öffnen im Video-Audio-Import zeigt integriertes WebView2-Fenster; Videolink übernehmen setzt das bestehende Importfeld. WebView2-Runtime erforderlich. Export unverändert. Windows-Prüfung und Live-YouTube-Abnahme getrennt bewerten.


## v0.65.45 – Zeichenreste beim Ziehen

Nutzervideo .44: violette Griffspuren, alte Tabellenposition und Werkzeugfragmente über Zählern. Layout setzte Module bei jedem Zug zunächst auf Y=0 und danach auf Y=32; jetzt einmalige endgültige Position. Nach Ziehen wird der betroffene Mittelbereich einschließlich nativer Kinder invalidiert und unmittelbar aktualisiert. Trennkante zeichnet gepuffert mit vollständigem Hintergrund. Keine Timer, kein Überdecken alter Controls. Persistenz und Export unverändert. Prüfung mit wiederholtem Ziehen in beide Richtungen.


## v0.65.46 – YouTube bleibt offen; violette Vorschau-Regler

Nutzer bestätigt YouTube und Linkübernahme. Browserfenster nun nichtmodal, bleibt bei Übernahme und Import geöffnet; erneuter Aufruf aktiviert vorhandenes Fenster. ModernForm, dunkle Gestaltung vor Handle, dunkler WebView-Hintergrund und explizites dunkles Browserprofil. Fremde Webseiten können eigene Bilder/Inhalte enthalten; keine Garantie über Fremdinhalte. Native TrackBars der Videovorschau durch StudioSlider ersetzt; fester Platz für Vorschautitel, Lautstärke und Wiedergabeposition. Position aktualisiert außer während tatsächlichem Ziehen. iPhone-Export unverändert. Windows-Prüfung prüft Linkübernahme ohne Schließen sowie Steuerelementtypen und dunkle Aufnahme; Live-YouTube separat.


## v0.65.47 – verbindliche gemeinsame Listenoberkante

Aktueller Nutzerauftrag ersetzt Einzelhöhen: alle Ansichten mit Titelliste erhalten dieselbe Höhe anhand der echten Audiobearbeitungs-Werkzeugleiste. Mindesthöhe 196 logische Pixel, bei schmalen Fenstern gemeinsam anhand umgebrochener Audiobearbeitungs-Controls berechnet. Bibliothek ebenfalls gleiche Tabellenoberkante. Einzelhöhen und Ziehgriffe entfernt/ignoriert. Oberer Modulcontainer ist nun ein Panel ohne Scrollmechanismus, kein bloß versteckter Scrollbalken. Videoimport und Einstellungsansichten ohne Titelliste bleiben Vollbereich. Export unverändert. Windows-Test prüft identische Bildschirm-Y-Koordinate über Seitenwechsel und alten gespeicherten Einzelwerten.


## v0.65.48 – Leerraum unter Audiobearbeitung entfernen

196-Pixel-Mindesthöhe und zusätzliche bevorzugte/Containerhöhe entfernt. Gemeinsame Werkzeughöhe aus tatsächlicher Unterkante sichtbarer Bedienelemente der Audio-Referenz plus acht logischen Pixeln berechnen. Identische Listenoberkante und obere Bereiche ohne Scrollen erhalten. Windows-Test prüft zusätzlich maximal 24 logische Pixel Restabstand unter Audio-Buttons. Export und YouTube unverändert.


## v0.65.75 – Bedienkorrekturen vom 29.12.2026

Verbindliche Nutzervorgabe: bestehende Mehrfachauswahl bei Rechtsklick erhalten; Titelcover statt Albumcover beim Doppelklick rechts oben; Werkzeug-/Listenhöhe pro Audiobereich durch Ziehen individuell verstellbar und dauerhaft gespeichert; Fortschritt bei Musikschneiden und Audiobearbeitung sichtbar wie bei MP3Gain. Diese individuelle Höhenverstellung ersetzt die frühere starre gemeinsame Höhe in diesen Audiobereichen.

Basis: Commit 38c0f53db0f4dade45badad362e9cc98be9fe74b (vollständige v0.65.74), ergänzt um den bereits ausgelieferten Sortiervergleich aus v0.65.68. Keine Änderungen am funktionierenden iPhone-Übertragungsweg. Bestehende Spalten, Auswahl, gemeinsame Titelliste und Anthrazit-/Violettgestaltung bleiben erhalten.

Prüfungen im Windows-Build: vorhandene Regressionen und neue Interaction75-/AudioProgress75-Prüfungen. Kein physischer iPhone-Test für diese Oberflächenänderungen erforderlich oder behauptet.

Ergänzung desselben Nutzerauftrags: Verschieben der Spaltenüberschriften mit gehaltener linker Maustaste zuverlässig machen. Speicherung der Spaltenanordnung erfolgt gesammelt nach Abschluss der internen Umordnung; echter Windows-Mauszug prüft Reihenfolge, Auswahl, Bildlauf, Bereichswechsel und Neustart.


## Kompakte Paketrevision v0.65.75 – 01.01.2027

Nutzerauftrag: ganzes Paket auf notwendige Dateien und Ordner prüfen und verkleinern; normale WinZip-kompatible ZIP-Ausgabe bevorzugt. Ausgangsbasis bleibt der vollständige getestete Stand 1941b18109f7d4673641169a9f8a0e6303d6cde1. Keine Funktionen stillschweigend entfernen. Audio-/Video- und Sprachwerkzeuge bleiben vollständig nutzbar. Entwicklungspaket mit sämtlichen ausgelagerten Quellen separat liefern.

Messung des Ausgangsarchivs: 2.768 Dateien, 1.342.730.657 Bytes unkomprimiert; Anwendungscode 781.824 Bytes. Identifiziert: 99.082.711 Bytes 32-Bit-VLC, 459 inhaltlich identische doppelte Laufzeitdateien des USB-Helfers (168.018.104 Bytes), unnötige Fremdarchitekturen, separat aufzubewahrende Entwicklerquellen. Native Start-/Funktionsprüfungen nach Bereinigung sind verbindlich; Entpacken allein gilt nicht als Starttest.
