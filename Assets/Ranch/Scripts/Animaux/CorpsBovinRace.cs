using UnityEngine;

namespace Ranch
{
    // SA RACE, SUR SON CORPS (prototype du 2026-12-30, Docs/Croisement.md) : la robe de sa race, et un corps mince ou rond.
    public partial class CorpsBovin
    {
        const float VitesseDeLaForme = 0.6f;   // (elle s'arrondit en une seconde environ quand elle devient adulte)

        int formeGrosse = -1, formeMaigre = -1;
        float gras;
        bool grasPose;

        public void PorterRace(RaceBovin race)
        {
            if (!race || !race.reglages || !peau || formeGrosse >= 0) return;
            var maillage = FormeRace.Pour(peau, race.reglages);
            if (!maillage) return;
            var matieres = new Material[maillage.subMeshCount];
            var avant = peau.sharedMaterials;
            for (int i = 0; i < matieres.Length; i++) matieres[i] = i < avant.Length ? avant[i] : null;
            if (matieres.Length > avant.Length) matieres[matieres.Length - 1] = race.Robe(avant[0]);
            peau.sharedMesh = maillage;
            peau.sharedMaterials = matieres;
            // (une grosse bête dépasse un peu du corps prévu : elle ne disparaît pas au bord de l'image)
            var place = peau.localBounds;
            place.Expand(place.size * 0.2f);
            peau.localBounds = place;
            formeGrosse = maillage.GetBlendShapeIndex(FormeRace.Grosse);
            formeMaigre = maillage.GetBlendShapeIndex(FormeRace.Maigre);
        }

        // −1 : mince ; 0 : normale ; 1 : toute ronde.
        public void Corpulence(float voulu)
        {
            if (formeGrosse < 0) return;
            float suivant = grasPose ? Mathf.MoveTowards(gras, voulu, VitesseDeLaForme * Time.deltaTime) : voulu;
            if (grasPose && Mathf.Approximately(suivant, gras)) return;
            grasPose = true;
            gras = suivant;
            peau.SetBlendShapeWeight(formeGrosse, 100f * Mathf.Max(0f, gras));
            peau.SetBlendShapeWeight(formeMaigre, 100f * Mathf.Max(0f, -gras));
        }
    }
}
