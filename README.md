# Kompakte Paketrevision zu Studio v0.65.75 – 01.01.2027

Prüfauftrag: Dateibestand und Abhängigkeiten prüfen, Dateianzahl und Paketgröße senken, alle bestehenden Programmfunktionen erhalten. Das Programmpaket ist allein lauffähig. Entwicklerquellen und Drittanbieterquellarchive werden in einem separaten Entwicklungspaket mitgeliefert.

Die Bereinigung ist als Skript in `Packaging/compact.py` nachvollziehbar. Entfernt werden ausschließlich Binärdateien fremder CPU-Architekturen; byteidentische .NET-Dateien des USB-Hilfsprogramms werden gemeinsam mit der Hauptanwendung genutzt. Die deutsche Oberfläche und neutralen englischen Frameworkressourcen bleiben vorhanden, zusätzliche Frameworkübersetzungen werden im Entwicklungspaket aufbewahrt. Mehrsprachige Spracherkennung und sämtliche x64-Codecs bleiben erhalten. Keine unkontrollierte Kürzung der .NET-Laufzeit.

Prüfung: echte veröffentlichte EXE starten; USB-Hilfsprogramm ohne installiertes .NET starten und Selbsttests ausführen; native USB-Bibliotheken laden; VLC, WebView, Audio-Werkzeuge und beide lokalen Sprachwege prüfen; gewöhnliches Deflate-ZIP mit Windows entpacken und die dortige EXE starten. Entpackzeit und Dateibestand werden gemessen. Keine Behauptung eines Tests mit einem physisch angeschlossenen iPhone.

Die eigentliche iPhone-Übertragungslogik, Titelliste und Gestaltung bleiben unverändert. Der Diagnoseordner des separaten USB-Hilfsprogramms bleibt bei seinem EXE-Pfad, auch wenn es die gemeinsame Laufzeit nutzt.

---

# Musikbox-Werkstatt Studio v0.65.75

Projektstand: 29.12.2026. Grundlage ist der vollständige Quellstand v0.65.74 einschließlich Ordner-/Albumcover-Export, Wunschlisten und Importkorrekturen. Die in v0.65.68 ausgelieferte numerische Tracksortierung und alphabetische Titelsortierung innerhalb eines Interpreten bleiben enthalten.

- Spaltenüberschriften lassen sich mit gehaltener linker Maustaste verschieben. Die vollständige Reihenfolge wird nach dem Verschieben einmal gespeichert, statt während der internen Umordnung viele Zwischenstände auf die Festplatte zu schreiben. Auswahl und Bildlauf bleiben erhalten.
- Rechtsklick öffnet das Kontextmenü und erhält eine bestehende Mehrfachauswahl sowie deren aktive Zelle.
- Doppelklick auf das Cover bei „Aktueller Titel“ öffnet das Singlecover aus den Titelinformationen bzw. der MP3. Ein Ordner-/Albumcover wird dort nicht ersatzweise verwendet. Suche und lokale Bildauswahl werden erst mit „Übernehmen“ gespeichert.
- Die violette Trennkante direkt über der Titelliste lässt sich mit gehaltener linker Maustaste nach oben oder unten ziehen. MP3-Tag-Editierung, Lautstärkeanpassung, Musikschneiden und Audiobearbeitung speichern jeweils ihre eigene Höhe in Daten/Fensterlayout.json. Es entstehen keine zusätzlichen Scrollflächen im Werkzeugbereich.
- Musikschneiden und Audiobearbeitung zeigen verarbeitete Dateien, Gesamtzahl, Prozent, laufenden Titel und Laufzeit. Abbruch und Fehler bleiben erkennbar. Ausgabedateien entstehen weiterhin als Kopien; der vollständige Abschluss wird erst nach Bereitstellung des Ausgabeordners angezeigt.

Die Änderung betrifft keine iPhone-Übertragungslogik. Neue Windows-Regressionsprüfungen: Interaction75 (echte Mausnachrichten, Kontextmenü, Cover-Doppelklick, getrennte Höhen und Neustart) sowie AudioProgress75 (echtes FFmpeg/fre:ac, sichtbare Fortschrittsanzeige und unveränderte Quelldateien). Die Testergebnisse werden im Komplettpaket mitgeliefert.

