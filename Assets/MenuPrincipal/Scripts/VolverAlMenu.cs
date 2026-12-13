using Karli.Memorama;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Karli.MenuPrincipal
{
    /// <summary>
    /// Se agrega solo (en tiempo de ejecución) a cualquier escena que no sea el menú, siempre que
    /// la escena "Menu" esté en Build Settings. Así no hay que tocar las escenas de los juegos.
    /// </summary>
    public static class ArranqueMenu
    {
        public const string EscenaMenu = "Menu";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneLoaded += AlCargarEscena;
            Revisar(SceneManager.GetActiveScene());
        }

        static void AlCargarEscena(Scene escena, LoadSceneMode modo) => Revisar(escena);

        static void Revisar(Scene escena)
        {
            // Recalcular la luz ambiental: las escenas cargadas desde otra escena no traen
            // la iluminación generada y se ven oscuras/raras.
            if (Object.FindFirstObjectByType<ActualizarIluminacion>() == null)
            {
                var luz = new GameObject("ActualizarIluminacion");
                SceneManager.MoveGameObjectToScene(luz, escena);
                luz.AddComponent<ActualizarIluminacion>();
            }

            if (escena.name == EscenaMenu) return;
            if (!Application.CanStreamedLevelBeLoaded(EscenaMenu)) return;
            if (Object.FindFirstObjectByType<VolverAlMenu>() != null) return;
            var go = new GameObject("VolverAlMenu");
            SceneManager.MoveGameObjectToScene(go, escena);
            go.AddComponent<VolverAlMenu>();
        }
    }

    /// <summary>
    /// Regresa al menú principal:
    ///  - con un botón MENÚ que se coloca en la esquina de la mesa del juego,
    ///  - manteniendo apretado el botón de menú del control izquierdo (≡) 1.5 segundos,
    ///  - o con la tecla Retroceso (Backspace) en la PC.
    /// </summary>
    public class VolverAlMenu : MonoBehaviour
    {
        public float segundosMantener = 1.5f;
        public Color colorBoton = new Color(1f, 0.55f, 0.15f);

#if ENABLE_INPUT_SYSTEM
        InputAction botonMenuXR;
#endif
        float tiempoApretado;
        bool saliendo;

        void Start()
        {
            CrearBotonEnMesa();
        }

        void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            botonMenuXR = new InputAction("MenuXR", InputActionType.Button);
            botonMenuXR.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            botonMenuXR.Enable();
#endif
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            botonMenuXR?.Disable();
            botonMenuXR?.Dispose();
            botonMenuXR = null;
#endif
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame) { Volver(); return; }

            // Hay que mantenerlo apretado para que un niño no se salga por accidente
            if (botonMenuXR != null && botonMenuXR.IsPressed())
            {
                tiempoApretado += Time.deltaTime;
                if (tiempoApretado >= segundosMantener) Volver();
            }
            else tiempoApretado = 0f;
#endif
        }

        public void Volver()
        {
            if (saliendo) return;
            saliendo = true;
            SceneManager.LoadSceneAsync(ArranqueMenu.EscenaMenu);
        }

        void CrearBotonEnMesa()
        {
            var mesa = GameObject.Find("Mesa");
            if (mesa == null) return;   // escena sin mesa: solo funciona el botón del control

            var t = mesa.transform;
            var s = t.lossyScale;
            // Esquina izquierda-frontal de la mesa
            Vector3 pos = t.position + t.rotation * new Vector3(-s.x / 2f + 0.1f, s.y / 2f + 0.025f, -s.z / 2f + 0.07f);

            var go = new GameObject("BotonMenu");
            go.SetActive(false);   // configuramos todo antes de que corra Awake
            go.transform.SetPositionAndRotation(pos, t.rotation);

            var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cuerpo.name = "Cuerpo";
            cuerpo.transform.SetParent(go.transform, false);
            cuerpo.transform.localScale = new Vector3(0.15f, 0.05f, 0.09f);
            var rMesa = mesa.GetComponent<Renderer>();
            if (rMesa != null) cuerpo.GetComponent<Renderer>().sharedMaterial = rMesa.sharedMaterial;

            // El texto se crea ACTIVO (fuera del botón apagado) para que TextMeshPro cargue
            // sus valores por defecto ahora, y no después encima de los nuestros.
            var textoGO = new GameObject("Etiqueta");
            var tmp = textoGO.AddComponent<TextMeshPro>();
            ConfigurarEtiqueta(tmp, go.transform);

            go.AddComponent<XRSimpleInteractable>();
            var boton = go.AddComponent<BotonMemorama>();
            boton.etiqueta = tmp;
            boton.cuerpo = cuerpo.GetComponent<Renderer>();
            boton.colorActivo = colorBoton;

            go.SetActive(true);
            boton.Configurar("MENÚ", true);
            ConfigurarEtiqueta(tmp, go.transform);   // por si acaso, volver a aplicar

            boton.Presionado += Volver;
        }
        static void ConfigurarEtiqueta(TextMeshPro tmp, Transform boton)
        {
            var rt = tmp.rectTransform;
            rt.SetParent(boton, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(0.14f, 0.08f);
            rt.localPosition = new Vector3(0f, 0.0265f, 0f);
            rt.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rt.localScale = Vector3.one;

            tmp.enableAutoSizing = false;
            tmp.fontSize = 0.35f;              // ~3.5 cm de alto
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.text = "MENÚ";

            var r = tmp.GetComponent<MeshRenderer>();
            if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tmp.ForceMeshUpdate();
        }
    }
}
