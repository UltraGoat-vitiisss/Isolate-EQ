> ARCHIVE HISTORIQUE v0.3 — les instructions d’installation et versions .NET ci-dessous sont obsolètes pour v0.4. Voir README.fr.md à la racine.

# Isolate EQ v0.3 — profils par application · Windows 11 x64

## Nouveautés v0.3

### Bibliothèque de profils
- Sélectionne « Nouveau » pour enregistrer les curseurs actuels dans un profil nommé. Tu peux associer un exécutable (ex. r5apex.exe) ou laisser ce champ vide.
- Choisis un profil dans la liste pour l’appliquer immédiatement. « Sauver » met à jour le profil sélectionné, ou crée un profil si aucun n’est sélectionné. « Modifier » change le nom et l’application ; « Supprimer » demande confirmation. « Exporter » sauvegarde les réglages actuels en JSON réimportable.
- Les profils sont conservés dans %LOCALAPPDATA%\IsolateEQ\profiles.json. Le profil de la v0.2.1, s’il existe, est migré en « Profil précédent » sans modifier profile.json. Une bibliothèque invalide n’est pas écrasée.
- Un seul profil automatique est autorisé par nom d’exécutable (plusieurs profils manuels restent possibles).

### Importer un profil
1. Clique sur « Importer ». Donne un nom au profil et, facultativement, le nom du processus associé.
2. Colle le texte, glisse un fichier sur la zone d’import ou utilise « Choisir un fichier ».
3. Clique sur Importer pour valider ; s’il faut convertir la réponse vers les 13 bandes fixes, une boîte affiche l’approximation et demande confirmation.

Formats pris en charge : JSON Isolate EQ (Gains, Preamp, Enabled) ; Equalizer APO texte (Preamp, GraphicEQ, filtres ON PK Fc/Gain/Q et OFF). Exemples dans Examples/. Les fichiers .peace natifs, autres types de filtres (shelf, passe-haut, etc.), directives Include/Device/Channel et mélanges GraphicEQ+PK ne sont pas interprétés. Exporte plutôt le profil en texte Equalizer APO. Les gains sont limités à ±12 dB et le préampli à -24 à 0 dB. L’import de filtres correspondant aux 13 centres et Q=1,4 est exact ; d’autres filtres PK et GraphicEQ sont ajustés approximativement à la réponse des filtres fixes à 48 kHz. Les curseurs acceptent maintenant des pas de 0,1 dB ; les profils JSON conservent leurs valeurs.

### Profils automatiques
1. Crée un profil pour chaque application, en utilisant le vrai nom de son exécutable. Tu peux choisir directement le fichier .exe dans la boîte de création.
2. Route une seule application à la fois vers CABLE Input dans le mélangeur Windows. Les autres applications restent sur le DAC. Démarre Isolate EQ et active « Profil auto ».
3. Isolate EQ interroge en arrière-plan les sessions audio actives du câble de lecture toutes les deux secondes et applique le profil correspondant. Si aucun profil ne correspond à la seule application active, l’EQ passe en bypass (baisse le volume au préalable : le bypass retire aussi le préampli). Si plusieurs applications sont détectées, l’auto est suspendu et le profil actuel reste en place. Les modifications non sauvegardées suspendent aussi le basculement automatique.
4. Sélectionner un profil manuellement désactive le mode auto. Le mode auto est désactivé au démarrage de l’application et nécessite un seul couple VB-CABLE détecté.

Limite : aucun routage automatique des applications ni traitement simultané indépendant de plusieurs applications sur le même câble. Le moteur fonctionne exactement comme la version précédente. Les sessions WASAPI sont validées au niveau compilation, mais la détection réelle sous Windows doit encore être testée.


