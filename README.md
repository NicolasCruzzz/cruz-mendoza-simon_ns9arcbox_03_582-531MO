# *Jeu intéractif - La Chambre Des Ombres*

- **Équipe** : 
    - Christian Mendoza
        - Adresse courriel académique : 2289684@cmontmorency.qc.ca
    - Nicolas Cruz
        - Adresse courriel académique : 2363567@cmontmorency.qc.ca
    - Nathan Simon
        - Adresse courriel académique : 2156790@cmontmorency.qc.ca
- **Dépot Github en équipe :** [Consulter notre Github en équipe](https://github.com/NicolasCruzzz/cruz-mendoza-simon_ns9arcbox_03_582-531MO)
- **Dépôt du code Arduino :** [Consulter notre code Arduino](https://github.com/NicolasCruzzz/cruz-mendoza-simon_ns9arcbox_03_582-531MO](https://github.com/NicolasCruzzz/cruz-mendoza-simon_ns9arcbox_03_582-531MO/tree/main/chambre_des_ombres_arduino))
- **Dépot du code Unity :** [Consulter notre code Unity](https://github.com/NicolasCruzzz/cruz-mendoza-simon_ns9arcbox_03_582-531MO](https://github.com/NicolasCruzzz/cruz-mendoza-simon_ns9arcbox_03_582-531MO/tree/main/chambre_des_ombres_unity))
- **Cours :** Objets interactifs
- **Période de réalisation :** Novembre - Décembre 2026 (Session d'automne 2026)
- **Programme d'études :** Techniques d'intégration multimédia
- **Établissement :** Collège Montmorency
- **Ville :** Laval, QC

# Concept

Tu es dans l’atelier d’un marionnettiste disparu. Sur sa table de travail sont posés des objets énigmatiques, accompagnés des indices de l’atelier accrochés au mur. 

En plaçant les bons objets sur la grille de la table et en orientant correctement la lampe, leurs ombres se rejoignent pour former une silhouette précise et révéler les secrets de l’atelier. 

La projection se met à jour pendant le déplacement d’un objet et la rotation de la molette. Les témoins au-dessus du jeu s’allument à mesure que tu résous les puzzles.

## Solutions des énigmes

1. Anneau en **B2**, fourchette en **D2**, angle de la lampe à **2 h**.
2. Masque rose en **B2**, masque violet en **D2**, sourire en **C3**, angle de la lampe à **8 h**.
3. Lettre N en **B2**, lettre S en **C2**, chiffre 9 en **D2**, angle de la lampe à **5 h**. Code final **NS9**.

## Commandes avec NS9 | ARCBOX

| Commande | Action |
| --- | --- |
| Joystick X/Y | Déplacer le curseur (et l’objet saisi) sur les cases de la table. |
| Bouton vert | Saisir ou déposer un objet. |
| Bouton orange | Activer ou désactiver l’aide visuelle (projection d’ombres). |
| Bouton bleu | Valider la silhouette / Continuer vers l’énigme suivante. |
| Potentiomètre | Faire tourner la lampe autour de la table (valeur de 0 à 1023) pour ajuster l’angle des ombres. |

## Commandes avec le clavier et la souris de l'ordinateur

| Commande | Action |
| --- | --- |
| Touches ← → ↑ ↓ | Déplacer le curseur (et l’objet saisi) sur les cases de la table. |
| Touche Q | Saisir ou déposer un objet. |
| Touche S | Activer ou désactiver l’aide visuelle (projection d’ombres). |
| Touche E | Valider la silhouette / Continuer vers l’énigme suivante. |
| Souris | Faire tourner la lampe autour de la table (valeur de 0 à 1023) pour ajuster l’angle des ombres. |

## Organisation du projet Arduino

- **chambre_des_ombres_arduino.ino** : contient le programme principal de l’Arduino Nano R4 (lecture des 3 boutons d’arcade, du potentiomètre et du joystick, gestion des DEL des boutons et de la bande DEL WS2812B, et communication OSC/SLIP à 115200 bauds).
- **platformio.ini** : contient la configuration PlatformIO pour la carte **nano_r4**, la vitesse du moniteur série (**115200**) et les bibliothèques utilisées (**FastLED**, **Bounce2**, **MicroOsc** et **Chrono**).
- **relais_osc_slip_vers_udp.pd** : patch Pure Data qui sert de relais entre le port série de l’Arduino (protocole SLIP via **comport**) et Unity (envoi en UDP vers **127.0.0.1** sur le port **8001**).
- **.gitignore** : définit les fichiers et dossiers locaux ignorés par Git (**.pio**, **.DS_Store** et certains fichiers de **.vscode**).
- **README.md** : documentation générale du projet, des commandes et des solutions des énigmes.

## Organisation du projet Unity

- **Assets/Scenes** : contient la scène principale du jeu (**Atelier.unity**).
- **Assets/Scripts** : contient **Chambre.cs** (logique des énigmes, interface et contrôles) et **OscProcess.cs** (réception et envoi des messages OSC avec l’ArcBox).
- **Assets/extOSC** : contient la librairie extOSC utilisée pour la communication OSC entre Unity et l’Arduino.
- **Assets/Resources/Images** : contient le décor illustré, les objets, les ombres et les icônes de l’interface en PNG (importés sans compression de texture).
- **Assets/Resources/Audio** : contient les trois boucles d’ambiance et les sept effets sonores.
- **Assets/Resources/Fonts** : contient les polices DejaVu et leur licence.
- **README.md** : documentation générale du projet, des commandes et des solutions des énigmes.
