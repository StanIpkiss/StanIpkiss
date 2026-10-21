using UnityEngine;
using UnityEngine.UI;

namespace Ranch.Editeur
{
    // La boussole en haut de l'écran (voir Boussole) : une bande sombre, masquée sur ses bords, où défilent les points
    // cardinaux (créés par le script au lancement), l'icône orange de l'objectif et, dessous, sa distance.
    public static partial class ConstructeurScene
    {
        static readonly Color OrangeObjectif = new Color(1f, 0.55f, 0.1f);

        static Boussole ConstruireBoussole(Transform canvas)
        {
            const float largeur = 600f, hauteur = 36f;
            var fond = FabriqueUI.Panneau(canvas, "Boussole", new Color(0f, 0f, 0f, 0.35f));
            FabriqueUI.Placer(fond.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(largeur, hauteur));
            var bande = FabriqueUI.Rect("Bande", fond.transform);
            FabriqueUI.Etirer(bande);
            bande.gameObject.AddComponent<RectMask2D>();

            // L'icône de l'objectif : un petit losange orange, en bas de la bande (sous les lettres).
            var icone = FabriqueUI.Panneau(bande, "Objectif", OrangeObjectif);
            FabriqueUI.Placer(icone.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -11f), new Vector2(11f, 11f));
            icone.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // Sa distance, sous la bande (hors du masque).
            var distance = FabriqueUI.Texte(fond.transform, "Distance", "", 17, TextAnchor.UpperCenter, OrangeObjectif);
            FabriqueUI.Contourer(distance, new Color(0f, 0f, 0f, 0.85f));
            FabriqueUI.Placer(distance.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -22f), new Vector2(80f, 22f));

            var boussole = fond.gameObject.AddComponent<Boussole>();
            Lier(boussole, "bande", bande);
            Lier(boussole, "icone", icone.rectTransform);
            Lier(boussole, "texteDistance", distance);
            AjouterTexteMission(boussole);
            return boussole;
        }

        // La mission en cours, sous la boussole (et sous la distance), en blanc.
        static void AjouterTexteMission(Boussole boussole)
        {
            var mission = FabriqueUI.Texte(boussole.transform, "Mission", "", 19, TextAnchor.UpperCenter, Color.white);
            FabriqueUI.Contourer(mission, new Color(0f, 0f, 0f, 0.85f));
            FabriqueUI.Placer(mission.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -46f), new Vector2(600f, 26f));
            Lier(boussole, "texteMission", mission);
        }
    }
}
