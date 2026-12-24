# Website und Changelog

- Website Code in einem GitHub Repository bereitstellen, damit die Seite über Netlify gehostet werden kann.
- Anmeldung über Discord OAuth einrichten. Nur die Discord Konten von Shawty und Snypez dürfen Changelog Einträge erstellen und bearbeiten; die erlaubten Discord Benutzer IDs werden über Netlify Umgebungsvariablen konfiguriert.
- Changelog Einträge dauerhaft speichern und öffentlich lesbar als versionierte JSON API ausgeben.
- Claudestrap liest die Einträge von dieser API und zeigt sie in der App an. Bei Netzfehlern bleiben zuletzt geladene Einträge verfügbar.
- Vor dem Veröffentlichen Domain, Discord App, beide Benutzer IDs und Speicherort der Einträge festlegen. Zugangsdaten bleiben außerhalb des Repositorys.
