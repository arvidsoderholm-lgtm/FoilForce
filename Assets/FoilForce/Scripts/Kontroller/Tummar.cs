using System.Collections.Generic;
using UnityEngine;

namespace FoilForce
{
    /// <summary>
    /// Två flytande joystickar, en per tumme, och tryck på knappar. Musen fungerar som ett finger på datorn.
    ///   Foilen: vänster/höger svänger.
    ///   Kiten:  vänster/höger flyttar kiten, neråt drar in bommen, uppåt släpper den.
    /// Datorn: A/D foilen, pilarna kiten.
    /// </summary>
    public class Tummar
    {
        public struct Spak { public int finger; public Vector2 mitt, nu; public Vector2 varde; }
        public Spak Foil, Kite;
        /// <summary>Byt tummar: foilen till höger, kiten till vänster.</summary>
        public static bool Bytt;

        /// <summary>Fingrar som landade den här bildrutan (skärmkoordinater med y nedåt).</summary>
        public readonly List<Vector2> Nya = new List<Vector2>();
        /// <summary>Knappar på skärmen: där startar ingen joystick.</summary>
        public readonly List<Rect> Upptaget = new List<Rect>();

        struct Finger { public int id; public Vector2 p; public bool ny, slut; }
        readonly List<Finger> fingrar = new List<Finger>();

        public static float Radie => Screen.height * 0.13f;

        public Tummar() { Foil.finger = Kite.finger = -1; }

        public void Slapp() { Foil.finger = Kite.finger = -1; Foil.varde = Kite.varde = Vector2.zero; }

        public void Las(bool spela)
        {
            fingrar.Clear(); Nya.Clear();
            float h = Screen.height;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                fingrar.Add(new Finger { id = t.fingerId, p = new Vector2(t.position.x, h - t.position.y), ny = t.phase == TouchPhase.Began, slut = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled });
            }
            if (Input.touchCount == 0 && (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0)))
            {
                Vector3 m = Input.mousePosition;
                fingrar.Add(new Finger { id = 100, p = new Vector2(m.x, h - m.y), ny = Input.GetMouseButtonDown(0), slut = Input.GetMouseButtonUp(0) });
            }
            foreach (var f in fingrar) if (f.ny) Nya.Add(f.p);
            if (!spela) { Slapp(); return; }

            foreach (var f in fingrar)
            {
                if (!f.ny || PaKnapp(f.p)) continue;
                bool vanster = f.p.x < Screen.width * 0.5f;
                if (vanster != Bytt) { if (Foil.finger < 0) { Foil.finger = f.id; Foil.mitt = f.p; } }
                else if (Kite.finger < 0) { Kite.finger = f.id; Kite.mitt = f.p; }
            }
            Folj(ref Foil); Folj(ref Kite);

            // Tangenterna
            float x = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            if (x != 0f) Foil.varde = new Vector2(x, 0f);
            Vector2 k = new Vector2((Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f),
                                    (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f));
            if (k.sqrMagnitude > 0f) Kite.varde = k;
        }

        void Folj(ref Spak s)
        {
            s.varde = Vector2.zero;
            if (s.finger < 0) return;
            foreach (var f in fingrar)
            {
                if (f.id != s.finger) continue;
                if (f.slut) break;
                s.nu = f.p;
                Vector2 d = s.nu - s.mitt; float r = Radie;
                // Joysticken följer med när tummen glider utanför
                if (d.magnitude > r) { s.mitt = s.nu - d.normalized * r; d = s.nu - s.mitt; }
                s.varde = new Vector2(Kurva(d.x / r), Kurva(d.y / r));
                return;
            }
            s.finger = -1;
        }

        /// <summary>Liten död zon och mjuk början.</summary>
        static float Kurva(float v)
        {
            float a = Mathf.Clamp01((Mathf.Abs(v) - 0.12f) / 0.83f);
            return Mathf.Sign(v) * (0.55f * a + 0.45f * a * a);
        }

        bool PaKnapp(Vector2 p) { foreach (var r in Upptaget) if (r.Contains(p)) return true; return false; }
    }
}
