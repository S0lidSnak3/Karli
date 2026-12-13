using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Karli.Memorama
{
    /// <summary>
    /// Uno de los 16 hoyos del tablero. Usa un XRSocketInteractor para recibir los tubos.
    /// </summary>
    [RequireComponent(typeof(XRSocketInteractor))]
    public class HoyoMemorama : MonoBehaviour
    {
        public int indice;
        [Tooltip("Disco que se ve en el tablero; cambia de color para dar retroalimentación.")]
        public Renderer indicador;
        public Color colorNormal = new Color(0.12f, 0.12f, 0.15f);

        /// <summary>Se dispara cuando un tubo entra o sale del hoyo.</summary>
        public event Action<HoyoMemorama> Cambio;

        XRSocketInteractor socket;
        Material materialIndicador;

        public XRSocketInteractor Socket
        {
            get
            {
                if (socket == null) socket = GetComponent<XRSocketInteractor>();
                return socket;
            }
        }

        /// <summary>Punto donde queda el centro del tubo al estar en el hoyo.</summary>
        public Vector3 PuntoTubo => Socket.attachTransform != null ? Socket.attachTransform.position : transform.position;

        /// <summary>El tubo que está actualmente en el hoyo (o null).</summary>
        public TuboMemorama Tubo
        {
            get
            {
                if (!Socket.hasSelection) return null;
                var interactable = Socket.interactablesSelected[0];
                return interactable != null ? interactable.transform.GetComponent<TuboMemorama>() : null;
            }
        }

        void Awake()
        {
            Socket.selectEntered.AddListener(_ => Cambio?.Invoke(this));
            Socket.selectExited.AddListener(_ => Cambio?.Invoke(this));
            if (indicador != null) materialIndicador = indicador.material; // instancia propia
            PonerColor(colorNormal);
        }

        public void ActivarSocket(bool activo)
        {
            Socket.socketActive = activo;
        }

        /// <summary>Saca el tubo que esté en el hoyo (si hay) y apaga el socket.</summary>
        public void Liberar()
        {
            if (Socket.hasSelection && Socket.interactionManager != null)
            {
                var interactable = Socket.interactablesSelected[0];
                Socket.interactionManager.SelectExit(Socket, interactable);
            }
            ActivarSocket(false);
        }

        public void PonerColor(Color c)
        {
            if (materialIndicador == null) return;
            if (materialIndicador.HasProperty("_BaseColor")) materialIndicador.SetColor("_BaseColor", c);
            if (materialIndicador.HasProperty("_Color")) materialIndicador.SetColor("_Color", c);
        }

        public void ColorNormal() => PonerColor(colorNormal);
    }
}
