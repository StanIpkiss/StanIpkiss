using UnityEngine;

namespace Ranch
{
    // JAMAIS SUR UN OBJET (2026-12-19, Benjamin : « elle s'est bloquée juste au-dessus de l'abreuvoir… faut pas qu'elle puisse monter sur les
    // abreuvoirs, etc. »). Journal : Capucine 3, choisie alors qu'elle était DÉJÀ dans le bac (à 0,5 m du sol), n'a plus bougé de 33 s : une
    // bête ne gravit aucune marche, donc pas non plus le rebord pour en sortir.
    // 1. Elle n'apparaît plus et ne va plus flâner sur un objet : Paturage.PointAleatoire.
    // 2. Poussée contre un bac, elle ne glisse pas par-dessus : RetenirAuSol.
    // 3. Si elle s'y trouve quand même (ancienne partie, objet posé sous elle) : elle en descend toute seule, en marchant, à la place libre
    //    la plus proche, du bon côté de la clôture.
    public partial class Bovin
    {
        const float HauteurPerchee = 0.25f;
        static readonly RaycastHit[] dessous = new RaycastHit[16];

        Vector3 placeAvant, departDescente, arriveeDescente;
        bool placeConnue, descend;
        float prochainControlePerchee, debutDescente, dureeDescente, solDessous;
        int foisPerchee;

        // (dans le van, dans une benne, conduite par un employé : ce sont eux qui la déplacent)
        bool SurSesPattes => (Libre && activite != Activite.Reproduction) || activite == Activite.Menee;

        // Une image ; vrai : elle est en train de descendre, elle ne fait rien d'autre.
        bool RedescendreSiPerchee()
        {
            if (descend) return AvancerDescente();
            if (!corps.enabled || !SurSesPattes)
            {
                placeConnue = false;
                foisPerchee = 0;
                return false;
            }
            RetenirAuSol();
            if (Time.time < prochainControlePerchee) return false;
            prochainControlePerchee = Time.time + Random.Range(0.18f, 0.25f);
            foisPerchee = Perchee() ? foisPerchee + 1 : 0;
            if (foisPerchee < 2) return false;   // (une fois : elle finit peut-être de tomber)
            foisPerchee = 0;
            return Descendre();
        }

        // Elle monte plus raide qu'une pente, et c'est sur un objet : elle revient où elle était.
        void RetenirAuSol()
        {
            Vector3 p = transform.position;
            if (placeConnue)
            {
                Vector3 fait = p - placeAvant;
                float plat = new Vector2(fait.x, fait.z).magnitude;
                if (plat < 1f && fait.y > 0.002f && fait.y > plat * 0.8f && Perchee()) corps.Move(placeAvant - p);
            }
            placeAvant = transform.position;
            placeConnue = true;
        }

        // Est-elle au-dessus du vrai sol (terrain, route, pont, rampe), posée sur un objet ou une autre bête ?
        bool Perchee()
        {
            Vector3 p = transform.position;
            int n = Physics.RaycastNonAlloc(p + Vector3.up, Vector3.down, dessous, 3.5f, ~0, QueryTriggerInteraction.Ignore);
            float plusBas = float.MaxValue;
            for (int i = 0; i < n; i++) plusBas = Mathf.Min(plusBas, dessous[i].point.y);
            float sol = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                var c = dessous[i].collider;
                if (c is CharacterController || c.transform.IsChildOf(transform) || EstUnObjet(c, plusBas)) continue;
                sol = Mathf.Max(sol, dessous[i].point.y);
            }
            if (sol == float.MinValue) return false;
            solDessous = sol;
            return p.y - sol > HauteurPerchee;
        }

        // Un objet posé par terre : un bac, un râtelier, un coffre, une caisse, une autre bête. (Pas un pont : rien dessous ne le touche.)
        static bool EstUnObjet(Collider c, float plusBas)
        {
            if (c is TerrainCollider || c.GetComponentInParent<Vehicule>() || c.GetComponentInParent<Remorque>()) return false;
            if (c.GetComponentInParent<Animal>() || c.GetComponentInParent<Abreuvoir>() || c.GetComponentInParent<Ratelier>()
                || c.GetComponentInParent<Mangeoire>() || c.GetComponentInParent<Stockage>()) return true;
            var b = c.bounds;
            return b.size.x < 6f && b.size.z < 6f && b.min.y < plusBas + 0.3f;
        }

