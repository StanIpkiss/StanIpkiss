using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranger les cartes » d'un dialogue (2026-11-13, Benjamin : « un bouton qui organise les fils, des placements beaucoup plus
    // propres ») : des COLONNES de gauche à droite selon la distance depuis le Début (la plus courte), chaque carte à hauteur de celles qui y
    // mènent, sans chevauchement. Les cartes qu'on n'atteint pas depuis le Début : rangées pareil, en dessous.
    // Partagé (2026-11-23, Benjamin : « les cartes sont les unes sur les autres ») : la fenêtre des dialogues l'appelle avec la taille
    // réelle de chaque carte affichée ; les outils qui AJOUTENT des cartes à un dialogue l'appellent avec TailleEstimee, toujours un peu
    // plus grande que la vraie (une carte ne peut pas en chevaucher une autre).
    public static class RangementCartes
    {
        const float EcartColonnes = 110f, EcartCartes = 36f, EcartGroupes = 160f;

        public static IEnumerable<string> Liens(GrapheDialogue.Carte c)
        {
            if (c.type != GrapheDialogue.TypeCarte.Retour && !string.IsNullOrEmpty(c.suivante)) yield return c.suivante;   // Retour : une cible, pas un fil
            if (!string.IsNullOrEmpty(c.sinon)) yield return c.sinon;
            foreach (var ch in c.choix) if (!string.IsNullOrEmpty(ch.suivante)) yield return ch.suivante;
        }

        // La place que prend une carte dans la fenêtre, estimée par excès (sans la fenêtre ouverte).
        public static Vector2 TailleEstimee(GrapheDialogue.Carte c) => c.type switch
        {
            GrapheDialogue.TypeCarte.Replique => new Vector2(270f, 230f + 24f * c.choix.Count),
            GrapheDialogue.TypeCarte.Faire or GrapheDialogue.TypeCarte.Si or GrapheDialogue.TypeCarte.Selon
                => new Vector2(270f, 120f + 26f * Mathf.Max(1, c.lignes.Count) + 24f * c.choix.Count),
            GrapheDialogue.TypeCarte.Fin or GrapheDialogue.TypeCarte.Debut => new Vector2(90f, 70f),
            _ => new Vector2(270f, 160f),
        };

        // Range les cartes d'un niveau du dialogue (« groupe » : null ou vide = le dialogue principal ; sinon l'intérieur d'un sous-dialogue).
        public static void Ranger(GrapheDialogue g, string groupe, Func<GrapheDialogue.Carte, Vector2> taille)
        {
            var places = new HashSet<string>();
            var premiere = string.IsNullOrEmpty(groupe) ? g.Debut : g.EntreeDe(groupe);
            var ici = g.cartes.Where(c => GrapheDialogue.Dans(c, groupe)).ToList();
            var departs = new List<GrapheDialogue.Carte> { premiere };
            departs.AddRange(ici.Where(c => c != premiere));
            float haut = premiere.position.y;
            float gauche = premiere.position.x;
            foreach (var depart in departs)
            {
                if (places.Contains(depart.id)) continue;
                // les colonnes de ce groupe (distance la plus courte depuis son départ)
                var colonne = new Dictionary<string, int> { [depart.id] = 0 };
                var colonnes = new List<List<GrapheDialogue.Carte>> { new List<GrapheDialogue.Carte> { depart } };
                var file = new Queue<GrapheDialogue.Carte>();
                file.Enqueue(depart);
                while (file.Count > 0)
                {
                    var c = file.Dequeue();
                    foreach (var id in Liens(c))
                    {
                        var cible = g.Trouver(id);
                        if (cible == null || !GrapheDialogue.Dans(cible, groupe) || colonne.ContainsKey(id) || places.Contains(id)) continue;
                        int k = colonne[c.id] + 1;
                        colonne[id] = k;
                        while (colonnes.Count <= k) colonnes.Add(new List<GrapheDialogue.Carte>());
                        colonnes[k].Add(cible);
                        file.Enqueue(cible);
                    }
                }
                // la hauteur : la 1re colonne en pile ; les suivantes à hauteur moyenne de celles qui y mènent, puis poussées vers le bas
                var centre = new Dictionary<string, float>();
                float x = gauche, bas = haut;
                for (int k = 0; k < colonnes.Count; k++)
                {
                    var col = colonnes[k];
                    var voulu = new Dictionary<string, float>();
                    for (int i = 0; i < col.Count; i++)
                    {
                        var c = col[i];
                        var parents = ici.Where(p => colonne.TryGetValue(p.id, out int kp) && kp < k && centre.ContainsKey(p.id) && Liens(p).Contains(c.id)).ToList();
                        voulu[c.id] = parents.Count > 0 ? parents.Average(p => centre[p.id]) + i * 0.001f : haut + i * 1000f;
                    }
                    col.Sort((a, b) => voulu[a.id].CompareTo(voulu[b.id]));
                    float largeur = col.Max(c => taille(c).x);
                    float suivant = haut;
                    foreach (var c in col)
                    {
                        var t = taille(c);
                        float y = Mathf.Max(k == 0 ? suivant : voulu[c.id] - t.y / 2f, suivant);
                        c.position = new Vector2(x, y);
                        centre[c.id] = y + t.y / 2f;
                        suivant = y + t.y + EcartCartes;
                        bas = Mathf.Max(bas, y + t.y);
                        places.Add(c.id);
                    }
                    x += largeur + EcartColonnes;
                }
                haut = bas + EcartGroupes;
            }
        }
    }
}
