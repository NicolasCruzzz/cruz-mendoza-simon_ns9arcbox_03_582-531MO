// FICHIER PRINCIPAL DU PROJET ARDUINO POUR LE PROJET "CHAMBRE DES OMBRES"

// Ce code gère les interactions avec les boutons arcades, le bandeau LED, le potentiomètre et le joystick.
// Il utilise les bibliothèques FastLED, Bounce2, MicroOsc et Chrono pour faciliter la gestion des composants matériels et la communication OSC avec Unity.
// Auteur(s) du code arduino : Christian Mendoza, Nathan Simon & Nicolas Cruz.

// BIBLIOTHÈQUES UTILISÉES
#include <Arduino.h>
#include <FastLED.h>
#include <Bounce2.h>
#include <MicroOscSlip.h>
#include <Chrono.h>

// INSTANCIATION DES BOUTONS ARCADES
Bounce2::Button but0;
Bounce2::Button but1;
Bounce2::Button but2;

// DÉFINITION DU NOMBRE DE PIXELS ET DE LA BROCHE DE SORTIE POUR LE BANDE DE PIXELS LED
#define MES_PIXELS_BROCHE 6
#define MES_PIXELS_COMPTE 30
// Définition du tableau de pixels pour le bande de pixels LED
CRGB mesPixels[MES_PIXELS_COMPTE];

// INITIALISATION DE LA COMMUNICATION MICROOSC
MicroOscSlip<128> monOsc(&Serial);

// INSTANCIATION DE L'OBJET CHRONO POUR GÉRER LE TEMPS DU POTEPIOMÈTRE, DU JOYSTICK ET DE LA BANDE DE PIXELS LED
Chrono chronoPot;
Chrono chronoJoystickX;
Chrono chronoJoystickY;
Chrono chronoLed;

// Variable pour gérer l'état temporaire de la bande LED et sa durée d'affichage
bool ledTemporaire = false;
unsigned long dureeLed = 2000;

// Broches des boutons arcades dans le circuit
const int BOUTON_BLEU_PIN_1 = 2;
const int BOUTON_ORANGE_PIN_2 = 4;
const int BOUTON_VERT_PIN_3 = 8;

// Broches des LED dans le circuit
const int LED_BOUTON_BLEU_PIN_1 = 3;
const int LED_BOUTON_ORANGE_PIN_2 = 5;
const int LED_BOUTON_VERT_PIN_3 = 9;

// Broches des potentiomètre et du joystick dans le circuit
const int POT_LAMPE_PIN = 2;
const int JOYSTICK_X_PIN = 0;
const int JOYSTICK_Y_PIN = 1;

// FONCTION POUR AFFICHER UNE COULEUR SUR LE BANDE DE PIXELS LED
void afficherCouleur(CRGB couleur)
{
    // Remplissage du tableau de pixels avec la couleur spécifiée
    fill_solid(mesPixels, MES_PIXELS_COMPTE, couleur);
    FastLED.show();
}

// RÉCEPTION DES MESSAGES OSC VENANT DE UNITY ("/led" : 1 = Vert, 2 = Rouge, 0 = Blanc)
void myOscMessageParser(MicroOscMessage &oscMessage)
{
    if (oscMessage.checkOscAddress("/led"))
    {
        int etat = oscMessage.nextAsInt();

        if (etat == 1) // Forme confirmée -> VERT fixe (2 secondes)
        {
            afficherCouleur(CRGB::Green);
            dureeLed = 2000;
            chronoLed.restart();
            ledTemporaire = true;
        }
        else if (etat == 2) // Message d'erreur rouge -> ROUGE fixe (3 secondes)
        {
            afficherCouleur(CRGB::Red);
            dureeLed = 3000;
            chronoLed.restart();
            ledTemporaire = true;
        }
        else // Normal -> BLANC fixe
        {
            afficherCouleur(CRGB::White);
            ledTemporaire = false;
        }
    }
}

