using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // CE QU'IL PEUT DONNER À SES HOMMES (2026-12-28, Benjamin : « j'aimerais pouvoir ajouter plusieurs trucs différents […] des armes, des fusils d'assaut et tout
    // […] c'est juste un proto »). Les modèles du pack « Low Poly Weapons VOL.1 », le même que le pistolet du jeu : l'homme les tient pour de vrai dans la vue du
    // PC (PoseHomme). PROTO : seul le pistolet tire en livraison ; le reste se choisit, se voit et se retient, sans effet.
    // Le fichier : Assets/Ranch/Resources/ArmoireLivraison.asset. Garder l'ordre (EquipeLivraison retient des numéros).
    public class ArmoireLivraison : ScriptableObject
    {
        public enum Genre { Arme, Pistolet, Grenade }

        [Serializable]
        public class Arme
        {
            public string nom;
            public Genre genre;
            public GameObject modele;
            public Sprite image;
            [Tooltip("Où va la main droite (repère du modèle, le canon vers -Z).")]
            public Vector3 poignee;
            [Tooltip("Où va la main gauche. Zéro : elle se tient d'une main, canon en l'air.")]
            public Vector3 appui;
            public bool ADeuxMains => appui != Vector3.zero;
        }

        public List<Arme> armes = new List<Arme>();
        [Tooltip("Les images des voitures à choisir, dans l'ordre du garage (EquipeLivraison.Garage).")]
        public List<Sprite> voitures = new List<Sprite>();

        static ArmoireLivraison charge;
        static ArmoireLivraison Charge => charge ? charge : charge = Resources.Load<ArmoireLivraison>("ArmoireLivraison");
        public static IReadOnlyList<Arme> Armes => Charge ? Charge.armes : (IReadOnlyList<Arme>)Array.Empty<Arme>();
        // Le vrai, celui qui tire.
        public static Arme Pistolet { get { foreach (var a in Armes) if (a.genre == Genre.Pistolet) return a; return null; } }
        public static Sprite Voiture(int modele) => Charge && modele < Charge.voitures.Count ? Charge.voitures[modele] : null;
    }
}
