using UnityEngine;

namespace Ranch
{
    // LA CORDE AU COU d'une bête choisie (2026-12-19, Benjamin, à propos du ruban rouge d'avant : « je vais pas vouloir mettre un bandeau rouge dans la
    // version finale » ; « on peut essayer la corde au cou ») : la boucle du lasso reste sur elle, avec un bout qui pend. Posée sur le garrot et
    // passée devant le poitrail : elle se voit aussi de DERRIÈRE, là où est le cavalier (autour de la tête, le corps la cachait). Elle se
    // serre quand on choisit la bête, et s'enlève quand elle est à sa place dans le van, ou plus choisie. Elle porte aussi le son de ses
    // sabots et son meuglement.
    public class CordeChoisie : MonoBehaviour
    {
        const float Epaisseur = 0.05f, DureeSerrage = 0.35f, LongueurBout = 0.5f;
        const int PointsBout = 7;
        static Material materiau;

        LineRenderer bout;
        Vector3 noeud;
        float elan, balance;
        Vector3 placeAvant;
        Bovin bete;
        AudioSource son;
        float debut;

        float echelle = 1f;

        // « meugle » : on vient de la choisir (faux : elle a seulement grandi, la corde se repose sur son nouveau corps).
        public static void Mettre(Bovin b, bool meugle = true)
        {
            if (b.GetComponentInChildren<CordeChoisie>()) return;
            if (b.CorpsVivant) { MettreSurLaPeau(b, meugle); return; }
            Bounds corps = Corps(b);
            // le tour de l'encolure, en biais : le garrot en haut, le poitrail (sous la tête) en bas devant
            const float Marge = Epaisseur * 0.5f;
            float x = corps.extents.x + Marge, haut = corps.max.y + Marge, bas = Mathf.Lerp(corps.min.y, corps.max.y, 0.28f);
            float arriere = Mathf.Lerp(corps.min.z, corps.max.z, 0.78f), avant = corps.max.z + Marge, cx = corps.center.x;
            var centre = new Vector3(cx, (haut + bas) * 0.5f, (arriere + avant) * 0.5f);
            var o = new GameObject("Corde au cou (choisie)");
            o.transform.SetParent(b.transform, false);
            o.transform.localPosition = centre;
            var ruban = o.AddComponent<CordeChoisie>();
            ruban.bete = b;
            ruban.debut = Time.time;
            ruban.placeAvant = b.transform.position;
            Vector3 hautGauche = new Vector3(cx - x, haut, arriere) - centre, hautDroit = new Vector3(cx + x, haut, arriere) - centre;
            Vector3 basDroit = new Vector3(cx + x, bas, avant) - centre, basGauche = new Vector3(cx - x, bas, avant) - centre;
            var tour = new System.Collections.Generic.List<Vector3> { hautGauche, hautDroit, basDroit };
            // devant le poitrail, elle pend un peu
            for (int i = 1; i < 6; i++) tour.Add(Vector3.Lerp(basDroit, basGauche, i / 6f) + Vector3.down * (0.07f * Mathf.Sin(i / 6f * Mathf.PI)));
            tour.Add(basGauche);
            var boucle = Ligne(o.transform, "Boucle", Epaisseur);
            boucle.loop = true;
            boucle.positionCount = tour.Count;
            boucle.SetPositions(tour.ToArray());
            // le nœud, sur l'épaule
            ruban.noeud = Vector3.Lerp(hautDroit, basDroit, 0.16f) + Vector3.right * 0.02f;
            ruban.Finir(meugle);
        }

        // Un vrai corps : la corde est posée sur sa peau, tout autour, et tient à son encolure.
        static void MettreSurLaPeau(Bovin b, bool meugle)
        {
            var corps = b.CorpsVivant;
            var tour = corps.TourEncolure(28, Epaisseur * 0.45f, out Vector3 centre);
            if (tour.Count < 8) return;
            var o = new GameObject("Corde au cou (choisie)");
            o.transform.SetPositionAndRotation(centre, b.transform.rotation);
            var ruban = o.AddComponent<CordeChoisie>();
            ruban.bete = b;
            ruban.debut = meugle ? Time.time : Time.time - DureeSerrage;
            ruban.placeAvant = b.transform.position;
            for (int i = 0; i < tour.Count; i++) tour[i] = o.transform.InverseTransformPoint(tour[i]);
            var boucle = Ligne(o.transform, "Boucle", Epaisseur);
            boucle.loop = true;
            boucle.positionCount = tour.Count;
            boucle.SetPositions(tour.ToArray());
            ruban.noeud = tour[tour.Count / 8] + Vector3.right * 0.02f;
            o.transform.SetParent(corps.Os("Dos"), true);
            ruban.echelle = o.transform.localScale.x;
            ruban.Finir(meugle);
        }