Start: ZIP vollständig entpacken und Musikbox-Werkstatt-Studio.exe im Hauptordner starten. Programm, Werkzeuge, Daten, Dokumentation und Quellcode gehören zum portablen Paket.

---

# Musikbox-Werkstatt Studio v0.65.48

C# / .NET 8 / Windows Forms, portable Windows x64. Grundlage: GitHub `jsxxl2003/Musikbox`, `main`, Ausgangscommit `0e4bff9`. Das bestehende Anthrazit-Lila-Studio und die gemeinsame Titelliste bleiben erhalten.

## Start und Paket

Das GitHub-Actions-Artefakt `MW-065-48` (Download `MW-065-48.zip`) vollstaendig in einen neuen Ordner entpacken. Die ZIP-Datei enthaelt Anwendung, Werkzeuge, Quellcode und Pruefbericht gemeinsam, ohne ein zweites ZIP im ZIP. `Musikbox-Werkstatt-Studio.exe` im Hauptordner starten. `Programm`, `Werkzeuge`, `Daten`, `Dokumentation` und `Quellcode` gehören zusammen. Bisherige Einstellungen bei geschlossenem Programm über den bisherigen Ordner `Daten` übernehmen. Originaldateien enthalten weiterhin ihre gespeicherten Tags und Cover.

## Nachkorrektur vom 08.11.2026

- Nach dem Coverwechsel bleibt eine ausstehende Neuladung als solche markiert. Mehrere unmittelbar aufeinanderfolgende Anzeigeaktualisierungen können dadurch nicht das alte Cover aus dem Cache zurückholen. Titelkarte und Player laden das neue Cover getrennt und passend zum jeweiligen Titel.
- Neue Suchergebnisse erscheinen nach Trefferqualität. Eine genaue Titelübereinstimmung wie „Neon Moon“ steht vor unscharfen Treffern, auch wenn zuvor nach Ordner sortiert war. Die neue Ergebnisliste startet oben; beim Leeren der Suche wird die vorherige Sortierung wiederhergestellt.
- Der Mikrofonstatus steht sichtbar unter dem Suchfeld, auch wenn dort bereits Text steht. Der Mikrofonbutton bleibt während des Gerätestarts bedienbar. X und ein erneuter Klick beenden die Sprachsitzung; der Suchtext bleibt erhalten. Ein nicht reagierender Gerätestart endet nach zehn Sekunden mit einer konkreten Fehlermeldung.
- Physisches Mikrofon und tatsächliche Whisper-Erkennung auf Jens Rechner sind weiterhin nicht hier abgenommen. Die automatisierten Windows-Tests verwenden ein austauschbares Aufnahmegerät und prüfen den echten Controller-/Oberflächenablauf.

## Korrekturen dieses Prüfstands

- Nur noch eine zentrale Player-Timer-Verarbeitung; automatische Weiterschaltung folgt der sichtbaren Sortierung beziehungsweise einer aktiven Wiedergabeliste. Der nächste sichtbare Titel wird markiert und eingeblendet, am Listenende endet die automatische Wiedergabe.
- Die Sortierbedienung liest Spalte und Richtung aus der aktiven Liste. Ereignisse der unsichtbaren Liste verändern die gewählte Sortierspalte nicht mehr. Titel- und Ordnerzustände bleiben getrennt.
- Audio-Protokolle erscheinen erst bei Ausgabe als kompakte Fläche; Status, Fehler und Abbruchmeldungen bleiben sichtbar. Keine leere Füllfläche über der gemeinsamen Liste. In fre:ac und FFmpeg steht der Zielpfad vor „Speicherort wählen“.
- Dropdowns zeichnen ihre gesamte eigene Fläche einschließlich Pfeil und Rahmen vor jeder nativen Zeichnung; es gibt keinen zweiten darübergelegten Zeichenlauf. Die Scrollanbindung verändert während WM_PAINT kein Layout mehr. Listen passen ihre Höhe nicht zusätzlich auf ganze Einträge an; unveränderte Scrollbereiche werden nicht erneut invalidiert.
- Beim Kategorienwechsel wird der Listenstand nach dem endgültigen Layout wiederhergestellt. Auch bei schmalem Fenster bleiben echte Titelzeilen unter den Werkzeugen; längere Werkzeugzeilen verwenden ihren eigenen Bildlauf.
- Die Metadaten-Feldauswahl verwendet jetzt ebenfalls die Studio-Scrollanbindung. Sofortiges Speichern nach An-/Abwahl berücksichtigt bereits die neue Auswahl. Vorhandene Korrekturen für Coversuche, Vorschaubild und Dropdown-Zeichenablauf sind erhalten.
- Verbleibende helle Initialfarben in Tabellen/Seitenbereichen wurden beseitigt; Cover-Designer-Aktionen verwenden Studio-Schaltflächen.
- Projektverweise und Prüfskripte passen zur tatsächlichen Repository-Struktur. GitHub Actions führt zusätzlich zum Build Logik-, Sprachsitzungs- und Windows-Steuerelementprüfungen aus.
- Portable Veröffentlichung erzeugt wieder den vorgesehenen Hauptordner mit einer Startdatei und separatem `Programm`-Ordner. Das vollständige Übergabepaket enthält auch Werkzeuge, Quellen und Prüfbericht.

