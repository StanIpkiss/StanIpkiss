using UnityEngine;

namespace Ranch
{
    // La séance « Tenir la corde », deuxième compétence du cheval de particulier (Benjamin, 2026-11-05). Le faux taureau (FauxTaureau) est dans la carrière dès le lancement et
    // disparaît à la fin. Il va de gauche à droite sur son rail. Une seule zone est tracée sur le sable de la carrière dès le lancement (Benjamin, 2026-11-05) : un contour jaune, le
    // centre vide, vert quand le cheval y est ; elle change d'endroit à chaque manche, au hasard, et s'éloigne à chaque séance. Il faut y être pour lancer : un lancer tiré dehors ne compte pas, même si la boucle passe sur
    // lui (jugé au moment du lancer, pas à l'arrivée). Monté, le joueur le prend au lasso ; dès cet instant, le temps est compté : viser la selle et y poser la corde (le
    // cheval la tient, CordeDeSelle), descendre, courir l'immobiliser avec [E]. Réussi : une prise, un point vert. Le temps fini, la corde échappe : une erreur ; à `erreursPourPerdre`, la séance est ratée. Un
    // lancer raté ne compte pas : il suffit de ramener la corde. `prisesAFaire` prises : séance réussie (3 séances = 100 %, la compétence acquise, le cheval tient toutes les bêtes).
    // Chaque séance réussie durcit la suivante : la zone est plus loin, il va plus vite, et il y a moins de temps. Cheval le mène depuis son Update.
    [System.Serializable]
    public class SeanceCorde
    {
        [Tooltip("Où est le faux taureau, dans la carrière (m autour de son centre).")]
        public Vector3 place = new Vector3(0f, 0.05f, 6f);
        [Min(1)] public int prisesAFaire = 3;
        [Tooltip("Erreurs qui font perdre la séance : à 2, la deuxième la termine.")]
        [Min(1)] public int erreursPourPerdre = 2;
        [Tooltip("Secondes pour descendre et l'immobiliser, comptées dès qu'il est pris : 1re, 2e, 3e séance. (Mesuré à 14 s : 7,6 et 3,5 s, après la descente.)")]
        public Vector3 dureesTenue = new Vector3(8f, 7f, 6f);
        [Tooltip("Distance de la zone au faux taureau, entre ces deux valeurs (m) : 1re, 2e, 3e séance. La zone change d'endroit à chaque manche, au hasard, à cette distance. " +
                 "Le cheval doit y être quand le joueur lance. Le lasso porte à 16 m.")]
        public Vector2[] distancesZone = { new Vector2(6f, 9f), new Vector2(9f, 12f), new Vector2(12f, 14.5f) };
        [Tooltip("Où la zone peut tomber, dans la carrière (m autour de son centre) : à gauche et à droite (x, pour rester entre les obstacles) ; du fond au plus près du faux taureau (z).")]
        public Vector2 limiteZoneX = new Vector2(-6f, 6f), limiteZoneZ = new Vector2(-8.3f, 2.5f);
        [Tooltip("La zone suivante tombe à au moins tant de mètres de la précédente.")]
        [Min(0f)] public float ecartZones = 4f;
        [Tooltip("Taille de la zone (m) : en largeur, en profondeur.")]
        public Vector2 tailleZone = new Vector2(7f, 3f);
        [Tooltip("Épaisseur du trait de la zone (m).")]
        [Min(0.02f)] public float traitZone = 0.2f;
        [Tooltip("Course du rail : il va de gauche à droite de tant de mètres de chaque côté.")]
        [Min(0.1f)] public float courseRail = 4f;
        [Tooltip("Sa vitesse sur le rail (m/s, au plus fort) : 1re, 2e, 3e séance.")]
        public Vector3 vitessesRail = new Vector3(2f, 3f, 4f);

