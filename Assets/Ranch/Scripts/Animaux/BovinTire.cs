using UnityEngine;

namespace Ranch
{
    // TIRER SUR LA CORDE (2026-12-20, Benjamin : « avec le clic gauche, tirer la corde ; à un moment la bête veut aller à l'opposé de là où on veut
    // qu'elle aille ; jouer avec la corde pour qu'on décide où elle va » ; « pas forcément dur et compliqué »). À pied et à cheval, une bête au lasso :
    //  - DÈS LA PRISE (même jour : « je prends une bête, je fais choisir cette bête, et il n'y a aucun enjeu » ; journal : choisie avant d'avoir résisté), elle se
    //    débat ; tant qu'elle n'a pas cédé, ni « Choisir » ni « Reproduire » ;
    //  - puis de temps en temps, pendant qu'on avance, elle SE DÉBAT : elle meugle, tire à l'opposé par coups de tête, la corde tendue ; chaque coup secoue
    //    l'écran, tire la main, le regard et le joueur vers elle (CordeTendue, Lasso) ;
    //  - CHAQUE CLIC GAUCHE tire un coup : elle vient d'un pas vers lui et se calme ; au 3e elle cède et suit (2026-12-20 : « une fois clic gauche, 2 ou 3 fois, que
    //    la bête se calme » ; avant, clic TENU : par petits clics la lutte ne finissait jamais). Le clic gardé ne fait rien (« que le joueur fasse plusieurs clics ») ;
    //  - L'ENJEU (« il n'y a pas d'enjeu ») : sans un clic pendant `secondesAvantFuite`, elle SE LIBÈRE et s'en va, il faut la reprendre au lasso ;
    //  - « trop violent, diminue le fait que la bête bouge trop » : des coups espacés, doux, qui faiblissent à chaque clic ;
    //  - un clic quand elle est sage la fait venir d'un pas.
    // Réglages : ReglagesRanch. Journal : Logs/Tests/troupeau.txt (« ÉCART »). Une lutte dure quelques secondes : elle n'est pas sauvée.
    public partial class Bovin
    {
        const float PlusPres = 1.8f, DureeCoup = 0.8f, EntreClics = 0.85f, ArretAvant = 0.15f, DureeTraction = 0.4f;
        bool ecartEnCours, maitrisee;
        Vector3 sensEcart, placeMeneur;
        float avantEcart = 5f, prise, debutEcart, sansTirer, prochainCoup, debutCoup = -10f, debutTraction = -10f;
        int tiragesVus, coupsTires, coups, clicsEnAttente;
        float prochainClic;
        Vector3 elanLutte, placeGeste;

        bool CordeABout(CordeTendue corde, float distance) => meneur.Monture ? longueurTenue > 0f && distance > longueurTenue + 1.5f : corde.Tension >= 1f;

        public bool FaitUnEcart => ecartEnCours;

        // Au bout du lasso, elle n'a pas encore cédé (ou elle recommence) : rien d'autre que la ramener ou la lâcher.
        public bool ResisteAuLasso => ecartEnCours || (!maitrisee && Lasso.Retient(this));

        // Elle vient d'être prise : elle résiste tout de suite.
        void PreparerEcart()
        {
            ecartEnCours = maitrisee = false;
            placeMeneur = Vector3.zero;
        }

