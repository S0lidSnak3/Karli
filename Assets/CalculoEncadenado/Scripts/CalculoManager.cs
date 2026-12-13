using System.Collections;
using System.Collections.Generic;
using Karli.Memorama;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Karli.Calculo
{
    /// <summary>
    /// Mini juego 2: Cálculo encadenado.
    /// Empieza en 3 y alterna sumas y restas (ej. +2, -1) hasta llegar a 10.
    /// El niño responde aventando a la cubeta el pez con el número correcto.
    ///
    /// Niveles:
    ///  1 = se ve la operación completa ("5 + 2 = ?") y el camino recorrido.
    ///  2 = solo se ve "+ 2 = ?": el niño debe recordar en qué número va.
    ///  3 = como el 2, pero los números de las sumas y restas cambian en cada paso.
    /// </summary>
    public class CalculoManager : MonoBehaviour
    {
        public enum Estado { Inicio, Jugando, Fin }

        [Header("Reglas")]
        public int inicio = 3;
        public int meta = 10;
        [Range(1, 3)] public int nivel = 1;

        [Tooltip("Niveles 1 y 2: elegir al azar entre (+2,-1), (+3,-1) y (+3,-2) en cada partida.")]
        public bool operacionesAlAzar = true;
        [Tooltip("Si 'operacionesAlAzar' está apagado, se usan estos valores.")]
        public int suma = 2;
        public int resta = 1;

        [Tooltip("Revolver los peces después de cada respuesta correcta (más difícil). Si no, solo al inicio.")]
        public bool revolverCadaPaso = false;
        public float segundosRetroalimentacion = 1.2f;

        [Header("Referencias (las llena el generador de escena)")]
        public PezNumero[] peces;
        public Transform[] lugares;
        public CubetaRespuesta cubeta;
        public BotonMemorama botonPrincipal;
        public BotonMemorama botonNivel;
        public TextMeshPro textoOperacion;
        public TextMeshPro textoCamino;
        public TextMeshPro textoInfo;
        [Tooltip("Ancla (borde izquierdo) de la barra de progreso; el relleno es su hijo.")]
        public Transform barraRelleno;
        public float anchoBarra = 1f;

        struct Paso
        {
            public int desde;
            public int operando;
            public bool esSuma;
            public int resultado;
        }

        public Estado EstadoActual { get; private set; } = Estado.Inicio;

        readonly List<Paso> pasos = new List<Paso>();
        readonly List<int> recorrido = new List<int>();
        int indice, aciertos, errores, partidas;
        float tiempoInicio;
        bool bloqueado;

        static readonly Vector2Int[] ParesOperaciones = { new Vector2Int(2, 1), new Vector2Int(3, 1), new Vector2Int(3, 2) };

        void Start()
        {
            if (cubeta != null)
            {
                cubeta.peces = peces;
                cubeta.PezRecibido += AlRecibirPez;
            }
            if (botonPrincipal != null) botonPrincipal.Presionado += AlPresionarPrincipal;
            if (botonNivel != null) botonNivel.Presionado += AlPresionarNivel;

            for (int i = 0; i < peces.Length; i++) peces[i].AsignarCasa(lugares[i]);
            MostrarInicio();
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            // Atajos para probar en la PC (no chocan con el XR Device Simulator):
            // Enter = COMENZAR, P = cambiar nivel, teclado numérico 1-9 = pez, 0 = pez 10
            var kb = Keyboard.current;
            if (kb == null) return;
            if ((kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && botonPrincipal != null) botonPrincipal.Presionar();
            if (kb.pKey.wasPressedThisFrame && botonNivel != null) botonNivel.Presionar();
            Key[] teclas = { Key.Numpad0, Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4,
                             Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
            for (int d = 0; d < teclas.Length; d++)
            {
                if (!kb[teclas[d]].wasPressedThisFrame) continue;
                int n = d == 0 ? 10 : d; // la tecla 0 = pez 10
                var pez = System.Array.Find(peces, p => p.numero == n);
                if (pez != null && !pez.Procesado) { pez.Procesado = true; AlRecibirPez(pez); }
            }
#endif
        }

        // ---------------- Pantallas ----------------

        void MostrarInicio()
        {
            EstadoActual = Estado.Inicio;
            Revolver();
            Texto(textoOperacion, $"Cálculo encadenado\n<size=70%>Nivel {nivel}</size>");
            Texto(textoCamino, DescripcionNivel());
            Texto(textoInfo, "Elige el nivel y presiona COMENZAR");
            ActualizarBarra(0f);
            botonPrincipal.Configurar("COMENZAR", true);
            botonNivel.Configurar($"NIVEL {nivel}", true);
        }

        string DescripcionNivel()
        {
            switch (nivel)
            {
                case 1: return "Verás toda la operación";
                case 2: return "Recuerda en qué número vas";
                default: return "Los números cambian, ¡pon atención!";
            }
        }

        void AlPresionarNivel()
        {
            if (EstadoActual == Estado.Jugando) return;
            nivel = nivel % 3 + 1;
            if (EstadoActual == Estado.Inicio) MostrarInicio();
            else botonNivel.Configurar($"NIVEL {nivel}", true);
        }

        void AlPresionarPrincipal()
        {
            if (EstadoActual != Estado.Jugando) Comenzar();
        }

        void Comenzar()
        {
            GenerarCadena();
            recorrido.Clear();
            recorrido.Add(inicio);
            indice = 0; aciertos = 0; errores = 0;
            bloqueado = false;
            tiempoInicio = Time.time;
            EstadoActual = Estado.Jugando;
            Revolver();
            botonPrincipal.Configurar("...", false);
            botonNivel.Configurar($"NIVEL {nivel}", false);
            MostrarPaso();
        }

        void MostrarPaso()
        {
            var p = pasos[indice];
            string signo = p.esSuma ? "+" : "-";

            if (nivel == 1)
            {
                Texto(textoOperacion, $"{p.desde} {signo} {p.operando} = ?");
                Texto(textoCamino, string.Join("  >  ", recorrido));
            }
            else
            {
                Texto(textoOperacion, indice == 0
                    ? $"<size=60%>Empezamos en {inicio}</size>\n{signo} {p.operando} = ?"
                    : $"{signo} {p.operando} = ?");
                Texto(textoCamino, "Recuerda en qué número vas");
            }
            Texto(textoInfo, $"Paso {indice + 1} de {pasos.Count}    Aciertos: {aciertos}   Errores: {errores}");
            ActualizarBarra((float)indice / pasos.Count);
        }

        // ---------------- Respuestas ----------------

        void AlRecibirPez(PezNumero pez)
        {
            StartCoroutine(RegresarPez(pez));
            if (EstadoActual != Estado.Jugando || bloqueado) return;

            var p = pasos[indice];
            bool bien = pez.numero == p.resultado;
            cubeta.Destello(bien);

            if (bien)
            {
                aciertos++;
                recorrido.Add(p.resultado);
                indice++;
                StartCoroutine(RutinaAcierto(p.resultado));
            }
            else
            {
                errores++;
                StartCoroutine(RutinaError());
            }
        }

        IEnumerator RutinaAcierto(int resultado)
        {
            bloqueado = true;
            Texto(textoOperacion, $"¡Muy bien!\n<size=140%>{resultado}</size>");
            ActualizarBarra((float)indice / pasos.Count);
            yield return new WaitForSeconds(segundosRetroalimentacion);
            bloqueado = false;

            if (indice >= pasos.Count) { Terminar(); yield break; }
            if (revolverCadaPaso) Revolver();
            MostrarPaso();
        }

        IEnumerator RutinaError()
        {
            bloqueado = true;
            Texto(textoInfo, "¡Casi! Intenta otra vez");
            yield return new WaitForSeconds(0.6f);
            bloqueado = false;
            MostrarPaso();
        }

        IEnumerator RegresarPez(PezNumero pez)
        {
            pez.Procesado = true;
            pez.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.4f);
            pez.gameObject.SetActive(true);
            pez.IrACasa();
        }

        void Terminar()
        {
            EstadoActual = Estado.Fin;
            partidas++;
            float segundos = Time.time - tiempoInicio;
            Texto(textoOperacion, $"¡Llegaste al {meta}!");
            Texto(textoCamino, nivel == 1 ? string.Join("  >  ", recorrido) : "¡Excelente memoria!");
            Texto(textoInfo, $"Aciertos: {aciertos}   Errores: {errores}   Tiempo: {segundos:0} s");
            ActualizarBarra(1f);
            botonPrincipal.Configurar("OTRA VEZ", true);
            botonNivel.Configurar($"NIVEL {nivel}", true);
            Debug.Log($"[Cálculo] Partida {partidas}: nivel={nivel} pasos={pasos.Count} aciertos={aciertos} errores={errores} tiempo={segundos:0.0}s");
        }

        // ---------------- Generación de la cadena ----------------

        void GenerarCadena()
        {
            pasos.Clear();
            int s = suma, r = resta;
            if (nivel < 3 && operacionesAlAzar)
            {
                var par = ParesOperaciones[Random.Range(0, ParesOperaciones.Length)];
                s = par.x; r = par.y;
            }
            s = Mathf.Max(1, s);
            r = Mathf.Clamp(r, 0, s - 1); // la resta siempre menor que la suma: así siempre avanza

            int c = inicio;
            bool tocaSuma = true;
            int ultimaSuma = s;
            int guardia = 0;

            while (c < meta && guardia++ < 200)
            {
                if (tocaSuma)
                {
                    int a = nivel == 3 ? Random.Range(2, 4) : s;   // nivel 3: +2 o +3
                    a = Mathf.Min(a, meta - c);                     // nunca pasarse de la meta
                    pasos.Add(new Paso { desde = c, operando = a, esSuma = true, resultado = c + a });
                    c += a;
                    ultimaSuma = a;
                }
                else
                {
                    int b = nivel == 3 ? Random.Range(1, Mathf.Max(2, ultimaSuma)) : r;
                    b = Mathf.Min(b, ultimaSuma - 1);
                    if (b >= 1 && c - b >= 1)
                    {
                        pasos.Add(new Paso { desde = c, operando = b, esSuma = false, resultado = c - b });
                        c -= b;
                    }
                }
                tocaSuma = !tocaSuma;
            }
        }

        // ---------------- Utilidades ----------------

        void Revolver()
        {
            var orden = new List<int>();
            for (int i = 0; i < lugares.Length; i++) orden.Add(i);
            for (int i = 0; i < orden.Count; i++)
            {
                int j = Random.Range(i, orden.Count);
                (orden[i], orden[j]) = (orden[j], orden[i]);
            }
            for (int i = 0; i < peces.Length && i < orden.Count; i++)
            {
                var pez = peces[i];
                var lugar = lugares[orden[i]];
                if (pez.Grab.isSelected || !pez.gameObject.activeSelf) pez.AsignarCasa(lugar);
                else pez.IrACasa(lugar);
            }
        }

        void ActualizarBarra(float p)
        {
            if (barraRelleno == null) return;
            p = Mathf.Clamp01(p);
            float w = Mathf.Max(0.001f, anchoBarra * p);
            var s = barraRelleno.localScale;
            barraRelleno.localScale = new Vector3(w, s.y, s.z);
            barraRelleno.localPosition = new Vector3(w / 2f, 0f, 0f);
        }

        static void Texto(TextMeshPro tmp, string s)
        {
            if (tmp != null) tmp.text = s;
        }
    }
}
