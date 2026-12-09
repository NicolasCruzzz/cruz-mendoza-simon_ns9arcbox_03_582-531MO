// FICHIER PRINCIPAL DU JEU UNITY POUR LE PROJET "LA CHAMBRE DES OMBRES"

// Ce code gère toute la logique du jeu : les 3 énigmes, le déplacement des objets, la rotation de la lampe, les sons et l'affichage de l'interface.
// Il fonctionne à la fois avec la console physique ArcBox (via OscProcess.cs) et avec le clavier/souris.
// Auteur(s) du code Chambre : Christian Mendoza, Nathan Simon & Nicolas Cruz.

using UnityEngine;

namespace AtelierOmbres
{
    [DisallowMultipleComponent]
    public sealed class Chambre : MonoBehaviour
    {
        // DIMENSIONS DE RÉFÉRENCE DE L'ÉCRAN ET POSITIONS FIXES.
        private const float W = 1440;
        private const float H = 880;
        private static readonly Vector2 DialCenter = new Vector2(1209, 608);
        private static readonly Vector2 ProjectionCenter = new Vector2(611, 292);

        // PALETTE DE COULEURS DU JEU.
        private static readonly Color Cream = new Color32(255, 232, 187, 255);
        private static readonly Color Ink = new Color32(39, 28, 53, 255);
        private static readonly Color PaperInk = new Color32(73, 42, 56, 255);
        private static readonly Color Mint = new Color32(132, 224, 197, 255);
        private static readonly Color Rose = new Color32(249, 141, 141, 255);
        private static readonly Color Gold = new Color32(255, 200, 113, 255);
        private static readonly Color Blue = new Color32(151, 197, 242, 255);

        // STRUCTURE D'UNE ÉNIGME (titre, indice, message de victoire, heure cible et positions).
        private sealed class Puzzle
        {
            public readonly string Title, Clue, Result;
            public readonly int Offset, Hour;
            public readonly Vector2Int[] Targets, Starts;

            public Puzzle(string title, string clue, string result, int offset, int hour, Vector2Int[] targets, Vector2Int[] starts)
            {
                Title = title;
                Clue = clue;
                Result = result;
                Offset = offset;
                Hour = hour;
                Targets = targets;
                Starts = starts;
            }
        }

        // Petit raccourci pour créer une case de la grille (colonne x, rangée y).
        private static Vector2Int Cell(int x, int y) => new Vector2Int(x, y);

        // DÉFINITION DES 3 ÉNIGMES DU JEU ET DE LEURS SOLUTIONS.
        private static readonly Puzzle[] Puzzles =
        {
            // Énigme 1 : La clé (Anneau en B2, Fourchette en D2, lampe à 2 h).
            new Puzzle("La clé",
                "L’anneau va sur B2.\nLa fourchette va sur D2.\n\nÀ deux heures, l’anneau et les dents ne font plus qu’une clé.",
                "Bravo ! L’ombre de la clé déverrouille la première étape de l’atelier.", 0, 2,
                new[] { Cell(1, 1), Cell(3, 1) }, new[] { Cell(0, 0), Cell(4, 2) }),

            // Énigme 2 : Le visage (Masque rose en B2, Masque violet en D2, Sourire en C3, lampe à 8 h). 
            new Puzzle("Le visage",
                "Le masque rose va sur B2. Le masque violet se place sur la même rangée, juste après la colonne C.\n\nLe sourire se place sur la rangée du bas, au milieu entre B et D. La lampe pointe à l’opposé de 2 h.",
                "Bien joué ! Le visage est complet et révèle le secret contenant trois symboles cachés.", 2, 8,
                new[] { Cell(1, 1), Cell(3, 1), Cell(2, 2) }, new[] { Cell(0, 0), Cell(4, 0), Cell(0, 2) }),

            // Énigme 3 : Le code caché (N en B2, S en C2, 9 en D2, lampe à 5 h).
            new Puzzle("Le code caché",
                "Aligne les trois formes sur la rangée du milieu, de B à D.\n\nLe N va en premier et le chiffre en dernier.\n\nTourne la lampe à mi-chemin de 2 h à 8 h, dans le sens horaire.",
                "Félicitations ! Toutes les ombres sont alignées et le code secret est révélé.", 5, 5,
                new[] { Cell(1, 1), Cell(2, 1), Cell(3, 1) }, new[] { Cell(4, 0), Cell(0, 0), Cell(4, 2) }),
        };

