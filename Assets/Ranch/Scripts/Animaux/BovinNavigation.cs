using UnityEngine;

namespace Ranch
{
    // LES DÉPLACEMENTS D'UNE BÊTE LIBRE (2026-12-19, Benjamin : « elles étaient toutes les unes sur les autres… faut que ça soit espacé…
    // fluide et agréable ») : flâner, aller boire ou manger, sortir par la barrière, errer dehors.
    // 1. OÙ ELLE VA : un coin libre. Elle tient compte de la place des autres ET de l'endroit où elles vont (avant : un point au hasard, le
    //    plus vert, donc le même pour toutes).
    // 2. COMMENT ELLE Y VA (Cheminer) : toujours dans le sens où elle regarde, en arrondissant ses virages, sans à-coup ; elle voit venir les
    //    autres bêtes et les obstacles, et les contourne.
    // 3. ARRÊTÉE : une autre s'installe trop près, l'une des deux repart. Bac complet : elle n'y va pas, elle continue sa vie ailleurs.
    // 4. LE JOUEUR À CHEVAL : elle ne sort pas par la barrière ouverte, et celle qui est dehors rentre.
    // (Celles qu'on conduit à cheval : BovinChoisie. Les corps qui se touchent : BovinEspace.)
    public partial class Bovin
    {
        float vitesseLibre, lacetLibre, deviation, deviationVoulue, prochainCoupDOeil, mieuxDistance, sansProgres;
        int imageMarche = -10;
        Vector3 cibleSuivie;
        // Le but qu'elle vient d'atteindre : elle choisira le suivant en repartant (les autres auront bougé).
        Vector3? butAtteint;
        bool vientDeButer;
        // Quand redemander s'il y a une place au bac.
        float prochaineDemandeEau, prochaineDemandeFoin;
        bool rentre;
        float prochaineRentree;
        // Appelée par l'eau qu'on verse : elle va jusqu'au bac, même si elle n'a qu'un peu soif (avant, elle changeait d'avis à chaque image).
        bool accourt;
        bool serree;
        float prochainControleDeSerree;

        bool EnTrainDeMarcher => Time.frameCount - imageMarche <= 2 && vitesseLibre > 0.05f;
        // Chacune son pas (de -12 à +12 %) : elles n'avancent pas toutes pareil.
        float SonPas => 0.88f + 0.24f * Mathf.Repeat(Mathf.Abs(GetInstanceID() % 1000) * 0.618034f, 1f);

        // Là où elle est, ou là où elle va se poser.
        Vector3 OuElleSera => (activite == Activite.Errance || activite == Activite.Echappee) && Time.time >= finPause && !butAtteint.HasValue
            || activite == Activite.VersAbreuvoir || activite == Activite.VersRatelier ? destination : transform.position;

        // ───── Où aller ─────

        // L'écart qu'elle cherche entre elle et les autres : celui des réglages, moins si le pâturage est trop petit pour le nombre de bêtes.
        float EspaceVoulu => paturage && activite != Activite.Echappee
            ? Mathf.Min(reglages.espaceBetes, 0.85f * Mathf.Sqrt(paturage.SurfaceUtile / Mathf.Max(1, paturage.Occupants)))
            : reglages.espaceBetes * 0.7f;

        // Distance de ce point à la bête la plus proche (à sa place, ou à celle qu'elle va prendre).
        float EspaceAutour(Vector3 point)
        {
            float mieux = 100f;
            foreach (var b in toutes)
            {
                if (!b || b == this || b.Sauvage || b.Transportee) continue;
                mieux = Mathf.Min(mieux, Vector3.ProjectOnPlane(b.OuElleSera - point, Vector3.up).magnitude);
            }
            return mieux;
        }

