using System;
using UnityEngine;

namespace Ranch
{
    // Toujours ajouter à la fin : les fiches existantes gardent leur type (enregistré comme un numéro).
    public enum TypeNourriture { Herbe, Foin, Cereales, Graines,
        // (2026-12-16) pas une nourriture : le fumier voyage dans la brouette comme un lot de foin (FumierPaturage)
        Fumier,
        // (2026-12-16) le fumier mélangé à du foin, chauffé dans le bac (BacCompost)
        Compost,
        // (2026-12-30) les deux autres fourrages des croisements (MangeoireMelange) : comme du foin, à la fourche, chacun sa couleur
        Luzerne, Trefle }
    public enum QualiteNourriture { Faible, Moyenne, Elevee }
    public enum EffetSante { Positif, Neutre, NegatifALaLongue }

    // Fiche d'une nourriture (un asset par type et qualité : Create > Ranch > Nourriture).
    // Toutes ses caractéristiques se règlent ici ; aucune qualité ne doit être
    // toujours la meilleure (chacune a un avantage et un inconvénient).
    [CreateAssetMenu(menuName = "Ranch/Nourriture", fileName = "Nourriture")]
    public class Nourriture : ScriptableObject
    {
        public TypeNourriture type = TypeNourriture.Foin;
        public QualiteNourriture qualite = QualiteNourriture.Moyenne;
        [Tooltip("Points de la jauge de faim remplis par unité mangée.")]
        public float valeurNutritive = 2f;
        [Tooltip("Kilos pris par la bête par unité mangée.")]
        public float gainPoids = 0.8f;
        [Tooltip("Positif : la santé monte tant qu'elle en mange. Négatif à la longue : la santé baisse si c'est sa seule nourriture trop longtemps.")]
        public EffetSante effetSante = EffetSante.Neutre;
        [Tooltip("Points de santé gagnés ou perdus par minute quand l'effet s'applique.")]
        public float santeParMinute = 0.3f;
        [Tooltip("Négatif à la longue : minutes où c'est la seule nourriture avant que la santé baisse.")]
        public float minutesAvantEffetNegatif = 20f;
        [Tooltip("Minutes avant qu'un lot s'abîme (il est alors perdu).")]
        public float conservationMinutes = 150f;
        [Tooltip("Place prise par une unité dans la grange, la benne et la brouette.")]
        public float encombrement = 1f;

        // « foin faible », « herbe », « céréales de qualité »...
        // Couleur de debug selon la qualité : gris = faible, jaune = moyen, vert = de qualité.
        public Color CouleurDebug =>
            type == TypeNourriture.Fumier ? new Color(0.27f, 0.17f, 0.09f)
            : type == TypeNourriture.Compost ? new Color(0.08f, 0.055f, 0.04f)
            : qualite == QualiteNourriture.Faible ? new Color(0.55f, 0.55f, 0.55f)
            : qualite == QualiteNourriture.Elevee ? new Color(0.35f, 0.75f, 0.2f)
            : new Color(0.9f, 0.78f, 0.25f);

        // Se montre en vraie paille (FormePaille), à sa couleur.
        public bool EnPaille => type == TypeNourriture.Foin || type == TypeNourriture.Luzerne || type == TypeNourriture.Trefle;

        // Ni à manger, ni pour un râtelier : pour la terre.
        public bool PourLaTerre => type == TypeNourriture.Fumier || type == TypeNourriture.Compost;

        public string Nom
        {
            get
            {
                if (type == TypeNourriture.Fumier) return "fumier";
                if (type == TypeNourriture.Compost) return "compost";
                if (type == TypeNourriture.Luzerne) return "luzerne";
                if (type == TypeNourriture.Trefle) return "trèfle";
                string nom = type == TypeNourriture.Herbe ? "herbe" : type == TypeNourriture.Cereales ? "céréales"
                    : type == TypeNourriture.Graines ? "graines" : "foin";
                if (type == TypeNourriture.Herbe) return nom;
                bool feminin = type == TypeNourriture.Cereales || type == TypeNourriture.Graines;
                switch (qualite)
                {
                    case QualiteNourriture.Faible: return nom + (feminin ? " faibles" : " faible");
                    case QualiteNourriture.Elevee: return nom + " de qualité";
                    default: return nom + (feminin ? " moyennes" : " moyen");
                }
            }
        }
    }

