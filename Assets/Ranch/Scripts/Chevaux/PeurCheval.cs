using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch
{
    // La peur du cheval (Benjamin, 2026-11-05) : ce qu'il fait d'un bruit (Bruits). Quelle que soit la force, il part À L'OPPOSÉ du bruit, plus ou moins loin : force reçue,
    // multipliée par sa `sensibilite`, faible : il s'alerte et s'éloigne de quelques mètres au trot (monté, il regarde seulement) ; moyenne : il fait volte-face et part au trot ; forte : il pile, se
    // cabre sur place, fait volte-face et part au galop. La fuite se compte en mètres, pas en secondes. Le temps de sa réaction, il n'écoute plus le joueur, puis lui rend la main.
    // Jamais d'éjection, et rien pendant une séance, un soin ou un mini-jeu (Cheval.PeutAvoirPeur).
    // `sensibilite` est le seul chiffre que les compétences auront à changer (désensibilisation, spécialisations). Cheval le mène depuis son Update. Docs/Peur.md.
    [System.Serializable]
    public class PeurCheval
    {
        public enum Reaction { Aucune, Alerte, Ecart, Frayeur }

        [Tooltip("La force d'un bruit est multipliée par ce chiffre : 0, plus rien ne lui fait peur ; 1, un cheval ordinaire.")]
        [Range(0f, 2f)] public float sensibilite = 1f;
        [Tooltip("Force reçue à partir de laquelle il s'alerte, fait un écart, prend une grosse frayeur.")]
        [Range(0f, 1f)] public float seuilAlerte = 0.15f, seuilEcart = 0.35f, seuilFrayeur = 0.7f;
        [Tooltip("Secondes après une réaction où un bruit qui n'est pas plus fort ne fait plus rien : klaxonner sans arrêt ne le fait pas sauter sans arrêt.")]
        [Min(0f)] public float repit = 2.5f;
        [Tooltip("Secondes où il regarde d'où vient le bruit.")]
        [Min(0f)] public float dureeRegard = 1.5f;

        [Header("Il s'éloigne du bruit")]
        [Tooltip("Mètres parcourus à l'opposé du bruit : alerte, écart, grosse frayeur.")]
        [Min(0f)] public float distanceAlerte = 4f, distanceEcartFuite = 12f, distanceFrayeurFuite = 28f;
        [Tooltip("Allure de sa fuite (0 pas, 1 trot, 2 galop) : alerte, écart, grosse frayeur. Il y va à la vitesse de l'allure, même avec des stats basses.")]
        [Range(0, 2)] public int allureAlerte = 1, allureEcart = 1, allureFrayeur = 2;
        [Tooltip("Part de ces distances quand il est tenu (monté, ou à la longe) : le cavalier le retient.")]
        [Range(0f, 1f)] public float partRetenu = 0.5f;
        [Tooltip("Son accélération est multipliée par ce chiffre pendant sa fuite : il part d'un coup.")]
        [Min(1f)] public float accelerationFuite = 3f;

        [Header("Volte-face")]
        [Tooltip("Secondes pour se tourner à l'opposé du bruit, d'où qu'il vienne.")]
        [Min(0.05f)] public float dureeVolte = 0.5f;
        [Tooltip("Mètres du bond qu'il fait en se tournant.")]
        [Min(0f)] public float distanceBond = 1.5f;
        [Tooltip("Tremblement de l'écran du cavalier (degrés) pendant la volte-face.")]
        [Min(0f)] public float secousseVolte = 1.2f;

        [Header("Grosse frayeur")]
        [Tooltip("Ralentissement (m/s²) quand il pile : il se cabre une fois presque arrêté, jamais en courant.")]
        [Min(0.1f)] public float freinageFrayeur = 14f;
        [Tooltip("Secondes au plus du cabrage, si le clip ne dit pas sa fin.")]
        [Min(0.1f)] public float cabrageMax = 3f;
        [Tooltip("Tremblement de l'écran du cavalier (degrés) pendant qu'il pile.")]
        [Min(0f)] public float secousseFrayeur = 2f;

        [Header("Essai dans l'éditeur (monté)")]
        [Tooltip("Dans l'éditeur, en selle : un bruit à côté du cheval (on ne peut pas klaxonner en le montant).")]
        public Key toucheEssai = Key.J;
        [Tooltip("Force du bruit d'essai : 0,7 fait un écart, 1 une grosse frayeur.")]
        [Range(0f, 1f)] public float forceEssai = 0.7f;

        const float DistanceEssai = 3f, PorteeEssai = 35f, VitesseCabrage = 0.5f, TenueOrdreCabrage = 0.15f, AttenteClipCabrage = 0.3f;
        // Sa fuite s'arrête au bout de tant de secondes, ou s'il est bloqué de tous les côtés (un box) : il ne reste pas à piétiner contre.
        const float FuiteMax = 8f, DelaiBlocage = 1.5f, VitesseBloque = 0.3f;
        // Il cherche la direction libre la plus proche de l'opposé du bruit, tant de mètres devant lui, tant de fois par seconde : il longe une clôture au lieu de s'y coller.
        const float PlaceFuite = 5f, RepitCap = 0.25f, PlaceBloquee = 1f;

        public Reaction EnCours { get; private set; }
        // Il a pris la main : le joueur ne le commande plus.
        public bool Active => EnCours != Reaction.Aucune;
        // Il casse son élan (Cheval ralentit d'autant).
        public bool Pile { get; private set; }
        // Le bond de la volte-face, en m/s : ajouté à son déplacement.
        public Vector3 Bond { get; private set; }

        Reaction derniere;
        Vector3 origine, fuite, cap, positionAvant;
        float debutVolte, debutFuite, debutCabrage, finRepit, finRegard, angleVolte, parcouru, distanceDepart, placeCap, prochainCap;
        // Ce qui barre sa direction voulue et à quelle distance : le texte n'est composé qu'au journal de fin de fuite.
        string gene;
        float distanceGene;
        bool enVolte, enFuite, cabrageLance;
        Joueur secoue;

        public bool Regarde(out Vector3 point)
        {
            point = origine;
            return Time.time < finRegard;
        }

        public void Entendre(Cheval cheval, in BruitEntendu bruit)
        {
            // Sa désensibilisation retire sa peur à mesure (EducationCheval.PartPeur).
            float recue = bruit.force * sensibilite * cheval.Education.PartPeur;
            var reaction = recue >= seuilFrayeur ? Reaction.Frayeur : recue >= seuilEcart ? Reaction.Ecart : recue >= seuilAlerte ? Reaction.Alerte : Reaction.Aucune;
            string refus = reaction == Reaction.Aucune ? null
                : !cheval.PeutAvoirPeur || !cheval.AuSol ? " (occupé : ignoré)"
                : (Active || Time.time < finRepit) && reaction <= derniere ? " (répit : ignoré)" : null;
            // « Aucune » (trop loin, trop faible) ne s'écrit pas : un klaxon ferait une ligne par cheval à portée.
            if (reaction == Reaction.Aucune) return;
            Debug.Log($"Ranch : peur : {cheval.Nom} entend {bruit.bruit.genre} à {bruit.distance:0.0} m, force reçue {recue:0.00} : {reaction}{refus}.", cheval);
            if (refus == null) Commencer(cheval, reaction, bruit.origine);
        }

        // Une réaction voulue, sans bruit : ce qui l'a effrayé est à cet endroit (un objet de la séance de désensibilisation).
        public void Effrayer(Cheval cheval, Reaction reaction, Vector3 depuis) => Commencer(cheval, reaction, depuis);

        // Dans l'éditeur, en selle.
        public void Essayer(Cheval cheval)
        {
            var corps = cheval.transform;
            Vector3 point = corps.position + corps.right * (Random.value < 0.5f ? -DistanceEssai : DistanceEssai);
            AudioSource.PlayClipAtPoint(SonsVehicules.Klaxon, point);
            Bruits.Emettre(new Bruit(GenreBruit.Autre, forceEssai, PorteeEssai), point);
        }

        void Commencer(Cheval cheval, Reaction reaction, Vector3 depuis)
        {
            Arreter(cheval);
            var corps = cheval.transform;
            derniere = reaction;
            origine = depuis;
            finRepit = Time.time + repit;
            finRegard = Time.time + dureeRegard;
            cheval.Raler(reaction == Reaction.Frayeur, 0f);
            // Monté, une simple alerte ne lui prend pas les rênes.
            if (reaction == Reaction.Alerte && cheval.EnSelle) return;

            EnCours = reaction;
            fuite = Vector3.ProjectOnPlane(corps.position - depuis, Vector3.up).normalized;
            if (fuite == Vector3.zero) fuite = corps.forward;
            cap = fuite;
            if (reaction == Reaction.Alerte) LancerFuite(cheval, null);
            else if (reaction == Reaction.Ecart) LancerVolte(cheval);
        }

        // Une image, tant qu'il a la main.
        public void Suivre(Cheval cheval, Joueur cavalier, float dt, ref bool avance, ref bool retient, ref float direction, ref int allure)
        {
            if (!cheval.PeutAvoirPeur)
            {
                Arreter(cheval);
                return;
            }
            avance = retient = false;
            direction = 0f;
            Bond = Vector3.zero;
            Pile = false;
            if (enFuite)
            {
                if (Fuir(cheval, ref avance, ref direction, ref allure)) Arreter(cheval);
            }
            else if (enVolte) Tourner(cheval, cavalier, dt);
            else Cabrer(cheval, cavalier);
        }

        void LancerVolte(Cheval cheval)
        {
            enVolte = true;
            debutVolte = Time.time;
            distanceDepart = Vector3.Distance(cheval.transform.position, origine);
            cap = cheval.DirectionLibre(fuite, PlaceFuite, out placeCap, out gene, out distanceGene);
            angleVolte = Vector3.SignedAngle(cheval.transform.forward, cap, Vector3.up);
        }

        // Il se tourne d'un coup à l'opposé du bruit, en bondissant : son élan se casse, il ne glisse pas à reculons.
        void Tourner(Cheval cheval, Joueur cavalier, float dt)
        {
            float t = (Time.time - debutVolte) / dureeVolte;
            if (t >= 1f)
            {
                enVoltePassee = true;
                LancerFuite(cheval, cavalier);
                return;
            }
            Pile = true;
            cheval.transform.Rotate(0f, angleVolte * dt / dureeVolte, 0f);
            Bond = cap * (distanceBond / dureeVolte);
            Secouer(cavalier, secousseVolte * (1f - t));
        }

        // Il pile, puis se cabre sur place (un cheval qui se cabre ne court pas), puis fait volte-face.
        void Cabrer(Cheval cheval, Joueur cavalier)
        {
            if (!cabrageLance)
            {
                Pile = true;
                Secouer(cavalier, secousseFrayeur);
                if (Mathf.Abs(cheval.Vitesse) > VitesseCabrage) return;
                cabrageLance = true;
                debutCabrage = Time.time;
                cheval.Cabrage = 1f;
                return;
            }
            float passe = Time.time - debutCabrage;
            if (passe >= TenueOrdreCabrage) cheval.Cabrage = 0f;
            if (passe < cabrageMax && (passe < AttenteClipCabrage || cheval.SeCabreAuClip)) return;
            LancerVolte(cheval);
        }

        void LancerFuite(Cheval cheval, Joueur cavalier)
        {
            enVolte = false;
            enFuite = true;
            debutFuite = Time.time;
            positionAvant = cheval.transform.position;
            parcouru = 0f;
            prochainCap = 0f;
            if (!enVoltePassee) distanceDepart = Vector3.Distance(positionAvant, origine);
            enVoltePassee = false;
            Secouer(cavalier, 0f);
        }

        // La distance au bruit est prise à la volte-face ; une alerte n'en fait pas.
        bool enVoltePassee;

        // Il s'éloigne à l'opposé du bruit, sur une distance. Vrai : c'est fini, le joueur reprend la main.
        bool Fuir(Cheval cheval, ref bool avance, ref float direction, ref int allure)
        {
            float voulu = (EnCours == Reaction.Frayeur ? distanceFrayeurFuite : EnCours == Reaction.Ecart ? distanceEcartFuite : distanceAlerte)
                          * (cheval.EnSelle || cheval.Pilote ? partRetenu : 1f);
            var corps = cheval.transform;
            float passe = Time.time - debutFuite;
            parcouru += Vector3.Distance(corps.position, positionAvant);
            positionAvant = corps.position;
            if (Time.time >= prochainCap)
            {
                prochainCap = Time.time + RepitCap;
                cap = cheval.DirectionLibre(fuite, PlaceFuite, out placeCap, out gene, out distanceGene);
            }
            bool bloque = passe >= DelaiBlocage && Mathf.Abs(cheval.Vitesse) < VitesseBloque && placeCap < PlaceBloquee;
            if (parcouru >= voulu || passe >= FuiteMax || bloque)
            {
                // Le journal de sa fuite : de quoi voir ce qui l'a gêné, sans autre essai.
                string genant = gene != null ? $"{gene} à {distanceGene:0.0} m" : "rien";
                Debug.Log($"Ranch : peur : {cheval.Nom} {EnCours} : {parcouru:0.0} m parcourus sur {voulu:0.0} voulus, en {passe:0.0} s ; du bruit : {distanceDepart:0.0} m -> " +
                          $"{Vector3.Distance(corps.position, origine):0.0} m ; cap à {Vector3.Angle(cap, fuite):0}° de l'opposé, {placeCap:0.0} m libres ; " +
                          $"gêné par : {genant} ; {(BoxCheval.Contenant(corps.position) ? "dans un box" : "hors box")}{(bloque ? ", bloqué" : "")}, vitesse {cheval.Vitesse:0.0} m/s.", cheval);
                return true;
            }
            avance = true;
            allure = EnCours == Reaction.Frayeur ? allureFrayeur : EnCours == Reaction.Ecart ? allureEcart : allureAlerte;
            direction = Mathf.Clamp(Vector3.SignedAngle(corps.forward, cap, Vector3.up) / 45f, -1f, 1f);
            return false;
        }

        void Secouer(Joueur cavalier, float force)
        {
            if (cavalier) cavalier.SecousseCamera = new Vector2(Mathf.Sin(Time.time * 31f), Mathf.Sin(Time.time * 23f + 1f)) * force;
            secoue = cavalier;
        }

        // Fin de la réaction, ou coupée : tout revient à zéro.
        public void Arreter(Cheval cheval)
        {
            if (cabrageLance && cheval) cheval.Cabrage = 0f;
            if (secoue) secoue.SecousseCamera = Vector2.zero;
            secoue = null;
            EnCours = Reaction.Aucune;
            Bond = Vector3.zero;
            Pile = enVolte = enFuite = cabrageLance = false;
        }
    }
}