        float NoterPoint(Vector3 point, float espace)
        {
            Vector3 vers = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            float d = vers.magnitude, libre = EspaceAutour(point);
            float note = 3f * Mathf.Clamp01(libre / Mathf.Max(1f, espace)) + Random.value * 0.6f;
            if (libre < 3.5f) note -= 2f;
            // une petite marche, plutôt devant elle (derrière si elle vient de buter)
            note -= Mathf.Abs(d - 7f) / 12f;
            if (d < 2f) note -= 1f;
            else note += Vector3.Dot(transform.forward, vers / d) * (vientDeButer ? -0.8f : 0.5f);
            return note;
        }

        // Un coin du pâturage où flâner : loin des autres, vert si elle a faim, pas devant un bac, ni dans le passage quand on sort des bêtes.
        Vector3 PointDErrance()
        {
            float espace = EspaceVoulu, meilleure = float.MinValue;
            Vector3 choix = transform.position;
            var passage = TroupeauChoisi.Passage;
            for (int essai = 0; essai < 16; essai++)
            {
                Vector3 point = paturage.PointAleatoire();
                float note = NoterPoint(point, espace);
                if (paturage.HerbeLocale) note += paturage.HerbeLocale.Appetissante(point) * (faim < 80f ? 1.5f : 0.6f);
                if (PresDUnBac(point)) note -= 1.5f;
                if (passage && Vector3.ProjectOnPlane(point - passage.Milieu, Vector3.up).magnitude < 8f) note -= 4f;
                if (note <= meilleure) continue;
                if (!PeutAllerToutDroit(point)) note -= 1.5f;   // elle sait contourner, mais le plus simple d'abord
                if (note <= meilleure) continue;
                meilleure = note;
                choix = point;
            }
            vientDeButer = false;
            return choix;
        }

        bool PresDUnBac(Vector3 point)
        {
            foreach (var a in paturage.Abreuvoirs) if (a && (a.transform.position - point).sqrMagnitude < 16f) return true;
            foreach (var r in paturage.Rateliers) if (r && (r.transform.position - point).sqrMagnitude < 16f) return true;
            return false;
        }

        // Un point dehors, près de l'endroit où elle est sortie : jamais dans un pâturage (elle ne rentre pas seule). Plus elles sont nombreuses
        // dehors, plus elles s'étalent. Laissée dans un enclos de vente : elle flâne dedans, sans jamais en sortir d'elle-même.
        Vector3 PointDehors()
        {
            var enclos = EnclosVente.Contenant(centreEchappee);
            int nombre = 0;
            if (!enclos)
                foreach (var b in toutes)
                    if (b && b != this && b.activite == Activite.Echappee && (b.transform.position - centreEchappee).sqrMagnitude < 400f) nombre++;
            float rayon = reglages.rayonEchappee + Mathf.Min(10f, 1.5f * nombre), espace = EspaceVoulu, meilleure = float.MinValue;
            Vector3 choix = transform.position;
            for (int essai = 0; essai < 14; essai++)
            {
                Vector3 point;
                if (enclos) point = enclos.PointInterieur();
                else
                {
                    var cercle = Random.insideUnitCircle * rayon;
                    point = centreEchappee + new Vector3(cercle.x, 0f, cercle.y);
                    if (Paturage.Contenant(point)) continue;
                }
                point.y = transform.position.y;
                float note = NoterPoint(point, espace);
                if (note <= meilleure) continue;
                if (!PeutAllerToutDroit(point)) note -= 4f;
                if (note <= meilleure) continue;
                meilleure = note;
                choix = point;
            }
            vientDeButer = false;
            return choix;
        }

        // Une place pour elle, maintenant ? (demandé de temps en temps seulement)
        bool PlaceAuBac(bool eau)
        {
            if (Time.time < (eau ? prochaineDemandeEau : prochaineDemandeFoin)) return false;
            float prochaine = Time.time + Random.Range(0.4f, 0.9f);
            if (eau) prochaineDemandeEau = prochaine;
            else prochaineDemandeFoin = prochaine;
            return eau ? paturage.AbreuvoirLibrePour(this) : (bool)paturage.RatelierLibrePour(this);
        }

