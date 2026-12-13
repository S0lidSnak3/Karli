using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Karli.MenuPrincipal
{
    /// <summary>
    /// Una estación del menú (un juego). Se elige apuntando con el control y apretando el grip.
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class OpcionMenu : MonoBehaviour
    {
        [Tooltip("Nombre exacto de la escena a cargar (debe estar en Build Settings).")]
        public string escena;
        public string titulo;
        public Transform icono;
        public Renderer pedestal;
        public Color colorPedestal = new Color(0.5f, 0.4f, 0.9f);

        public event Action<OpcionMenu> Elegida;

        public bool Activa { get; set; } = true;

        XRSimpleInteractable interactable;
        Material material;
        Vector3 escalaIcono = Vector3.one;

        void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(_ => Elegir());
            interactable.hoverEntered.AddListener(_ => Resaltar(true));
            interactable.hoverExited.AddListener(_ => Resaltar(false));
            if (icono != null) escalaIcono = icono.localScale;
            if (pedestal != null) material = pedestal.material;
            Resaltar(false);
        }

        public void Elegir()
        {
            if (!Activa) return;
            Elegida?.Invoke(this);
        }

        void Resaltar(bool si)
        {
            if (icono != null) icono.localScale = escalaIcono * (si ? 1.25f : 1f);
            if (material == null) return;
            var c = si ? Color.Lerp(colorPedestal, Color.white, 0.35f) : colorPedestal;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", c);
            if (material.HasProperty("_Color")) material.SetColor("_Color", c);
        }
    }
}
