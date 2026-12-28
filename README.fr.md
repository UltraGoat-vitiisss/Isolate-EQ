# Isolate EQ — 0.4.0-beta.4

**Égaliseur audio par application pour Windows 11 x64.** Gratuit, sous licence MIT, par **UltraGoat-vitiisss**. [English](README.md)

## Fonctionnalités
Égaliseur stéréo 13 bandes, préampli, courbe de réponse, profils locaux, import JSON et texte Equalizer APO, association de profils aux applications, français/anglais, zone de notification et démarrage Windows optionnel. Aucune injection dans le jeu, aucun pilote maison, aucune télémétrie.

## Installation
1. Décompresse le ZIP de la bêta et lance l'installateur. Il est non signé ; le code source est fourni pour inspection/compilation. Aucun runtime .NET supplémentaire nécessaire.
2. Si VB-CABLE manque, sélectionne le composant **VB-CABLE** facultatif dans le setup. Il contient le ZIP officiel Pack 46 intact, vérifie son empreinte et la signature Windows du programme puis ouvre le véritable installateur VB-Audio avec les droits administrateur. Choisis Install Driver et redémarre Windows. C’est un pilote tiers donationware ; toutes les contributions sont bienvenues sur [www.vb-cable.com](https://www.vb-cable.com). Les installations déjà détectées restent intactes.
3. Garde tes écouteurs/DAC comme sortie Windows par défaut. Lance un son dans l'application cible, puis attribue **CABLE Input** (pas CABLE In 16 Ch) à elle seule dans Paramètres > Système > Son > Mélangeur de volume.
4. Dans Isolate EQ, choisis **CABLE Output** en entrée virtuelle et ton vrai casque/DAC en sortie. Démarre à faible volume avec 20 ms et des réglages prudents.
5. Pour ne plus utiliser l'égaliseur, remets d'abord la sortie de l'application sur Par défaut, puis arrête le moteur. Le bouton Restaurer le son direct guide vers le mélangeur : il ne modifie pas le routage lui-même.

Teste dans un navigateur avant un jeu. L'absence d'injection ne garantit pas la compatibilité avec tous les anti-cheats. La latence totale n'est pas mesurée. La bêta n'est pas signée ; vérifie le SHA-256 de la version et compile depuis les sources en cas de doute.

## Zone de notification
La croix masque la fenêtre dans la zone de notification Windows, sans interrompre le son ni les profils automatiques. Double-clique sur l'icône pour rouvrir. Clic droit → Quitter pour fermer réellement, notamment avant une mise à jour. L'option de réduction dans la zone de notification concerne séparément le bouton réduire.

## Profils
La liste des applications détectées recherche les applications ouvertes, les exécutables enregistrés dans Windows, les raccourcis du menu Démarrer et les installations locales connues (Apex, League of Legends, VALORANT, Counter-Strike 2). Sélectionne le jeu pour remplir automatiquement son exécutable. Actualise ou lance le jeu s'il manque. La liste n'est pas exhaustive ; la sélection manuelle reste disponible. La détection est locale et ne modifie pas le routage.
Crée des profils nommés, associe facultativement un exécutable et sauvegarde/modifie/exporte/importe via le panneau EQ. Formats natifs JSON, texte Equalizer APO avec PK et GraphicEQ. La conversion vers les 13 bandes fixes peut être approximative et demande confirmation. Les commandes non prises en charge sont rejetées. Ne route qu'une application à la fois vers le câble ; le mode auto n'est pas un traitement simultané indépendant. Il exige un couple de câbles reconnu et une session active identifiable. En l'absence de profil correspondant, il peut désactiver l'EQ, y compris le préampli : garde le volume bas.

## Architecture
Application → CABLE Input → VB-CABLE → CABLE Output → capture WASAPI → tampon stéréo borné → 13 filtres biquad + préampli → rééchantillonnage optionnel → WASAPI lecture → DAC. Les autres applications vont directement au DAC. Tout flux envoyé sur le câble est traité, sans filtrage PID ; le routage Windows est manuel. Les tampons 20/40/60 ms donnent une durée demandée, pas la latence totale. La dérive d'horloge peut entraîner des coupures prolongées. Pas de mise à jour automatique ni d'enregistrement audio.

## Compiler
Installe le SDK .NET 10 x64 puis, à la racine :
```powershell
dotnet build IsolateEQ.sln -c Release
dotnet run --project tests/DspChecks -c Release --no-build
dotnet run --project src/IsolateEQ -c Release
dotnet publish src/IsolateEQ -c Release -r win-x64 --self-contained true -o dist/windows-x64
```
Le workflow GitHub Actions crée l'installateur autonome et les notices de dépendances.

## Participer à la bêta
[Plan de test bilingue](docs/TESTING.md) · [Confidentialité](docs/PRIVACY.md) · [Sécurité](SECURITY.md) · [Historique](CHANGELOG.md) · [Licence MIT](LICENSE) · [Dépendances](THIRD-PARTY-NOTICES.md)

Profils, préférences et dernier diagnostic restent dans `%LOCALAPPDATA%\IsolateEQ`. La désinstallation les conserve, ainsi que VB-CABLE. Vérifie les informations personnelles avant de partager un diagnostic. Ouvre un ticket GitHub lorsque le dépôt sera publié.

[Guide des réglages de l’interface](docs/USER-GUIDE.fr.md)