        // NOMS DES FICHIERS IMAGES ET NOMS AFFICHÉS POUR LES 8 OBJETS.
        private static readonly string[] ObjectNames =
            { "Anneau", "Fourchette", "MasqueG", "MasqueD", "Sourire", "LettreN", "LettreS", "Chiffre9" };
        private static readonly string[] Labels =
            { "Anneau", "Fourchette", "Masque rose", "Masque violet", "Sourire", "Lettre N", "Lettre S", "Chiffre 9" };

        // RESSOURCES VISUELLES, AUDIO ET POLICES.
        private readonly Texture2D[] controlIcons = new Texture2D[4];
        private readonly Texture2D[] props = new Texture2D[8];
        private readonly Texture2D[] shadows = new Texture2D[8];
        private readonly Texture2D[] seals = new Texture2D[3];
        private readonly AudioClip[] music = new AudioClip[3];
        private readonly AudioClip[] cues = new AudioClip[7];
        private readonly Vector2Int[] positions = new Vector2Int[3];
        private Texture2D room, frame, paper, dial, lamp, glow, spark;
        private AudioSource ambience, effects;
        private Font body, bold, display;
        private GUIStyle label;

        // VARIABLES D'ÉTAT DU JEU.
        private int level, held = -1;
        private Vector2Int cursor;
        private Vector2Int lastDirection;
        private bool silhouetteView, draggingDial, solved, complete;
        private float angle, elapsed, moveDelay, solvedAt, feedbackUntil;
        private string feedback = "";

        // ENTRÉES MATÉRIELLES ARCBOX VIA OscProcess.cs
        private float joyX;
        private float joyY;
        private bool oscPotActive;
        private float lastOscPot = -1f;
        private float targetAngle;
        private const float JoystickDeadzone = 0.35f;

        // ANTI-REBOND LOGICIEL POUR ÉVITER LES DOUBLES CLICS DES BOUTONS D'ARCADE.
        private float lastBleuPress = -1f;
        private float lastOrangePress = -1f;
        private float lastVertPress = -1f;
        private const float ButtonCooldown = 0.25f;

        // ÉVÉNEMENT ENVOYÉ À OscProcess POUR CONTRÔLER LA BANDE LED (1 = Vert, 2 = Rouge).
        public System.Action<int> OnLedStateChanged;

        // Conversion de l'angle de la lampe (0 à 360°) en valeur de potentiomètre (0 à 1023).
        public int ValeurMolette => Mathf.Clamp(Mathf.RoundToInt(angle / 360f * 1023f), 0, 1023);
        private Puzzle Current => Puzzles[level];

        // MÉTHODES PUBLIQUES APPELÉES PAR OscProcess.cs 

        // Bouton Bleu (broche 2 -> /but0) : Valider la silhouette ou continuer à l'énigme suivante.
        public void AppuyerBoutonBleu()
        {
            if (elapsed - lastBleuPress < ButtonCooldown) return;
            lastBleuPress = elapsed;

            // Si l'énigme est déjà résolue, on passe à la suivante après un court délai.
            if (solved)
            {
                if (elapsed - solvedAt >= 0.85f)
                    Advance();
                return;
            }
            Validate();
        }

        // Bouton Orange (broche 4 -> /but1) : Activer ou désactiver l'aide visuelle de l'ombre.
        public void AppuyerBoutonOrange()
        {
            if (solved || elapsed - lastOrangePress < ButtonCooldown) return;
            lastOrangePress = elapsed;
            silhouetteView = !silhouetteView;
            Sound(2);
        }

        // Bouton Vert (broche 8 -> /but2) : Saisir ou déposer un objet sur la grille.
        public void AppuyerBoutonVert()
        {
            if (solved || elapsed - lastVertPress < ButtonCooldown) return;
            lastVertPress = elapsed;
            GrabOrPlace();
        }

        // Potentiomètre lampe (broche A2 -> /pot, valeur entre 0.0 et 1.0).
        public void SetPosition(float valeurNormalisee)
        {
            if (solved) return;
            float clamped = Mathf.Clamp01(valeurNormalisee);

            // On ignore les petites variations tant que le potentiomètre n'a pas vraiment bougé (~2%).
            if (lastOscPot >= 0f && Mathf.Abs(clamped - lastOscPot) < 0.02f)
                return;

            if (!oscPotActive && lastOscPot >= 0f)
                oscPotActive = true;

            lastOscPot = clamped;

            // On calcule l'angle cible en degrés (0 à 360°).
            if (oscPotActive && !draggingDial)
                targetAngle = Mathf.Repeat(clamped * 360f, 360f);
        }