        // Sa place est prise ou hors d'atteinte : elle la laisse et réessaiera dans quelques secondes.
        void RenoncerAuBac(bool eau)
        {
            float plusTard = Time.time + Random.Range(3f, 5f);
            if (eau) prochaineDemandeEau = plusTard;
            else prochaineDemandeFoin = plusTard;
            CommencerErrance();
        }

        // ───── Le joueur à cheval : on ne sort pas, et on rentre ─────

        // Le joueur est à cheval, ou conduit des bêtes choisies : les autres n'ont rien à faire dehors.
        static bool AvecUnCavalier => TroupeauChoisi.AuTravail || TroupeauChoisi.ACheval;

        // Dehors (sortie seule, ou poussée), la barrière ouverte et personne en train de la passer : elle rentre par là. Vrai : c'est ce qu'elle
        // fait cette image. Pas celle que le joueur a laissée là, ni celle d'un enclos de vente.
        bool RentrerSeule()
        {
            var barriere = !laissee && !vaAttendre && paturage && AvecUnCavalier && Time.time >= prochaineRentree && !TroupeauChoisi.Passage
                && !EnclosVente.Contenant(transform.position) ? paturage.BarriereOuverteLaPlusProche(transform.position) : null;
            Vector3 depuis = barriere ? Vector3.ProjectOnPlane(transform.position - barriere.Milieu, Vector3.up) : Vector3.zero;
            if (!barriere || depuis.magnitude > 40f)
            {
                if (rentre) destination = PointDehors();
                return rentre = false;
            }
            if (paturage.Contient(transform.position, 2f))
            {
                rentre = false;
                CommencerErrance();
                return true;
            }
            rentre = true;
            finPause = 0f;
            butAtteint = null;
            // d'abord en face de l'ouverture, puis tout droit dedans
            Vector3 dehors = barriere.VersLExterieur(paturage.transform.position);
            float decalage = Mathf.Abs(Vector3.Dot(depuis, Vector3.Cross(Vector3.up, dehors)));
            bool enFace = decalage < 1.2f || paturage.Contient(transform.position);
            destination = enFace ? paturage.DevantLaBarriere(barriere, 5f) : paturage.DerriereLaBarriere(barriere, 4f);
            Cheminer(destination, reglages.vitesseErrance * 1.7f, false, 0.6f);
            if (Bloquee()) prochaineRentree = Time.time + 4f;
            return true;
        }

        // ───── Arrêtée : trop près d'une autre ─────

        // Vrai : à elle de repartir (l'autre est installée, mange, boit, ou est conduite ; entre deux pareilles, une seule s'en va) ; ou elle est
        // dans le passage alors qu'on sort des bêtes par là.
        bool Serree
        {
            get
            {
                if (Time.time < prochainControleDeSerree) return serree;
                prochainControleDeSerree = Time.time + Random.Range(0.5f, 0.8f);
                serree = false;
                var passage = TroupeauChoisi.Passage;
                if (passage && Vector3.ProjectOnPlane(transform.position - passage.Milieu, Vector3.up).magnitude < 6f) return serree = true;
                var moi = MaPlace();
                float confort = Mathf.Min(reglages.confortBetes, EspaceVoulu * 0.25f);
                foreach (var p in places)
                {
                    if (!p.bete || p.bete == this || p.bete.EnTrainDeMarcher || (p.centre - moi.centre).sqrMagnitude > 49f) continue;
                    if (Distance(moi, p, out _) - moi.rayon - p.rayon > confort) continue;
                    bool pareille = p.bete.activite == Activite.Errance || p.bete.activite == Activite.Echappee || p.bete.activite == Activite.Broute;
                    if (!pareille || GetInstanceID() > p.bete.GetInstanceID()) return serree = true;
                }
                return false;
            }
        }

        // ───── Marcher ─────