// FONCTION setup() : INITIALISATION DES COMPOSANTS ET DE LA COMMUNICATION OSC
void setup()
{
    // Démarrage de la communication OSC
    Serial.begin(115200);

    // Initialisation bande LED
    FastLED.addLeds<WS2812B, MES_PIXELS_BROCHE, GRB>(
        mesPixels, MES_PIXELS_COMPTE);

    FastLED.setBrightness(100);

    // Les 30 pixels LED sont allumés en blanc au démarrage
    afficherCouleur(CRGB::White);

    // Configuration des boutons arcades
    // Les boutons sont configurés en INPUT_PULLUP avec un intervalle de rebond de 50 ms et l'état pressé est LOW

    // Bouton 1 (BLEU - Valider)
    but0.attach(BOUTON_BLEU_PIN_1, INPUT_PULLUP);
    but0.interval(50);
    but0.setPressedState(LOW);

    // Bouton 2 (ORANGE - Vue de l'ombre)
    but1.attach(BOUTON_ORANGE_PIN_2, INPUT_PULLUP);
    but1.interval(50);
    but1.setPressedState(LOW);

    // Bouton 3 (VERT - Saisir/Déposer)
    but2.attach(BOUTON_VERT_PIN_3, INPUT_PULLUP);
    but2.interval(50);
    but2.setPressedState(LOW);

    // Configuration des LED des boutons arcades
    // Les LED sont configurées en OUTPUT et sont allumées au départ

    // LED du Bouton 1 (BLEU - Valider)
    pinMode(LED_BOUTON_BLEU_PIN_1, OUTPUT);
    // LED du Bouton 2 (ORANGE - Vue de l'ombre)
    pinMode(LED_BOUTON_ORANGE_PIN_2, OUTPUT);
    // LED du Bouton 3 (VERT - Saisir/Déposer)
    pinMode(LED_BOUTON_VERT_PIN_3, OUTPUT);

    // LED des boutons arcades allumées au départ
    // LED du Bouton 1 (BLEU - Valider)
    digitalWrite(LED_BOUTON_BLEU_PIN_1, HIGH);
    // LED du Bouton 2 (ORANGE - Vue de l'ombre)
    digitalWrite(LED_BOUTON_ORANGE_PIN_2, HIGH);
    // LED du Bouton 3 (VERT - Saisir/Déposer)
    digitalWrite(LED_BOUTON_VERT_PIN_3, HIGH);
}

// FONCTION loop() : BOUCLE PRINCIPALE DU PROGRAMME
void loop()
{
    // Écoute des messages OSC reçus de Unity
    monOsc.onOscMessageReceived(myOscMessageParser);

    // Retour automatique au BLANC après la durée prévue
    if (ledTemporaire && chronoLed.hasPassed(dureeLed))
    {
        afficherCouleur(CRGB::White);
        ledTemporaire = false;
    }

    // MISE À JOUR DES BOUTONS ARCADES

    // Bouton 1 (BLEU - Valider)
    but0.update();
    // Bouton 2 (ORANGE - Vue de l'ombre)
    but1.update();
    // Bouton 3 (VERT - Saisir/Déposer)
    but2.update();

    // BOUTON 1 (BLEU - Valider)
    digitalWrite(LED_BOUTON_BLEU_PIN_1, but0.isPressed() ? LOW : HIGH);

    // Envoi d'un message OSC à Unity lorsque le bouton bleu est pressé
    if (but0.pressed())
    {
        monOsc.sendInt("/but0", 1);
    }
    // Envoi d'un message OSC à Unity lorsque le bouton bleu est relâché
    if (but0.released())
    {
        monOsc.sendInt("/but0", 0);
    }

    // BOUTON 2 (ORANGE - Vue de l'ombre)
    digitalWrite(LED_BOUTON_ORANGE_PIN_2, but1.isPressed() ? LOW : HIGH);

    // Envoi d'un message OSC à Unity lorsque le bouton orange est pressé
    if (but1.pressed())
    {
        monOsc.sendInt("/but1", 1);
    }
    // Envoi d'un message OSC à Unity lorsque le bouton orange est relâché
    if (but1.released())
    {
        monOsc.sendInt("/but1", 0);
    }

    // BOUTON 3 (VERT - Saisir/Déposer)
    digitalWrite(LED_BOUTON_VERT_PIN_3, but2.isPressed() ? LOW : HIGH);

    // Envoi d'un message OSC à Unity lorsque le bouton vert est pressé
    if (but2.pressed())
    {
        monOsc.sendInt("/but2", 1);
    }
    // Envoi d'un message OSC à Unity lorsque le bouton vert est relâché
    if (but2.released())
    {
        monOsc.sendInt("/but2", 0);
    }

    // GESTION DU POTENTIOMÈTRE QUI TOURNE LA LAMPE (Broche A2)

    // Envoi d'un message OSC à Unity toutes les 20 ms avec la valeur du potentiomètre
    if (chronoPot.hasPassed(20))
    {
        chronoPot.restart();
        int valeur = analogRead(POT_LAMPE_PIN);
        monOsc.sendInt("/pot", valeur);
    }

    // GESTION DU POTENTIOMÈTRE QUI FAIT DÉPLACER EN AXE X LE JOYSTICK (Broche A0)
    // Envoi d'un message OSC à Unity toutes les 20 ms avec la valeur du joystick en axe X
    if (chronoJoystickX.hasPassed(20))
    {
        chronoJoystickX.restart();
        int valeur = analogRead(JOYSTICK_X_PIN);
        monOsc.sendInt("/joystickX", valeur);
    }

    // GESTION DU POTENTIOMÈTRE QUI FAIT DÉPLACER EN AXE Y LE JOYSTICK (Broche A1)
    // Envoi d'un message OSC à Unity toutes les 20 ms avec la valeur du joystick en axe Y
    if (chronoJoystickY.hasPassed(20))
    {
        chronoJoystickY.restart();
        int valeur = analogRead(JOYSTICK_Y_PIN);
        monOsc.sendInt("/joystickY", valeur);
    }
}