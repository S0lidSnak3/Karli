using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Karli.Figuras
{
    /// <summary>Botón en forma de diana: se activa disparándole.</summary>
    public class BotonDiana : MonoBehaviour, IDisparable
    {
        public TextMeshPro etiqueta;
        public Renderer fondo;
        public event Action Disparado;
        float ultimo = -10f;

        public void Configurar(string texto, bool visible)
        {
            if (etiqueta != null) etiqueta.text = texto;
            gameObject.SetActive(visible);
        }

        public void RecibirDisparo()
        {
            if (!isActiveAndEnabled || Time.time - ultimo < 0.4f) return;
            ultimo = Time.time;
            Disparado?.Invoke();
        }
    }
}
