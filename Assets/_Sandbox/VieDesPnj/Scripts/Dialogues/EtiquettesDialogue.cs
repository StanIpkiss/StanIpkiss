using System;

namespace Ranch
{
    // Les étiquettes qui remplissent les listes de l'éditeur de dialogues (2026-11-09, demande de Benjamin : « quelque chose de
    // générique, pas 10 000 boutons »). L'éditeur n'a que 4 cartes (Réplique, Si…, Faire…, Fin) ; ce qu'une carte Si… peut vérifier
    // et ce qu'une carte Faire… peut faire, c'est la liste des fonctions qui portent ces étiquettes (lue toute seule par l'éditeur).
    // Ajouter une condition ou une action = UNE fonction de plus (dans PontYarn ou ailleurs), rien à toucher dans l'éditeur.
    //
    //   [YarnFunction("connait"), ConditionDialogue("Connaît le joueur")]              une fonction qui rend vrai/faux
    //   static bool Connait() …
    //   [YarnCommand("retenir"), ActionDialogue("Retenir…", "importance (0 à 1)")]     une commande
    //   static void Retenir(string souvenir, float importance) …
    //
    // Réglages de chaque ligne = les paramètres de la fonction, dans l'ordre : nombre (float, int) → case à chiffre ; texte (string)
    // → case à texte ; un texte nommé « souvenir » → liste des souvenirs déjà employés (+ nouveau). Les noms affichés à côté des cases
    // sont donnés après le libellé (sinon : le nom du paramètre).

    // Un mot qu'on tape dans le texte d'une réplique ou d'un choix avec @ (ex. @NomJoueur) : remplacé en jeu par ce que rend la
    // fonction (sans paramètre, [YarnFunction]). Taper @ dans l'éditeur ouvre la liste de tous ces mots.
    [AttributeUsage(AttributeTargets.Method)]
    public class MotDialogueAttribute : Attribute
    {
        public readonly string mot;
        public readonly string description;
        public MotDialogueAttribute(string mot, string description) { this.mot = mot; this.description = description; }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class ConditionDialogueAttribute : Attribute
    {
        public readonly string libelle;
        public readonly string[] champs;
        public ConditionDialogueAttribute(string libelle, params string[] champs) { this.libelle = libelle; this.champs = champs; }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class ActionDialogueAttribute : Attribute
    {
        public readonly string libelle;
        public readonly string[] champs;
        // Vrai : l'action ferme la conversation (ex. la cabine d'essayage) : la carte n'a pas de suite.
        public bool Termine { get; set; }
        public ActionDialogueAttribute(string libelle, params string[] champs) { this.libelle = libelle; this.champs = champs; }
    }
}
