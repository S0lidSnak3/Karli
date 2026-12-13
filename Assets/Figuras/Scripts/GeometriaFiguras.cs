using System.Collections.Generic;
using UnityEngine;

namespace Karli.Figuras
{
    /// <summary>
    /// Una pieza dibujada dentro de una tarjeta cuadrada. Las coordenadas van de (0,0) abajo-izquierda a (1,1) arriba-derecha.
    /// Si es relleno, los puntos forman un polígono convexo; si es línea, forman una línea quebrada (zigzag).
    /// </summary>
    public class DefinicionPieza
    {
        public string id;
        public bool linea;
        public Vector2[] puntos;

        bool[] mascara;
        int area = -1;

        public DefinicionPieza(string id, bool linea, params Vector2[] puntos)
        {
            this.id = id;
            this.linea = linea;
            this.puntos = puntos;
        }

        /// <summary>Qué celdas de una cuadrícula de 32x32 cubre la pieza (sirve para comparar piezas).</summary>
        public bool[] Mascara => mascara ??= GeometriaFiguras.CalcularMascara(this);

        public int Area
        {
            get
            {
                if (area < 0) { area = 0; foreach (var b in Mascara) if (b) area++; }
                return area;
            }
        }
    }

    public static class GeometriaFiguras
    {
        public const int Resolucion = 32;
        public const float MedioGrosorLinea = 0.04f;   // en unidades de tarjeta (0..1)

        static Vector2 P(float x, float y) => new Vector2(x, y);

        /// <summary>Piezas rellenas (niveles 1 y 2).</summary>
        public static readonly DefinicionPieza[] Rellenas =
        {
            // Triángulos que llegan al centro (se pueden juntar de distintos colores sin encimarse)
            new DefinicionPieza("centroSup", false, P(0, 1), P(1, 1), P(0.5f, 0.5f)),
            new DefinicionPieza("centroInf", false, P(0, 0), P(0.5f, 0.5f), P(1, 0)),
            new DefinicionPieza("centroIzq", false, P(0, 0), P(0, 1), P(0.5f, 0.5f)),
            new DefinicionPieza("centroDer", false, P(1, 0), P(0.5f, 0.5f), P(1, 1)),
            // Cuartos (cuadritos en las esquinas)
            new DefinicionPieza("cuartoInfIzq", false, P(0, 0), P(0, 0.5f), P(0.5f, 0.5f), P(0.5f, 0)),
            new DefinicionPieza("cuartoInfDer", false, P(0.5f, 0), P(0.5f, 0.5f), P(1, 0.5f), P(1, 0)),
            new DefinicionPieza("cuartoSupIzq", false, P(0, 0.5f), P(0, 1), P(0.5f, 1), P(0.5f, 0.5f)),
            new DefinicionPieza("cuartoSupDer", false, P(0.5f, 0.5f), P(0.5f, 1), P(1, 1), P(1, 0.5f)),
            // Figuras grandes
            new DefinicionPieza("triArriba", false, P(0, 0), P(0.5f, 1), P(1, 0)),
            new DefinicionPieza("triAbajo", false, P(0, 1), P(1, 1), P(0.5f, 0)),
            new DefinicionPieza("triDerecha", false, P(0, 0), P(0, 1), P(1, 0.5f)),
            new DefinicionPieza("triIzquierda", false, P(1, 0), P(0, 0.5f), P(1, 1)),
            new DefinicionPieza("esqInfIzq", false, P(0, 0), P(0, 1), P(1, 0)),
            new DefinicionPieza("esqInfDer", false, P(0, 0), P(1, 1), P(1, 0)),
            new DefinicionPieza("esqSupIzq", false, P(0, 0), P(0, 1), P(1, 1)),
            new DefinicionPieza("esqSupDer", false, P(1, 0), P(0, 1), P(1, 1)),
            new DefinicionPieza("mitadIzq", false, P(0, 0), P(0, 1), P(0.5f, 1), P(0.5f, 0)),
            new DefinicionPieza("mitadSup", false, P(0, 0.5f), P(0, 1), P(1, 1), P(1, 0.5f)),
            new DefinicionPieza("rombo", false, P(0.5f, 0), P(0, 0.5f), P(0.5f, 1), P(1, 0.5f)),
            new DefinicionPieza("cuadroCentro", false, P(0.3f, 0.3f), P(0.3f, 0.7f), P(0.7f, 0.7f), P(0.7f, 0.3f)),
            new DefinicionPieza("barraDiagonal", false, P(0.15f, 0), P(0.55f, 1), P(0.85f, 1), P(0.45f, 0)),
        };