    // Un lot de nourriture dans un contenant (stock, benne, brouette, râtelier,
    // fourche) : une seule nourriture à la fois, une quantité, et son âge en minutes
    // (passé la conservation, le lot est abîmé et perdu). La place prise dépend de
    // l'encombrement de la nourriture.
    [Serializable]
    public class Lot
    {
        public Nourriture nourriture;
        public float quantite;
        public float age;

        public bool Vide => !nourriture || quantite < 0.01f;
        public bool Accepte(Nourriture n) => Vide || n == nourriture;
        public string Nom => nourriture ? nourriture.Nom : "rien";
        public float MinutesAvantAbime => nourriture ? Mathf.Max(0f, nourriture.conservationMinutes - age) : 0f;

        // Quantité qui tient encore dans « capacitePlace » (en unités de place).
        public float QuantiteMax(Nourriture n, float capacitePlace) =>
            Mathf.Max(0f, (capacitePlace - (Vide ? 0f : quantite * nourriture.encombrement)) / Mathf.Max(0.01f, n.encombrement));

        // Retourne la quantité réellement entrée (0 si autre nourriture ou plus de place).
        // L'âge devient la moyenne des deux lots, pondérée par les quantités.
        public float Ajouter(Nourriture n, float q, float ageArrivee, float capacitePlace)
        {
            if (!n || !Accepte(n)) return 0f;
            // Vide (ou presque) d'une autre nourriture : on repart de zéro. De la même, on garde le peu qui reste :
            // versée par petites quantités (des graines, quelques grammes par image), elle doit s'accumuler.
            if (!nourriture || (Vide && n != nourriture)) { nourriture = n; quantite = 0f; age = ageArrivee; }
            float ajoute = Mathf.Clamp(q, 0f, QuantiteMax(n, capacitePlace));
            if (ajoute <= 0f) return 0f;
            age = (age * quantite + ageArrivee * ajoute) / (quantite + ajoute);
            quantite += ajoute;
            return ajoute;
        }

        // Le dernier visuel teinté et sa couleur (pas sauvés) : « Afficher » est appelé à chaque image, et la teinte ne change presque jamais
        // (chaque appel cherchait les rendus et lisait « material », qui fabrique une copie du matériau).
        [NonSerialized] Transform visuelTeinte;
        [NonSerialized] Color couleurTeinte;

        // Le foin visible prend la couleur de debug de la nourriture contenue.
        public void Teinter(Transform visuel)
        {
            if (Vide) return;
            var couleur = nourriture.CouleurDebug;
            if (visuelTeinte == visuel && couleurTeinte == couleur) return;
            foreach (var rendu in visuel.GetComponentsInChildren<Renderer>(true))
                if (rendu.material.color != couleur) rendu.material.color = couleur;
            visuelTeinte = visuel;
            couleurTeinte = couleur;
        }

        public float Retirer(float q)
        {
            float retire = Mathf.Clamp(q, 0f, quantite);
            quantite -= retire;
            return retire;
        }

        // Le lot vieillit ; passé sa conservation, il est abîmé et perdu.
        public void Vieillir(float minutes)
        {
            if (Vide) return;
            age += minutes;
            if (age >= nourriture.conservationMinutes) quantite = 0f;
        }

        // Le temps de cette frame, lu sur l'horloge du ranch (à appeler une fois par frame).
        public void VieillirCetteFrame() => Vieillir(Temps.MinutesEcoulees);

        // Le foin visible du contenant : teinté, caché s'il est vide, à la hauteur de ce qui reste
        // (« capacitePlace » = plein).
        public void Afficher(Transform visuel, float capacitePlace)
        {
            Teinter(visuel);
            visuel.gameObject.SetActive(!Vide);
            if (!Vide) visuel.localScale = new Vector3(1f, Mathf.Max(0.05f, quantite * nourriture.encombrement / capacitePlace), 1f);
        }
    }
}
