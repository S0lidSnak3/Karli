using System;
using System.Collections;
using UnityEngine;

namespace Karli.Calculo
{
    /// <summary>
    /// Cubeta donde se avientan los peces. Detecta qué número cayó, da retroalimentación
    /// (color + sonido) y, opcionalmente, "jala" los peces que pasan cerca (ayuda magnética).
    /// Necesita un Collider con IsTrigger en este mismo objeto.
    /// </summary>
    public class CubetaRespuesta : MonoBehaviour
    {
        [Tooltip("Centro de la boca de la cubeta.")]
        public Transform boca;
        [Tooltip("Paredes y fondo; cambian de color al acertar o fallar.")]
        public Renderer[] partes;
        public Color colorNormal = new Color(0.2f, 0.55f, 0.95f);
        public Color colorBien = new Color(0.15f, 0.9f, 0.35f);
        public Color colorMal = new Color(1f, 0.35f, 0.3f);

        [Header("Ayuda magnética")]
        public bool ayudaMagnetica = true;
        [Tooltip("Qué tan lejos (horizontal) de la boca empieza a jalar.")]
        public float radioMagnetico = 0.45f;
        public float fuerzaMagnetica = 6f;

        [Header("Sonido")]
        [Range(0f, 1f)] public float volumen = 0.5f;

        [HideInInspector] public PezNumero[] peces;

        public event Action<PezNumero> PezRecibido;

        Material material;
        AudioSource fuente;
        AudioClip sonidoBien, sonidoMal;

        void Awake()
        {
            if (partes != null && partes.Length > 0 && partes[0] != null)
            {
                material = new Material(partes[0].sharedMaterial);
                foreach (var r in partes) if (r != null) r.sharedMaterial = material;
            }
            PonerColor(colorNormal);

            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0.6f;
            sonidoBien = CrearTonos("bien", new[] { 660f, 880f, 1320f }, 0.11f);
            sonidoMal = CrearTonos("mal", new[] { 330f, 262f }, 0.16f);
        }

        void OnTriggerStay(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (rb == null) return;
            var pez = rb.GetComponent<PezNumero>();
            if (pez == null || pez.Procesado || pez.Grab.isSelected) return;
            pez.Procesado = true;
            PezRecibido?.Invoke(pez);
        }

        void FixedUpdate()
        {
            if (!ayudaMagnetica || peces == null || boca == null) return;
            Vector3 centro = boca.position;
            foreach (var pez in peces)
            {
                if (pez == null || !pez.isActiveAndEnabled || pez.Procesado || pez.Grab.isSelected) continue;
                var rb = pez.Rb;
                if (rb.isKinematic) continue;

                Vector3 pos = rb.position;
                if (pos.y < centro.y - 0.05f || pos.y > centro.y + 0.8f) continue;
                Vector3 dh = centro - pos; dh.y = 0f;
                if (dh.magnitude > radioMagnetico) continue;
                // Solo si el pez va en vuelo (no si está quieto sobre la mesa)
                if (rb.linearVelocity.sqrMagnitude < 0.05f) continue;

                Vector3 v = rb.linearVelocity;
                Vector3 vh = new Vector3(v.x, 0f, v.z);
                vh = Vector3.Lerp(vh, dh * 4f, fuerzaMagnetica * Time.fixedDeltaTime);
                rb.linearVelocity = new Vector3(vh.x, v.y, vh.z);
            }
        }

        public void Destello(bool bien)
        {
            StopAllCoroutines();
            StartCoroutine(RutinaDestello(bien ? colorBien : colorMal));
            if (fuente != null) fuente.PlayOneShot(bien ? sonidoBien : sonidoMal, volumen);
        }

        IEnumerator RutinaDestello(Color c)
        {
            PonerColor(c);
            yield return new WaitForSeconds(0.8f);
            PonerColor(colorNormal);
        }

        void PonerColor(Color c)
        {
            if (material == null) return;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", c);
            if (material.HasProperty("_Color")) material.SetColor("_Color", c);
        }

        /// <summary>Genera un sonido sencillo (tonos seguidos) sin necesitar archivos de audio.</summary>
        static AudioClip CrearTonos(string nombre, float[] frecuencias, float duracionTono)
        {
            const int rate = 44100;
            int porTono = Mathf.RoundToInt(rate * duracionTono);
            var datos = new float[porTono * frecuencias.Length];
            for (int t = 0; t < frecuencias.Length; t++)
            {
                for (int i = 0; i < porTono; i++)
                {
                    float tiempo = (float)i / rate;
                    float env = Mathf.Min(1f, i / (rate * 0.005f)) * (1f - (float)i / porTono);
                    datos[t * porTono + i] = Mathf.Sin(2f * Mathf.PI * frecuencias[t] * tiempo) * env * 0.6f;
                }
            }
            var clip = AudioClip.Create(nombre, datos.Length, 1, rate, false);
            clip.SetData(datos, 0);
            return clip;
        }
    }
}