        // Joystick axe X (valeur entre -1.0 et 1.0).
        public void SetPosition2(float valeurNormaliseeX)
        {
            joyX = Mathf.Clamp(valeurNormaliseeX, -1f, 1f);
        }

        // Joystick axe Y (valeur normalisée -1.0 à 1.0).
        public void SetPosition3(float valeurNormaliseeY)
        {
            joyY = Mathf.Clamp(valeurNormaliseeY, -1f, 1f);
        }

        // FONCTION Awake() : CHARGEMENT DE LA CAMÉRA, DES IMAGES, DES POLICES ET DES SONS.
        private void Awake()
        {
            // Configuration de la caméra principale
            Camera cam = GetComponent<Camera>();
            if (cam == null) cam = gameObject.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Ink;
            if (GetComponent<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            // Création des deux sources audio (musique d'ambiance + effets sonores).
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.loop = true;
            ambience.volume = 0.62f;
            effects = gameObject.AddComponent<AudioSource>();
            effects.volume = 0.42f;

            // Chargement des images de décor et d'interface.
            room = Art("Atelier"); frame = Art("Frame"); paper = Art("Paper");
            dial = Art("Dial"); lamp = Art("Lamp"); glow = Art("Glow"); spark = Art("Spark");
            controlIcons[0] = Art("Joystick");
            controlIcons[1] = Art("BoutonVert");
            controlIcons[2] = Art("BoutonOrange");
            controlIcons[3] = Art("BoutonBleu");

            // Chargement des polices.
            body = Resources.Load<Font>("Fonts/DejaVuSans");
            bold = Resources.Load<Font>("Fonts/DejaVuSans-Bold");
            display = Resources.Load<Font>("Fonts/DejaVuSerif-Bold");

            // Chargement des 8 objets et de leurs ombres.
            for (int i = 0; i < props.Length; i++)
            {
                props[i] = Art(ObjectNames[i]);
                shadows[i] = Art("Shadow" + i);
            }

            // Chargement des 3 sceaux de progression et des 3 musiques
            for (int i = 0; i < seals.Length; i++)
            {
                seals[i] = Art("Seal" + i);
                music[i] = Resources.Load<AudioClip>("Audio/Ambiance" + (i + 1));
            }

            // Chargement des 7 effets sonores.
            string[] names = { "Saisir", "Deposer", "Ombre", "Erreur", "Valide", "Tiroir", "Final" };
            for (int i = 0; i < names.Length; i++) cues[i] = Resources.Load<AudioClip>("Audio/" + names[i]);

            // Lancement de la première énigme.
            LoadLevel(0);
        }

        // CHARGEMENT ET RÉINITIALISATION D'UNE ÉNIGME (0, 1 ou 2)
        private void LoadLevel(int index)
        {
            level = index;
            solved = complete = draggingDial = false;
            // On commence toujours en mode "Silhouette seulement"
            silhouetteView = true;
            feedback = "";
            feedbackUntil = 0;
            // Curseur centré sur la case C2
            cursor = Cell(2, 1);
            held = -1;
            lastDirection = Vector2Int.zero;
            if (!oscPotActive)
            {
                angle = 0;
                targetAngle = 0;
            }

            // Placement des objets à leurs positions de départ.
            for (int i = 0; i < Current.Starts.Length; i++) positions[i] = Current.Starts[i];

            // Changement de la musique d'ambiance selon le niveau.
            ambience.clip = music[level];
            if (ambience.clip != null) ambience.Play();
        }

        // Raccourci pour charger une image depuis Resources/Images.
        private static Texture2D Art(string name) => Resources.Load<Texture2D>("Images/" + name);

        // Joue un effet sonore selon son numéro dans le tableau cues.
        private void Sound(int index)
        {
            if (cues[index] != null) effects.PlayOneShot(cues[index]);
        }

        // FONCTION Update() : BOUCLE PRINCIPALE EXÉCUTÉE À CHAQUE IMAGE.
        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;

            // Si l'énigme est réussie, on attend que le joueur appuie sur Entrée ou E pour continuer.
            if (solved)
            {
                if (elapsed - solvedAt >= 0.85f &&
                    (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E)))
                    Advance();
                return;
            }

            // Gestion du curseur et de la lampe.
            HandleMovement(dt);
            HandleDial();

            // Lissage fluide de l'angle quand on tourne le potentiomètre physique.
            if (oscPotActive && !draggingDial)
                angle = Mathf.Repeat(Mathf.LerpAngle(angle, targetAngle, dt * 10f), 360f);