        const string ObjLieu = "seance.corde.lieu", ObjSeance = "seance.corde";
        // Le but de toute la séance (traduit par Objectifs.Ajouter, qui passe par Langue.T).
        const string TexteObjectif = "Immobiliser le faux taureau";
        const int NombreZones = 3;
        const float HauteurTrait = 0.04f;
        static readonly Color Jaune = new Color(1f, 0.85f, 0.1f), Vert = new Color(0.3f, 0.95f, 0.35f);

        enum Phase { Lieu, Attraper, Poser, Immobiliser }

        public bool EnCours { get; private set; }
        public bool PeutEtrePris => phase == Phase.Attraper && cheval && cheval.EnSelle && lanceDepuisLaZone;
        // Le milieu de la zone de cette séance, dans le monde.
        public Vector3 ZoneActuelle => carriere ? carriere.transform.TransformPoint(CentreZone) : Vector3.zero;
        Vector3 CentreZone => new Vector3(placeZone.x, place.y, placeZone.y);
        bool DansLaZone
        {
            get
            {
                Vector3 ecart = carriere.transform.InverseTransformPoint(cheval.transform.position) - CentreZone;
                return Mathf.Abs(ecart.x) <= tailleZone.x / 2f && Mathf.Abs(ecart.z) <= tailleZone.y / 2f;
            }
        }
        public bool EstAuLasso => phase == Phase.Poser || phase == Phase.Immobiliser;
        public bool PeutImmobiliser => phase == Phase.Immobiliser && !cheval.EnSelle;

        Phase phase;
        Cheval cheval;
        Mains mains;
        Carriere carriere;
        FauxTaureau faux;
        LineRenderer zone;
        // L'endroit de la zone, cette manche (x, z dans la carrière).
        Vector2 placeZone;
        Lasso lassoPrete;
        int rang, prises, erreurs;
        float restant, dureeTenue;
        string dernierObjectif;
        // Ce dont le texte de l'objectif dépend (prises, erreurs, prises à faire) : tant que rien ne change, il n'est pas reconstruit.
        (int, int, int) cleObjectif;
        bool cleObjectifEcrite;
        // Le cheval est dans la zone (relevé à chaque image, et quand la zone change d'endroit) ; la couleur du trait n'est écrite que quand ça change.
        bool dansLaZone, zoneVerte, couleurEcrite;
        // Le lancer en cours : parti de la zone, ou non.
        bool lanceDepuisLaZone, volait;

        // La sauvegarde : prises faites, erreurs ; reprise juste après Commencer.
        public (int, int) Avancee => (prises, erreurs);
        public void Reprendre(int lesPrises, int lesErreurs)
        {
            prises = Mathf.Clamp(lesPrises, 0, prisesAFaire - 1);
            erreurs = Mathf.Clamp(lesErreurs, 0, erreursPourPerdre - 1);
        }
        // Le lasso prêté pour la séance (il n'est pas au joueur : pas sauvé dans son inventaire).
        public bool Prete(IObjetInventaire objet) => lassoPrete && ReferenceEquals(lassoPrete, objet);

        public void Commencer(Cheval leCheval, Mains leJoueur, Carriere laCarriere, int palierDeLaSeance)
        {
            cheval = leCheval;
            mains = leJoueur;
            carriere = laCarriere;
            rang = Mathf.Clamp(palierDeLaSeance, 0, NombreZones - 1);
            EnCours = true;
            phase = Phase.Lieu;
            prises = erreurs = 0;
            dernierObjectif = null;
            cleObjectifEcrite = couleurEcrite = false;
            lanceDepuisLaZone = volait = false;
            dureeTenue = dureesTenue[rang];
            faux = FauxTaureau.Creer(this, carriere.transform, place, courseRail, vitessesRail[rang]);
            placeZone = TirerPlaceZone(true);
            zone = ObjetEffrayant.TracerRectangle("Zone de lancer", carriere.transform, CentreZone + Vector3.up * HauteurTrait, tailleZone, traitZone);
            dansLaZone = DansLaZone;
            Objectifs.Ajouter(ObjLieu, "Aller à la carrière");
        }