## Neubau und Prüfung

Windows mit .NET SDK 8: `Quellcode/Neu-bauen.cmd` oder `Quellcode/Bauen.ps1`. Die Werkzeuge werden aus dem benachbarten vollständigen `Werkzeuge`-Ordner übernommen. Für einen reinen Repository-Checkout `Bauen.ps1 -WerkzeugePfad <vollständiger Werkzeugordner>` verwenden. Fehlende Komponenten führen zum Abbruch statt zu einem unvollständigen Paket.

`Pruefen.ps1 -QS` prüft Logik, Sprachsitzungen und Windows-Steuerelemente. `-Oberflaeche` prüft die Windows-Ansichten; `-Sprache` verwendet ein austauschbares Aufnahmegerät. Dateiprüfungen über `-Dateitags -Testmusikordner <eigener Testordner>` benötigen eigene MP3-/Bilddateien gemäß Skripthinweis. Keine Originalsammlung als Testdaten verwenden.

Die tatsächlichen Ergebnisse und offenen Abnahmen stehen in `Dokumentation/PRUEFBERICHT-v0.65.md`. Physisches Mikrofon, hörbare Wiedergabe und zeitliches Flackern auf Jens Ziel-PC sind durch simulierte Geräte und automatische Steuerelementprüfungen nicht nachgewiesen. Es wurden keine Testvideos erzeugt.

## GitHub Actions: vollstaendiges Paket

Der Workflow baut und prueft unter Windows. `Werkzeuge.ps1` stellt die festgelegten Werkzeugversionen inklusive Whisper-Basismodell bereit; ein Actions-Cache vermeidet wiederholte Downloads und Werkzeug-Builds. Kleine originale MP3Gain-Dateien sind samt LGPL-Quellen versioniert.

`Bauen.ps1` uebernimmt das vorhandene Publish-Ergebnis, alle versionierten Quelldateien und die aktuellen Pruefprotokolle. ZIP-Innenpfade duerfen hoechstens 120 Zeichen haben; das Archiv wird in einen langen Testpfad entpackt. Ein Fehler verhindert die Auslieferung. Die Datei `Dokumentation/Paket.txt` nennt Commit und Pfadpruefung.

## Kompakte Bereiche und feste Metadaten-Startansicht

Grosse Bereichsueberschriften und Einleitungstexte entfallen zentral in Bibliothek und Werkzeugseiten. Bedienelemente ruecken nach oben; die Navigation bezeichnet den aktuellen Bereich. Der Track-Nummern-Assistent ist wieder als eigener Button im Metadatenbereich vorhanden. Bei jedem Programmstart gelten Interpret, Titel, Album, Genre, Track, Jahr und Ordner in dieser Reihenfolge. Die Feldauswahl kann fuer die laufende Sitzung geaendert werden; gespeicherte Dateinamen-/Tag-Ausgabeformate bleiben erhalten. Windows-QS prueft diese Startansicht auch bei abweichend gespeichertem Ausgabeformat, die Bedienbarkeit und ueberlappungsfreie Lage des Assistenten sowie die kompakten Bereichskoepfe. Nachweis fuer diesen neuen Stand: zugehoeriger Actions-Lauf und mitgelieferte aktuelle QS-Protokolle.

Nutzerkorrektur: Der nicht angeforderte Button „Felder auswählen“ unter dem Track-Nummern-Assistenten ist entfernt; der reservierte Platz entfaellt ebenfalls. Die sieben Startfelder und der Assistent bleiben erhalten.

