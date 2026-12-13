using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Karli.Figuras
{
    /// <summary>
    /// Pistola de juguete: se agarra con el grip y dispara con el gatillo.
    /// Tiene un láser de mira para que al niño se le haga fácil apuntar.
    /// Al soltarla regresa sola a su base.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class PistolaDiana : MonoBehaviour
    {
        public Transform boca;
        public LineRenderer laser;
        public float alcance = 15f;
        public Color colorMira = new Color(1f, 0.2f, 0.2f, 0.6f);
        public Color colorDisparo = new Color(1f, 1f, 0.3f, 1f);
        public float grosorMira = 0.004f;
        public float grosorDisparo = 0.015f;
        [Range(0f, 1f)] public float volumen = 0.5f;

        XRGrabInteractable grab;
        Vector3 posCasa;
        Quaternion rotCasa;
        Coroutine regreso, destello;
        AudioSource fuente;
        AudioClip sonidoDisparo;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            posCasa = transform.position;
            rotCasa = transform.rotation;

            grab.activated.AddListener(AlActivar);
            grab.selectEntered.AddListener(_ => { if (regreso != null) StopCoroutine(regreso); });
            grab.selectExited.AddListener(_ => regreso = StartCoroutine(Regresar()));

            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            fuente.spatialBlend = 0.5f;
            sonidoDisparo = UtilFiguras.CrearTonos("pium", new[] { 1400f }, 0.12f, barrido: true);

            if (laser != null)
            {
                laser.positionCount = 2;
                laser.useWorldSpace = true;
                PonerLaser(colorMira, grosorMira);
                laser.enabled = false;
            }
        }

        void AlActivar(ActivateEventArgs args)
        {
            Disparar();
            if (args.interactorObject is XRBaseInputInteractor control)
                control.SendHapticImpulse(0.5f, 0.08f);
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            // Para probar en PC: F dispara mientras tienes la pistola agarrada
            if (grab.isSelected && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
                Disparar();
#endif
            if (laser == null || boca == null) return;
            laser.enabled = grab.isSelected;
            if (!laser.enabled) return;

            Vector3 fin = boca.position + boca.forward * alcance;
            if (Physics.Raycast(boca.position, boca.forward, out var hit, alcance, ~0, QueryTriggerInteraction.Ignore))
                fin = hit.point;
            laser.SetPosition(0, boca.position);
            laser.SetPosition(1, fin);
        }

        public void Disparar()
        {
            if (boca == null) return;
            if (fuente != null) fuente.PlayOneShot(sonidoDisparo, volumen);
            if (destello != null) StopCoroutine(destello);
            destello = StartCoroutine(Destello());

            if (Physics.Raycast(boca.position, boca.forward, out var hit, alcance, ~0, QueryTriggerInteraction.Ignore))
            {
                var objetivo = hit.collider.GetComponentInParent<IDisparable>();
                objetivo?.RecibirDisparo();
            }
        }

        IEnumerator Destello()
        {
            PonerLaser(colorDisparo, grosorDisparo);
            yield return new WaitForSeconds(0.08f);
            PonerLaser(colorMira, grosorMira);
        }

        void PonerLaser(Color c, float grosor)
        {
            if (laser == null) return;
            laser.startColor = c;
            laser.endColor = c;
            laser.startWidth = grosor;
            laser.endWidth = grosor;
            if (laser.material != null) UtilFiguras.PonerColor(laser.material, c);
        }

        IEnumerator Regresar()
        {
            yield return new WaitForSeconds(0.5f);
            Vector3 p0 = transform.position;
            Quaternion r0 = transform.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f)
            {
                transform.SetPositionAndRotation(Vector3.Lerp(p0, posCasa, t), Quaternion.Slerp(r0, rotCasa, t));
                yield return null;
            }
            transform.SetPositionAndRotation(posCasa, rotCasa);
            regreso = null;
        }
    }
}