        // Un endroit au hasard, à la distance de la séance, loin du précédent (`premiere` : il n'y en a pas). Si rien ne convient après assez d'essais, le dernier tiré.
        Vector2 TirerPlaceZone(bool premiere)
        {
            const int Essais = 40;
            var bornes = distancesZone[rang];
            var faux = new Vector2(place.x, place.z);
            var tire = placeZone;
            for (int i = 0; i < Essais; i++)
            {
                tire = new Vector2(Random.Range(limiteZoneX.x, limiteZoneX.y), Random.Range(limiteZoneZ.x, limiteZoneZ.y));
                float distance = Vector2.Distance(tire, faux);
                if (distance >= bornes.x && distance <= bornes.y && (premiere || Vector2.Distance(tire, placeZone) >= ecartZones)) break;
            }
            return tire;
        }

        // Une nouvelle manche : la zone part ailleurs.
        void DeplacerZone()
        {
            placeZone = TirerPlaceZone(false);
            zone.transform.localPosition = CentreZone + Vector3.up * HauteurTrait;
            dansLaZone = DansLaZone;
        }

        // Une image, la séance en cours.
        public void Suivre(float dt)
        {
            // Jaune ; vert quand le cheval y est (écrit seulement quand ça change).
            dansLaZone = DansLaZone;
            if (!couleurEcrite || dansLaZone != zoneVerte)
            {
                zone.startColor = zone.endColor = dansLaZone ? Vert : Jaune;
                zoneVerte = dansLaZone;
                couleurEcrite = true;
            }
            if (phase == Phase.Lieu)
            {
                if (!cheval.EnSelle || !carriere.Contient(cheval.transform.position)) return;
                Objectifs.Cocher(ObjLieu);
                DonnerLeLasso();
                faux.SurRail = true;
                phase = Phase.Attraper;
            }
            // Le lancer se juge quand il part : d'où le joueur a tiré.
            bool vole = lassoPrete && lassoPrete.EnVol;
            if (vole && !volait)
            {
                lanceDepuisLaZone = dansLaZone;
                Debug.Log($"Ranch : corde : lancer {(lanceDepuisLaZone ? "depuis la zone" : "hors de la zone : il ne compte pas")}.", cheval);
            }
            volait = vole;
            if (phase == Phase.Poser && cheval.Corde.Tient)
            {
                phase = Phase.Immobiliser;
                faux.Tire = true;
            }
            // Le lasso a été rangé, le faux taureau au bout : il est lâché.
            else if (phase == Phase.Poser && (!lassoPrete || lassoPrete.Attachee == null)) Rearmer();
            // Le temps court dès qu'il est pris : descendre fait partie de l'épreuve.
            if (EstAuLasso)
            {
                restant -= dt;
                RepereCalme.Montrer(Mathf.Clamp01(restant / dureeTenue), false);
                if (restant <= 0f)
                {
                    Erreur();
                    if (!EnCours) return;
                }
            }
            EcrireObjectif();
        }

        // La séance prête son lasso : le joueur n'a pas à en avoir un.
        void DonnerLeLasso()
        {
            lassoPrete = mains.Inventaire.Nouveau(TypeObjet.Lasso) as Lasso;
            if (lassoPrete) mains.Inventaire.Prendre(lassoPrete);
        }

        // Le lasso se referme sur lui (FauxTaureau.Attraper).
        public bool Prendre()
        {
            if (!PeutEtrePris) return false;
            phase = Phase.Poser;
            restant = dureeTenue;
            faux.SurRail = false;
            Debug.Log($"Ranch : corde : pris à {Mathf.Abs(cheval.Vitesse):0.0} m/s.", cheval);
            return true;
        }

        // Clic droit sur le lasso : il le lâche, et repart de zéro.
        public void Relacher()
        {
            if (phase == Phase.Poser) Rearmer();
        }

