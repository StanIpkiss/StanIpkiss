#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Ranch.Tests
{
    // La règle du Saut (Benjamin, 2026-10-30) : de base le cheval ne saute pas ; il apprend dans la carrière (SeanceSaut) : 3 sauts du vertical sans toucher la
    // barre, 2 erreurs permises ; une de trop, séance ratée et temps d'attente. Monté (vraies touches), au galop vers le vertical.
    // 1) Saut 0, hors séance : [Espace] ne le fait pas sauter, il s'arrête devant la barre (elle reste en place).
    // 2) Séance, le cavalier saute à ~3 m de la barre : 3 sauts réussis, Saut 0 → 30, attente.
    // 3) Séance, le cavalier ne saute jamais : la barre tombe 3 fois (2 erreurs puis la 3e) : séance ratée, Saut inchangé, attente quand même.
    public class SeanceSautCarriere : Scenario
    {
        public override string Description => "Saut : pas de saut sans la compétence ; séance dans la carrière (3 sauts, 2 erreurs permises), palier, échec avec attente";
        public override float DureeMax => 360f;

        public override IEnumerator Jouer(Banc banc)
        {
            yield return banc.ChargerScene("Assets/Ranch/BacASable.unity");
            yield return banc.Attendre(0.5f);
            var joueur = Object.FindAnyObjectByType<Joueur>();
            var mains = joueur.GetComponent<Mains>();
            var vertical = ObstacleSaut.Tous.OrderByDescending(o => o.HauteurBarre).FirstOrDefault();
            if (!vertical) { banc.Verifier(false, "un obstacle de saut"); yield break; }
            // La carrière : son composant (posé par la migration « séance de saut » ; s'il manque, posé ici le temps de l'essai).
            var racine = vertical.transform.parent;
            var carriere = racine.GetComponent<Carriere>();
            bool ajoute = !carriere;
            if (ajoute) carriere = racine.gameObject.AddComponent<Carriere>();
            banc.Note($"carrière : composant {(ajoute ? "ajouté pour l'essai (migration pas lancée)" : "déjà là")} ; obstacle {carriere.Obstacle?.name}, barre à {vertical.HauteurBarre:F2} m");
            var cheval = Cheval.Tous.Where(c => !c.Sauvage && !RondDebourrage.Contenant(c.transform.position))
                .OrderBy(c => Vector3.Distance(c.transform.position, vertical.transform.position)).FirstOrDefault();
            if (!cheval) { banc.Verifier(false, "un cheval à soi"); yield break; }
            var edu = cheval.Education;
            edu.PoserNiveau(CompetenceDeBase.Saut, 0f);
            edu.AnnulerAttente(CompetenceDeBase.Saut);
            if (!cheval.EstSelle && mains.Inventaire.Nouveau(TypeObjet.Selle) is Selle selle) cheval.PoserSelle(selle);

            var cc = cheval.GetComponent<CharacterController>();
            Vector3 pied = vertical.PiedDeLaBarre;
            Vector3 sens = Vector3.Project(carriere.Centre - pied, carriere.transform.right).normalized;
            if (sens == Vector3.zero) sens = -carriere.transform.right;
            void Placer()
            {
                cc.enabled = false;
                Vector3 p = pied + sens * 16f;
                cheval.transform.SetPositionAndRotation(new Vector3(p.x, cheval.transform.position.y, p.z), Quaternion.LookRotation(-sens));
                cc.enabled = true;
            }
            IEnumerator Monter()
            {
                if (cheval.EnSelle) { cheval.Descendre(); yield return banc.Attendre(1.5f); }
                Placer();
                var ctrl = joueur.GetComponent<CharacterController>();
                ctrl.enabled = false;
                joueur.transform.position = cheval.transform.position + cheval.transform.right * 1.2f;
                ctrl.enabled = true;
                yield return null;
                cheval.Interagir(mains);
                yield return banc.Attendre(1.5f);
            }
            // Un passage au galop vers la barre ; « sauter » : [Espace] à 3 m. Rend la distance restante quand il s'arrête (ou -1 s'il est passé).
            float hauteur = 0f, distanceArret = -1f;
            // « galop » faux : au trot (sans sauter, il prend la barre à 4 m/s et s'arrête vite, loin de la lice).
            IEnumerator Passage(bool sauter, bool galop = true)
            {
                // Le cavalier par terre (une chute) : il remonte ; la séance l'attend (une chute n'est pas une erreur).
                if (!cheval.EnSelle)
                {
                    banc.Note($"   cavalier par terre (chute {cheval.EnChute}) : il remonte");
                    yield return banc.AttendreJusqua(() => !cheval.EnChute, 12f, "le cheval relevé");
                    yield return banc.Attendre(1f);
                    yield return Monter();
                }
                Placer();
                yield return banc.AttendreJusqua(() => !vertical.Tombee, 8f, "la barre est en place");
                yield return banc.Attendre(0.3f);
                banc.Touche(Key.W, true); yield return null; banc.Touche(Key.W, false); yield return null; banc.Touche(Key.W, true);
                if (galop) banc.Touche(Key.LeftShift, true);
                bool appuye = false;
                float sol = cheval.transform.position.y, arrete = 0f;
                hauteur = 0f; distanceArret = -1f;
                int mancheVue = -1;
                for (float t = 0f; t < 10f; t += Time.deltaTime)
                {
                    float avant = Vector3.Dot(pied - cheval.transform.position, -sens);
                    if (SeanceElevage.Courante is SeanceSaut sc && sc.Manche != mancheVue)
                    {
                        if (mancheVue >= 0) banc.Note($"   manche {mancheVue} → {sc.Manche} à {avant:F1} m de la barre, faute {sc.DerniereFaute}, franchis {sc.Franchis}, barre tombée {vertical.Tombee}");
                        mancheVue = sc.Manche;
                    }
                    hauteur = Mathf.Max(hauteur, cheval.transform.position.y - sol);
                    if (sauter && !appuye && avant < 3f) { banc.Touche(Key.Space, true); appuye = true; }
                    else if (appuye) banc.Touche(Key.Space, false);
                    // Passé la barre : on freine (la lice est à 9 m derrière elle ; au galop, sans freiner, il la percutait et le cavalier tombait).
                    if (avant < -1.5f) { banc.Touche(Key.W, false); banc.Touche(Key.LeftShift, false); banc.Touche(Key.S, true); }
                    if (avant < -1.5f && cheval.Vitesse < 0.5f) break;
                    arrete = cheval.Vitesse < 0.2f ? arrete + Time.deltaTime : 0f;
                    if (t > 2f && arrete > 1.5f) { distanceArret = avant; break; }
                    yield return null;
                }
                banc.LacherLesTouches();
                for (float t = 0f; t < 0.8f; t += Time.deltaTime)
                {
                    if (SeanceElevage.Courante is SeanceSaut sc && sc.Manche != mancheVue)
                    {
                        if (mancheVue >= 0) banc.Note($"   (arrêté) manche {mancheVue} → {sc.Manche}, faute {sc.DerniereFaute}, franchis {sc.Franchis} ; {sc.Etat}");
                        mancheVue = sc.Manche;
                    }
                    yield return null;
                }
            }

            // Chaque saut jugé (l'obstacle, sans toucher ?) et où en est la séance à ce moment-là.
            cheval.SautJuge += (o, sansToucher) =>
            {
                var s = SeanceElevage.Courante as SeanceSaut;
                banc.Note($"   saut jugé : {o.name}, sans toucher {sansToucher}, séance {(s ? $"manche {s.Manche}, franchis {s.Franchis}" : "aucune")}");
            };

            // 1) Saut 0, hors séance.
            yield return Monter();
            banc.Verifier(cheval.EnSelle, "monté");
            int rales0 = cheval.Rales;
            yield return Passage(true);
            banc.Note($"1) Saut 0 hors séance : hauteur {hauteur:F2} m, arrêté à {distanceArret:F1} m de la barre, barre tombée {vertical.Tombee}, râles +{cheval.Rales - rales0}");
            banc.Verifier(hauteur < 0.2f, $"1) il ne saute pas ({hauteur:F2} m)");
            banc.Verifier(distanceArret > 0f && !vertical.Tombee, $"1) il s'arrête devant la barre ({distanceArret:F1} m) sans la faire tomber");

            // 1 bis) Sans Mener et Obéissance à 100 : pas de séance de Saut (règle du 2026-10-30).
            edu.PoserNiveau(CompetenceDeBase.Mener, 50f);
            var refusee = SeanceSaut.Preparer(cheval, mains);
            banc.Verifier(!refusee, $"1 bis) Mener 50 : la séance de Saut ne se prépare pas ({SeanceSaut.Refus(cheval, mains)})");
            if (refusee) refusee.Abandonner();
            edu.PoserNiveau(CompetenceDeBase.Mener, 100f);

            // 2) Séance réussie : il saute à 3 m.
            var seance = SeanceSaut.Preparer(cheval, mains);
            yield return banc.Attendre(0.3f);
            banc.Note($"2) départ : en selle {cheval.EnSelle}, monture {(mains.Monture ? mains.Monture.name : "aucune")} (cheval {cheval.name}), dans la carrière {carriere.Contient(cheval.transform.position)} " +
                      $"(local {carriere.transform.InverseTransformPoint(cheval.transform.position)}, échelle {carriere.transform.lossyScale}), carrières connues {Carriere.Tous.Count}, " +
                      $"séance {(seance ? (seance.EnAttente ? "en attente" : "démarrée") : "nulle")}, courante {SeanceElevage.Courante?.GetType().Name}");
            banc.Verifier(seance && !seance.EnAttente, "2) la séance démarre (monté dans la carrière)");
            if (!seance) yield break;
            // (La séance finie est détruite 2,5 s après : son état est relevé à chaque passage.)
            float[] hauteurs = new float[6];
            int passages = 0, erreurs = 0;
            bool finie = false, bonne = false;
            void Relever(SeanceSaut s)
            {
                if (!s) return;
                finie = s.Terminee; bonne = s.Bonne; erreurs = s.Erreurs;
                banc.Note($"   passage : manche {s.Manche}, franchis {s.Franchis}, erreurs {s.Erreurs}, dernière faute {s.DerniereFaute}, finie {s.Terminee}, " +
                          $"hauteur {hauteur:F2} m, cheval à {carriere.transform.InverseTransformPoint(cheval.transform.position)}, en selle {cheval.EnSelle}");
            }
            while (seance && !seance.Terminee && passages < 6)
            {
                yield return banc.AttendreJusqua(() => !seance || seance.Terminee || !seance.Obstacle || !seance.Obstacle.Tombee, 10f, "la barre remise");
                yield return Passage(true);
                hauteurs[passages++] = hauteur;
                Relever(seance);
                if (!finie) yield return banc.Attendre(2.5f);
            }
            float apres = edu.Niveau(CompetenceDeBase.Saut);
            banc.Note($"2) {passages} passages (hauteurs {string.Join(", ", hauteurs.Take(passages).Select(h => h.ToString("F2")))} m) : séance {(finie ? (bonne ? "réussie" : "ratée") : "pas finie")}, " +
                      $"{erreurs} erreur(s), Saut 0 → {apres:F0}, attente {edu.AttenteRestante(CompetenceDeBase.Saut):F1} min");
            banc.Verifier(finie && bonne && Mathf.Abs(apres - 30f) < 0.01f, $"2) 3 sauts sans toucher : Saut 0 → 30 ({apres:F0})");
            banc.Verifier(edu.AttenteRestante(CompetenceDeBase.Saut) > 0f, "2) puis le temps d'attente");

            // 3) Séance ratée : il ne saute jamais (la barre tombe à chaque fois).
            edu.AnnulerAttente(CompetenceDeBase.Saut);
            yield return banc.Attendre(2.5f);
            banc.Note($"3) avant : en selle {cheval.EnSelle}, en chute {cheval.EnChute}");
            yield return banc.AttendreJusqua(() => !cheval.EnChute, 12f, "3) le cheval relevé");
            yield return banc.Attendre(1f);
            if (!cheval.EnSelle) yield return Monter();
            var rate = SeanceSaut.Preparer(cheval, mains);
            yield return banc.Attendre(0.3f);
            banc.Verifier(rate && !rate.EnAttente, "3) la séance redémarre");
            if (!rate) yield break;
            passages = 0; erreurs = 0; finie = bonne = false;
            while (rate && !rate.Terminee && passages < 5)
            {
                yield return banc.AttendreJusqua(() => !rate || rate.Terminee || !rate.Obstacle || !rate.Obstacle.Tombee, 10f, "la barre remise");
                yield return Passage(false, false);
                passages++;
                Relever(rate);
                if (!finie) yield return banc.Attendre(2.5f);
            }
            float apresRate = edu.Niveau(CompetenceDeBase.Saut);
            banc.Note($"3) {passages} passages sans sauter : séance {(finie ? (bonne ? "réussie" : "ratée") : "pas finie")}, {erreurs} erreurs, " +
                      $"Saut {apresRate:F0}, attente {edu.AttenteRestante(CompetenceDeBase.Saut):F1} min");
            banc.Verifier(finie && !bonne && erreurs == 3, $"3) 3e erreur : séance ratée ({erreurs} erreurs)");
            banc.Verifier(Mathf.Abs(apresRate - 30f) < 0.01f, $"3) rien de gagné (Saut {apresRate:F0})");
            banc.Verifier(edu.AttenteRestante(CompetenceDeBase.Saut) > 0f, "3) le temps d'attente court quand même");

            // 4) Amélioration du saut (onglet Amélioration) : Saut acquis, amélioration 0 : la barre est posée plus haut (le niveau visé, 25 %), 3 sauts sans
            // faute → 25 %, puis la barre revient à sa hauteur.
            edu.PoserNiveau(CompetenceDeBase.Saut, 100f);
            edu.PoserNiveau(Amelioration.Saut, 0f);
            edu.AnnulerAttente(Amelioration.Saut);
            yield return banc.Attendre(2.5f);
            if (!cheval.EnSelle) { yield return banc.AttendreJusqua(() => !cheval.EnChute, 12f, "4) le cheval relevé"); yield return Monter(); }
            float barreAvant = vertical.HauteurActuelle;
            var amelioration = SeanceAmeliorationSaut.Preparer(cheval, mains);
            yield return banc.Attendre(0.3f);
            float barreSeance = vertical.HauteurActuelle, voulue = cheval.BarreA(25f);
            banc.Note($"4) amélioration : séance {(amelioration ? (amelioration.EnAttente ? "en attente" : "démarrée") : "nulle")}, barre {barreAvant:F2} → {barreSeance:F2} m (voulue {voulue:F2}, max du cheval {cheval.HauteurBarreMax:F2})");
            banc.Verifier(amelioration && !amelioration.EnAttente && Mathf.Abs(barreSeance - voulue) < 0.01f, $"4) la séance démarre, la barre monte à {barreSeance:F2} m");
            if (amelioration)
            {
                passages = 0; erreurs = 0; finie = bonne = false;
                float[] hauteursA = new float[5];
                while (amelioration && !amelioration.Terminee && passages < 5)
                {
                    yield return banc.AttendreJusqua(() => !amelioration || amelioration.Terminee || !vertical.Tombee, 10f, "la barre remise");
                    yield return Passage(true);
                    hauteursA[passages++] = hauteur;
                    Relever(amelioration);
                    if (!finie) yield return banc.Attendre(2.5f);
                }
                yield return banc.Attendre(0.5f);
                float niveauA = edu.Niveau(Amelioration.Saut);
                banc.Note($"4) {passages} passages (hauteurs {string.Join(", ", hauteursA.Take(passages).Select(h => h.ToString("F2")))} m) : {(finie ? (bonne ? "réussie" : "ratée") : "pas finie")}, " +
                          $"{erreurs} faute(s), amélioration 0 → {niveauA:F0} %, barre revenue à {vertical.HauteurActuelle:F2} m, attente {edu.AttenteRestante(Amelioration.Saut):F1} min");
                banc.Verifier(finie && bonne && Mathf.Abs(niveauA - 25f) < 0.01f, $"4) 3 sauts sans faute : amélioration 0 → 25 % ({niveauA:F0})");
                banc.Verifier(Mathf.Abs(vertical.HauteurActuelle - barreAvant) < 0.01f, "4) la barre revient à sa hauteur");
            }

            if (cheval.EnSelle) cheval.Descendre();
            if (ajoute) Object.Destroy(carriere);
        }
    }
}
#endif
