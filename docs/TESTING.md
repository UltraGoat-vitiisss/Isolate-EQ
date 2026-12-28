# Public beta acceptance / Validation de la bêta publique

Record Windows build, output device (USB, built-in, Bluetooth), driver sample rates, app version, result and reproduction steps. / Note la version Windows, le périphérique (USB, intégré, Bluetooth), les fréquences, la version de l'application, le résultat et les étapes.

- [ ] Clean Windows 11 x64 user account, install/uninstall without a separate .NET runtime. / Installation/désinstallation sur compte Windows 11 x64 sans runtime séparé.
- [ ] No VB-CABLE: setup guide appears; engine does not start without valid devices. / Sans VB-CABLE : guide visible, démarrage impossible sans périphériques valides.
- [ ] Install VB-CABLE from official website, refresh list, select cable + DAC. / Installer VB-CABLE depuis le site officiel, actualiser la liste, choisir câble + DAC.
- [ ] FR/EN switch on Save without restart: test both directions with engine stopped and running, verify labels, tray, graph, status and dialogs, preserve unsaved gains, selected profile, devices, automatic mode and cumulative counters; cancel settings and verify language stays unchanged; restart to verify persistence. Check layouts at 100%, 125%, 150%. / Changer FR/EN via Enregistrer sans relance, moteur arrêté puis actif, dans les deux sens ; vérifier libellés, tray, courbe, statuts et dialogues, conserver gains non sauvegardés, profil, périphériques, mode auto et compteurs ; annuler puis vérifier la langue inchangée ; relancer pour vérifier la persistance. Vérifier les échelles 100/125/150 %.
- [ ] Browser on cable, Discord/another app on DAC; vary EQ at low volume and confirm only browser changes. / Navigateur sur câble, Discord/autre sur DAC ; varier l'EQ à faible volume et vérifier l'isolation.
- [ ] Stop, confirm only routed application becomes silent, restore its Default output. / Arrêter, vérifier que seule l'appli routée est muette, remettre sa sortie Par défaut.
- [ ] Profile migration from 0.3; JSON import/export, PK/GraphicEQ import warning; auto switch with one active app, unknown and ambiguous sessions. / Migration 0.3, import/export et avertissement approximations, auto avec une appli, sessions inconnues/ambiguës.
- [ ] Run 30 minutes at 20/40/60 ms, log underflows and overflows, test 44.1/48 kHz and unplug/replug DAC. / 30 min à 20/40/60 ms, surveiller compteurs, tester 44,1/48 kHz et débranchement.
- [ ] Minimize/restore via tray, exit from tray, second launch blocked, optional startup starts engine stopped. / Réduire/restaurer, quitter, instance double bloquée, démarrage Windows moteur arrêté.
- [ ] Restore direct sound guide before exit; uninstall while closed, keep profiles and driver; reinstall and verify. / Restauration avant fermeture ; désinstaller à l'arrêt, conserver profils et pilote, réinstaller.
- [ ] Apex training range only after browser checks; confirm normal direct playback after restoring routing. / Stand de tir Apex après test navigateur ; confirmer retour au son direct.

- [ ] With engine running, click X; audio and automatic profiles continue, icon appears. Double-click restores UI. Right-click Exit; cancel and verify a later X still hides. Confirm exit and verify process stops. / Moteur actif, cliquer X, vérifier son et profils ; double-clic pour rouvrir, Quitter puis annuler et vérifier X, quitter réellement.
- [ ] Create/edit/import profile: check detection while Apex, League, VALORANT and CS2 are installed but closed (including custom drive); when running, refresh, confirm real game exe rather than its launcher. Check no duplicate names for same executable and manual entry works. / Créer/modifier/importer, vérifier jeux installés fermés et ouverts, disque secondaire, vrai .exe, absence de doublons et saisie manuelle.
- [ ] Close profile dialog during discovery, reopen; confirm responsiveness and preservation of manual edits while scanning. / Fermer pendant la recherche, rouvrir, vérifier réactivité et conservation de la saisie.

- [ ] Clean PC without VB-CABLE: select optional driver component, accept vendor UAC, click Install Driver, restart manually, verify CABLE Input and Output and preserve default physical output. / PC sans VB-CABLE : sélectionner le composant, accepter UAC, installer, redémarrer, vérifier les deux périphériques.
- [ ] Skip optional driver or decline UAC: Isolate EQ remains installed, no misleading success claim. / Ignorer le pilote ou refuser UAC : Isolate EQ reste installé.
- [ ] Existing VB-CABLE service (old or current): component is unchecked/read-only; test no removal or upgrade. / Pilote existant : composant désactivé, aucune suppression/mise à jour.
- [ ] Pack 46: CABLE In 16 Ch idle should not block auto profiles; active auxiliary session should pause auto. Verify two actual separate cables still prevent ambiguous auto switching. / Pack 46 : sortie 16 canaux inactive autorise l'auto, active elle le suspend ; plusieurs câbles restent ambigus.
- [ ] Uninstall Isolate EQ; verify VB-CABLE is preserved for other software. / Désinstaller Isolate EQ sans retirer VB-CABLE.

**Release gate / Condition de publication:** no blocking crashes, confirmed isolation and sound recovery on multiple Windows PCs; record measured latency separately, do not claim a number without measurement. / Aucun crash bloquant, isolation et récupération sur plusieurs PC Windows ; mesurer la latence séparément.