        // Une image vers la cible ; vrai quand elle y est. « precis » : une place exacte (au bac) : les derniers pas se font sans détour.
        bool Cheminer(Vector3 cible, float vitesse, bool precis, float tolerance = 0.8f)
        {
            vitesse = AllureNaturelle(vitesse);
            Vector3 vers = Vector3.ProjectOnPlane(cible - transform.position, Vector3.up);
            float d = vers.magnitude;
            if (!precis && d < tolerance)
            {
                tempsBloque = sansProgres = 0f;
                return true;
            }
            // elle repart de l'arrêt, ou change de but
            if (Time.frameCount - imageMarche > 2)
            {
                vitesseLibre = deviation = deviationVoulue = lacetLibre = 0f;
                prochainCoupDOeil = 0f;
            }
            imageMarche = Time.frameCount;
            if ((cible - cibleSuivie).sqrMagnitude > 1f)
            {
                cibleSuivie = cible;
                mieuxDistance = d;
                sansProgres = 0f;
                prochainCoupDOeil = 0f;
            }
            if (precis && d < 1.6f)
            {
                vitesseLibre = Mathf.Min(vitesse, 0.4f + d);
                if (!Avancer(cible, vitesseLibre)) return false;
                vitesseLibre = 0f;
                return true;
            }

            Vector3 direction = vers / d;
            bool versLeBac = precis && d < 4f;
            if (Time.time >= prochainCoupDOeil)
            {
                prochainCoupDOeil = Time.time + Random.Range(0.2f, 0.3f);
                deviationVoulue = ChoisirDeviation(direction, d, versLeBac);
            }
            deviation = Mathf.MoveTowards(deviation, deviationVoulue, 130f * Time.deltaTime);
            Vector3 cap = Quaternion.Euler(0f, deviation, 0f) * direction;

            // elle arrondit : d'autant plus vite que l'écart est grand
            float lacet = transform.eulerAngles.y, voulu = Mathf.Atan2(cap.x, cap.z) * Mathf.Rad2Deg;
            float ecart = Mathf.Abs(Mathf.DeltaAngle(lacet, voulu));
            NoterCap(cap);
            if (CorpsVivant)
            {
                // un vrai corps ne part pas d'un bloc : la tête se tourne, puis il prend son virage, et il en sort doucement
                bool sEcarte = Time.time < finDeLEcart;   // (le joueur est tout près : plus vive, elle tourne et part plus franchement)
                float max = Mathf.Min(reglages.virageBetes, croissance.VirageDeMarche * (sEcarte ? 1.8f : 1f));
                float taux = Mathf.Sign(Mathf.DeltaAngle(lacet, voulu)) * Mathf.Min(ecart * 1.8f, max);
                lacetLibre = Mathf.MoveTowards(lacetLibre, taux, max * 2.2f * Time.deltaTime);
                lacet += lacetLibre * Time.deltaTime;
            }
            else lacet = Mathf.MoveTowardsAngle(lacet, voulu, Mathf.Clamp(ecart * 2.5f, 8f, reglages.virageBetes) * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, lacet, 0f);
            Vector3 regard = transform.forward;

            // moins vite en plein virage et en arrivant ; une autre juste devant : elle s'arrête (elle se tourne vers le passage, puis repart)
            float voie = VoieDevant(versLeBac);
            float allure = vitesse * SonPas * Mathf.Clamp(Vector3.Dot(regard, cap), 0.15f, 1f) * voie;
            if (!precis) allure *= Mathf.Lerp(0.45f, 1f, Mathf.InverseLerp(tolerance, tolerance + 1.2f, d));
            vitesseLibre = Mathf.MoveTowards(vitesseLibre, allure, (allure > vitesseLibre ? (CorpsVivant ? (Time.time < finDeLEcart ? 1.5f : 0.7f) : 1.1f) : (CorpsVivant ? 1.2f : 2f)) * Time.deltaTime);

            Vector3 avant = transform.position;
            float pas = vitesseLibre * Time.deltaTime;
            corps.Move(regard * pas + Vector3.down * (5f * Time.deltaTime));
            float fait = Vector3.ProjectOnPlane(transform.position - avant, Vector3.up).magnitude;
            tempsBloque = vitesseLibre > 0.1f && fait < pas * 0.3f ? tempsBloque + Time.deltaTime : 0f;

            // elle marche mais n'approche plus (elle tourne autour d'un obstacle) : autant chercher ailleurs
            if (d < mieuxDistance - 0.3f)
            {
                mieuxDistance = d;
                sansProgres = 0f;
            }
            else sansProgres += Time.deltaTime;
            if (sansProgres > 6f)
            {
                sansProgres = 0f;
                mieuxDistance = d;
                tempsBloque = 10f;
            }
            return false;
        }

