// FICHIER : OscProcess.cs

// Ce code gère la communication OSC entre la console physique ArcBox (Arduino) et le jeu dans Unity.
// Il utilise la bibliothèque extOSC pour recevoir les actions des boutons, du potentiomètre et du joystick, et pour envoyer la couleur de la bande LED.
// Auteur(s) du code OscProcess : Christian Mendoza, Nathan Simon & Nicolas Cruz.

// BIBLIOTHÈQUES UTILISÉES.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using extOSC;
using AtelierOmbres;

public class OscProcess : MonoBehaviour
{
    // RÉFÉRENCES AUX COMPOSANTS OSC ET AU SCRIPT DU JEU.
    public OSCReceiver oscReceiver;
    public OSCTransmitter oscTransmitter;
    public Chambre chambre;

    // RÉGLAGES DE CONVERSION POUR LE POTENTIOMÈTRE (0 à 1023 -> 0.0 à 1.0).
    public int potInMin = 0;
    public int potInMax = 1023;
    public float potOutMin = 0.0f;
    public float potOutMax = 1.0f;

    // RÉGLAGES DE CONVERSION POUR LE JOYSTICK EN AXE X (0 à 1023 -> -1.0 à 1.0).
    public int joyxInMin = 0;
    public int joyxInMax = 1023;
    public float joyxOutMin = -1.0f;
    public float joyxOutMax = 1.0f;

    // RÉGLAGES DE CONVERSION POUR LE JOYSTICK EN AXE Y (0 à 1023 -> -1.0 à 1.0).
    public int joyyInMin = 0;
    public int joyyInMax = 1023;
    public float joyyOutMin = -1.0f;
    public float joyyOutMax = 1.0f;

    // FONCTION Start() : INITIALISATION DES LIENS OSC AU DÉMARRAGE DU JEU.
    void Start()
    {
        // Si le script Chambre n'est pas relié dans l'Inspecteur, on le cherche dans la scène.
        if (chambre == null)
            chambre = FindObjectOfType<Chambre>();

        // On écoute l'événement du jeu pour envoyer la couleur de la bande LED à l'Arduino.
        if (chambre != null)
            chambre.OnLedStateChanged += EnvoyerEtatLed;

        // Association de chaque adresse OSC reçue avec sa fonction de traitement.
        oscReceiver.Bind("/but0", TraiterMessageBut0);
        oscReceiver.Bind("/but1", TraiterMessageBut1);
        oscReceiver.Bind("/but2", TraiterMessageBut2);
        oscReceiver.Bind("/pot", TraiterMessagePot);
        oscReceiver.Bind("/joystickX", TraiterMessageJoystickX);
        oscReceiver.Bind("/joystickY", TraiterMessageJoystickY);
    }

    // FONCTION OnDestroy() : NETTOYAGE LORS DE LA FERMETURE DU JEU
    void OnDestroy()
    {
        // On se désabonne de l'événement LED pour éviter les erreurs
        if (chambre != null)
            chambre.OnLedStateChanged -= EnvoyerEtatLed;
    }

    // ENVOI DE L'ÉTAT DE LA BANDE LED À L'ARDUINO (0 = Blanc, 1 = Vert réussite, 2 = Rouge erreur)
    public void EnvoyerEtatLed(int etat)
    {
        if (oscTransmitter == null) return;

        // Création et envoi du message OSC sur l'adresse "/led"
        OSCMessage message = new OSCMessage("/led");
        message.AddValue(OSCValue.Int(etat));
        oscTransmitter.Send(message);
    }

    // RÉCEPTION DU BOUTON BLEU (/but0) : VALIDER OU CONTINUER
    void TraiterMessageBut0(OSCMessage message)
    {
        // Récupérer la valeur du premier argument en tant qu'entier :
        int valeur = message.Values[0].IntValue;

        // Déboguer
        // Debug.Log("Reçu : " + message.Address + " " + valeur);

        // Traiter la valeur (1 = bouton appuyé, 0 = relâché)
        if (valeur == 1)
        {
            chambre.AppuyerBoutonBleu();
        }
        else
        {
            // Rien à faire quand le bouton est relâché
        }
    }

    // RÉCEPTION DU BOUTON ORANGE (/but1) : ACTIVER OU DÉSACTIVER L'OMBRE
    void TraiterMessageBut1(OSCMessage message)
    {
        // Récupérer la valeur du premier argument en tant qu'entier :
        int valeur = message.Values[0].IntValue;

        // Déboguer
        // Debug.Log("Reçu : " + message.Address + " " + valeur);

        // Traiter la valeur (1 = bouton appuyé, 0 = relâché)
        if (valeur == 1)
        {
            chambre.AppuyerBoutonOrange();
        }
        else
        {
            // Rien à faire quand le bouton est relâché
        }
    }

    // RÉCEPTION DU BOUTON VERT (/but2) : SAISIR OU DÉPOSER UN OBJET
    void TraiterMessageBut2(OSCMessage message)
    {
        // Récupérer la valeur du premier argument en tant qu'entier :
        int valeur = message.Values[0].IntValue;

        // Déboguer
        // Debug.Log("Reçu : " + message.Address + " " + valeur);

        // Traiter la valeur (1 = bouton appuyé, 0 = relâché)
        if (valeur == 1)
        {
            chambre.AppuyerBoutonVert();
        }
        else
        {
            // Rien à faire quand le bouton est relâché
        }
    }

    // RÉCEPTION DU POTENTIOMÈTRE (/pot) : ANGLE DE LA LAMPE
    void TraiterMessagePot(OSCMessage message)
    {
        // Récupérer la valeur du premier argument en tant qu'entier :
        int valeur = message.Values[0].IntValue;

        // Déboguer
        // Debug.Log("Reçu : " + message.Address + " " + valeur);

        // Conversion de la valeur brute (0 à 1023) en valeur entre 0.0 et 1.0
        float ajustee = (((float)valeur - potInMin) / (potInMax - potInMin) * (potOutMax - potOutMin) + potOutMin);

        // Traiter la valeur (Destination : angle de la lampe)
        chambre.SetPosition(ajustee);
    }

    // RÉCEPTION DU JOYSTICK AXE X (/joystickX) : DÉPLACEMENT GAUCHE / DROITE
    void TraiterMessageJoystickX(OSCMessage message)
    {
        // Récupérer la valeur du premier argument en tant qu'entier :
        int valeur = message.Values[0].IntValue;

        // Déboguer
        // Debug.Log("Reçu : " + message.Address + " " + valeur);

        // Conversion de la valeur brute (0 à 1023) en valeur entre -1.0 et 1.0
        float ajustee = (((float)valeur - joyxInMin) / (joyxInMax - joyxInMin) * (joyxOutMax - joyxOutMin) + joyxOutMin);

        // Traiter la valeur (Destination : déplacement gauche/droite)
        chambre.SetPosition2(ajustee);
    }

    // RÉCEPTION DU JOYSTICK AXE Y (/joystickY) : DÉPLACEMENT HAUT / BAS
    void TraiterMessageJoystickY(OSCMessage message)
    {
        // Récupérer la valeur du premier argument en tant qu'entier :
        int valeur = message.Values[0].IntValue;

        // Déboguer
        // Debug.Log("Reçu : " + message.Address + " " + valeur);

        // Conversion de la valeur brute (0 à 1023) en valeur entre -1.0 et 1.0
        float ajustee = (((float)valeur - joyyInMin) / (joyyInMax - joyyInMin) * (joyyOutMax - joyyOutMin) + joyyOutMin);

        // Traiter la valeur (Destination : déplacement haut/bas)
        chambre.SetPosition3(ajustee);
    }
}