        bool Descendre()
        {
            Vector3 ici = transform.position;
            if (!PlaceParTerre(true, out arriveeDescente) && !PlaceParTerre(false, out arriveeDescente))
            {
                NoterPerchee($"PERCHÉE : {Nom} en {ici:0.0}, et aucune place libre à 5 m");
                prochainControlePerchee = Time.time + 2f;
                return false;
            }
            arriveeDescente.y = TerrainJeu.SolOuRoute(arriveeDescente, solDessous, transform);
            departDescente = ici;
            debutDescente = Time.time;
            dureeDescente = Mathf.Clamp(Vector3.ProjectOnPlane(arriveeDescente - ici, Vector3.up).magnitude / 1.3f, 0.7f, 3f);
            descend = true;
            corps.enabled = false;   // (son corps buterait sur le rebord)
            NoterPerchee($"PERCHÉE : {Nom} ({activite}) en {ici:0.0}, elle descend en {arriveeDescente:0.0}");
            return true;
        }

        // La place libre la plus proche, devant elle de préférence ; « loinDesAutres » : pas sur une autre bête.
        bool PlaceParTerre(bool loinDesAutres, out Vector3 place)
        {
            Vector3 ici = transform.position;
            bool dedans = DansSonPaturage;
            for (float r = 0.8f; r <= 5f; r += 0.4f)
                for (int a = 0; a < 16; a++)
                {
                    Vector3 d = Quaternion.Euler(0f, transform.eulerAngles.y + (a % 2 == 0 ? 1f : -1f) * ((a + 1) / 2) * 22.5f, 0f) * Vector3.forward;
                    place = ici + d * r;
                    place.y = solDessous;
                    if (dedans ? !paturage.Contient(place, 0.8f) : (bool)Paturage.Contenant(place)) continue;
                    if (!CheminTroupeau.Libre(place) || !CheminTroupeau.Libre(place + d * 0.4f)) continue;
                    if (loinDesAutres && UneAutreLa(place)) continue;
                    return true;
                }
            place = ici;
            return false;
        }

        bool UneAutreLa(Vector3 place)
        {
            foreach (var b in toutes)
                if (b && b != this && !b.Transportee && Vector3.ProjectOnPlane(b.transform.position - place, Vector3.up).sqrMagnitude < 2.5f) return true;
            return false;
        }

        bool AvancerDescente()
        {
            if (!SurSesPattes)
            {
                // (pendant ce temps, on l'a fait monter dans un van ou une benne)
                descend = placeConnue = false;
                if (activite != Activite.Transportee) corps.enabled = true;
                return false;
            }
            float t = Mathf.Clamp01((Time.time - debutDescente) / dureeDescente);
            Vector3 vers = Vector3.ProjectOnPlane(arriveeDescente - departDescente, Vector3.up);
            if (vers.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.RotateTowards(Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Quaternion.LookRotation(vers), 160f * Time.deltaTime);
            Vector3 p = Vector3.Lerp(departDescente, arriveeDescente, Mathf.SmoothStep(0f, 1f, t));
            p.y = Mathf.Lerp(departDescente.y, arriveeDescente.y, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.9f, t)));
            transform.position = p;
            lacetChoisie = transform.eulerAngles.y;
            if (t < 1f) return true;
            descend = placeConnue = false;
            corps.enabled = true;
            // elle allait au bac, ou y mangeait d'en haut : elle recommence, d'en bas
            if (paturage && (activite == Activite.Errance || activite == Activite.Broute || activite == Activite.Boit || activite == Activite.MangeFoin
                             || activite == Activite.VersAbreuvoir || activite == Activite.VersRatelier)) CommencerErrance();
            return true;
        }

        static void NoterPerchee(string texte)
        {
            TroupeauChoisi.Noter(texte);
            Debug.Log("Ranch : " + texte);
        }
    }
}
