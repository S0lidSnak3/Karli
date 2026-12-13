using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Karli.MenuPrincipal
{
    /// <summary>
    /// Menú principal: muestra los juegos y carga el que el niño elija.
    /// </summary>
    public class MenuManager : MonoBehaviour
    {
        public OpcionMenu[] opciones;
        public TextMeshPro textoEstado;

        bool cargando;

        void Start()
        {
            foreach (var o in opciones) o.Elegida += Cargar;
            Texto("Apunta a un juego y aprieta el botón de agarre");
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            // Para probar en PC: teclado numérico 1, 2, 3 = elegir juego
            var kb = Keyboard.current;
            if (kb == null) return;
            Key[] teclas = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5 };
            for (int i = 0; i < teclas.Length && i < opciones.Length; i++)
                if (kb[teclas[i]].wasPressedThisFrame) opciones[i].Elegir();
#endif
        }

        void Cargar(OpcionMenu opcion)
        {
            if (cargando) return;
            if (string.IsNullOrEmpty(opcion.escena) || !Application.CanStreamedLevelBeLoaded(opcion.escena))
            {
                Texto($"No encontré la escena '{opcion.escena}'.\nRevisa que esté en Build Settings.");
                Debug.LogWarning($"[Menú] La escena '{opcion.escena}' no está en Build Settings.");
                return;
            }
            StartCoroutine(RutinaCargar(opcion));
        }

        IEnumerator RutinaCargar(OpcionMenu opcion)
        {
            cargando = true;
            foreach (var o in opciones) o.Activa = false;
            Texto($"¡Vamos a jugar {opcion.titulo}!");
            yield return new WaitForSeconds(0.6f);
            yield return SceneManager.LoadSceneAsync(opcion.escena);
        }

        void Texto(string s)
        {
            if (textoEstado != null) textoEstado.text = s;
        }
    }
}
