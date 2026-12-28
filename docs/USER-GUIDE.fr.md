# Guide de l'interface — Isolate EQ

## Routage et moteur
Garde ton casque/DAC comme sortie Windows par défaut. Dans le mélangeur Windows, envoie seulement le jeu vers **CABLE Input** (pas CABLE In 16 Ch). Dans Isolate EQ, choisis **CABLE Output** en entrée virtuelle et le casque/DAC en sortie physique. Actualiser relit la liste des périphériques. Démarrer ouvre le traitement WASAPI en stéréo ; Arrêter coupe ce chemin, pas le routage Windows. Remettre le jeu sur la sortie par défaut via Restaurer le son direct/mélangeur pour retrouver le son direct. Le guide de configuration rappelle ces étapes.

## Tampon WASAPI
20/40/60 ms est la durée de tampon demandée aux interfaces de capture et de lecture audio Windows, pas une mesure de la latence totale. 20 ms : choix initial pour les jeux si stable. 40 ms : compromis si coupures/craquements. 60 ms : davantage de marge si 40 ms est instable. Arrêter le moteur avant de modifier. Le chemin VB-CABLE, le tampon logiciel, les périphériques et le mixeur contribuent également à la latence. Le tampon ne change pas la courbe EQ.

## Égaliseur
- **Actif / Bypass** : active ou contourne les 13 filtres et le préampli ; le moteur et le routage restent actifs. Un bypass peut augmenter le volume car il retire le préampli : réduire le volume physique avant de comparer.
- **Courbe théorique** : réponse combinée des filtres et du préampli (pas le spectre en temps réel du jeu). Au-dessus de 0 dB : amplification relative à l'entrée ; en dessous : atténuation. Les filtres se chevauchent.
- **Gain par bande** : ajustement de -12 à +12 dB autour des fréquences affichées. 31–125 Hz graves/profondeur, 250–500 Hz corps, 1–4 kHz présence/attaque, 6–16 kHz détails/aigus. Les sons du jeu se recouvrent ; aucun filtre ne peut isoler uniquement les pas ou les tirs.
- **Préampli** : atténuation globale avant les filtres (-24 à 0 dB). Réduit le risque d'écrêtage dû aux boosts ; ce n'est pas le volume matériel. La v0.4.0-beta.4 utilise -7,5 dB pour le preset FPS (500 Hz +2 dB, 8 kHz +1 dB, autres bandes inchangées). La réponse théorique stationnaire est légèrement sous 0 dB, mais les transitoires peuvent encore saturer. Surveille Écrêtées.
- **Neutre** : tous les gains à zéro, préampli à zéro, égaliseur actif.
- **FPS (exemple)** : charge le preset indicatif ; ce n'est ni une mesure du jeu ni une garantie de meilleures performances.

## Profils
Liste : choisir un profil enregistré. Nouveau : nommer les réglages actuels et associer facultativement une application détectée. Importer : JSON natif ou texte APO (approximation si nécessaire). Modifier : renommer ou changer l'association du profil. Supprimer : retirer le profil de la bibliothèque, curseurs conservés. Sauver : mettre à jour le profil sélectionné ou créer un profil si aucun n'est sélectionné. Exporter : enregistrer les gains/préampli/état en JSON. Actualiser dans le formulaire relance la découverte ; sélection manuelle d'un .exe possible.

Profil auto : le moteur détecte les sessions actives sur le câble et choisit le profil associé si une seule application est reconnue. Si aucun profil ne correspond, bypass ; si plusieurs applications ou sortie 16 canaux active, l'auto se met en pause et conserve le profil. S'il n'y a pas de session, ne change pas le profil ; les modifications non sauvegardées suspendent l'auto. Le routage Windows reste manuel.

## Niveau et diagnostic
- Niveau d'entrée (dBFS) : crête avant traitement ; 0 dBFS = pleine échelle numérique, -∞ = aucune crête détectée (silence, moteur arrêté ou routage absent). Ce n'est pas une mesure de pression acoustique au casque.
- Fréquence : fréquence d'échantillonnage de la capture, généralement 44,1 ou 48 kHz ; rééchantillonnage si sortie différente.
- File audio : quantité de son actuellement en attente dans le tampon logiciel, pas la latence totale.
- Trames vides : échantillons stéréo manquants remplacés par du silence (compteur de trames, y compris au démarrage). Quelques valeurs au démarrage peuvent être normales ; progression continue = vérifier tampon et périphériques.
- Trames perdues : trames stéréo abandonnées quand le tampon est plein ; progression continue = flux désynchronisé ou traitement trop lent.
- Écrêtées : nombre d'échantillons limités au niveau numérique maximal. Si le compteur augmente, réduire le préampli (le rendre plus négatif) ou les boosts ; pas de garantie de protection auditive.
- Trames reçues : cumul des trames stéréo capturées ; augmente quand le flux est capturé même si silencieux.
Les compteurs repartent à zéro au redémarrage du moteur. L'interface ne mesure pas la latence de bout en bout.

## Paramètres et zone de notification
Langue FR/EN (appliquée dès Enregistrer, sans arrêter le son), réduction dans le tray optionnelle pour le bouton réduire, démarrage Windows optionnel (moteur arrêté). La croix masque dans la zone de notification, le moteur continue. Double-clic sur l'icône pour revenir, clic droit → Quitter pour fermer. Conserve un volume d'écoute modéré.
