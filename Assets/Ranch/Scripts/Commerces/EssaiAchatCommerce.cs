using System.IO;
using UnityEngine;

namespace Ranch
{
    // L'ESSAI « Acheter un commerce » (scène Essais/AchatCommerce, « TOUT LANCER : acheter un commerce », 2026-11-29) :
    //  - l'état en direct, en clair, en haut à gauche : l'étape, l'argent, le respect chez les Fox, le prix pour lui, la caisse ; et des
    //    boutons d'essai (de l'argent, du respect, une semaine de recette, remettre à vendre) ;
    //  - le journal Logs/Tests/achat_commerce.txt (éditeur) : chaque étape avec l'heure depuis le début (pancarte lue, signature, payé,
    //    enseigne, fin de la scène), pour mesurer le temps de chaque moment.
    public class EssaiAchatCommerce : MonoBehaviour
    {
        [SerializeField] CommerceAVendre commerce;
        [Tooltip("Argent donné au joueur au début de l'essai.")]
        [SerializeField] int argentDepart = 16000;
        [Tooltip("Les boutiques déjà au joueur au début (le racket : une par clan), avec cet argent dans la caisse.")]
        [SerializeField] CommerceAVendre[] possedesAuDebut;
        [SerializeField] float caisseAuDebut = 250f;

        float debut;
        string derniere = "le joueur arrive";
        StreamWriter journal;
        Mains mains;