Das vereinbarte Rechtsklick-Kontextmenue zur Metadaten-Feldauswahl bleibt erhalten. Der zentrale Menustil wird jetzt auch vor den fruehen Rueckgaben fuer StudioPanel/StudioExact angewandt. Eigene Darstellung von Menuflaeche, Auswahl, Texfarbe und Bildrand verhindert weisse Systemfarben; der bildlose Metadatenmenueeintrag benoetigt keinen Iconrand. Der zusaetzliche Button bleibt entfernt. Windows-QS prueft das vorhandene Kontextmenue und dessen normale sowie ausgewaehlte Darstellung.

## v0.65 – Metadaten und Bibliotheksanschluss

Album-Interpret (`%albumartist%`) und CD-Nummer (`%discnumber%`, auch Nummer/Gesamtzahl) sind in der vorhandenen Feldauswahl, im Tag-Editor und als Spalten verfuegbar. Die bisherigen sieben Startfelder bleiben bestehen. Originalalbum und physischer Ordner werden getrennt behandelt. Video-Audio-Import uebernimmt den geoeffneten Bibliotheksordner und fuegt fertige Dateien zur vorhandenen Sammlung hinzu. Details und Pruefgrenzen: `Dokumentation/PROJEKTAKTE-v0.65.md` und `Dokumentation/PRUEFBERICHT-v0.65.md`.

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

## Nachkorrektur v0.65.6 – Auswahl vorhandener Metadatenwerte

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

Windows-QS prueft automatische Speicherung, Schliessen und echtes neues Hauptfenster mit nur Dateiname/Interpret/Titel in geaenderter Reihenfolge und eigenen Breiten, Uebernahme in einen frischen Versionsordner, zusaetzliche neue Spalte und Rueckgriff auf gueltige Einstellungen bei beschaedigter lokaler Datei. Dieser Auftrag wird zusammen mit der endungslosen Dateinamenanzeige in v0.65.14 ausgeliefert.

## Nachkorrektur v0.65.13 – MP3Gain sichtbar verarbeiten

Ursache der fehlenden Rueckmeldung: Der vorhandene Fortschrittsbalken wurde weder dem Modul hinzugefuegt noch eingeblendet. Trackverarbeitung meldete erst nach Gruppen von bis zu 32 Dateien Fortschritt. Jetzt werden Trackanalyse, Track-Gain und Undo je Datei verarbeitet; Albumverarbeitung behaelt die gemeinsame Albumgruppe. Sichtbarer Gesamtbalken, Dateizaehler, aktueller Titel/Aktion und Laufzeit sind ab Start vorhanden. Echte Prozentmeldungen der Engine werden aus stdout/stderr einschliesslich Wagenruecklauf live gelesen; solange die Engine noch nichts ausgibt, aktualisiert eine Lebensmeldung die Laufzeit. Kein erfundener Dateifortschritt. stdin wird geschlossen, damit der unsichtbare Prozess nicht auf Eingabe wartet. Doppelstarts sind gesperrt; Abbrechen bleibt bedienbar. Abschluss, Abbruch und Fehler bleiben im Modul sichtbar. Eine gegebenenfalls laufende ausgewaehlte Datei wird fuer Schreibaktionen im Player freigegeben und danach fortgesetzt.

Neue Windows-Pruefung mit dem tatsaechlich ausgelieferten mp3gain.exe und durch FFmpeg erzeugten MP3-Testtoenen: 47 Dateien mit sichtbarem Zwischenfortschritt, Bytegleichheit nach Analyse, Abbruch, Werkzeugfehler, Track-Gain bei 97 dB, echte Pegelaenderung per Nachmessung, Undo des gemessenen Pegels und gemeinsame Albumverarbeitung. Keine persoenlichen Musikdateien werden als Testdaten verwendet. Ausfuehrungsstatus: zugehoeriger Actions-Lauf und GainProgress13-Protokoll. Grundlage v0.65.12, GitHub 7329b449ba3acb055ea19f861aaea2a0af2710f6.

## Nachkorrektur v0.65.14 – CopyTrans oeffnet den Arbeitsordner