## Correctifs v0.2.1
- Correction du crash « Source array type cannot be assigned to destination array type. » : remplacement de SampleToWaveProvider par un adaptateur qui effectue une copie explicite de vrais échantillons float vers le tampon d’octets. Le test de régression reproduit l’ancien crash et vérifie le nouveau chemin audio, à fréquence identique et après rééchantillonnage.
- Recherche des périphériques en arrière-plan, noms et identifiants mis en cache. Plus de lecture COM lors de l’ouverture ou de l’affichage du sélecteur. Menu déroulant sans animation, virtualisé et élargi.
- En cas d’erreur audio ou de détection, un diagnostic local est écrit dans %LOCALAPPDATA%\IsolateEQ\last-error.txt. Aucun enregistrement audio.
- Les filtres, profils, réglages et design restent les mêmes. Ferme l’ancienne version avant de démarrer la nouvelle.


## Nouveautés v0.2
- Interface WPF native, thème anthracite et accent menthe, routage à gauche, réglages à droite.
- Courbe théorique calculée des 13 filtres et du préampli, axe de fréquence logarithmique : pas un spectre du son joué. La courbe se met à jour immédiatement, et est neutre en bypass.
- Fréquence réelle du flux utilisée après démarrage ; 48 kHz affiché avant démarrage.
- Faders personnalisés ; double-clic sur une bande pour la remettre à zéro.
- État du moteur séparé du bypass EQ, crête d’entrée en dBFS, diagnostics séparés dans des compteurs.
- Lors de la v0.2, le moteur audio et DSP étaient inchangés par rapport à la v0.1. La v0.2.1 corrige uniquement le chemin de lecture audio et la gestion des périphériques, sans modifier les filtres ni le tampon. Même câble virtuel et même routage.
- Le fichier de profil v0.1 reste compatible. Le bouton Charger récupère le profil précédemment sauvé.
- Lance Windows-x64/IsolateEQ.exe sans réinstaller les dépendances si la v0.1 fonctionne déjà. Ferme l’ancien logiciel avant de lancer celui-ci.


## 1. Architecture et limites
Apex (ou une autre application choisie) → **CABLE Input** (lecture Windows) → pilote VB-CABLE → **CABLE Output** (enregistrement Windows) → WASAPI Capture → tampon stéréo borné → 13 filtres peaking biquad (Q = 1,4) + préampli → rééchantillonnage si nécessaire → WASAPI Out partagé → DAC / écouteurs.

Les autres applications vont directement vers la sortie physique. Ce prototype traite **tout** ce qui arrive sur le câble dédié : l'isolation dépend donc du routage correct dans Windows, et non d'un filtre PID. Ne route qu'une application vers ce câble. Aucun pilote personnalisé, injection DLL, hook, lecture mémoire de jeu, modification de fichiers de jeu ou accès micro physique. Aucun enregistrement audio sur disque ni réseau. L'application ne change pas automatiquement le routage de Windows. Le pilote VB-CABLE est une dépendance tierce à installer séparément, uniquement depuis son site officiel. Aucun engagement de compatibilité anti-cheat universelle.

La capture par processus (Microsoft ApplicationLoopback) existe sur Windows, mais ne supprime pas le flux original. Ce prototype choisit le routage par câble pour rendre le remplacement du son possible sans double écoute. Le mode partagé autorise Discord/Spotify à jouer sur le DAC en même temps.

Sources techniques :
- https://learn.microsoft.com/en-us/samples/microsoft/windows-classic-samples/applicationloopbackaudio-sample/
- https://learn.microsoft.com/en-us/windows/win32/coreaudio/loopback-recording
- https://vb-audio.com/Cable/
- https://www.nuget.org/packages/NAudio/2.2.1
- https://naudio.github.io/NAudio/docs/WasapiOut.html

## 2. Installation
1. Windows 11, x64, sortie stéréo.
2. Télécharge VB-CABLE depuis https://vb-audio.com/Cable/ (pilote tiers ; voir conditions de licence sur le site). Décompresse et utilise son installateur 64 bits en administrateur. Redémarre si demandé. Ne réinstalle pas s'il est déjà présent.
3. Installe le **SDK .NET 8 x64** depuis https://dotnet.microsoft.com/download/dotnet/8.0. Pour ouvrir l'exécutable publié framework-dependent, seul le runtime **.NET Desktop 8 x64** est nécessaire.
4. Décompresse toute l’archive dans un dossier de ton choix. **Pour tester sans compiler**, ouvre Windows-x64 puis double-clique sur IsolateEQ.exe (conserve les DLL à côté). Il s’agit d’un prototype non signé et non installé ; Windows peut afficher un avertissement. Tu peux toujours compiler toi-même à partir du code source plutôt que lancer le binaire.

