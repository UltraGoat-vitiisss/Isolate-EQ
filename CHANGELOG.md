# Changelog / Historique

## Unreleased / À venir
- Fix manual profile selection regression caused by mutable selector item identity during live FR/EN bindings / Correction de la sélection manuelle des profils après le changement de langue instantané.

## 0.4.0-beta.4
- Live FR/EN switching on Save without restarting the application or audio engine / Changement de langue immédiat à l’enregistrement, sans redémarrage de l’application ni du moteur audio.
- FPS example: 500 Hz +2 dB and 8 kHz +1 dB; all other band values unchanged. Preamp -7.5 dB to leave small theoretical headroom for overlapping filters. Existing named profiles not migrated or overwritten.
- Bilingual user guide and importable FPS example included.

## 0.4.0-beta.3
- Optional official VB-CABLE driver package bundled unchanged, existing driver detection, SHA-256 and Authenticode checks, graphical vendor setup with UAC and restart instructions / Pilote officiel facultatif, paquet intact, détection, contrôles et installateur VB-Audio.
- Automatic profiles tolerate an idle extra 16-channel output; active secondary audio suspends automatic switching / Gestion de la sortie 16 canaux supplémentaire.
- DSP and audio playback engine unchanged / Moteur audio et DSP inchangés.

## 0.4.0-beta.2
- Close button hides in system tray; explicit Exit keeps the audio restoration warning / La croix masque la fenêtre, Quitter conserve l'avertissement audio.
- Background installed/running app detection and named list in profile dialogs / Détection locale en arrière-plan des applications et jeux, liste dans les profils.
- Manual executable selection remains available; engine unchanged / Sélection manuelle conservée, moteur inchangé.

## 0.4.0-beta.1
- MIT license / Licence MIT, UltraGoat-vitiisss.
- .NET 10 Windows x64, self-contained NSIS installer / installateur autonome.
- FR/EN interface and language preference / interface bilingue et préférence de langue.
- First-run setup guide, manual direct sound recovery / guide initial et restauration manuelle du son direct.
- Optional tray minimize and Windows startup, single instance / réduction tray et démarrage optionnels, instance unique.
- GitHub CI, issue template and beta test plan / CI GitHub, modèle de ticket et plan de test.
- Existing audio engine and profiles retained / moteur audio et profils conservés.

## 0.3
Named and app-associated profiles, text/JSON import/export, auto profile switching.
## 0.2.1
Playback adapter fix, async cached device enumeration.
## 0.2
WPF interface and live response graph.
## 0.1
Initial per-app virtual-cable prototype.
