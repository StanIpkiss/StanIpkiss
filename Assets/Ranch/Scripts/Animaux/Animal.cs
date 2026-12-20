using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // Ce que toutes les bêtes du ranch partagent : trois jauges (soif, faim, santé), la santé qui en découle,
    // la qualité d'élevage, un vrai corps (CharacterController) qui bute sur les clôtures et les autres bêtes,
    // une prise de poids qui ralentit en approchant du poids max, et ses actions ([E], la colonne : ChoixActions).
    // Chaque espèce a sa classe (Bovin, Poule, Cheval) avec ses réglages et son comportement.
    [RequireComponent(typeof(CharacterController))]
    public abstract class Animal : MonoBehaviour, IActionsColonne
    {
        // Au-delà, une bête qui n'avance plus (coincée contre une clôture ou une autre bête) change de but.
        const float DureeBlocageMax = 1.5f;

        protected CharacterController corps;
        // Secondes depuis lesquelles la bête n'avance presque plus.
        protected float tempsBloque;

        public abstract float Soif { get; }
        public abstract float Faim { get; }
        public abstract float Sante { get; }

        // Ce qu'elle montre quand elle perd de la santé (rougit, chancelle, crie).
        Detresse detresse;
        // Minutes passées sans eau ou sans nourriture depuis la dernière perte de santé.
        float minutesPrivation;

        // Rassasiée un peu avant 100 : sinon la baisse continue des besoins l'empêcherait de jamais finir de boire ou de manger.
        protected const float Rassasiee = 98f;

        protected virtual void Awake()
        {
            corps = GetComponent<CharacterController>();
            // Normalement sur le prefab (réglable) ; sinon ajoutée avec ses valeurs par défaut.
            detresse = GetComponent<Detresse>();
            if (!detresse) detresse = gameObject.AddComponent<Detresse>();
        }

        // ───── La colonne des actions ([E], ChoixActions) ─────
        // Une bête ordinaire n'a que son action habituelle ; le cheval y ajoute ses soins (Cheval.ActionsColonne). Son état ne se lit plus en
        // la visant (la roue d'actions et sa part « État » sont supprimées le 2026-11-14 ; Benjamin : « on peut le voir via la pancarte »).
        // Une liste vide partagée (lue seulement : Interaction.GererColonne la parcourt, ne la modifie jamais) : rien à allouer à chaque appel.
        static readonly List<ActionColonne> aucuneActionColonne = new List<ActionColonne>();
        public virtual List<ActionColonne> ActionsColonne(Mains mains) => aucuneActionColonne;
        // Vrai : [E] ouvre la colonne même pour une seule action (IActionsColonne.ColonneMemeSeule ; le bœuf, 2026-12-07).
        public virtual bool ColonneMemeSeule => false;

        // Le seuil « bien nourri » sous lequel une jauge passe à l'orange.
        protected abstract float SeuilEtat { get; }

        // Ses jauges, lues en direct : soif, faim, santé (le cheval y ajoute la propreté et l'endurance) ; montrées quand on monte le cheval
        // (JaugesMonture).
        public virtual List<Jauge> Jauges() => new List<Jauge>
        {
            new Jauge { nom = "Soif", icone = IconesDessinees.Goutte(), valeur = () => Soif, seuil = SeuilEtat },
            new Jauge { nom = "Faim", icone = IconesDessinees.Assiette(), valeur = () => Faim, seuil = SeuilEtat },
            new Jauge { nom = "Santé", icone = IconesDessinees.Croix(), valeur = () => Sante, seuil = SeuilEtat },
        };

        // ───── Qualité de l'élevage ─────
        // Qualité (0-100) : moitié la moyenne des jauges (soif, faim, santé) sur toute la vie de la bête,
        // moitié la note moyenne de ce qu'elle a mangé.
        // Non sérialisés : un petit (copie de sa mère) repart de zéro.

        protected float cumulJauges, minutesSuivies, cumulNoteNourriture, unitesMangees;
        protected virtual float JaugesActuelles => (Soif + Faim + Sante) / 3f;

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
        protected Nourriture DernierRepas => dernierRepas;
        float minutesMemeNourriture;

        // À appeler quand elle mange : sa note compte dans la qualité, et la nourriture agit sur la santé.
        protected void NoterRepas(Nourriture nourriture, float unites, float note)
        {
            if (nourriture != dernierRepas) minutesMemeNourriture = 0f;
            dernierRepas = nourriture;
            cumulNoteNourriture += note * unites;
            unitesMangees += unites;
        }

        // Santé gagnée (ou perdue) pendant « minutes » : elle monte si la soif et la faim sont au-dessus du seuil
        // « bien nourri ». S'y ajoute l'effet de la nourriture : positif tant qu'elle en mange, négatif si c'est sa
        // seule nourriture depuis trop longtemps. Privée d'eau ou de nourriture, elle perd en plus « perte » points
        // d'un coup, toutes les « secondesUneVide » si la soif OU la faim est à 0, toutes les « secondesDeuxVides » si
        // les deux le sont ; à chaque fois, on le voit et on l'entend (Detresse).
        protected float SanteGagnee(float minutes, float seuilBienNourri, float gainParMinute,
            float perte, float secondesUneVide, float secondesDeuxVides)
        {
            float gain = SanteNourriture(minutes);
            bool soifVide = Soif <= 0f, faimVide = Faim <= 0f;
            if (!soifVide && !faimVide)
            {
                minutesPrivation = 0f;
                if (Soif > seuilBienNourri && Faim > seuilBienNourri) gain += gainParMinute * minutes;
                return gain;
            }
            float intervalle = Mathf.Max(1f, soifVide && faimVide ? secondesDeuxVides : secondesUneVide) / 60f;
            minutesPrivation += minutes;
            bool perdue = false;
            while (minutesPrivation >= intervalle)
            {
                minutesPrivation -= intervalle;
                gain -= perte;
                perdue = true;
            }
            if (perdue && perte > 0f && detresse) detresse.Souffrir();
            return gain;
        }

        // Elle souffre : on le voit et on l'entend (Detresse).
        protected void MontrerDetresse() { if (detresse) detresse.Souffrir(); }

        // L'effet de ce qu'elle mange sur sa santé pendant « minutes ».
        float SanteNourriture(float minutes)
        {
            float gain = 0f;
            if (dernierRepas)
            {
                minutesMemeNourriture += minutes;
                if (dernierRepas.effetSante == EffetSante.Positif) gain += dernierRepas.santeParMinute * minutes;
                else if (dernierRepas.effetSante == EffetSante.NegatifALaLongue && minutesMemeNourriture > dernierRepas.minutesAvantEffetNegatif)
                    gain -= dernierRepas.santeParMinute * minutes;
            }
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
        // et des autres bêtes au lieu de les traverser. Retourne vrai une fois arrivée (à « tolerance » mètres de la cible :
        // 15 cm pour flâner ; resserrée pour une place de repas, où la bouche doit tomber sur la nourriture).
        protected bool Avancer(Vector3 cible, float vitesse, float tolerance = 0.15f)
        {
            Vector3 versCible = cible - transform.position;
            versCible.y = 0f;
            float distance = versCible.magnitude;
            if (distance < tolerance)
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
            NoterCap(direction);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(direction), VirageMax * Time.deltaTime);
        }

        // Degrés par seconde quand elle se tourne vers un point.
        protected virtual float VirageMax => 120f;

        // Là où elle veut aller : sa tête s'y tourne avant son corps (CorpsBovinVirage).
        float capVoulu;
        int imageCap = -10;
        protected void NoterCap(Vector3 direction)
        {
            capVoulu = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            imageCap = Time.frameCount;
        }
        public float EcartDeCap => Time.frameCount - imageCap <= 1 ? Mathf.DeltaAngle(transform.eulerAngles.y, capVoulu) : 0f;

        // ───── Repas : détecter où est la nourriture pour que la bouche tombe dessus (pour toutes les bêtes) ─────
        // Chaque espèce donne sa portée de bouche (distance entre son pivot et son bec ou son museau quand elle mange) ;
        // l'objet (mangeoire, abreuvoir, râtelier…) donne son emprise et la hauteur de ce qu'il contient.

        // Le point où la bouche doit arriver : le point de l'emprise le plus proche de « depuis », enfoncé de « enfoncement »
        // vers son centre (sans dépasser la moitié de ce qui reste), à la hauteur « hauteur » (la surface de la nourriture).
        protected static Vector3 PointDeBouche(Bounds emprise, Vector3 depuis, float enfoncement, float hauteur)
        {
            var plan = new Vector3(depuis.x, emprise.center.y, depuis.z);
            Vector3 bord = emprise.ClosestPoint(plan);
            Vector3 versCentre = emprise.center - bord;
            versCentre.y = 0f;
            float restant = versCentre.magnitude;
            if (restant > 0.001f) bord += versCentre / restant * Mathf.Min(enfoncement, restant * 0.5f);
            return new Vector3(bord.x, hauteur, bord.z);
        }
    }
}