**Pour compiler**, ouvre PowerShell dans le dossier contenant IsolateEQ.sln.

```powershell
dotnet --version
dotnet restore .\IsolateEQ.sln
dotnet build .\IsolateEQ.sln -c Release
dotnet run --project .\src\IsolateEQ -c Release
```

Tu peux aussi ouvrir IsolateEQ.sln dans Visual Studio 2022 avec la charge de travail Développement Desktop .NET (version prenant en charge .NET 8). Des scripts build.cmd et run.cmd sont inclus pour le SDK. L'application n'a pas besoin de droits administrateur.

## 3. Premier test : navigateur/VLC avant Apex
1. Baisse le volume physique pour éviter un niveau soudain. Désactive temporairement Equalizer APO/Peace sur le DAC (ou sélectionne un profil réellement neutre avec préampli à 0), ainsi que toute autre amélioration audio globale, afin de comparer le résultat. Tu pourras réactiver ton EQ quotidien plus tard : il s'appliquera en plus à la sortie traitée et aux autres applications.
2. Dans Paramètres > Système > Son, choisis tes écouteurs/DAC USB comme sortie Windows par défaut, y compris les périphériques par défaut de communication. Ne choisis PAS CABLE Input comme périphérique par défaut.
3. Dans les propriétés avancées des périphériques, choisis si possible **2 canaux, 48 kHz** pour CABLE Input/CABLE Output et le DAC. Décoche, si présent, le mode exclusif pour le test et désactive « Écouter ce périphérique » pour CABLE Output. Vérifie que le câble n'est pas muet et que ses niveaux ne sont pas à zéro.
4. Lance un son dans l'application cible (une vidéo dans Brave par exemple). Ouvre Paramètres > Système > Son > Mélangeur de volume, ou le bouton « Mélangeur Windows ». Dans la liste des applications, sélectionne uniquement cette appli et choisis **CABLE Input (VB-Audio Virtual Cable)** comme sortie. Les autres applications doivent rester sur le DAC. Redémarre l'application cible si elle ignore le changement.
5. Ouvre Isolate EQ. Choisis l'entrée **CABLE Output (VB-Audio Virtual Cable)**, et la sortie correspondant au DAC USB qui alimente tes Kiwi Ears Cadenza II (pas le nom des IEM s'il n'est pas affiché). Démarre sur 20 ms, volume physique bas.
6. Mets le préampli à -6 dB, puis varie fortement 250 Hz ou 3 kHz pendant un court test. Le son cible doit changer ; Discord / une autre application sur le DAC doit rester inchangé. Le bouton « Égalisation active » désactive aussi le préampli : baisse d'abord le volume pour la comparaison. Le preset « FPS (exemple) » est seulement indicatif, pas le profil Peace exact. Le garde-fou écrête à ±1 ; si le compteur augmente, réduis le préampli. Il ne garantit pas la sécurité auditive.
7. Appuie sur Arrêter : seule la cible devrait devenir silencieuse, les autres applications doivent rester audibles. Ceci prouve l'absence de trajet audio original audible. Si la cible reste audible, vérifie le routage et « Écouter ce périphérique ».
8. Pour retrouver le son normal, remets la sortie de l'application cible sur **Par défaut** dans le mélangeur Windows. Cette étape est indispensable si Isolate EQ est fermé ou si le moteur échoue.

## 4. Test Apex
Après réussite du test précédent, lance Apex, attends l'audio du lobby, sélectionne Apex (ou son processus audio affiché par Windows) dans le mélangeur, attribue CABLE Input et laisse Discord directement sur le DAC. Teste d'abord dans le stand de tir. Si le jeu n'adopte pas la nouvelle sortie, redémarre-le après réglage. Ne modifie pas les paramètres de l'anti-cheat. En cas d'anomalie, arrête l'application et restaure le routage normal.

