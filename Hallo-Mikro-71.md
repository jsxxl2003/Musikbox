# Hallo Mikro und die Warteliste

In Hallo Mikro unter Musikwünsche auf „An Musikbox senden“ tippen. Beim ersten Mal den Zugriff auf das lokale Netzwerk erlauben. Die persönliche IPA und die Werkstatt unter dem zugehörigen Windows-Konto verwenden. Die IPA privat aufbewahren.

Die Werkstatt muss geöffnet sein. Im gleichen privaten WLAN (IPv4, Bonjour, keine Geräteisolierung) wird die Liste mit Interpret und Titel automatisch abgeholt, solange Hallo Mikro entsperrt im Vordergrund ist. Ein erneuter Tipp ersetzt den vorgemerkten Versand durch die aktuelle Liste. Die Originale bleiben auf dem iPhone. Bereits vorhandene Titel behalten ihre Notizen.

Die Kopplung liegt im Windows-Benutzerprofil unter LocalAppData/Musikbox-Werkstatt/HalloMikro.key. Der Schlüssel ist mit Windows DPAPI geschützt und wird bei Folgeversionen wiederverwendet. Er gehört niemals ins Repository.