Der USB-Export verwendet die tatsaechlichen Quellordner der aktuellen Titelauswahl. Ohne markierte Titel werden die Titel der aktuell angezeigten Arbeitsliste verwendet, nicht ein alter Standard-Musikordner. Ordner werden direkt ueber Windows ShellExecute geoeffnet; die fehlerhaften Backslash-Anfuehrungszeichen in den bisherigen explorer.exe-Argumenten entfallen. Dadurch wird der vorhandene Musikordner direkt adressiert, auch bei Leerzeichen und Sonderzeichen. Bei mehreren Quellordnern werden diese jeweils einmal geoeffnet; die fruehere Fuenf-Ordner-Begrenzung mit manueller Nachsuche entfaellt. Der Dialog zeigt die konkreten Pfade. Die Export-Schaltflaeche heisst passend zum vorhandenen Weg „iPhone (CopyTrans)“. Die bestehende CopyTrans-Startsuche bleibt erhalten.

Die bisherige Windows-/Datei-/MP3Gain-Pruefkette wird erneut ausgefuehrt. Die reale CopyTrans-Installation und iPhone-Verbindung auf Jens PC sind hier nicht verfuegbar und damit nicht als End-to-End-abgenommen bezeichnet. Basis v0.65.13, GitHub fd36d9c3decf9aaf706e8fbb354493dc91fdb35a.

Weiter offener separater Wunsch: Favoritenstern in der Werkstatt mit Uebernahme als echter Apple-Music-Favorit fuer eigene, mit CopyTrans uebertragene MP3s. CopyTrans dokumentiert Wertungen; eine verifizierte Uebertragung des Apple-Favoritenstatus ist bislang nicht belegt. Nicht als implementiert oder automatisch kompatibel darstellen.

## Apple-Favoriten v0.65.15

Sternspalte in der gemeinsamen Titelliste (Bibliothek/MP3-Tag-Editierung): ★ setzen, nochmals anklicken zum Entfernen. Auswahl per Rechtsklick gemeinsam markieren/entfernen. Die Wahl bleibt lokal und im gespeicherten Projekt erhalten. Ein unberuehrter Titel hat keinen Uebertragungsauftrag.

„Apple-Favoriten uebernehmen“ rechts im Metadatenbereich oeffnet die USB-Uebernahme fuer ausgewaehlte Titel mit ausdruecklicher Favoritenwahl (ohne Auswahl: alle festgelegten Wuensche). iPhone anschliessen/entsperren, Music und CopyTrans fuer diesen Schritt schliessen. Nach „Auf iPhone uebernehmen“ werden Titel eindeutig nach Interpret/Titel/Album und gegebenenfalls Dauer zugeordnet und individuell geschrieben. Nicht auf dem iPhone vorhandene Titel zuerst wie bisher mit CopyTrans uebertragen. Der Favoritenstatus wird danach direkt vom iPhone gelesen; ein Dienstabschluss allein gilt nicht als Erfolg. Keine Abo-/Cloud-Anmeldung und keine Favoritenbearbeitung in CopyTrans.

Grundlage: am Nutzer-iPhone nachgewiesene Sternuebernahme fuer Amber Phoenix / Wildfire Heart mit Diagnose 0.5. Bekannte Cover-/Genius-Zusatzanforderungen werden jetzt beantwortet, ohne Audiodateien nachzuladen; unbekannte oder Audioanforderungen stoppen den Abschluss. Der neue integrierte Mehrtitelablauf ist automatisiert unter Windows geprueft, seine reale iPhone-Abnahme bleibt bis zum Nutzertest offen.

## Cover auf dem iPhone ergaenzen – v0.65.16

Genau einen MP3-Titel markieren. Im Cover-Studio oder per Rechtsklick „Cover auf iPhone uebernehmen“ waehlen. Verwendet wird das ausgewaehlte lokale Titelcover bzw. das eingebettete Cover; fehlt beides, kann eine JPEG-/PNG-Datei ausgewaehlt werden. Die Vorschau zeigt das fuer die Uebertragung vorbereitete Bild. Mit „Auf iPhone uebernehmen“ bei entsperrtem USB-iPhone starten; Music und CopyTrans waehrenddessen schliessen. Apple Music kann dabei auch das zugehoerige Albumcover aktualisieren.

