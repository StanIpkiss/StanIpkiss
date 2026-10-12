using UnityEngine;

namespace Ranch
{
    // Ce que toutes les bêtes du ranch partagent : trois jauges (soif, faim, santé), la santé qui en découle,
    // la qualité d'élevage, un vrai corps (CharacterController) qui bute sur les clôtures et les autres bêtes,
    // et une prise de poids qui ralentit en approchant du poids max.
    // Chaque espèce a sa classe (Boeuf, Poule) avec ses réglages et son comportement.
    [RequireComponent(typeof(CharacterController))]
    public abstract class Animal : MonoBehaviour
    {
        // Au-delà, une bête qui n'avance plus (coincée contre une clôture ou une autre bête) change de but.
        const float DureeBlocageMax = 1.5f;

        protected CharacterController corps;
        // Secondes depuis lesquelles la bête n'avance presque plus.
        protected float tempsBloque;

        public abstract float Soif { get; }
        public abstract float Faim { get; }
        public abstract float Sante { get; }

        protected virtual void Awake()
        {
            corps = GetComponent<CharacterController>();
        }

        // ───── Qualité de l'élevage ─────
        // Qualité (0-100) : moitié la moyenne des jauges (soif, faim, santé) sur toute la vie de la bête,
        // moitié la note moyenne de ce qu'elle a mangé.
        // Non sérialisés : un petit (copie de sa mère) repart de zéro.

        protected float cumulJauges, minutesSuivies, cumulNoteNourriture, unitesMangees;
        float JaugesActuelles => (Soif + Faim + Sante) / 3f;

        public float Qualite
        {
            get
            {
                float jauges = minutesSuivies > 0f ? cumulJauges / minutesSuivies : JaugesActuelles;
                return unitesMangees > 0f ? (jauges + cumulNoteNourriture / unitesMangees) / 2f : jauges;
            }
        }

        // À appeler à chaque évolution des jauges : la moyenne de vie avance.
        protected void SuivreJauges(float minutes)
        {
            cumulJauges += JaugesActuelles * minutes;
            minutesSuivies += minutes;
        }

        // ───── Santé ─────

        // Effet sur la santé : ce que la bête mange, et depuis combien de minutes elle ne mange que ça.
        Nourriture dernierRepas;
        float minutesMemeNourriture;

        // À appeler quand elle mange : sa note compte dans la qualité, et la nourriture agit sur la santé.
        protected void NoterRepas(Nourriture nourriture, float unites, float note)
        {
            if (nourriture != dernierRepas) minutesMemeNourriture = 0f;
            dernierRepas = nourriture;
            cumulNoteNourriture += note * unites;
            unitesMangees += unites;
        }

        // Santé gagnée (ou perdue) pendant « minutes » : elle baisse si la soif OU la faim est à 0, monte si les deux
        // sont au-dessus du seuil « bien nourri ». S'y ajoute l'effet de la nourriture : positif tant qu'elle en
        // mange, négatif si c'est sa seule nourriture depuis trop longtemps.
        protected float SanteGagnee(float minutes, float seuilBienNourri, float perteParMinute, float gainParMinute)
        {
            float gain = 0f;
            if (dernierRepas)
            {
                minutesMemeNourriture += minutes;
                if (dernierRepas.effetSante == EffetSante.Positif) gain += dernierRepas.santeParMinute * minutes;
                else if (dernierRepas.effetSante == EffetSante.NegatifALaLongue && minutesMemeNourriture > dernierRepas.minutesAvantEffetNegatif)
                    gain -= dernierRepas.santeParMinute * minutes;
            }
            if (Soif <= 0f || Faim <= 0f) gain -= perteParMinute * minutes;
            else if (Soif > seuilBienNourri && Faim > seuilBienNourri) gain += gainParMinute * minutes;
            return gain;
        }

        // ───── Corps ─────

        // Le poids réellement pris pour un gain « brut » : de moins en moins en approchant du poids max,
        // vite au début, puis lentement, sans jamais le dépasser.
        protected static float PoidsPris(float gainBrut, float poids, float poidsMax)
        {
            float rapport = poids / Mathf.Max(0.001f, poidsMax);
            return gainBrut * Mathf.Max(0f, 1f - rapport * rapport);
        }

        // Déplacement vers la cible avec un vrai corps : la bête glisse le long des clôtures
        // et des autres bêtes au lieu de les traverser. Retourne vrai une fois arrivée.
        protected bool Avancer(Vector3 cible, float vitesse)
        {
            Vector3 versCible = cible - transform.position;
            versCible.y = 0f;
            float distance = versCible.magnitude;
            if (distance < 0.15f)
            {
                tempsBloque = 0f;
                return true;
            }

            Vector3 direction = versCible / distance;
            Regarder(cible);
            // Ralentit tant qu'elle n'est pas tournée vers sa cible : évite de « glisser » de côté.
            float alignement = Mathf.Max(0.2f, Vector3.Dot(transform.forward, direction));
            float voulu = Mathf.Min(vitesse * alignement * Time.deltaTime, distance);
            Vector3 avant = transform.position;
            corps.Move(direction * voulu + Vector3.down * 5f * Time.deltaTime);
            Vector3 fait = transform.position - avant;
            fait.y = 0f;
            tempsBloque = fait.magnitude < voulu * 0.3f ? tempsBloque + Time.deltaTime : 0f;
            return false;
        }

        protected bool Bloquee()
        {
            if (tempsBloque < DureeBlocageMax) return false;
            tempsBloque = 0f;
            return true;
        }

        protected void Regarder(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(direction), 120f * Time.deltaTime);
        }
    }
}