Les 13 centres sont 31, 63, 125, 250, 500, 1000, 2000, 3000, 4000, 6000, 8000, 12000 et 16000 Hz. Les fréquences exactes et les Q du profil Peace ne sont pas connus ici ; on pourra les reproduire à partir d'un export fourni. Les réglages se modifient en direct, avec transition de 256 trames entre filtres. Enregistre et charge des profils nommés via la bibliothèque de profils.

## 5. Latence et diagnostics
20/40/60 ms est la durée de tampon **demandée** à WASAPI pour la capture et la lecture, pas la latence totale. Le pilote virtuel, le moteur Windows, le tampon logiciel et le DAC y contribuent. La file bornée évite une accumulation illimitée et abandonne des trames anciennes si elle déborde. Deux horloges indépendantes peuvent dériver : ce prototype n'implémente pas encore de compensation adaptative. En cas de clics/coupures, teste 40 puis 60 ms et vérifie les compteurs. Une fréquence identique sur les périphériques évite le rééchantillonnage logiciel ; sinon WDL convertit vers le taux de sortie. Des pertes persistantes restent un défaut à corriger.

- « file » = quantité de trames actuellement dans le tampon logiciel, convertie en ms ; ce n'est pas la latence de bout en bout.
- « reçues » = trames stéréo capturées ; « vides » = trames remplacées par silence (inclut le démarrage) ; « perdues » = trames abandonnées par débordement ; « écrêtées » = échantillons L/R saturés.
- Jauge « Entrée » = crête du signal entrant, avant EQ.
- Pour mesurer la latence réelle : sur un téléphone, filme en 120/240 fps une application de test qui affiche un flash et émet un clic simultanément, écouteurs/speaker à proximité du micro du téléphone, volume prudent. Compare plusieurs essais en sortie directe puis via Isolate EQ sur le même appareil. La différence approximative est la latence ajoutée ; ce test n'est pas une mesure de laboratoire.
- Fais tourner le son 10 minutes et note si les compteurs de pertes ou de vides augmentent continuellement. Si c'est le cas, nous ajusterons le moteur.

## 6. Tests DSP hors Windows
```powershell
dotnet run --project .\tests\DspChecks -c Release
```
Le programme teste l'EQ neutre, gain 3 kHz, réponse hors bande, séparation stéréo, bypass, saturation, transition temps réel, impulsions à quatre taux et comportement du tampon, ainsi que l’accord entre la courbe théorique et le DSP mesuré. Ne teste pas WASAPI, le pilote ou la latence physique.

## 7. Remise à zéro / sécurité
Fermer Isolate EQ ne rétablit pas automatiquement la sortie de l'application cible. Remets celle-ci sur Par défaut dans le mélangeur. Pas de service de démarrage, pas d'injection, pas de modification des paramètres système par Isolate EQ. Ne désinstalle le pilote que si tu ne souhaites plus l'utiliser, via son installateur officiel ou les paramètres Windows. Si les périphériques audio changent pendant le fonctionnement, arrête le moteur, actualise puis redémarre.

## 8. Structure
- src/IsolateEQ : interface WPF, moteur WASAPI et DSP.
- tests/DspChecks : tests autonomes du DSP, de la lecture NAudio, de l’import et des profils (sans WASAPI).
- IsolateEQ.sln : solution Visual Studio.
- build.cmd / run.cmd : compilation et lancement local.

## 9. Vérification du livrable
Compilation Release avec .NET SDK 8.0.428, cible Windows x64, 0 erreur / 0 avertissement ; publication framework-dependent réussie. 37 tests DSP, réponse théorique, lecture, import et persistance exécutés dans notre environnement Linux. Le crash de l’ancien adaptateur est reproduit ; les tests du nouveau chemin audio passent. Le XAML WPF est compilé. Pas de test audio WASAPI ni de validation visuelle Windows possible dans cet environnement. Voir validation.txt.