            // Commandes clavier de secours (Q = Saisir/Déposer, S = Ombre, E = Valider).
            if (Input.GetKeyDown(KeyCode.Q)) GrabOrPlace();
            if (Input.GetKeyDown(KeyCode.S))
            {
                silhouetteView = !silhouetteView;
                Sound(2);
            }
            if (Input.GetKeyDown(KeyCode.E)) Validate();
        }

        // PASSE À L'ÉNIGME SUIVANTE (OU RECOMMENCE AU NIVEAU 1 SI TOUT EST FINI).
        private void Advance()
        {
            if (complete) LoadLevel(0);
            else if (level < 2) LoadLevel(level + 1);
        }

        // GESTION DU DÉPLACEMENT DU CURSEUR SUR LA GRILLE (JOYSTICK OU FLÈCHES DU CLAVIER).
        private void HandleMovement(float dt)
        {
            int keyX = (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            int keyY = (Input.GetKey(KeyCode.DownArrow) ? 1 : 0) - (Input.GetKey(KeyCode.UpArrow) ? 1 : 0);

            int stickX = Mathf.Abs(joyX) >= JoystickDeadzone ? (joyX > 0 ? 1 : -1) : 0;
            int stickY = Mathf.Abs(joyY) >= JoystickDeadzone ? (joyY > 0 ? 1 : -1) : 0;

            // Le joystick a la priorité sur le clavier s'il est incliné.
            int x = stickX != 0 ? stickX : keyX;
            int y = stickY != 0 ? stickY : keyY;

            Vector2Int direction = Cell(x, y);
            if (direction == Vector2Int.zero)
            {
                lastDirection = direction;
                return;
            }

            // Délai entre chaque déplacement pour éviter que le curseur aille trop vite.
            moveDelay -= dt;
            bool changed = lastDirection != direction;
            if (changed || moveDelay <= 0)
            {
                cursor = Cell(Mathf.Clamp(cursor.x + x, 0, 4), Mathf.Clamp(cursor.y + y, 0, 2));
                moveDelay = changed ? 0.30f : 0.145f;
            }
            lastDirection = direction;
        }

        // GESTION DE LA ROTATION DE LA LAMPE À LA SOURIS.
        private void HandleDial()
        {
            float scale = Scale();
            if (scale <= 0) return;
            Vector2 mouse = Input.mousePosition;
            mouse.y = Screen.height - mouse.y;
            Vector2 d = (mouse - Offset(scale)) / scale - DialCenter;

            // Si on clique sur le cadran de la lampe, on active la rotation à la souris.
            if (Input.GetMouseButtonDown(0) && d.magnitude >= 38 && d.magnitude <= 108)
            {
                draggingDial = true;
                oscPotActive = false;
            }
            if (!Input.GetMouseButton(0)) draggingDial = false;
            if (draggingDial && d.sqrMagnitude >= 144)
                angle = Mathf.Repeat(Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg, 360);
        }

        // VÉRIFIE S'IL Y A UN OBJET SUR UNE CASE PRÉCISE (RETOURNE -1 SI LA CASE EST VIDE).
        private int ObjectAt(Vector2Int c)
        {
            for (int i = 0; i < Current.Targets.Length; i++)
                if (i != held && positions[i] == c) return i;
            return -1;
        }

        // SAISIR OU DÉPOSER UN OBJET SUR LA CASE SÉLECTIONNÉE
        private void GrabOrPlace()
        {
            int other = ObjectAt(cursor);
            if (held >= 0)
            {
                // Impossible de déposer si un autre objet est déjà sur la case.
                if (other >= 0) { Flash("Cette case est occupée."); return; }
                positions[held] = cursor;
                held = -1;
                Sound(1);
            }
            else if (other >= 0)
            {
                // On saisit l'objet présent sous le curseur.
                held = other;
                Sound(0);
            }
            else Flash("Place le curseur sur un objet pour le saisir.");
        }

        // VÉRIFICATION DE LA SOLUTION DE L'ÉNIGME EN COURS.
        private void Validate()
        {
            // Vérifie que le joueur ne tient pas encore un objet en main.
            if (held >= 0) { Flash("Dépose d’abord ton objet avec le bouton vert."); return; }

            // Vérifie que chaque objet est sur sa bonne case.
            for (int i = 0; i < Current.Targets.Length; i++)
            {
                if (positions[i] != Current.Targets[i])
                {
                    Flash("Les formes ne se rejoignent pas. Relis les positions.");
                    return;
                }
            }

            // Vérifie que l'angle de la lampe est proche de l'heure demandée (marge de 11°).
            if (Mathf.Abs(Mathf.DeltaAngle(Current.Hour * 30, angle)) > 11)
            {
                Flash("Les objets sont bien placés. Ajuste l’angle de la lampe.");
                return;
            }

            // Réussite de l'énigme !
            angle = targetAngle = Current.Hour * 30f;
            solved = true;
            complete = level == 2;
            solvedAt = elapsed;
            Sound(complete ? 6 : level == 1 ? 5 : 4);
            // Bande LED en VERT.
            OnLedStateChanged?.Invoke(1); 
        }

        // AFFICHE UN MESSAGE D'ERREUR TEMPORAIRE ET MET LA BANDE LED EN ROUGE.
        private void Flash(string message)
        {
            feedback = message;
            feedbackUntil = elapsed + 3.1f;
            Sound(3);
            // Bande LED en ROUGE.
            OnLedStateChanged?.Invoke(2); 
        }

        // OUTILS DE CALCUL POUR ADAPTER L'AFFICHAGE À LA TAILLE DE L'ÉCRAN.
        private static float Scale() => Mathf.Min(Screen.width / W, Screen.height / H);
        private static Vector2 Offset(float s) => new Vector2((Screen.width - s * W) / 2, (Screen.height - s * H) / 2);
        private static Vector2 Point(Vector2Int c) => new Vector2(342 + c.x * 128, 546 + c.y * 67);
        private static Vector2 Polar(float degrees, float r) =>
            new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), -Mathf.Cos(degrees * Mathf.Deg2Rad)) * r;

        // FONCTION OnGUI() : DESSINE TOUS LES ÉLÉMENTS VISUELS DU JEU À L'ÉCRAN.
        private void OnGUI()
        {
            if (frame == null || Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { wordWrap = true };
            float scale = Scale();

            // Mise à l'échelle pour garder les bonnes proportions peu importe la résolution.
            Matrix4x4 previous = GUI.matrix;
            Vector2 offset = Offset(scale);
            GUI.matrix = Matrix4x4.TRS(new Vector3(offset.x, offset.y, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                EnvironmentArt();
                ScreenArt();
                TableArt();
                DialArt();
                InterfaceArt();
                if (solved && elapsed - solvedAt > 0.65f) ResultArt();
            }
            finally { GUI.matrix = previous; }
        }

        // DESSINE LE DÉCOR DE L'ATELIER, LA LAMPE SUSPENDUE ET LES PARTICULES LUMINEUSES
        private void EnvironmentArt()
        {
            Fill(new Rect(0, 0, W, H), Ink);
            Paint(room, new Rect(0, 0, W, 810), Color.white);
            float drift = Mathf.Sin(elapsed * 1.55f) * 11;
            Paint(glow, Around(new Vector2(219 + drift, 146), 295, 310), Tint(Gold, .42f));
            Paint(lamp, Around(new Vector2(117, 291), 91, 99), Color.white, drift * .62f);

            // Poussières lumineuses qui flottent dans l'atelier.
            for (int i = 0; i < 25; i++)
            {
                float t = elapsed * (5 + i % 5);
                float x = 64 + (i * 149 + t) % 1320;
                float y = 135 + (i * 61 % 595) + Mathf.Sin(elapsed * .9f + i) * 17;
                Paint(spark, Around(new Vector2(x, y), 7, 7), Tint(Cream, .28f + .23f * Mathf.Sin(elapsed * 2f + i)));
            }

            // Ambiance lumineuse qui change de couleur selon l'énigme.
            Color light = level == 0 ? Gold : level == 1 ? Rose : Blue;
            Paint(glow, Around(new Vector2(1065, 424 + Mathf.Sin(elapsed) * 19), 310, 245), Tint(light, .31f));
            if (level == 1)
                Paint(glow, Around(new Vector2(1378, 225 + Mathf.Sin(elapsed * 0.7f) * 75), 147, 280), Tint(Rose, .33f));
            if (level == 2)
                Paint(glow, Around(new Vector2(704 + Mathf.Sin(elapsed * 0.55f) * 390, 74), 405, 165), Tint(Blue, .44f));
        }

        // DESSINE L'ÉCRAN DE PROJECTION DES OMBRES ET LES SILHOUETTES DES OBJETS.
        private void ScreenArt()
        {
            Paint(frame, new Rect(181, 103, 860, 354), Color.white);
            if (silhouetteView) Fill(new Rect(208, 127, 806, 297), new Color32(255, 234, 187, 255));
            Text(new Rect(239, 138, 746, 32),
                silhouetteView ? "SILHOUETTE SEULEMENT" : "PROJECTION D'OMBRES", 18, PaperInk, bold);
            Vector2 canvasOrigin = new Vector2(208, 171);
            GUI.BeginGroup(new Rect(canvasOrigin.x, canvasOrigin.y, 806, 253));
            try
            {
                // Si l'aide visuelle est activée, on affiche l'ombre cible en pâle.
                if (!solved && !silhouetteView)
                {
                    if (level == 0)
                    {
                        for (int i = 0; i < 2; i++)
                            Paint(shadows[i], Around(ProjectionCenter - canvasOrigin, 360, 180), Tint(PaperInk, .18f));
                    }
                    else if (level == 1)
                    {
                        for (int i = 2; i <= 4; i++)
                            Paint(shadows[i], Around(ProjectionCenter - canvasOrigin, 360, 180), Tint(PaperInk, .19f));
                    }
                    else if (level == 2)
                    {
                        for (int i = 5; i <= 7; i++)
                            Paint(shadows[i], Around(ProjectionCenter - canvasOrigin, 360, 180), Tint(PaperInk, .19f));
                    }
                }

                // Calcul et affichage de l'ombre de chaque objet selon sa case et l'angle de la lampe.
                for (int i = 0; i < Current.Targets.Length; i++)
                {
                    Vector2Int cell = held == i ? cursor : positions[i];
                    Vector2Int diff = cell - Current.Targets[i];
                    float turn = Mathf.DeltaAngle(Current.Hour * 30, angle);
                    float dirSign = (i == 0) ? 1f : (i == 1 ? -1f : 0.5f);
                    float shiftScale = (level == 2) ? 10f : 22f;
                    Vector2 origin = ProjectionCenter + new Vector2(diff.x * 81, diff.y * 55) +
                        (Polar(angle, 1) - Polar(Current.Hour * 30, 1)) * (shiftScale * dirSign);
                    origin.x = Mathf.Clamp(origin.x, 388, 834);
                    origin.y = Mathf.Clamp(origin.y, 249, 339);
                    float rotScale = (level == 2) ? 0.05f : 0.16f;
                    Paint(shadows[Current.Offset + i], Around(origin - canvasOrigin, 360, 180), Tint(Ink, .93f), turn * (rotScale * dirSign));
                }

                // Lueur dorée quand l'énigme est réussie.
                if (solved)
                    Paint(glow, Around(ProjectionCenter - canvasOrigin, 365, 275), Tint(Gold, .16f + .09f * Mathf.Sin(elapsed * 5f)));
            }
            finally { GUI.EndGroup(); }
        }

        // DESSINE LA GRILLE DE LA TABLE (A1 À E3), LES OBJETS ET LE TEXTE D'INFO.
        private void TableArt()
        {
            Box(new Rect(229, 491, 744, 236), Tint(Cream, .56f), new Color32(58, 35, 52, 224));
            for (int row = 0; row < 3; row++)
            {
                // Numéros de rangées (1, 2, 3).
                Text(new Rect(243, 530 + row * 67, 28, 32), (row + 1).ToString(), 17, Cream, bold);
                for (int column = 0; column < 5; column++)
                {
                    Vector2Int cell = Cell(column, row);
                    Vector2 p = Point(cell);
                    bool selected = cursor == cell;
                    Color border = selected ? Gold : Tint(Cream, .27f);
                    Color fill = selected ? new Color32(109, 62, 64, 255) : new Color32(81, 52, 66, 247);
                    Box(Around(p, 116, 60), border, fill);

                    // Affichage de l'objet posé sur la case ou tenu en main
                    int found = ObjectAt(cell);
                    if ((held >= 0 && selected) || found >= 0)
                    {
                        int index = found >= 0 ? found : held;
                        int artIndex = Current.Offset + index;
                        float bob = held == index && found < 0 ? Mathf.Sin(elapsed * 7f) * 3 : 0;
                        Paint(props[artIndex], Around(p + new Vector2(0, bob), 86, 54), Color.white, fit: ScaleMode.ScaleToFit);
                        if (selected && held >= 0 && found >= 0)
                            Paint(props[Current.Offset + held], Around(p + new Vector2(33, -15), 44, 39), Tint(Color.white, .65f), fit: ScaleMode.ScaleToFit);
                    }

                    // Lettres de colonnes (A à E).
                    if (row == 0)
                        Text(new Rect(p.x - 17, 491, 34, 22), ((char)('A' + column)).ToString(), 15, Cream, bold);
                }
            }

            // Affiche le nom de l'objet sélectionné ou le message d'erreur en rouge.
            int focus = held >= 0 ? held : ObjectAt(cursor);
            string hint = focus >= 0 ? Labels[Current.Offset + focus] + (held >= 0 ? " en main" : "") : "";
            if (elapsed < feedbackUntil) hint = feedback;
            Text(new Rect(229, 451, 744, 39), hint, 17, elapsed < feedbackUntil ? Rose : Cream, bold);
        }

        // DESSINE LE CADRAN DE LA LAMPE (HORLOGE 1 À 12) ET LA VALEUR DU POTENTIOMÈTRE.
        private void DialArt()
        {
            Paint(dial, Around(DialCenter, 198, 198), Color.white);
            for (int h = 0; h < 12; h++)
            {
                Vector2 p = DialCenter + Polar(h * 30, 69);
                Text(Around(p, 31, 29), h == 0 ? "12" : h.ToString(), 13, Cream, bold);
            }
            Vector2 knob = DialCenter + Polar(angle, 84);
            Paint(glow, Around(knob, 50, 50), Tint(Gold, .9f));
            Paint(spark, Around(knob, 28, 28), Gold);
            Paint(lamp, Around(DialCenter, 48, 52), Color.white, angle);
            Text(new Rect(1050, 476, 321, 29), "ANGLE DE LA LAMPE", 15, Cream, bold);
            Text(new Rect(1045, 713, 328, 28), "Potentiomètre  ·  " + ValeurMolette + " / 1023", 15, Cream, body);
        }

        // DESSINE LA BARRE DU HAUT, LE PARCHEMIN D'INDICES, LES COMMANDES ET LES CRÉDITS.
        private void InterfaceArt()
        {
            // Barre du haut : titre du jeu, numéro d'énigme et 3 sceaux de progression.
            Fill(new Rect(0, 0, W, 85), Tint(Ink, .94f));
            Text(new Rect(39, 9, 780, 65), "La Chambre Des Ombres", 38, Cream, display, TextAnchor.MiddleLeft);
            Text(new Rect(905, 21, 297, 43), "ÉNIGME " + (level + 1) + " / 3", 20, Cream, bold, TextAnchor.MiddleRight);
            for (int i = 0; i < 3; i++)
            {
                bool on = i < level || (solved && i == level);
                Vector2 p = new Vector2(1250 + i * 57, 43);
                if (on) Paint(glow, Around(p, 73, 73), Tint(Mint, .6f + .18f * Mathf.Sin(elapsed * 4 + i)));
                Paint(seals[i], Around(p, 42, 42), Tint(Color.white, on ? 1 : .43f));
            }

            // Parchemin d'indices à droite.
            Paint(paper, new Rect(1065, 110, 322, 348), Color.white);
            Text(new Rect(1076, 131, 300, 30), "INDICES DE L’ATELIER", 21, PaperInk, bold);
            Text(new Rect(1094, 165, 264, 36), Current.Title, 23, PaperInk, display);
            Text(new Rect(1100, 204, 252, 212), Current.Clue, 17, PaperInk, body, TextAnchor.UpperLeft);

            // Barre du bas : légende des 4 contrôles ArcBox et crédits de l'équipe.
            Fill(new Rect(0, 751, W, 129), Tint(Ink, .97f));
            Control(175, 0, "Se déplacer");
            Control(380, 1, "Saisir/Déposer l’objet");
            Control(680, 2, "Activer/Désactiver l’ombre");
            Control(1025, 3, "Valider la silhouette");

            Text(new Rect(0, 824, W, 22), "© 2026 La chambre des ombres. Tous droits réservés.", 15, Tint(Cream, .85f), body);
            Text(new Rect(0, 847, W, 22), "Réalisé par : Christian Mendoza, Nathan Simon & Nicolas Cruz.", 15, Tint(Cream, .85f), body);
        }

        // DESSINE UNE ICÔNE DE CONTRÔLE AVEC SON TEXTE DANS LA BARRE DU BAS.
        private void Control(float x, int icon, string caption)
        {
            Paint(controlIcons[icon], new Rect(x, 756, 50, 50), Color.white);
            Text(new Rect(x + 60, 760, 380, 41), caption, 18, Cream, body, TextAnchor.MiddleLeft);
        }

        // DESSINE LA FENÊTRE DE RÉUSSITE QUAND UNE ÉNIGME EST RÉSOLUE.
        private void ResultArt()
        {
            float f = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - solvedAt - 0.65f) * 2.8f));
            Fill(new Rect(0, 0, W, H), Tint(Ink, f * .66f));
            float y = 217 + (1 - f) * 32;
            Box(new Rect(399, y, 642, 354), Gold, Ink);
            Paint(glow, Around(new Vector2(720, y + 82), 278, 168), Tint(Gold, .38f));
            Paint(seals[level], Around(new Vector2(720, y + 65 + Mathf.Sin(elapsed * 4) * 5), 78, 78), Color.white);
            Text(new Rect(415, y + 118, 610, 48), complete ? "Le code de l’atelier" : "Énigme résolue", 33, Cream, display);
            Text(new Rect(433, y + 170, 574, 58), Current.Result, 18, Cream, body);

            // Affiche la silhouette dorée de la récompense selon le niveau réussi.
            if (level == 0)
            {
                // Figure de la clé en couleur jaune pâle (Gold)
                for (int i = 0; i < 2; i++)
                    Paint(shadows[i], Around(new Vector2(720, y + 254), 180, 90), Gold);
            }
            else if (level == 1)
            {
                // Figure du visage (masques + sourire) en couleur jaune pâle (Gold)
                for (int i = 2; i <= 4; i++)
                    Paint(shadows[i], Around(new Vector2(720, y + 254), 180, 90), Gold);
            }
            else if (complete)
            {
                // Code final NS9 avec étincelles animées.
                Text(new Rect(443, y + 216, 554, 68), "NS9", 46, Gold, bold);
                for (int i = 0; i < 12; i++)
                {
                    Vector2 p = new Vector2(720, y + 245) + Polar(i * 30 + elapsed * 9, 318 + Mathf.Sin(elapsed * 3 + i) * 25);
                    Paint(spark, Around(p, 13, 13), Tint(Gold, .66f + .3f * Mathf.Sin(elapsed * 4 + i)));
                }
            }

            // Bouton bleu + texte "Continuer" (ou "Rejouer" à la fin) centrés en bas de la fenêtre.
            string actionLabel = complete ? "Rejouer" : "Continuer";
            float iconSize = 34f;
            float spacing = 10f;
            float textWidth = 120f;
            float totalWidth = iconSize + spacing + textWidth;
            float startX = 720f - totalWidth / 2f;
            float rowY = y + 295f;

            Paint(controlIcons[3], new Rect(startX, rowY + 3f, iconSize, iconSize), Color.white);
            Text(new Rect(startX + iconSize + spacing, rowY, textWidth, 40f), actionLabel, 19, Mint, bold, TextAnchor.MiddleLeft);
        }

        // FONCTIONS UTILITAIRES DE DESSIN (TEXTE, IMAGES, RECTANGLES ET COULEURS).
        private void Text(Rect r, string value, int size, Color color, Font font, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            label.normal.textColor = color;
            label.hover.textColor = color;
            label.active.textColor = color;
            label.focused.textColor = color;
            label.font = font;
            label.fontSize = size;
            label.alignment = alignment;
            GUI.Label(r, value, label);
        }

        private static void Paint(Texture2D image, Rect r, Color tint, float turn = 0, ScaleMode fit = ScaleMode.StretchToFill)
        {
            if (image == null) return;
            var oldColor = GUI.color;
            var oldMatrix = GUI.matrix;
            try
            {
                // Applique une rotation autour du centre de l'image si nécessaire.
                if (turn != 0)
                {
                    Vector3 p = new Vector3(r.center.x, r.center.y);
                    GUI.matrix = oldMatrix * Matrix4x4.Translate(p) *
                        Matrix4x4.Rotate(Quaternion.Euler(0, 0, turn)) * Matrix4x4.Translate(-p);
                }
                GUI.color = tint;
                GUI.DrawTexture(r, image, fit);
            }
            finally { GUI.color = oldColor; GUI.matrix = oldMatrix; }
        }

        private static void Fill(Rect r, Color c) => Paint(Texture2D.whiteTexture, r, c);
        private static void Box(Rect r, Color stroke, Color fill)
        {
            Fill(r, stroke);
            Fill(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), fill);
        }
        private static Rect Around(Vector2 p, float w, float h) => new Rect(p.x - w / 2, p.y - h / 2, w, h);
        private static Color Tint(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}