        // Le joueur a repris la corde à la selle : le faux taureau reste au bout de son lasso.
        public void CordeReprise()
        {
            if (phase != Phase.Immobiliser) return;
            phase = Phase.Poser;
            faux.Tire = false;
        }

        // [E] sur lui, le cheval tient la corde : une prise.
        public void Immobiliser()
        {
            if (phase != Phase.Immobiliser) return;
            prises++;
            Debug.Log($"Ranch : corde : prise {prises}/{prisesAFaire}, en {dureeTenue - restant:0.0} s sur {dureeTenue:0.0}, {erreurs} erreurs.", cheval);
            cheval.Corde.Lacher(cheval);
            cheval.Souffler();
            if (prises >= prisesAFaire)
            {
                EcrireObjectif();
                Objectifs.Cocher(ObjSeance);
                Finir(true);
                return;
            }
            DeplacerZone();
            Rearmer();
        }

        // Le temps est fini : la corde échappe au cheval.
        void Erreur()
        {
            erreurs++;
            Debug.Log($"Ranch : corde : elle a échappé au cheval, {erreurs} erreurs ({erreursPourPerdre} font perdre).", cheval);
            cheval.Corde.Lacher(cheval);
            cheval.Raler(false, 0f);
            if (erreurs >= erreursPourPerdre)
            {
                Objectifs.Echouer(ObjSeance, $"{prises} / {prisesAFaire}");
                Finir(false);
                return;
            }
            DeplacerZone();
            Rearmer();
        }

        void Rearmer()
        {
            phase = Phase.Attraper;
            faux.Tire = false;
            faux.SurRail = true;
        }

        // L'objectif de la séance, un seul vrai but (Benjamin, 2026-11-17 : plus d'étapes écrites ; la zone jaune/verte, le viseur sur la selle, l'anneau du temps et [E] sur le faux taureau les montrent), avec un point
        // par prise (vert faite, blanc en cours, gris à faire), puis un point rouge par erreur.
        void EcrireObjectif()
        {
            // Appelée chaque image : le texte n'est reconstruit que si un de ces nombres a changé.
            var cle = (prises, erreurs, prisesAFaire);
            if (cleObjectifEcrite && cle == cleObjectif) return;
            cleObjectif = cle;
            cleObjectifEcrite = true;
            var texte = new System.Text.StringBuilder(TexteObjectif);
            for (int i = 0; i < prisesAFaire; i++)
                texte.Append($" <color={(i < prises ? "#5DF05D" : i == prises ? "#FFFFFF" : "#FFFFFF55")}><size=180%><voffset=-0.12em>•</voffset></size></color>");
            for (int i = 0; i < erreurs; i++)
                texte.Append(" <color=#FF594D><size=180%><voffset=-0.12em>•</voffset></size></color>");
            string complet = texte.ToString();
            if (complet == dernierObjectif) return;
            dernierObjectif = complet;
            Objectifs.Ajouter(ObjSeance, complet);
        }

        void Finir(bool reussie)
        {
            int faites = prises;
            Nettoyer();
            cheval.Education.TerminerCorde(reussie, faites, prisesAFaire);
        }

        // Abandon : rien n'est gagné, rien n'est perdu.
        public void Arreter()
        {
            if (!EnCours) return;
            Objectifs.Retirer(ObjLieu);
            Objectifs.Retirer(ObjSeance);
            Nettoyer();
        }

        // Le faux taureau disparaît avec la séance, et le lasso prêté retourne d'où il vient.
        void Nettoyer()
        {
            EnCours = false;
            // (En quittant le Play, le joueur peut avoir déjà disparu.)
            if (cheval && mains) cheval.Corde.Lacher(cheval);
            if (faux) Object.Destroy(faux.gameObject);
            if (zone) Object.Destroy(zone.gameObject);
            if (lassoPrete)
            {
                if (mains) mains.Inventaire.Retirer(lassoPrete);
                Object.Destroy(lassoPrete.gameObject);
            }
            lassoPrete = null;
        }
    }
}
