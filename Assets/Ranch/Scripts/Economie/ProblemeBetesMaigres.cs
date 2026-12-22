using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // « LES HILL ME VENDENT DES BÊTES MAIGRES » (2026-12-16, le problème de Sam Miller, choisi par Benjamin) : le joueur lui AMÈNE UNE belle
    // bête, d'au moins `poidsMin` kg, dans son enclos de vente.
    //  - Une bête du joueur est dans l'enclos : il quitte son comptoir et VIENT LA VOIR (devant la clôture) ; on lui parle là.
    //  - En chemin ou devant l'enclos, il VOIT le joueur à côté : il s'arrête, se tourne vers lui et l'INTERPELLE (son dialogue s'ouvre), une
    //    fois par bête (Benjamin : « s'il me voit, hop, il m'interpelle »). Le dialogue fermé sans conclure, il reprend son chemin.
    //  - Assez lourde : il accepte de négocier. PAS D'ARGENT (Benjamin) : c'est une preuve, pas une vente. IL LA PREND (2026-12-17, Benjamin : « il
    //    ne la prend pas, elle reste ; si ensuite je fais une livraison, la bête est comptée ») : elle ne sert plus à la première vente.
    //  - Trop légère : il dit combien de kilos il manque ; elle reste au joueur, qui la ressort.
    //  - Plus de bête à voir (ou c'est réglé et la conversation est finie) : il retourne à son comptoir.
    // Temps mesuré sur les réglages : une vache achetée (250 kg) bien nourrie au foin moyen fait 350 kg en 5 min, 500 kg en 17 min (un taureau :
    // 11 min) ; 1,5 fois plus vite au foin de qualité.
    public class ProblemeBetesMaigres : ProblemeCommercant
    {
        [Tooltip("Le poids (kg) de la bête qu'il veut voir.")]
        [Min(1f)] [SerializeField] float poidsMin = 500f;
        [Tooltip("Où on l'amène, dans l'objectif à l'écran.")]
        [SerializeField] string amenerA = "à la boucherie";

        [Header("Il interpelle le joueur")]
        [Tooltip("Il le voit d'aussi près (m), devant lui, sans mur entre eux.")]
        [Min(0f)] [SerializeField] float distanceInterpeller = 5f;
        [Tooltip("Son champ de vision (degrés, de chaque côté de son avant).")]
        [Range(0f, 180f)] [SerializeField] float champ = 100f;
        [Header("Il retourne à son comptoir")]
        [Tooltip("La conversation finie, il attend que le joueur soit à cette distance (m)...")]
        [Min(0f)] [SerializeField] float distanceDepart = 4f;
        [Tooltip("... ou tant de secondes.")]
        [Min(0f)] [SerializeField] float attenteDepart = 8f;

        // La bête qu'il regarde : la plus lourde du joueur dans son enclos.
        public Bovin Bete { get; private set; }
        public float PoidsMin => poidsMin;

        // (2026-12-21) CLIENT DU GRAND ABATTOIR : on l'y amène ; l'abattoir la prend, lui en livre une caisse, il la goûte, et c'est fait.
        bool remise, goutee;
        public bool Remise => remise;
        public bool PourLAbattoir => Accepte && !Regle && !remise && Commercant.Abattoir && Bete && Bete.Poids >= poidsMin;
        public Bovin RemettreALAbattoir()
        {
            var b = Bete;
            NegociationCommercant.Noter($"{b.Nom}, {b.Poids:0} kg : l'abattoir la prend pour {Commercant.Nom}, sans argent");
            remise = true;
            b.Pour = null;
            Bete = null;
            return b;
        }
        public void Gouter()
        {
            if (!remise || goutee) return;
            goutee = true;
            interpelle = false;
            NegociationCommercant.Noter($"{Commercant.Nom} a goûté la viande : il est prêt à négocier");
        }

        public override string SauverLeReste() => (remise ? "1" : "0") + (goutee ? "1" : "0");
        protected override void RelireLeReste(string reste)
        {
            remise = reste[0] == '1';
            // (la caisse était en route : la tournée du camion n'est pas sauvée, il l'a goûtée)
            goutee = remise;
            interpelle = false;
        }

        public override bool Fait => Commercant.Abattoir ? goutee : Bete && Bete.Poids >= poidsMin;
        public override bool Presque => Bete && Bete.Poids < poidsMin;
        public override int Demande => Mathf.RoundToInt(poidsMin);
        public override int Manque => Bete ? Mathf.Max(1, Mathf.CeilToInt(poidsMin - Bete.Poids)) : Demande;

        protected override string TexteObjectif => Commercant.Abattoir
            ? (remise ? $"Retourner voir {Commercant.Nom} dans sa boutique" : $"Amener une bête d'au moins {Demande} kg à l'abattoir")
            : Fait ? $"Montrer la bête à {Commercant.Nom}" : $"Amener une bête d'au moins {Demande} kg {amenerA}";
        protected override Vector3 LieuObjectif => Fait || remise || !Commercant.Enclos ? transform.position : Commercant.Enclos.transform.position;

        protected override void Conclure()
        {
            if (!Bete) return;   // (l'abattoir l'a déjà prise)
            // (Benjamin : « il ne faut pas que le joueur reçoive de l'argent » ; il la prend, comme les bêtes d'une vente)
            NegociationCommercant.Noter($"{Bete.Nom}, {Bete.Poids:0} kg : {Commercant.Nom} la prend, sans argent");
            Destroy(Bete.gameObject);
            Bete = null;
        }

        float prochainRegard;

        void Update()
        {
            if (Time.time < prochainRegard) return;
            prochainRegard = Time.time + 0.25f;
            if (Accepte && !Regle)
            {
                if (!remise) Regarder();
                SuivreObjectif();
            }
            if (DialoguePnj.Parle(transform))   // il reste là, le temps de parler ou de négocier
            {
                finConversation = Time.time;
                if (Bete) interpelle = true;   // (le joueur lui a parlé le premier : pas besoin de l'interpeller ensuite)
                return;
            }
            Interpeller();
            SeDeplacer();
        }

        void Regarder()
        {
            Bovin belle = null;
            foreach (var b in Commercant.BetesApportees()) if (!belle || b.Poids > belle.Poids) belle = b;
            if (belle == Bete) return;
            Bete = belle;
            interpelle = false;
            NegociationCommercant.Noter(belle ? $"dans l'enclos : {belle.Nom}, {belle.Poids:0} kg (il veut {poidsMin:0} kg)" : "plus de bête dans l'enclos");
        }

        // ───── Il voit le joueur : il l'interpelle ─────

        bool interpelle;          // déjà fait pour cette bête
        float finConversation = -100f;

        static Mains MainsDuJoueur => Joueur.Actuel ? Joueur.Actuel.GetComponentInChildren<Mains>() : null;

        float DistanceDuJoueur => Joueur.Actuel ? Vector3.ProjectOnPlane(Joueur.Actuel.transform.position - transform.position, Vector3.up).magnitude : float.MaxValue;

        void Interpeller()
        {
            if (Commercant.Abattoir ? interpelle || !goutee || Regle || !Accepte
                : interpelle || !dehors || !Bete || Regle) return;
            if (DistanceDuJoueur > distanceInterpeller || !VoitLeJoueur(transform, champ) || !Aborder(transform)) return;
            interpelle = true;
            NegociationCommercant.Noter($"{Commercant.Nom} voit le joueur à {DistanceDuJoueur:0.0} m : il s'arrête et l'interpelle");
        }

        // Il ouvre la conversation avec le joueur ; faux : pas maintenant (au volant, un menu, le joueur vise, un combat vient d'avoir lieu...).
        public static bool Aborder(Transform transform)
        {
            var mains = MainsDuJoueur;
            if (!mains || mains.Vehicule || mains.MenuOuvert || mains.MiniJeuEnCours || DialoguePnj.UnDialogueEnCours) return false;
            if (!transform.TryGetComponent(out VendeurMenu vendeur)) return false;
            vendeur.Aborder(mains);
            return DialoguePnj.UnDialogueEnCours;
        }

        static readonly RaycastHit[] entre = new RaycastHit[16];

        // (pour tout commerçant : aussi ReceptionCommercant)
        public static bool VoitLeJoueur(Transform transform, float champ)
        {
            var corps = CorpsPnj.De(transform);
            var joueur = Joueur.Actuel.transform;
            var vers = joueur.position - transform.position;
            vers.y = 0f;
            if (corps && vers.sqrMagnitude > 0.01f && Vector3.Angle(corps.Avant, vers) > champ) return false;
            int n = Physics.RaycastNonAlloc(transform.position + Vector3.up * 1.6f, vers.normalized, entre, vers.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (!entre[i].transform.IsChildOf(transform) && !entre[i].transform.IsChildOf(joueur)) return false;
            return true;
        }

        // ───── Il vient la voir, puis retourne à son comptoir ─────

        Vector3 poste, facePoste;
        bool dehors;
        float prochainDepart;
        readonly List<Vector3> chemin = new List<Vector3>();

        void SeDeplacer()
        {
            if (Commercant.Abattoir) return;   // (la bête est à l'abattoir : il reste chez lui)
            bool voulu = Bete && !Regle;
            // (une livraison est en cours : c'est ReceptionCommercant qui le déplace, et qui le ramènera)
            if (!voulu && Commercant.Reception && Commercant.Reception.Occupe) { dehors = false; return; }
            if (voulu == dehors || Time.time < prochainDepart) return;
            // (il ne tourne pas le dos dès que la conversation se ferme)
            if (!voulu && DistanceDuJoueur < distanceDepart && Time.time - finConversation < attenteDepart) return;
            var corps = CorpsPnj.De(transform);
            var enclos = Commercant.Enclos;
            if (!corps || (voulu && !enclos)) return;
            if (voulu) { poste = transform.position; facePoste = corps.Avant; }
            Vector3 but = voulu ? enclos.PlaceDevant : poste, face = voulu ? Bete.transform.position - but : facePoste;
            face.y = 0f;
            if (!Chemin.Trouver(transform.position, but, 0.3f, new[] { transform }, chemin))
            {
                prochainDepart = Time.time + 2f;
                NegociationCommercant.Noter($"{Commercant.Nom} ne trouve pas de chemin {(voulu ? "vers l'enclos" : "vers son comptoir")}");
                return;
            }
            dehors = voulu;
            corps.SuivreChemin(chemin, face);
            NegociationCommercant.Noter($"{Commercant.Nom} {(voulu ? "va voir la bête" : "retourne à son comptoir")}");
        }
    }
}