        void Start()
        {
            debut = Time.time;
            if (!commerce) commerce = FindAnyObjectByType<CommerceAVendre>();
            mains = FindAnyObjectByType<Mains>();
            int ecart = argentDepart - Argent.Solde;
            if (ecart > 0) Argent.Ajouter(ecart);
            CommerceAVendre.Evenement += Noter;
            Pistolet.Evenement += NoterArme;   // (2026-11-30 : chaque tir dans le journal : ce qu'il touche, tête ou corps, vie avant → après)
            if (possedesAuDebut != null)
                foreach (var c in possedesAuDebut) if (c) c.Restaurer(true, caisseAuDebut);
#if UNITY_EDITOR
            try
            {
                Directory.CreateDirectory("Logs/Tests");
                journal = new StreamWriter("Logs/Tests/achat_commerce.txt", false) { AutoFlush = true };
                journal.WriteLine($"Achat d'un commerce — {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            }
            catch (System.Exception e) { Debug.LogWarning($"Ranch : essai de l'achat : journal impossible ({e.Message})."); }
#endif
            Noter($"début : {Argent.Solde} $, respect Fox {StatutSocial.ValeurDe(mains, Clan.Fox):0}, prix pour lui {(commerce ? commerce.Prix(mains) : 0)} $");
            StartCoroutine(DonnerPistolet());
        }

        // (2026-11-30, « sous la menace » : tenir les hommes du racket en joue) : le pistolet dans une case libre (sa touche le sort)
        System.Collections.IEnumerator DonnerPistolet()
        {
            yield return null;   // (l'inventaire se prépare d'abord)
            var inventaire = mains ? mains.Inventaire : null;
            if (!inventaire) yield break;
            foreach (var o in inventaire.Cases) if (o is Pistolet) yield break;
            var pistolet = inventaire.NouveauPistolet();
            if (pistolet && inventaire.Ajouter(pistolet))
            {
                int i = 0;
                while (i < inventaire.Cases.Count && !ReferenceEquals(inventaire.Cases[i], pistolet)) i++;
                Noter($"le pistolet est dans la case {i + 1} (sa touche le sort ; clic droit sur un homme du racket : Intimider, Ordonner de partir)");
            }
            else Noter("pas de pistolet donné (inventaire plein, ou « Créer le prefab du pistolet » pas encore lancé)");
        }

        void OnDestroy()
        {
            CommerceAVendre.Evenement -= Noter;
            Pistolet.Evenement -= NoterArme;
            journal?.Dispose();
            journal = null;
        }

        void NoterArme(string quoi) => Noter($"arme : {quoi}");

        void Noter(string quoi)
        {
            derniere = quoi;
            string ligne = $"[{Time.time - debut:0.0} s] {quoi}";
            Debug.Log($"Ranch : essai de l'achat : {ligne}");
            journal?.WriteLine(ligne);
        }

        // (2026-11-29, Benjamin : « là je vois rien ; ajoute une catégorie dans la fenêtre de debug et mets le commerce dedans ») : plus de
        // panneau à l'écran ; tout est dans l'onglet « Commerces » de la fenêtre de debug [F8] (DebugJeu appelle DessinerOnglet).
        static EssaiAchatCommerce actuel;
        void OnEnable() => actuel = this;
        void OnDisable() { if (actuel == this) actuel = null; }

        public static void DessinerOnglet()
        {
            if (!actuel || !actuel.commerce) { GUILayout.Label("Aucun essai de commerce dans cette scène (« TOUT LANCER : acheter un commerce »)."); return; }
            actuel.Dessiner();
        }

        float prochaineNoteRenommee;

        // (essai) un moment des armes : la renommée, l'employé armé ou non, tout le monde debout, la caisse, et ils arrivent
        void LancerMoment(RacketClan r, float renommee, bool employeArme, string nom)
        {
            var ren = Renommee.De(mains);
            if (ren) ren.Poser(renommee);
            foreach (var e in r.Commerce.Equipe) e.arme = employeArme;
            Relever(r);
            RemplirCaisse(r);
            Noter($"essai : MOMENT « {nom} » : renommée {renommee:0}, employé {(employeArme ? "armé" : "pas armé")}");
            r.Recommencer();
        }

        // (essai) un PROFIL d'employé armé : son caractère posé sur lui seul (CaractereIci : sa fiche n'est pas touchée), fidèle (loyauté
        // 70), armé ; le joueur ABSENT (posé dans la rue, plus loin que `distanceJoueurPresent`, face à la boutique) ou LÀ (à 5 m) ; la
        // renommée gardée ; ils arrivent
        void LancerProfil(RacketClan r, CommerceAVendre.ProfilEmploye profil, bool joueurLa)
        {
            foreach (var e in r.Commerce.Equipe)
            {
                if (!e.pnj) continue;
                var racine = DialoguePnj.RacineDe(e.pnj);
                var ici = racine.GetComponentInChildren<CaractereIci>(true);
                if (!ici) ici = racine.gameObject.AddComponent<CaractereIci>();
                var avant = CaracterePnj.De(e.pnj);
                if (profil == CommerceAVendre.ProfilEmploye.Peureux) ici.Regler(avant.civisme, 85, 30);
                else if (profil == CommerceAVendre.ProfilEmploye.Prudent) ici.Regler(avant.civisme, 50, 40);
                else ici.Regler(avant.civisme, 20, 80);
                e.loyaute = Mathf.Max(e.loyaute, 70f);
                e.arme = true;
            }
            Relever(r);
            RemplirCaisse(r);
            if (mains)
            {
                var c = r.Commerce.transform;
                float recul = joueurLa ? 5f : r.distanceJoueurPresent + 6f;
                var cc = mains.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
                mains.transform.position = c.position - c.forward * recul + Vector3.up * 0.2f;
                mains.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(c.forward, Vector3.up));
                if (cc) cc.enabled = true;
            }
            Noter($"essai : MOMENT employé armé {profil}, toi {(joueurLa ? "LÀ" : "ABSENT (dans la rue)")}, renommée {Renommee.ValeurDe(mains):0}");
            r.Recommencer();
        }

        // (essai) les employés et le joueur relevés, vie pleine (un employé tué à l'essai d'avant)
        void Relever(RacketClan r)
        {
            foreach (var e in r.Commerce.Equipe)
            {
                if (!e.pnj) continue;
                var c = CombattantPnj.De(e.pnj);
                if (c) c.Remettre();
                ArmePnj.Sur(e.pnj)?.Ranger();
            }
            var joueur = mains ? mains.Joueur : null;
            var v = joueur ? Vie.De(joueur) : null;
            if (v) v.Remettre();
        }

        // (essai) une caisse presque vide ne montrerait aucune perte s'il ne vient pas : une semaine de recette d'abord
        void RemplirCaisse(RacketClan r)
        {
            var caisse = r.Commerce.Caisse;
            if (!caisse || !caisse.Ouverte || caisse.Argent >= r.Commerce.RecetteParSemaine) return;
            caisse.AjouterSemaine();
            Noter($"essai : la caisse de {r.Commerce.nomCommerce} remplie d'une semaine ({caisse.Argent:0} $) pour voir ce qui est perdu");
        }

        void Dessiner()
        {
            GUILayout.Label($"Étape : {derniere}");
            GUILayout.Label($"Argent : {Argent.Solde} $   ·   Respect Fox : {StatutSocial.ValeurDe(mains, Clan.Fox):0}   ·   Renommée : {Renommee.ValeurDe(mains):0}");
            // tous les commerces de la scène (le garage, le local vide)
            foreach (var c in CommerceAVendre.Tous)
            {
                if (!c) continue;
                string etat = !c.Achete ? (c.AchatEnCours ? "achat en cours" : "à vendre") : c.AAmenager ? "À TOI, vide (à aménager)" : c.localVide ? $"À TOI : {c.Amenagement}" : "À TOI";
                GUILayout.Label($"{c.nomCommerce} : {etat}   ·   prix pour toi {c.Prix(mains)} $ (base {c.prixDeBase} $)");
                if (c.Caisse && c.Achete && !c.AAmenager)
                    GUILayout.Label(c.ACommercant
                        ? $"     caisse {c.Caisse.Argent:0} $ ; {c.Equipe.Count} / {c.employesMax} employés : recette {c.RecetteParSemaine} $, salaires {c.SalairesParSemaine} $ par semaine, dus {c.SalairesDus} $"
                        : $"     caisse {c.Caisse.Argent:0} $ ; PAS DE COMMERÇANT : il ne rapporte rien (recruter au PC de la boutique)");
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+5 000 $")) { Argent.Ajouter(5000); Noter("essai : +5 000 $"); }
            if (GUILayout.Button("Respect Fox +30")) { StatutSocial.Changer(mains, Clan.Fox, 30f); Noter($"essai : respect Fox → {StatutSocial.ValeurDe(mains, Clan.Fox):0}"); }
            if (GUILayout.Button("Respect Fox −30")) { StatutSocial.Changer(mains, Clan.Fox, -30f); Noter($"essai : respect Fox → {StatutSocial.ValeurDe(mains, Clan.Fox):0}"); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Une semaine de recette"))
            {
                foreach (var c in CommerceAVendre.Tous) if (c) c.EssaiSemaine();
                foreach (var r in RacketClan.Tous) if (r) r.SemainePayee();
                Noter("essai : une semaine (recette dans les caisses, salaires dus, parts du racket prises)");
            }
            GUILayout.EndHorizontal();

            // LE RACKET (2026-11-29) : une boutique par clan
            GUILayout.Space(6);
            GUILayout.Label("RACKET (une boutique chez les Hill, une chez les Reed)");
            // armer : au PC de chaque boutique (onglet Employés), à partir de la LOYAUTÉ de l'employé (ReglagesRanch.loyautePourArmer)
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Loyauté {CommerceAVendre.SeuilArmer:0} pour armer un employé");
            if (GUILayout.Button("Loyauté +20 (tous les employés)"))
            {
                foreach (var c in CommerceAVendre.Tous) if (c) foreach (var e in c.Equipe) c.ChangerLoyaute(e, 20f, "essai");
            }
            // (2026-11-30, Benjamin : « un bouton pour ajouter direct une arme à l'employé ») : sans loyauté ni argent, l'essai seulement
            bool tousArmes = true, aucun = true;
            foreach (var c in CommerceAVendre.Tous) if (c && c.Achete) foreach (var e in c.Equipe) { if (e.arme) aucun = false; else tousArmes = false; }
            if (!aucun || !tousArmes)
            {
                bool armer = !tousArmes;
                if (GUILayout.Button(armer ? "Armer les employés (gratuit)" : "Désarmer les employés"))
                {
                    foreach (var c in CommerceAVendre.Tous)
                        if (c && c.Achete)
                            foreach (var e in c.Equipe)
                            {
                                e.arme = armer;
                                if (!armer && e.pnj) ArmePnj.Sur(e.pnj)?.Ranger();
                            }
                    Noter(armer ? "essai : les employés des boutiques sont armés (gratuit)" : "essai : les employés des boutiques sont désarmés");
                }
            }
            GUILayout.EndHorizontal();
            // LA RENOMMÉE (2026-11-30, Benjamin : « tester avec le point de renommée, que je puisse la gérer pour voir la différence à chaque
            // seuil ») : sa valeur, ce qu'elle permet face au racket, et un bouton par seuil
            var unRacket = RacketClan.Tous.Count > 0 ? RacketClan.Tous[0] : null;
            if (unRacket)
            {
                float renommee = Renommee.ValeurDe(mains);
                GUILayout.Space(6);
                GUILayout.Label($"RENOMMÉE : {renommee:0} ({Renommee.NomPalier(Renommee.PalierDe(renommee))})");
                GUILayout.Label($"     « Sortez de ma boutique » (dialogue) les fait reculer : {(renommee >= unRacket.renommeeTenirTete ? "OUI" : "non")} (à partir de {unRacket.renommeeTenirTete:0})");
                GUILayout.Label($"     Arme au poing, « Ordonner de partir » : {(renommee >= unRacket.renommeeOrdonner ? "OUI" : "refusé")} (à partir de {unRacket.renommeeOrdonner:0})");
                GUILayout.Label($"     Arme au poing, « Intimider » : {Mathf.Clamp01(renommee / unRacket.renommeeIntimiderSur) * 100f:0} % de chance (sûr à {unRacket.renommeeIntimiderSur:0})");
                var a = unRacket.AttitudeActuelle;
                string enJoue = a.pasEnJoue > 0 ? "ils avancent sur toi" : a.pasEnJoue == 0 ? "ils tiennent leur place" : $"ils reculent ({unRacket.pasDeReculMax} pas au plus), puis attendent ta décision";
                GUILayout.Label($"     En te voyant ({a.palier}) : hésitent {a.hesitation:0.0} s ; {(a.encadrent ? "ses hommes t'encadrent" : "ses hommes restent en retrait")} ; {(a.pressent ? "ils te pressent" : "pas de pression")} ; tension ×{a.tension:0.0}");
                GUILayout.Label($"     Tenus en joue : {enJoue}   ·   Visite de la semaine : {unRacket.ChanceVisite * 100f:0} % (moins souvent à partir de {unRacket.renommeeMoinsSouvent:0})");
                // (2026-11-30, Benjamin : « tous les points de renommée ») : n'importe quelle valeur, à la glissière ou au point près
                float voulue = renommee;
                GUILayout.BeginHorizontal();
                voulue = Mathf.Round(GUILayout.HorizontalSlider(voulue, Renommee.Minimum, Renommee.Maximum, GUILayout.Width(260f)));
                foreach (var pas in new[] { -10f, -1f, 1f, 10f })
                    if (GUILayout.Button(pas > 0f ? $"+{pas:0}" : $"{pas:0}", GUILayout.Width(40f))) voulue = Mathf.Clamp(renommee + pas, Renommee.Minimum, Renommee.Maximum);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("Seuils :", GUILayout.Width(55f));
                float[] seuils = { 0f, unRacket.renommeeOrdonner, unRacket.renommeeTenirTete, unRacket.renommeeIntimiderSur * 0.5f, unRacket.renommeeIntimiderSur, 100f };
                foreach (var s in seuils) if (GUILayout.Button($"{s:0}", GUILayout.Width(40f))) voulue = s;
                GUILayout.EndHorizontal();
                if (!Mathf.Approximately(voulue, renommee))
                {
                    var r = Renommee.De(mains);
                    if (r) r.Poser(voulue);
                    if (Time.unscaledTime >= prochaineNoteRenommee) { prochaineNoteRenommee = Time.unscaledTime + 0.5f; Noter($"essai : renommée posée à {voulue:0}"); }
                }
            }

            foreach (var r in RacketClan.Tous)
            {
                if (!r || !r.Commerce) continue;
                string detail = r.EtatActuel == RacketClan.Etat.FaceAFace ? $" (tension {r.Tension:0.00})"
                              : r.SecondesRestantes > 0f ? $" (encore {r.SecondesRestantes:0} s pour venir, sinon la caisse est vidée)" : "";
                GUILayout.Label($"{Clans.Nom(r.Clan)} → {r.Commerce.nomCommerce} : {r.EtatActuel}{detail} ; caisse {(r.Commerce.Caisse ? r.Commerce.Caisse.Argent : 0):0} $ ; {r.Commerce.Equipe.Count} employé(s) ; humiliations {r.Humiliations}");
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Ils arrivent")) { RemplirCaisse(r); r.Lancer(); }
                if (GUILayout.Button("Visite de la semaine (au sort)")) { RemplirCaisse(r); r.VisiteDeLaSemaine(); }
                GUILayout.EndHorizontal();

                // LES MOMENTS DES ARMES (2026-11-30, Benjamin : « je veux juste voir tous les moments possibles ») : un bouton par moment ; il
                // pose la renommée, arme ou désarme l'employé (gratuit, essai), relève ceux qui sont tombés, et lance le racket
                float milieu = (r.renommeeIlsTirent + r.renommeeIlsCedent) * 0.5f;
                GUILayout.Label($"     Armés : sous {r.renommeeIlsTirent:0} ils tirent les premiers ; à partir de {r.renommeeIlsCedent:0} ils ne sortent pas leurs armes ; entre les deux, ils braquent sans tirer les premiers.");
                // (2026-11-30) le PROFIL de chaque employé (son caractère décide ce qu'il fait ; absent, le clan se décide sur lui)
                foreach (var e in r.Commerce.Equipe)
                    if (e.pnj) GUILayout.Label($"     {e.nom} : {(e.arme ? "armé" : "pas armé")}, profil {CommerceAVendre.ProfilDe(e)} ({CommerceAVendre.RaisonProfil(e)})");
                GUILayout.BeginHorizontal();
                GUILayout.Label("     Toi ABSENT, employé :", GUILayout.Width(150f));
                if (GUILayout.Button("peureux")) LancerProfil(r, CommerceAVendre.ProfilEmploye.Peureux, false);
                if (GUILayout.Button("prudent")) LancerProfil(r, CommerceAVendre.ProfilEmploye.Prudent, false);
                if (GUILayout.Button("dur")) LancerProfil(r, CommerceAVendre.ProfilEmploye.Dur, false);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("     Toi LÀ, employé :", GUILayout.Width(150f));
                if (GUILayout.Button("peureux")) LancerProfil(r, CommerceAVendre.ProfilEmploye.Peureux, true);
                if (GUILayout.Button("prudent")) LancerProfil(r, CommerceAVendre.ProfilEmploye.Prudent, true);
                if (GUILayout.Button("dur")) LancerProfil(r, CommerceAVendre.ProfilEmploye.Dur, true);
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("     Toi seul (vise-les) :", GUILayout.Width(130f));
                if (GUILayout.Button("ils te braquent")) LancerMoment(r, milieu, false, "toi seul, ils te braquent sans tirer les premiers");
                if (GUILayout.Button("ils te tirent dessus")) LancerMoment(r, 0f, false, "toi seul, ils tirent les premiers");
                if (GUILayout.Button("ils fuient (tire)")) LancerMoment(r, r.renommeeIlsCedent, false, "toi seul, intimidés : ils fuient au premier coup de feu");
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("La fusillade, maintenant")) r.Fusillade("essai : bouton");
                if (GUILayout.Button("Relever tout le monde")) Relever(r);
                if (GUILayout.Button("Aller voir") && mains)
                {
                    var cc = mains.GetComponent<CharacterController>();
                    if (cc) cc.enabled = false;
                    mains.transform.position = r.Commerce.transform.position - r.Commerce.transform.forward * 5f + Vector3.up * 0.2f;
                    if (cc) cc.enabled = true;
                }
                GUILayout.EndHorizontal();
            }
        }
    }
}
