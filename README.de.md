# SetupPulse

<img src="assets/branding/setuppulse.png" alt="SetupPulse-Icon" width="88" height="88">

**Monitor-Setups und Audiogeräte mit einer Tastenkombination wechseln.**

[English](README.md) · [Änderungen](CHANGELOG.md)

Ein PC am Schreibtisch und am Fernseher: Speichere für jede Situation die passende Monitoranordnung und Audiogeräte. Wechsle anschließend über die App, das Tray oder eine Tastenkombination.

Audiofavoriten funktionieren auch unabhängig. Wechsle zwischen Lautsprechern und Headset, während die Monitore bleiben.

![SetupPulse-Workspace](docs/images/workspace-demo.png)

_Beispiel mit simulierten Geräten. Neue Installationen beginnen ohne gespeicherte Setups._

## Funktionen

- **Monitor-Setups:** aktive Monitore, Hauptmonitor, Auflösung, Bildwiederholrate, Ausrichtung, Position und Skalierung festlegen.
- **Audio direkt im Setup:** erkannte Ausgabegeräte und Mikrofone ohne Favoritenpflicht auswählen, optional mit eigenem Anzeigenamen. Favorisieren ist bei Bedarf per Klick möglich.
- **Audiofavoriten:** Wiedergabe-, Mikrofon- und Kommunikationsgeräte wählen, optional mit Lautstärke und Stummschaltung. Unabhängig nutzen oder mit einem Setup verknüpfen.
- **Audio-Mixer:** Lautstärke und Stummschaltung für Geräte und Apps, gruppierte App-Sitzungen, Pegelanzeige und Ausgabezuordnung pro App. Schnellmixer per Tray-Klick; optional Lautstärke per Tray-Mausrad und eigene Mixer-Shortcuts.
- **Globale Shortcuts:** Setups und Audiofavoriten wechseln, ohne die App zu öffnen. Nummernblock und obere Ziffernreihe werden unterschieden.
- **Dunkles Tray-Menü:** aktuell passende Setups, Audiofavoriten und ihre Shortcuts erkennen.
- **Home Assistant:** optionale MQTT-Erkennung, separate Setup-/Audio-Auswahl per Dashboard oder Zigbee-Taster-Automation und Rückmeldung zu Wechseln und Fehlern. [Einrichtung](docs/HOME-ASSISTANT.md).
- **Updates:** direkt im Tool nach stabilen GitHub Releases suchen und sie mit Paketprüfung und erhaltenen Einstellungen installieren. [Update-Anleitung](docs/UPDATES.md).
- **Alltag:** optionaler Windows-Autostart, Hell-/Dunkel-/Systemmodus sowie Profilimport und -export.
- **Bestätigung und Rücksetzung:** neue Monitor-Setups, andere beteiligte Monitore oder einen anderen Hauptmonitor innerhalb von 90 Sekunden bestätigen. Kleine Anpassungen behalten die Bestätigung. Ohne eine erforderliche Bestätigung versucht SetupPulse, den vorherigen Zustand wiederherzustellen.

## Loslegen

Benötigt werden **Windows 11 x64** und die [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/en-us/microsoft-edge/webview2/).