        // Le nœud, le bout qui pend et le son.
        void Finir(bool meugle)
        {
            var o = gameObject;
            var ruban = this;
            var boule = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boule.name = "Nœud";
            var c = boule.GetComponent<Collider>();
            c.enabled = false;   // (la destruction attend la fin de l'image)
            Destroy(c);
            boule.transform.SetParent(o.transform, false);
            boule.transform.localPosition = ruban.noeud;
            boule.transform.localScale = new Vector3(0.09f, 0.13f, 0.11f);
            boule.GetComponent<Renderer>().sharedMaterial = materiau;
            ruban.bout = Ligne(o.transform, "Bout", Epaisseur * 0.85f);
            ruban.bout.positionCount = PointsBout;
            var audio = o.AddComponent<AudioSource>();
            audio.spatialBlend = 1f;
            audio.minDistance = 5f;
            audio.maxDistance = 60f;
            audio.playOnAwake = false;
            audio.pitch = Random.Range(0.92f, 1.08f);
            if (meugle) audio.PlayOneShot(SonsBetes.Meuglement, 0.8f);
            ruban.son = audio;
        }

        public static void SonDePas(Bovin b, float volume)
        {
            if (volume <= 0.01f) return;
            var ruban = b.GetComponentInChildren<CordeChoisie>();
            if (ruban && ruban.son) ruban.son.PlayOneShot(SonsBetes.SabotSurTerre(Random.Range(0, 3)), volume * Random.Range(0.75f, 1f));
        }

        void Update()
        {
            if (!bete || !(bete.Choisie || bete.DansLeCheminDuVan)) { Destroy(gameObject); return; }
            // la boucle, large, se serre
            float u = Mathf.Clamp01((Time.time - debut) / DureeSerrage);
            transform.localScale = Vector3.one * echelle * Mathf.Lerp(1.3f, 1f, Mathf.SmoothStep(0f, 1f, u));
            // le bout pend, et se balance avec ses pas
            float fait = Vector3.ProjectOnPlane(bete.transform.position - placeAvant, Vector3.up).magnitude;
            placeAvant = bete.transform.position;
            if (fait < 1f) balance += fait * 5.5f;
            elan = Mathf.MoveTowards(elan, Mathf.Clamp01(fait / Mathf.Max(0.0001f, Time.deltaTime) / 2.5f), 2f * Time.deltaTime);
            for (int i = 0; i < PointsBout; i++)
            {
                float t = i / (float)(PointsBout - 1);
                bout.SetPosition(i, noeud + new Vector3(0.015f + 0.03f * t * elan, -LongueurBout * t, (Mathf.Sin(balance - t) * 0.12f * elan - 0.05f) * t * t));
            }
        }

        static LineRenderer Ligne(Transform parent, string nom, float epaisseur)
        {
            var o = new GameObject(nom);
            o.transform.SetParent(parent, false);
            var l = o.AddComponent<LineRenderer>();
            l.useWorldSpace = false;
            l.widthMultiplier = epaisseur;
            l.numCornerVertices = 4;
            l.numCapVertices = 3;
            if (!materiau)
            {
                // la corde du lasso, plus claire (elle se lit de loin sur une robe sombre)
                foreach (var lasso in Lasso.Tous) if (lasso && lasso.MateriauCorde) { materiau = new Material(lasso.MateriauCorde); break; }
                if (!materiau) materiau = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.72f, 0.6f, 0.4f) };
                materiau.name = "Corde au cou";
                materiau.color = Color.Lerp(materiau.color, new Color(1f, 0.93f, 0.76f), 0.45f);
            }
            l.sharedMaterial = materiau;
            return l;
        }

        // Son corps (le plus gros de ses blocs), dans son repère.
        static Bounds Corps(Bovin b)
        {
            var versLocal = b.transform.worldToLocalMatrix;
            var corps = new Bounds(Vector3.up, new Vector3(0.7f, 0.7f, 1.6f));
            float plusGrand = 0f;
            foreach (var r in b.GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || r.GetComponent<MarqueFer>()) continue;
                var m = versLocal * r.transform.localToWorldMatrix;
                var lb = r.localBounds;
                var boite = new Bounds(m.MultiplyPoint3x4(lb.center), Vector3.zero);
                for (int i = 0; i < 8; i++)
                    boite.Encapsulate(m.MultiplyPoint3x4(lb.center + Vector3.Scale(lb.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))));
                float volume = boite.size.x * boite.size.y * boite.size.z;
                if (volume > plusGrand) { plusGrand = volume; corps = boite; }
            }
            return corps;
        }
    }
}