Der erste Versuch ist auf einen bereits vorhandenen lokalen MP3-Titel begrenzt. Keine Musikdatei wird neu importiert, geloescht oder hochgeladen. Der bestehende ATC-Weg uebertraegt nur die beiden Cover-Metadatenfelder und das separat angeforderte JPEG. Farben/Transparenz werden fuer die Uebertragung in RGB-JPEG (max. 1600 Pixel Kantenlaenge) umgesetzt, lokale Musikdateien bleiben dabei unberuehrt. Vorher-Sicherung und Bericht liegen in Daten/Apple-Cover.

Erfolg setzt die zurueckgelesene Titelcover-Zuordnung, ein registriertes Coverobjekt und den bytegenauen Vergleich des auf dem iPhone gespeicherten Originals voraus. Musikmetadaten und Favoriten werden unabhaengig auf Erhalt geprueft. Windows-/Protokolltests sind vom erforderlichen ersten echten iPhone-Coverversuch zu unterscheiden. Bei Problemen ueber „Berichtordner oeffnen“ die Ergebnis-ZIP zurueckgeben.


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


## v0.65.48 · Geführte Vorbereitung und durchgängiger Mehrtitel-Export

Basis ist vollständige 0.65.30. Nutzer fordert Prüfung von Lautstärke, gewünschten Favoriten und Covern vor dem Versand mit direkter Weiterleitung zu den Bearbeitungsbereichen. Neuer dunkler Vorbereitungsdialog: drei bewusst bestätigte Punkte; Bearbeiten öffnet Lautstärkeanpassung, Favoritenspalte im Tag-Editor oder Coverzuweisung. Die Titelauswahl und bereits gegebenen Antworten bleiben beim Weg zur Bearbeitung erhalten. Neue Auswahl setzt die Antworten zurück. Kein automatisches Normalisieren oder Setzen von Sternen durch die Abfrage.

Bisher wartete jede Zwölfergruppe auch auf ihre Coverprüfung, bevor weitere MP3s starteten. Der neue produktive Serienablauf erhält die gesamte Auswahl in einem Auftrag/einer USB-Verbindung und sendet zuerst sämtliche MP3s und Sterne; die Coverphase folgt danach. Sicherheitsgrenzen für geordnetes Abbrechen bleiben intern zwischen Schreibgruppen bestehen. Jeder bestätigte Datenbankstand wird als Ausgangspunkt der nächsten Gruppe wiederverwendet; keine erneute Vorher-Kopie pro Gruppe. Bei 96 neuen Titeln mit 96 Covern: 17 statt zuvor 24 Datenbankaufnahmen. Die reale Dauer hängt vom Gerät ab und ist hier nicht gemessen. Coverfehler stoppen dadurch keine noch ausstehenden MP3s mehr. Sie bleiben echte Fehler und werden mit getrennten bestätigten MP3-/Coverzahlen angezeigt.

Abbrechen setzt einen lokalen Auftragshinweis; der Helfer stoppt vor der nächsten Audio-/Covergruppe, ohne einen laufenden Schreibvorgang abzuschießen. Fortschrittsbalken zeigt getrennte bestätigte MP3-/Coverzahlen. Gesamterfolg erfordert die angeforderte Titelanzahl und alle vorgesehenen Cover, auch wenn ein Helfer irrtümlich nur zwölf Titel als Erfolg melden sollte.

Neuer Test führt den tatsächlichen nativen Serienprozess mit einem austauschbaren SQLite-/USB-Transport für 96 MP3s mit 96 unterschiedlichen eingebetteten Covern unter einem gemeinsamen Albumnamen sowie individuellen Sternen aus. Interne Titelkennungen unterscheiden sich absichtlich von Sync-IDs. Geprüft werden durchgängige Audio-vor-Cover-Reihenfolge, acht Audio-/acht Cover-Schreibgruppen, 17 Aufnahmen, unveränderte lokale Dateien, Abbruch nach 24 bestätigten Titeln und ein simulierter Gerätefehler während der Coverphase nach bereits vollständig übertragenen 96 MP3s. Windows-Hauptfenstertest prüft Vorbereitung, alle drei Weiterleitungen und erhaltene 96er-Auswahl; echte iPhone-Prüfung bleibt offen. Der zuletzt konkrete Nutzerfehlerstand 0.65.30 ist angefragt und noch nicht geliefert; kein erfundener Hardware-Erfolgsnachweis.
