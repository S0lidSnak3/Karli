using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Karli.Memorama
{
    /// <summary>
    /// Tubo de color que el niño agarra con los controles y coloca en los hoyos.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class TuboMemorama : MonoBehaviour
    {
        public Renderer cuerpo;

        [Tooltip("Si el tubo cae por debajo de esta altura (al piso), regresa solo a la bandeja.")]
        public float alturaMinima = 0.3f;
        public float segundosAntesDeRegresar = 1f;

        public int ColorIndice { get; private set; } = -1;

        XRGrabInteractable grab;
        Rigidbody rb;
        Material material;
        Transform casa;
        float tiempoFuera;

        public XRGrabInteractable Grab => grab != null ? grab : (grab = GetComponent<XRGrabInteractable>());
        Rigidbody Rb => rb != null ? rb : (rb = GetComponent<Rigidbody>());

        void Awake()
        {
            if (cuerpo == null) cuerpo = GetComponentInChildren<Renderer>();
            if (cuerpo != null) material = cuerpo.material; // instancia propia
        }

        public void PonerColor(int indice, Color c)
        {
            ColorIndice = indice;
            if (material == null && cuerpo != null) material = cuerpo.material;
            if (material == null) return;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", c);
            if (material.HasProperty("_Color")) material.SetColor("_Color", c);
        }

        /// <summary>Deja el tubo fijo en una posición y sin poder agarrarlo (fase de memorizar).</summary>
        public void Congelar(Vector3 posicion)
        {
            Grab.enabled = false;
            Rb.isKinematic = true;
            transform.SetPositionAndRotation(posicion, Quaternion.identity);
        }

        /// <summary>Manda el tubo a su lugar en la bandeja.</summary>
        public void IrACasa(Transform lugar, bool agarrable)
        {
            if (lugar != null) casa = lugar;
            Grab.enabled = false;
            Rb.isKinematic = true;
            if (casa != null) transform.SetPositionAndRotation(casa.position, casa.rotation);
            Physics.SyncTransforms();

            if (agarrable)
            {
                Rb.isKinematic = false;
                Rb.linearVelocity = Vector3.zero;
                Rb.angularVelocity = Vector3.zero;
                Grab.enabled = true;
            }
            tiempoFuera = 0f;
        }

        void Update()
        {
            if (!Grab.enabled || Grab.isSelected || casa == null) { tiempoFuera = 0f; return; }

            bool perdido = transform.position.y < alturaMinima ||
                           Vector3.Distance(transform.position, casa.position) > 3f;
            if (perdido)
            {
                tiempoFuera += Time.deltaTime;
                if (tiempoFuera >= segundosAntesDeRegresar) IrACasa(null, true);
            }
            else tiempoFuera = 0f;
        }
    }
}