Lade [**SetupPulse.exe**](https://github.com/Skyline311/SetupPulse/releases/latest/download/SetupPulse.exe) herunter und starte sie direkt. Versionshinweise und Prüfsummen stehen unter [Releases](https://github.com/Skyline311/SetupPulse/releases/latest). Quellcode, Entwicklungswerkzeuge oder ein .NET SDK werden nicht benötigt.

Mit einem fertigen Paket:

1. **SetupPulse.exe** an einem dauerhaften Ort speichern und starten.
2. **Setup erstellen** wählen, Monitore einstellen und bei Bedarf Ausgabegerät und Mikrofon direkt auswählen.
3. Einen Shortcut vergeben. Unter **Audio** lässt sich ein Gerät über **Favorisieren** zusätzlich mit eigenem Namen und Shortcut speichern.
4. **Setup speichern** anklicken, das Setup aktivieren und das Bild innerhalb von 90 Sekunden mit **Enter** bestätigen.

Bereits bestätigte Monitoranordnungen wechseln später direkt. Beispielsweise verwendet `Strg+Alt+Num2` den Nummernblock, `Strg+Alt+2` die obere Ziffernreihe.

Änderungen an Hz, Auflösung, Skalierung, Position, Ausrichtung oder verknüpftem Audio behalten die Bestätigung; das Monitor-Setup bleibt in Home Assistant verfügbar. Erforderliche Bestätigungsknöpfe erscheinen, sobald der Wechsel bereit ist.

Bleibt ein Audiogerät des Setups zunächst nicht verfügbar, wird der Monitorwechsel mit einer Warnung fortgesetzt. Nach der Monitorbestätigung versucht SetupPulse die gespeicherte Audioauswahl bis zu zwei weitere Minuten nachzuholen. Eine andere Setup-/Audioauswahl oder eine geänderte Monitoranordnung beendet den Versuch. Ein App-Neustart setzt ihn nicht fort.

Für unterschiedlich hohe Bildschirme bearbeitest du unter **Setups** die X-/Y-Positionen. Negatives Y verschiebt einen Monitor nach oben, positives Y nach unten. Speichere und aktiviere das Setup, um die Anordnung anzuwenden. Der Live-Höhenabgleich ist vorübergehend nicht verfügbar.

Das Schließen des Fensters lässt die App normalerweise im Tray laufen, erkennbar am weißen Pulse-Pfeil-Symbol auf transparentem Hintergrund. Ein einzelner Linksklick öffnet nach der kurzen Doppelklick-Frist ein kleines Schnellmixer-Fenster am Tray; ein Doppelklick öffnet das Hauptfenster. Escape oder ein Klick außerhalb schließt den Schnellmixer; **Voller Mixer** öffnet **Audio-Mixer**. Vollständig beenden über **Tray → Beenden**. Unter **Einstellungen → Bearbeiten** lassen sich **Mit Windows starten** und **Beim Windows-Start minimiert starten** einstellen. Beim manuellen Öffnen erscheint das Hauptfenster. Beim Starten oder Aufwachen wird kein Setup automatisch angewendet.

Unter **Audio-Mixer** regelst du Geräte und laufende Apps oder wählst deren Ausgabe. **Windows-Standard** entfernt die feste App-Zuordnung. Manche Apps übernehmen einen neuen Ausgang erst beim nächsten Start ihrer Audiowiedergabe. Die Mixer-Abfragen pausieren außerhalb einer Mixeransicht und bei verborgenem Fenster. Tray-Mausrad und zusätzliche Shortcuts sind unter **Einstellungen** optional aktivierbar.

## Stand und Hilfe

**Frühe Vorschau · 0.4.9.** Builds sind nicht signiert und benötigen breitere Hardwaretests. Wiederherstellung hängt von Windows, Treibern und angeschlossenen Geräten ab. Die Oberfläche ist derzeit deutschsprachig. Unter Einstellungen werden physische Bluetooth-Adapter und ihr Windows-Status angezeigt; Adapter-Umschaltung ist nicht enthalten.

Hinweise zu Gerätekompatibilität, Einstellungen und Wiederherstellung stehen unter [Fehlersuche](docs/TROUBLESHOOTING.md) auf Englisch. Für Fehlerberichte die Issue-Vorlagen verwenden; Sicherheitsmeldungen sind in [SECURITY.md](SECURITY.md) beschrieben.

## Entwicklung und Lizenz

Anleitungen zum Bauen, Testen und Mitwirken stehen in [CONTRIBUTING.md](CONTRIBUTING.md).

Autor und Ersteller: [Skyline311](https://github.com/Skyline311). Eigener Projektcode steht unter [MIT](LICENSE); Abhängigkeiten behalten ihre Lizenzen, siehe [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