        // Une image, au bout du lasso du joueur. Vrai : elle a bougé (ou tient tête), le suivi attend.
        bool TenirTete(Vector3 joueur, float distance)
        {
            var corde = Lasso.QuiTient(this);
            if (!corde || !meneur) { ecartEnCours = false; return false; }
            float dt = Time.deltaTime;
            Vector3 marche = placeMeneur == Vector3.zero ? Vector3.zero : joueur - placeMeneur;
            placeMeneur = joueur;
            marche.y = 0f;
            bool avance = dt > 0f && marche.magnitude / dt > 0.8f;
            bool clic = corde.Tirages != tiragesVus;
            tiragesVus = corde.Tirages;
            Vector3 versLui = joueur - transform.position;
            versLui.y = 0f;
            versLui = versLui.sqrMagnitude > 0.0001f ? versLui.normalized : transform.forward;

            if (!ecartEnCours)
            {
                if (clic && maitrisee) debutTraction = Time.time;
                if (maitrisee && Time.time - debutTraction < DureeTraction)
                {
                    // sans écart : elle vient d'un pas par clic
                    if (EcartAuCorps(joueur) > PlusPres) Avancer(joueur, reglages.vitesseBeteTiree);
                    else Regarder(joueur);
                    return true;
                }
                if (!maitrisee)
                {
                    // elle vient d'être prise : loin de lui (pas la place : elle se débat sur place)
                    if (!ChoisirSensEcart(versLui)) sensEcart = -versLui;
                }
                else
                {
                    if (avance) avantEcart -= dt;
                    if (avantEcart > 0f || !avance) return false;
                    if (!ChoisirSensEcart(marche.normalized)) { avantEcart = 2f; return false; }   // (pas la place ici : un peu plus loin)
                }
                ecartEnCours = true;
                prise = sansTirer = 0f;
                coups = clicsEnAttente = 0;
                elanLutte = Vector3.zero;
                prochainClic = Time.time + 0.7f;   // (elle réagit d'abord : on la voit se dresser)
                coupsTires = 0;
                clic = false;   // (celui d'avant la lutte ne compte pas)
                debutTraction = -10f;
                debutEcart = Time.time;
                prochainCoup = 0f;   // (le premier coup tout de suite : on le sent)
                AudioSource.PlayClipAtPoint(SonsBetes.Meuglement, transform.position + Vector3.up, 1f);
                TroupeauChoisi.Noter($"ÉCART{(maitrisee ? "" : " À LA PRISE")} : {Nom} part à l'opposé, à {distance:0.0} m ({(meneur.Monture ? "à cheval" : "à pied")})");
            }

            var ressenti = meneur.Joueur.Corde;
            // (un menu, un geste en cours : la lutte attend)
            if (meneur.Occupe || meneur.MenuOuvert) return true;
            int aTirer = Mathf.Max(1, reglages.clicsPourCalmer);
            sansTirer += dt;
            // (2026-12-21, « on ne voit pas trop » : trois clics d'affilée finissaient la lutte avant qu'elle ait bougé) les clics comptent un par un,
            // une réponse de la bête entre deux ; un clic trop rapide n'est pas perdu, il attend son tour
            if (clic && coupsTires + clicsEnAttente < aTirer) { clicsEnAttente++; sansTirer = 0f; }
            // (et jamais pendant qu'elle est dressée ou qu'elle rue : il la tire quand elle a reposé ses sabots)
            bool surPlace = CorpsVivant && CorpsVivant.SurPlace;
            clic = clicsEnAttente > 0 && Time.time >= prochainClic && !surPlace && !(CorpsVivant && CorpsVivant.FaitUnGeste && CorpsVivant.GesteEnCours == CorpsBovin.Geste.Bondit);
            if (clic) { clicsEnAttente--; prochainClic = Time.time + EntreClics; }
            // (le compte atteint, les clics en trop ne font plus rien : ils relançaient le dernier pas, et elle ne cédait jamais)
            if (clic && coupsTires < aTirer)
            {
                // il tire un coup : elle vient d'un pas, et se calme
                coupsTires++;
                sansTirer = 0f;
                prise = (float)coupsTires / aTirer;
                debutTraction = Time.time;
                debutCoup = -10f;
                prochainCoup = Time.time + DureeTraction + ArretAvant;   // (elle répond aussitôt)
                ressenti.DonnerUnCoup(0.4f, false);
                PoussiereTroupeau.Lever(transform.position, 10, 0.8f, 1.1f);
                TroupeauChoisi.Noter($"   clic {coupsTires} / {aTirer} sur {Nom}");
            }
            else if (coupsTires < aTirer && Time.time >= prochainCoup)
            {
                // un coup de tête : moins fort à chaque clic
                debutCoup = Time.time;
                // (2026-12-21, « elle se laisse pas faire, elle bouge » : chaque coup part d'un autre côté, avec tout le corps, CorpsBovinLutte)
                ChoisirSensEcart(versLui);
                if (CorpsVivant)
                {
                    var geste = CorpsVivant.DonnerUnCoup(Mathf.Lerp(1f, 0.45f, prise) * reglages.ampleurLutte, coups++ == 0, prise > 0.5f, CordeABout(ressenti, distance));
                    TroupeauChoisi.Noter($"   {Nom} : {geste}{(coups > 1 ? $" (avant : bougé de {Vector3.Distance(placeGeste, transform.position):0.00} m)" : "")}");
                    placeGeste = transform.position;
                }
                prochainCoup = Time.time + (CorpsVivant ? CorpsVivant.DureeGeste : 0.8f) + Random.Range(0.3f, 0.55f);
                ressenti.DonnerUnCoup(Mathf.Lerp(1f, 0.4f, prise));
                PoussiereTroupeau.Lever(transform.position, 8, 0.8f, 1.1f);
            }
            ressenti.Lutter(Mathf.Lerp(0.8f, 0.35f, prise));
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

            float traction = Mathf.Clamp01(1f - (Time.time - debutTraction) / DureeTraction);
            bool libre = !surPlace && coupsTires < aTirer && sansTirer >= reglages.secondesAvantFuite;
            // (au dernier clic, elle finit son pas vers lui avant de céder)
            if (libre || (coupsTires >= aTirer && traction <= 0f))
            {
                ecartEnCours = false;
                avantEcart = Random.Range(reglages.entreEcarts.x, Mathf.Max(reglages.entreEcarts.x, reglages.entreEcarts.y));
                TroupeauChoisi.Noter($"ÉCART FINI : {Nom} {(libre ? "SE LIBÈRE" : "cède")} après {Time.time - debutEcart:0.0} s, {coupsTires} clic(s)");
                maitrisee = !libre;
                if (!libre) { PoussiereTroupeau.Lever(transform.position, 6, 0.6f, 0.9f); return false; }
                // la corde lui échappe : elle s'en va ; dans son pâturage, elle y reste
                ressenti.DonnerUnCoup(1f);
                AudioSource.PlayClipAtPoint(SonsBetes.Meuglement, transform.position + Vector3.up, 1f);
                PoussiereTroupeau.Lever(transform.position, 20, 1.3f, 1.6f);
                Vector3 loin = transform.position + sensEcart * 8f;
                EnleverLeLasso(meneur);
                if (Echappee) AttendreA(loin);
                return true;
            }

            float coup = Mathf.Clamp01(1f - (Time.time - debutCoup) / DureeCoup);
            bool auBout = CordeABout(ressenti, distance) && Vector3.Dot(sensEcart, versLui) < 0.2f;
            // face à lui tout du long : elle recule pour résister, chaque clic la tire vers lui (sans demi-tours)
            surPlace = CorpsVivant && CorpsVivant.SurPlace;
            bool enGeste = CorpsVivant && CorpsVivant.FaitUnGeste, bondit = enGeste && CorpsVivant.GesteEnCours == CorpsBovin.Geste.Bondit;
            if (!surPlace && !bondit) Regarder(joueur);
            Vector3 pas = Vector3.zero;
            // sur deux pattes, elle ne va nulle part ; juste avant un geste, elle s'arrête et prend ses appuis
            if (surPlace || (!enGeste && traction <= 0f && coupsTires < aTirer && prochainCoup - Time.time < ArretAvant)) { }
            else if (traction > 0f) { if (EcartAuCorps(joueur) > PlusPres) pas = versLui * reglages.vitesseBeteTiree; }
            else
            {
                // au bout de la corde, elle ne peut plus reculer : elle file de côté, autour de lui ; entre deux coups, elle ne tient pas en place
                Vector3 deCote = Vector3.ProjectOnPlane(sensEcart, versLui).normalized;
                if (deCote == Vector3.zero) deCote = Vector3.Cross(Vector3.up, versLui);
                float vite = reglages.vitesseLutte * Mathf.Lerp(1f, 0.55f, prise);
                if (!CorpsVivant) pas = coup > 0f ? (auBout ? deCote : sensEcart) * vite : deCote * (vite * 0.35f);
                else if (!enGeste) pas = deCote * (vite * 0.35f);
                else if (CorpsVivant.GesteEnCours == CorpsBovin.Geste.File) pas = deCote * vite;
                else if (bondit) pas = (auBout ? deCote : sensEcart) * vite;
                else pas = auBout ? deCote * (vite * 0.35f) : -versLui * vite;
            }
            // (de l'élan : une bête de 500 kg ne change pas de sens d'un coup)
            // (le bond part d'un coup, et l'arrêt aussi : elle se plante sur ses sabots)
            elanLutte = bondit ? pas : Vector3.MoveTowards(elanLutte, pas, (pas == Vector3.zero ? 22f : 12f) * dt);
            if (surPlace) elanLutte = Vector3.zero;
            corps.Move((elanLutte + Vector3.down * 5f) * dt);
            debat = true;
            if (CorpsVivant) { CorpsVivant.SeDebattre(Mathf.Lerp(1f, 0.35f, prise) * reglages.ampleurLutte, traction); return true; }
            // (une bête sans vrai corps) la tête et l'avant se soulèvent un peu à chaque coup
            float vif = Mathf.Sin(coup * Mathf.PI) * Mathf.Lerp(1f, 0.4f, prise);
            transform.rotation = Quaternion.Euler(-3f * vif, transform.eulerAngles.y, Mathf.Sin(Time.time * 8f) * 2f * vif);
            return true;
        }

        // Plus de lutte : elle se remet droite.
        bool debat;
        void SeRedresser()
        {
            if (activite != Activite.Menee) ecartEnCours = false;   // (lâchée en pleine lutte)
            if (!debat || ecartEnCours) return;
            debat = false;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        // À l'opposé de là où va le joueur, un peu de côté, là où elle a de la place.
        bool ChoisirSensEcart(Vector3 marche)
        {
            Vector3 origine = transform.TransformPoint(corps.center);
            float rayon = corps.radius * 0.9f * transform.lossyScale.x, cote = Random.value < 0.5f ? 1f : -1f;
            foreach (float angle in new[] { 30f, -30f, 0f, 65f, -65f })
            {
                Vector3 d = Quaternion.Euler(0f, angle * cote, 0f) * -marche;
                if (DistanceLibre(origine, d, rayon) < 2f) continue;
                sensEcart = d;
                return true;
            }
            return false;
        }
    }
}
