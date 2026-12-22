using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Ranch
{
    // UN PNJ QUE LE JOUEUR GÊNE (2026-12-21, Benjamin : « c'est pour tout le jeu : quand je bloque une situation, il faudrait que les Hill ou quelqu'un d'autre
    // s'énerve et me le fait ressentir… venir vers moi et dire : bouge de là… s'ils voient que je bouge pas, ils commencent vraiment à s'énerver, et là ça rentre
    // en bagarre » ; Docs/Agacement.md). Le même pour tout le monde :
    //  1. il vient voir le joueur et lui demande de bouger ;
    //  2. toujours là : il insiste, plus fâché ;
    //  3. toujours là : il se bat (CombattantPnj), s'il est du genre à le faire (CaracterePnj) ; sinon il continue de râler.
    // Le joueur s'écarte : il se calme et retourne à ce qu'il faisait. Il s'en souvient : bloqué de nouveau peu après, il commence plus fâché.
    // Ce qu'il dit est dans l'éditeur de dialogues (Systèmes, « Le joueur bloque quelqu'un ») ; celui qui est bloqué appelle Regler.
    public class Agacement : MonoBehaviour
    {
        public const string Noeud = "BougeDeLa";

        // Ce que lisent ses dialogues : il insiste ; c'est le véhicule du joueur qui gêne ; le joueur s'est écarté.
        public bool Insiste { get; private set; }
        public bool ParVehicule { get; private set; }
        public bool Soulage { get; private set; }
        // Il s'est battu la dernière fois ; et il a perdu.
        public bool SestBattu { get; private set; }
        public bool Battu { get; private set; }
        public string Etat { get; private set; } = "calme";

        int paroles;
        float finDernier = -1000f;
        static readonly List<Vector3> chemin = new List<Vector3>();
        static ReglagesRanch R => ReglagesRanch.Charges;

        public static Agacement De(Transform pnj)
        {
            var racine = DialoguePnj.RacineDe(pnj);
            var a = racine.GetComponent<Agacement>();
            return a ? a : racine.gameObject.AddComponent<Agacement>();
        }

        // ───── Ce qui est « au joueur » ─────

        // Lui, son cheval monté, ses bêtes, le véhicule qu'il conduit ou qu'il a laissé là, sa remorque.
        public static bool EstAuJoueur(Collider c, out bool vehicule)
        {
            vehicule = false;
            if (!c) return false;
            if (c.GetComponentInParent<Joueur>()) return true;
            var cheval = c.GetComponentInParent<Cheval>();
            if (cheval) return Mains && Mains.Monture == cheval;
            var bete = c.GetComponentInParent<Bovin>();
            if (bete) return bete.AuJoueur && !bete.Transportee && !bete.VaDansEnclos && !EnclosVente.Contenant(bete.transform.position);
            var remorque = c.GetComponentInParent<Remorque>();
            if (remorque) return vehicule = !remorque.AUnPnj && (!remorque.Tireur || AuJoueur(remorque.Tireur, true));
            var v = c.GetComponentInParent<Vehicule>();
            return v && (vehicule = AuJoueur(v, false));
        }

        static bool AuJoueur(Vehicule v, bool tireSaRemorque) =>
            v.EstConduite || ((v.ConduitParLeJoueur || tireSaRemorque) && !(v is VehiculeAMoteur m && (m.Pilote != null || m.Retenu)));

        static Mains mains;
        static Mains Mains => mains ? mains : mains = FindAnyObjectByType<Mains>();
        static bool AuVolantOuACheval => Mains && (Mains.Vehicule || Mains.Monture);

        // Où est le joueur (au volant : à sa portière).
        static Vector3 OuEstIl => Mains && Mains.Vehicule ? Mains.Vehicule.transform.TransformPoint(new Vector3(-1.4f, 0f, 0.4f)) : Joueur.Actuel.transform.position;
        public static float Loin(Vector3 depuis) => Joueur.Actuel ? Vector3.ProjectOnPlane(OuEstIl - depuis, Vector3.up).magnitude : float.MaxValue;

        // ───── La dispute ─────

        // « gene » : le joueur bloque encore ; « parVehicule » : avec son véhicule. Fini : il s'est écarté, il est parti à plus de « portee » m, ou la bagarre est
        // finie (Battu : le PNJ a perdu). Celui qui l'appelle le remet ensuite à sa tâche.
        public IEnumerator Regler(Func<bool> gene, Func<bool> parVehicule, Action<string> noter, float portee = 25f)
        {
            var corps = CorpsPnj.De(transform);
            var vie = Vie.De(this);
            var caractere = CaracterePnj.De(transform);
            var homme = GetComponent<HommeDeMain>();
            // un homme des Hill se bat toujours ; les autres selon leur caractère
            bool bagarreur = homme || (caractere.temperament >= 40 && caractere.peur < 70);
            float patience = Mathf.Lerp(1.4f, 0.6f, homme ? 0.8f : caractere.temperament / 100f);
            var dialogue = Dialogue();
            string avant = dialogue ? dialogue.NoeudImpose : null;
            if (dialogue) dialogue.NoeudImpose = Noeud;
            SestBattu = Battu = Soulage = false;
            // bloqué de nouveau peu après : il ne redemande pas gentiment
            paroles = Time.time - finDernier < (R ? R.agacementSouvenir : 90f) ? 1 : 0;
            Insiste = paroles > 0;
            float prochaine = 0f, libreDepuis = -1f, ordre = 0f;
            Vector3 dernierBut = Vector3.positiveInfinity;
            void Dire(string quoi) { Etat = quoi; noter?.Invoke($"{name} : {quoi}"); }
            Dire(Insiste ? "encore bloqué par le joueur : il descend, déjà fâché" : "bloqué par le joueur : il va le voir");

            while (Joueur.Actuel)
            {
                yield return null;
                if (vie.EstKO || vie.Mort) { SestBattu = Battu = true; if (homme || vie.Mort) break; continue; }
                if (CombattantPnj.OccupeDe(transform)) { SestBattu = true; continue; }
                if (SestBattu) break;
                if (DialoguePnj.Parle(transform)) { prochaine = Mathf.Max(prochaine, Time.time + Attente(paroles, patience)); continue; }

                ParVehicule = parVehicule != null && parVehicule();
                if (!gene())
                {
                    if (libreDepuis < 0f) libreDepuis = Time.time;
                    if (Time.time - libreDepuis < 0.8f) continue;
                    Soulage = true;
                    // il ne le dit que s'il lui avait déjà parlé, et que le joueur est encore à côté
                    if (paroles > 0 && Loin(transform.position) < 5f) Parler(dialogue);
                    break;
                }
                libreDepuis = -1f;
                float distance = Loin(transform.position);
                if (distance > portee) break;
                if (Vie.De(Joueur.Actuel).EstKO) continue;
                if (Pistolet.JoueurVise) { corps.Arreter(); continue; }   // (il ne s'approche pas d'une arme pointée)

                if (distance > 2.2f)
                {
                    Vector3 lui = OuEstIl, vers = Vector3.ProjectOnPlane(transform.position - lui, Vector3.up).normalized, but = lui + vers * 1.5f;
                    but.y = transform.position.y;
                    if (Time.time < ordre || (!corps.CheminFini && (but - dernierBut).sqrMagnitude < 1f)) continue;
                    ordre = Time.time + 0.6f;
                    dernierBut = but;
                    corps.Courir(Insiste && distance > 5f);
                    if (Chemin.Trouver(transform.position, but, 0.35f, new[] { transform }, chemin)) corps.SuivreChemin(chemin, -vers);
                    else corps.AllerA(but, -vers);
                    continue;
                }
                corps.Courir(false);
                if (!corps.CheminFini) corps.Arreter();
                corps.FaireFace(OuEstIl - transform.position);
                if (Time.time < prochaine || DialoguePnj.UnDialogueEnCours || MenuNegociation.Affichee || Time.timeScale <= 0f) continue;

                if (paroles >= 2 && bagarreur && !AuVolantOuACheval)
                {
                    Dire("le joueur ne bouge toujours pas : bagarre");
                    SestBattu = true;
                    CombattantPnj.De(transform).Engager(Joueur.Actuel.transform, Mains);
                    continue;
                }
                Insiste = paroles >= 1;
                Dire(Insiste ? "il insiste, plus fâché" : "il lui demande de bouger");
                Parler(dialogue);
                paroles++;
                prochaine = Time.time + Attente(paroles, patience);
            }
            corps.Courir(false);
            if (!vie.EstKO) corps.Arreter();
            finDernier = Time.time;
            Dire(Battu ? "il a perdu la bagarre" : SestBattu ? "la bagarre est finie" : Soulage ? "le joueur s'est écarté" : "le joueur est parti plus loin");
            // (sa dernière phrase finie, il retrouve son dialogue à lui)
            for (float limite = Time.time + 4f; DialoguePnj.Parle(transform) && Time.time < limite;) yield return null;
            if (dialogue) dialogue.NoeudImpose = avant;
            Etat = "calme";
        }

        // Le temps qu'il laisse au joueur pour bouger, après chaque phrase.
        static float Attente(int paroles, float patience) =>
            (paroles <= 1 ? (R ? R.agacementAvantInsister : 5f) : paroles == 2 ? (R ? R.agacementAvantBagarre : 4f) : 8f) * patience;

        void Parler(DialoguePnj dialogue)
        {
            if (dialogue && dialogue.PeutParler && Mains) dialogue.Interagir(Mains);
        }

        // Son dialogue ; celui de sa fiche s'il n'est pas encore posé.
        DialoguePnj Dialogue() => DialogueDe(transform);
        public static DialoguePnj DialogueDe(Transform pnj)
        {
            var d = pnj.GetComponentInChildren<DialoguePnj>();
            if (d) return d;
            var apparence = pnj.GetComponentInChildren<ApparencePnj>();
            return apparence && apparence.Profil && apparence.Profil.dialogue ? apparence.gameObject.AddComponent<DialoguePnj>() : null;
        }
    }
}