        // De combien de degrés s'écarter du tout droit : le plus petit détour qui ne frôle ni bête ni obstacle.
        float ChoisirDeviation(Vector3 direction, float distance, bool versLeBac)
        {
            const float Cran = 22f;
            var moi = MaPlace();
            Vector3 origine = transform.TransformPoint(corps.center);
            float rayon = DemiLargeur * 0.9f, confort = Mathf.Max(0.3f, reglages.confortBetes);
            float portee = Mathf.Min(distance, 4.5f), assez = Mathf.Min(distance, 2.8f);
            float meilleur = float.MaxValue, choix = 0f;
            for (int k = 0; k <= 6; k++)
                for (int s = 0; s < (k == 0 ? 1 : 2); s++)
                {
                    float cote = s == 0 ? coteEvite : -coteEvite;
                    float cout = k * 0.3f + (s == 1 ? 0.2f : 0f);   // du même côté que la dernière fois : pas de zigzag
                    if (cout >= meilleur) continue;
                    float angle = cote * k * Cran;
                    Vector3 d = Quaternion.Euler(0f, angle, 0f) * direction;
                    var trajet = new Place { croupe = moi.centre, museau = moi.centre + new Vector2(d.x, d.z) * portee, rayon = moi.rayon };
                    trajet.centre = (trajet.croupe + trajet.museau) * 0.5f;
                    foreach (var p in places)
                    {
                        if (!p.bete || p.bete == this || (p.centre - moi.centre).sqrMagnitude > 81f || (versLeBac && p.bete.AuxBacs)) continue;
                        var elle = p;
                        // là où elle sera dans un instant
                        Vector3 avance = p.bete.transform.forward * (p.bete.AllureDuMoment * 0.8f);
                        var decale = new Vector2(avance.x, avance.z);
                        elle.centre += decale;
                        elle.museau += decale;
                        elle.croupe += decale;
                        float libre = Distance(trajet, elle, out _) - trajet.rayon - elle.rayon;
                        if (libre < confort) cout += 2.5f * (1f - Mathf.Clamp01(libre / confort)) + (libre < 0.1f ? 1.5f : 0f);
                    }
                    if (cout >= meilleur) continue;
                    cout += 8f * (1f - Mathf.Clamp01(DistanceLibre(origine, d, rayon) / Mathf.Max(0.1f, assez)));
                    if (cout >= meilleur) continue;
                    meilleur = cout;
                    choix = angle;
                }
            if (choix != 0f) coteEvite = Mathf.Sign(choix);
            return choix;
        }

        float AllureDuMoment => Choisie ? vitesseChoisie : EnTrainDeMarcher ? vitesseLibre : 0f;

        // 1 : personne devant son museau ; 0 : une autre juste devant.
        float VoieDevant(bool versLeBac)
        {
            var moi = MaPlace();
            Vector3 f = transform.forward;
            var avant = new Vector2(f.x, f.z);
            float libre = 1f;
            foreach (var p in places)
            {
                if (!p.bete || p.bete == this || (p.centre - moi.centre).sqrMagnitude > 49f || (versLeBac && p.bete.AuxBacs)) continue;
                Vector2 vers = Proche(moi.museau, p.croupe, p.museau) - moi.museau;
                float d = vers.magnitude;
                if (d > 0.05f && Vector2.Dot(vers / d, avant) < 0.55f) continue;
                libre = Mathf.Min(libre, Mathf.Clamp01((d - moi.rayon - p.rayon - MargeEntreBetes) / 1.2f));
            }
            return libre;
        }

