# Xbox Firmware Lab – Architekturentwurf

## Status

**Phase 0: Offline-Simulator.** Die Windows-App enthält ein versioniertes Konfigurationsschema und einen Validator. Er prüft Wertebereiche, serialisiert ein kleines JSON-Testpaket und berechnet einen SHA-256-Integritätswert. Es findet keine Kommunikation mit einem Controller statt.

Handelsübliche Xbox Wireless Controller stellen keine allgemeine, öffentlich unterstützte Schnittstelle bereit, mit der beliebige Drittanbieter-Firmware über USB oder Bluetooth installiert werden kann. USB- oder Bluetooth-Erkennung ist keine Berechtigung zum Schreiben der Controller-Firmware. Dieses Projekt versucht deshalb ausdrücklich nicht, den Bootloader zu umgehen oder herstellerspezifische Update-Schutzmechanismen zu verändern.

## Komponenten

- **Windows Companion App:** erkennt Geräte über die bereits vorhandene Windows-Geräteinventarisierung und verwaltet lokale Profile.
- **Configuration schema v1:** Sensitivity (1–10), Deadzone (0–30 %), ResponseCurve (Linear/Sanft/Direkt), VibrationPreference (0–100).
- **Sandbox validator:** validiert Schema und Wertebereiche, serialisiert ein kleines JSON-Testpaket und erzeugt einen SHA-256-Integritätswert.
- **Future transport adapter:** noch nicht implementiert. USB/Bluetooth-Eingabedaten und ein Firmware-Update-Kanal sind unterschiedliche Schnittstellen; ein Eingabegerät darf nicht als Update-Endpunkt behandelt werden.

## Sichere Entwicklungsphasen

1. **Phase 0 – Simulator (implementiert):** Offline-Validierung ohne Gerätezugriff.
2. **Phase 1 – Read-only Geräteprüfung:** zuverlässige Modell-/Hardware-ID-Erkennung und Live-Eingabe-Monitoring über dokumentierte Windows-Schnittstellen, ohne Eingaben zu verändern.
3. **Phase 2 – Eigene Testhardware:** falls echte Firmware-Funktionen benötigt werden, Entwicklung auf einer separat beschafften, dokumentierten Mikrocontroller-Plattform mit eigenem USB/Bluetooth-HID-Design.
4. **Phase 3 – Sichere Updates für eigene Hardware:** signierte Images, Geräteidentität, Versions-/Rollback-Schutz, Stromausfall-Recovery, explizite Bestätigung und nachvollziehbare Update-Protokolle.

## Update-Sicherheitsanforderungen

Ein echter Updater wird erst gebaut, wenn Hardware und Bootloader dokumentiert und autorisiert sind. Er muss Signaturen vor dem Schreiben prüfen, Zielgerät und Hardware-Revision verifizieren, Paketgröße und Version begrenzen, niemals ein Image für ein anderes Modell flashen und einen Recovery-Pfad besitzen. Ein Hash allein beweist keine Authentizität; dafür ist eine Signatur mit einem vertrauenswürdigen öffentlichen Schlüssel nötig.

## Nicht enthalten

- Kein Flashen von Xbox-Originalcontroller-Firmware.
- Kein Bootloader-Zugriff, kein Firmware-Dump und kein Umgehen von Signaturprüfungen.
- Kein virtueller Xbox-Controller-Treiber und keine automatische Eingabe-Injektion in Spiele.
- Keine Behauptung, dass gespeicherte Profilwerte bereits in Spielen oder auf dem Controller aktiv sind.