        /// <summary>Piezas de línea (nivel 3, como los zigzag del dibujo).</summary>
        public static readonly DefinicionPieza[] Lineas =
        {
            new DefinicionPieza("zigSup", true, P(0, 0.9f), P(0.25f, 0.55f), P(0.5f, 0.9f), P(0.75f, 0.55f), P(1, 0.9f)),
            new DefinicionPieza("zigInf", true, P(0, 0.1f), P(0.25f, 0.45f), P(0.5f, 0.1f), P(0.75f, 0.45f), P(1, 0.1f)),
            new DefinicionPieza("W", true, P(0, 1), P(0.25f, 0), P(0.5f, 0.65f), P(0.75f, 0), P(1, 1)),
            new DefinicionPieza("M", true, P(0, 0), P(0.25f, 1), P(0.5f, 0.35f), P(0.75f, 1), P(1, 0)),
            new DefinicionPieza("V", true, P(0, 1), P(0.5f, 0), P(1, 1)),
            new DefinicionPieza("A", true, P(0, 0), P(0.5f, 1), P(1, 0)),
            new DefinicionPieza("diagonal1", true, P(0, 0), P(1, 1)),
            new DefinicionPieza("diagonal2", true, P(0, 1), P(1, 0)),
            new DefinicionPieza("horizontal", true, P(0, 0.5f), P(1, 0.5f)),
            new DefinicionPieza("vertical", true, P(0.5f, 0), P(0.5f, 1)),
            new DefinicionPieza("zigIzq", true, P(0.1f, 0), P(0.45f, 0.25f), P(0.1f, 0.5f), P(0.45f, 0.75f), P(0.1f, 1)),
            new DefinicionPieza("zigDer", true, P(0.9f, 0), P(0.55f, 0.25f), P(0.9f, 0.5f), P(0.55f, 0.75f), P(0.9f, 1)),
        };

        // ---------------- máscaras ----------------

        public static bool[] CalcularMascara(DefinicionPieza d)
        {
            var m = new bool[Resolucion * Resolucion];
            for (int y = 0; y < Resolucion; y++)
            {
                for (int x = 0; x < Resolucion; x++)
                {
                    var q = new Vector2((x + 0.5f) / Resolucion, (y + 0.5f) / Resolucion);
                    m[y * Resolucion + x] = d.linea ? CercaDeLinea(q, d.puntos) : DentroConvexo(q, d.puntos);
                }
            }
            return m;
        }

        static bool DentroConvexo(Vector2 q, Vector2[] poly)
        {
            int signo = 0;
            for (int i = 0; i < poly.Length; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
                float cruz = (b.x - a.x) * (q.y - a.y) - (b.y - a.y) * (q.x - a.x);
                int s = cruz > 0 ? 1 : (cruz < 0 ? -1 : 0);
                if (s == 0) continue;
                if (signo == 0) signo = s;
                else if (s != signo) return false;
            }
            return true;
        }

        static bool CercaDeLinea(Vector2 q, Vector2[] pts)
        {
            for (int i = 0; i < pts.Length - 1; i++)
                if (DistanciaSegmento(q, pts[i], pts[i + 1]) <= MedioGrosorLinea) return true;
            return false;
        }

        static float DistanciaSegmento(Vector2 q, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return Vector2.Distance(q, a + ab * t);
        }

        /// <summary>Cuántas celdas comparten dos piezas.</summary>
        public static int Traslape(DefinicionPieza a, DefinicionPieza b)
        {
            int n = 0;
            var ma = a.Mascara; var mb = b.Mascara;
            for (int i = 0; i < ma.Length; i++) if (ma[i] && mb[i]) n++;
            return n;
        }

        // ---------------- mallas ----------------

        /// <summary>
        /// Crea la malla de una pieza. 'extension' es el tamaño en metros del área de dibujo;
        /// la malla queda centrada y en el plano XY, mirando hacia -Z.
        /// </summary>
        public static Mesh CrearMalla(DefinicionPieza d, float extension)
        {
            var verts = new List<Vector3>();
            var tris = new List<int>();

            Vector3 Mapear(Vector2 p) => new Vector3((p.x - 0.5f) * extension, (p.y - 0.5f) * extension, 0f);

            if (!d.linea)
            {
                for (int i = 0; i < d.puntos.Length; i++) verts.Add(Mapear(d.puntos[i]));
                for (int i = 1; i < d.puntos.Length - 1; i++) { tris.Add(0); tris.Add(i); tris.Add(i + 1); }
            }
            else
            {
                float w = MedioGrosorLinea * extension;
                for (int i = 0; i < d.puntos.Length - 1; i++)
                {
                    Vector3 a = Mapear(d.puntos[i]), b = Mapear(d.puntos[i + 1]);
                    Vector3 dir = (b - a).normalized;
                    Vector3 perp = new Vector3(-dir.y, dir.x, 0f) * w;
                    int s = verts.Count;
                    verts.Add(a - perp); verts.Add(a + perp); verts.Add(b + perp); verts.Add(b - perp);
                    tris.Add(s); tris.Add(s + 1); tris.Add(s + 2);
                    tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
                }
                // Uniones redondeadas en cada vértice
                const int lados = 10;
                foreach (var p in d.puntos)
                {
                    Vector3 c = Mapear(p);
                    int centro = verts.Count;
                    verts.Add(c);
                    for (int k = 0; k < lados; k++)
                    {
                        float ang = k * Mathf.PI * 2f / lados;
                        verts.Add(c + new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f) * w);
                    }
                    for (int k = 0; k < lados; k++)
                    {
                        tris.Add(centro); tris.Add(centro + 1 + k); tris.Add(centro + 1 + (k + 1) % lados);
                    }
                }
            }

            var normales = new Vector3[verts.Count];
            for (int i = 0; i < normales.Length; i++) normales[i] = Vector3.back;

            var malla = new Mesh { name = d.id };
            malla.SetVertices(verts);
            malla.SetTriangles(tris, 0);
            malla.normals = normales;
            malla.RecalculateBounds();
            return malla;
        }
    }
}
