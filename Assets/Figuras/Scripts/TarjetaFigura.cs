using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Karli.Figuras
{
    /// <summary>
    /// Tarjeta cuadrada que muestra una o varias piezas. Las candidatas se pueden seleccionar disparándoles.
    /// </summary>
    public class TarjetaFigura : MonoBehaviour, IDisparable
    {
        [Tooltip("Tamaño del lado de la tarjeta en metros.")]
        public float tamano = 0.3f;
        public Transform contenedorDibujo;
        public Renderer[] marco;
        public bool esCandidata = true;

        [Header("Movimiento (flotar)")]
        public float amplitudFlotar = 0.025f;
        public float velocidadFlotar = 1.2f;

        public Color colorMarcoNormal = new Color(0.2f, 0.22f, 0.3f);
        public Color colorSeleccion = new Color(1f, 0.85f, 0.1f);

        public event Action<TarjetaFigura> Disparada;

        public bool Seleccionada { get; private set; }
        public bool EsCorrecta { get; set; }
        public bool AceptaDisparos { get; set; }

        Material materialMarco;
        readonly List<GameObject> dibujos = new List<GameObject>();
        readonly List<Mesh> mallas = new List<Mesh>();
        Vector3 posicionBase;
        float fase;

        void Awake()
        {
            if (marco != null && marco.Length > 0 && marco[0] != null)
            {
                materialMarco = new Material(marco[0].sharedMaterial);
                foreach (var r in marco) if (r != null) r.sharedMaterial = materialMarco;
            }
            ColorMarco(colorMarcoNormal);
            posicionBase = transform.position;
            fase = UnityEngine.Random.value * 10f;
        }

        void Update()
        {
            if (!esCandidata || amplitudFlotar <= 0f) return;
            float y = Mathf.Sin((Time.time + fase) * velocidadFlotar) * amplitudFlotar;
            transform.position = posicionBase + Vector3.up * y;
        }

        /// <summary>Dibuja las piezas indicadas en la tarjeta.</summary>
        public void Dibujar(IList<DefinicionPieza> piezas, IList<Material> materiales)
        {
            Limpiar();
            float extension = tamano * 0.8f;
            for (int i = 0; i < piezas.Count; i++)
            {
                var go = new GameObject(piezas[i].id);
                go.transform.SetParent(contenedorDibujo, false);
                // cada pieza un poquito más al frente para que no parpadeen al encimarse
                go.transform.localPosition = new Vector3(0f, 0f, -0.0006f * i);
                var malla = GeometriaFiguras.CrearMalla(piezas[i], extension);
                go.AddComponent<MeshFilter>().sharedMesh = malla;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = materiales[i];
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dibujos.Add(go);
                mallas.Add(malla);
            }
        }

        public void Limpiar()
        {
            foreach (var go in dibujos) if (go != null) Destroy(go);
            foreach (var m in mallas) if (m != null) Destroy(m);
            dibujos.Clear();
            mallas.Clear();
        }

        public void RecibirDisparo()
        {
            if (!AceptaDisparos) return;
            Seleccionada = !Seleccionada;
            ColorMarco(Seleccionada ? colorSeleccion : colorMarcoNormal);
            transform.localScale = Vector3.one * (Seleccionada ? 1.08f : 1f);
            Disparada?.Invoke(this);
        }

        public void Reiniciar()
        {
            Seleccionada = false;
            EsCorrecta = false;
            transform.localScale = Vector3.one;
            ColorMarco(colorMarcoNormal);
        }

        public void ColorMarco(Color c) => UtilFiguras.PonerColor(materialMarco, c);

        void OnDestroy() => Limpiar();
    }
}