        // La direction qui l'éloigne des bêtes à moins de « portee » d'elle (de bord à bord) ; zéro : elle a sa place.
        Vector3 EloigneDesAutres(float portee)
        {
            var moi = MaPlace();
            Vector2 total = Vector2.zero;
            foreach (var p in places)
            {
                if (!p.bete || p.bete == this || (p.centre - moi.centre).sqrMagnitude > 81f) continue;
                float libre = Distance(moi, p, out Vector2 vers) - moi.rayon - p.rayon;
                if (libre < portee) total += vers * (1f - Mathf.Clamp01(libre / portee));
            }
            total = Vector2.ClampMagnitude(total, 1f);
            return new Vector3(total.x, 0f, total.y);
        }

        // ───── Le journal : Logs/Tests/deplacements.txt (une ligne toutes les 10 s) ─────

#if UNITY_EDITOR
        static float prochaineMesure, prochaineLigne, sommeEcart, pireEcart = 100f, partEnMarche;
        static int mesures, bousculades, demiTours;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RemettreLeJournal()
        {
            prochaineMesure = prochaineLigne = 0f;
            RemettreLesMesures();
        }

        static void NoterDeplacement(string texte)
        {
            try
            {
                string dossier = System.IO.Path.Combine(Application.dataPath, "..", "Logs", "Tests");
                System.IO.Directory.CreateDirectory(dossier);
                System.IO.File.AppendAllText(System.IO.Path.Combine(dossier, "deplacements.txt"), $"[{System.DateTime.Now:dd/MM HH:mm} · {Time.time:0}s] {texte}\n");
            }
            catch (System.Exception) { }
        }

        static void RemettreLesMesures()
        {
            sommeEcart = partEnMarche = 0f;
            pireEcart = 100f;
            mesures = bousculades = demiTours = 0;
        }
#endif

        // Une bête quitte son pâturage : laquelle, où, et pourquoi.
        void NoterSortie(string pourquoi)
        {
            if (!paturage || paturage.Contient(transform.position)) return;
#if UNITY_EDITOR
            NoterDeplacement($"SORTIE : {Nom}, {pourquoi}, en {transform.position:0.0} (joueur à cheval : {(TroupeauChoisi.ACheval ? "oui" : "non")})");
#endif
        }

        static void NoterDemiTour()
        {
#if UNITY_EDITOR
            demiTours++;
#endif
        }

        static void MesurerDeplacements()
        {
#if UNITY_EDITOR
            if (Time.time < prochaineMesure) return;
            prochaineMesure = Time.time + 0.5f;
            foreach (var a in places)
            {
                if (a.cede <= 0f || a.bete.AuxBacs) continue;
                float mieux = 100f;
                foreach (var b in places)
                    if (b.bete != a.bete) mieux = Mathf.Min(mieux, Distance(a, b, out _) - a.rayon - b.rayon);
                if (mieux >= 100f) continue;
                mesures++;
                sommeEcart += mieux;
                pireEcart = Mathf.Min(pireEcart, mieux);
                if (mieux < 0f) bousculades++;
                if (a.bete.AllureDuMoment > 0.05f) partEnMarche++;
            }
            if (prochaineLigne <= 0f) prochaineLigne = Time.time + 10f;
            if (Time.time < prochaineLigne) return;
            prochaineLigne = Time.time + 10f;
            if (mesures == 0) return;
            var activites = new System.Text.StringBuilder();
            foreach (Activite quoi in System.Enum.GetValues(typeof(Activite)))
            {
                int nombre = 0;
                foreach (var p in places) if (p.bete.activite == quoi) nombre++;
                if (nombre > 0) activites.Append(' ').Append(nombre).Append(' ').Append(quoi);
            }
            NoterDeplacement($"{places.Count} bêtes · de bord à bord, la plus proche : {sommeEcart / mesures:0.0} m en moyenne, " +
                $"au pire {pireEcart:0.0} m · l'une sur l'autre {100f * bousculades / mesures:0} % du temps · en marche {100f * partEnMarche / mesures:0} % · " +
                $"butées {demiTours} ·{activites}");
            RemettreLesMesures();
#endif
        }
    }
}
