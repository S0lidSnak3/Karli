using System;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Karli.Memorama
{
    /// <summary>
    /// Botón 3D: se presiona apuntando con el rayo (o tocándolo) y apretando el botón de agarre (grip).
    /// </summary>
    [RequireComponent(typeof(XRSimpleInteractable))]
    public class BotonMemorama : MonoBehaviour
    {
        public TextMeshPro etiqueta;
        public Renderer cuerpo;
        public Color colorActivo = new Color(0.15f, 0.6f, 1f);
        public Color colorInactivo = new Color(0.45f, 0.45f, 0.5f);

        public event Action Presionado;

        XRSimpleInteractable interactable;
        Material material;
        Vector3 escalaBase;
        bool activo = true;
        float ultimoClick = -10f;

        void Awake()
        {
            escalaBase = transform.localScale;
            interactable = GetComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(_ => Presionar());
            interactable.hoverEntered.AddListener(_ => { if (activo) transform.localScale = escalaBase * 1.1f; });
            interactable.hoverExited.AddListener(_ => transform.localScale = escalaBase);
            if (cuerpo != null) material = cuerpo.material;
            AplicarColor();
        }

        public void Configurar(string texto, bool estaActivo)
        {
            if (etiqueta != null) etiqueta.text = texto;
            activo = estaActivo;
            if (!activo) transform.localScale = escalaBase;
            AplicarColor();
        }

        public void Presionar()
        {
            if (!activo || Time.time - ultimoClick < 0.5f) return;
            ultimoClick = Time.time;
            Presionado?.Invoke();
        }

        void AplicarColor()
        {
            if (material == null) return;
            var c = activo ? colorActivo : colorInactivo;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", c);
            if (material.HasProperty("_Color")) material.SetColor("_Color", c);
        }
    }
}
