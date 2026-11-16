using System;

// UN OUTIL DE LA FENÊTRE « Ranch > Outils et debug » (2026-11-16, Benjamin : « tous les debug du jeu, réorganise-les dans une fenêtre :
// ça libère le menu Ranch, je peux debug plus facilement, je sais trouver tous mes boutons »).
// Remplace [MenuItem("Ranch/…")] : même chemin (« Ranch/Carte/Routes : … » : la catégorie, puis le nom), la même méthode statique ; le
// menu Ranch ne garde que l'ouverture de la fenêtre (FenetreOutilsRanch). La description affichée sous chaque bouton vient des lignes
// de commentaire juste au-dessus de l'attribut, dans le code.
//  - validation = true : la méthode dit si l'outil est possible maintenant (sinon le bouton est grisé) ;
//  - Coche = nom d'une propriété ou d'un champ static bool de la même classe : l'outil est une case à cocher, la fenêtre montre son état.
// Hors d'un espace de noms : utilisable partout sans « using ».
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public class OutilRanchAttribute : Attribute
{
    public readonly string Chemin;
    public readonly bool Validation;
    // (comme MenuItem : l'ordre dans sa catégorie, plus petit d'abord)
    public int priority;
    public string Coche;

    public OutilRanchAttribute(string chemin) { Chemin = chemin; }
    public OutilRanchAttribute(string chemin, bool validation) { Chemin = chemin; Validation = validation; }
    public OutilRanchAttribute(string chemin, bool validation, int ordre) { Chemin = chemin; Validation = validation; priority = ordre; }
}
