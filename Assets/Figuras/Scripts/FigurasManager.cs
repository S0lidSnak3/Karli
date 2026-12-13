using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Karli.Figuras
{
    /// <summary>
    /// Mini juego 3: Figuras que forman el resultado.
    /// Arriba se muestra una figura hecha con varias piezas encimadas. Abajo flotan tarjetas con piezas sueltas.
    /// El niño dispara a las piezas que, juntas, forman el resultado. Cuentan la forma Y el color.
    ///
    /// Niveles:
    ///  1 = piezas rellenas, 2 piezas correctas del mismo color, 4 tarjetas.
    ///  2 = piezas rellenas, 2 o 3 correctas de distintos colores, 6 tarjetas.
    ///  3 = líneas (zigzag, V, diagonales…), 2 o 3 correctas, 6 tarjetas.
    /// </summary>
    public class FigurasManager : MonoBehaviour
    {
        public enum Estado { Inicio, Jugando, Revisando, Fin }

        struct Pieza
        {
            public DefinicionPieza def;
            public int color;
            public string Clave => def.id + "#" + color;
        }

        [Header("Reglas")]
        [Range(1, 3)] public int nivel = 1;
        public int rondasPorPartida = 5;
        public float segundosResultado = 2.5f;

        [Header("Colores (deben coincidir con 'materialesColores')")]
        public string[] nombresColores = { "verde", "rosa", "azul", "naranja", "morado" };
        public Material[] materialesColores;

        [Header("Colores del marco")]
        public Color colorCorrecto = new Color(0.1f, 0.9f, 0.3f);
        public Color colorIncorrecto = new Color(0.95f, 0.15f, 0.15f);
        public Color colorFalto = new Color(0.2f, 0.6f, 1f);

        [Header("Referencias (las llena el generador de escena)")]
        public TarjetaFigura tarjetaResultado;
        public TarjetaFigura[] tarjetas;   // 6 lugares
        public BotonDiana botonComenzar;
        public BotonDiana botonNivel;
        public TextMeshPro textoInstruccion;
        public TextMeshPro textoInfo;

        public Estado EstadoActual { get; private set; } = Estado.Inicio;

        readonly List<Pieza> correctas = new List<Pieza>();
        readonly List<TarjetaFigura> enUso = new List<TarjetaFigura>();
        int ronda, perfectas, partidas;
        float inicioPartida;
        AudioSource fuente;
        AudioClip sonidoBien, sonidoMal, sonidoSeleccion;

        void Start()
        {
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            sonidoBien = UtilFiguras.CrearTonos("bien", new[] { 660f, 880f, 1320f }, 0.11f);
            sonidoMal = UtilFiguras.CrearTonos("mal", new[] { 330f, 262f }, 0.16f);
            sonidoSeleccion = UtilFiguras.CrearTonos("sel", new[] { 990f }, 0.06f);

            foreach (var t in tarjetas) t.Disparada += AlDispararTarjeta;
            tarjetaResultado.esCandidata = false;
            botonComenzar.Disparado += AlComenzar;
            botonNivel.Disparado += AlCambiarNivel;
            MostrarInicio();
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            // Atajos para probar en PC (no chocan con el XR Device Simulator):
            // teclado numérico 1-6 = disparar a las tarjetas, Enter = COMENZAR, P = nivel
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) botonComenzar.RecibirDisparo();
            if (kb.pKey.wasPressedThisFrame) botonNivel.RecibirDisparo();
            Key[] teclas = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6 };
            for (int i = 0; i < teclas.Length && i < enUso.Count; i++)
                if (kb[teclas[i]].wasPressedThisFrame) enUso[i].RecibirDisparo();
#endif
        }

        // ---------------- Pantallas ----------------

        void MostrarInicio()
        {
            EstadoActual = Estado.Inicio;
            OcultarTarjetas();
            MostrarEjemplo();
            Texto(textoInstruccion, "Dispara a las piezas que forman la figura");
            Texto(textoInfo, $"Nivel {nivel}: {DescripcionNivel()}\nToma la pistola y dispara a COMENZAR");
            botonComenzar.Configurar("COMENZAR", true);
            botonNivel.Configurar($"NIVEL {nivel}", true);
        }

        string DescripcionNivel()
        {
            switch (nivel)
            {
                case 1: return "2 piezas del mismo color";
                case 2: return "piezas de varios colores";
                default: return "figuras de líneas";
            }
        }

        void MostrarEjemplo()
        {
            // En la pantalla de inicio el resultado muestra un ejemplo del nivel
            if (GenerarRonda(out var piezas)) DibujarResultado();
        }

        void AlCambiarNivel()
        {
            if (EstadoActual == Estado.Jugando || EstadoActual == Estado.Revisando) return;
            nivel = nivel % 3 + 1;
            MostrarInicio();
        }

        void AlComenzar()
        {
            if (EstadoActual == Estado.Jugando || EstadoActual == Estado.Revisando) return;
            ronda = 0; perfectas = 0;
            inicioPartida = Time.time;
            botonComenzar.Configurar("", false);
            botonNivel.Configurar("", false);
            SiguienteRonda();
        }

        void SiguienteRonda()
        {
            ronda++;
            if (!GenerarRonda(out var piezas))
            {
                Debug.LogWarning("[Figuras] No se pudo generar una ronda válida; reintentando.");
                GenerarRonda(out piezas);
            }

            DibujarResultado();

            // Repartir las tarjetas candidatas centradas en los lugares disponibles
            OcultarTarjetas();
            int offset = Mathf.Max(0, (tarjetas.Length - piezas.Count) / 2);
            for (int i = 0; i < piezas.Count && offset + i < tarjetas.Length; i++)
            {
                var t = tarjetas[offset + i];
                t.gameObject.SetActive(true);
                t.Reiniciar();
                t.EsCorrecta = correctas.Exists(c => c.Clave == piezas[i].Clave);
                t.Dibujar(new[] { piezas[i].def }, new[] { materialesColores[piezas[i].color] });
                t.AceptaDisparos = true;
                enUso.Add(t);
            }

            EstadoActual = Estado.Jugando;
            Texto(textoInstruccion, $"Dispara a las {correctas.Count} piezas que forman la figura");
            ActualizarInfo();
        }

        void ActualizarInfo()
        {
            int sel = enUso.FindAll(t => t.Seleccionada).Count;
            Texto(textoInfo, $"Ronda {ronda} de {rondasPorPartida}    Elegidas: {sel} de {correctas.Count}");
        }

        void AlDispararTarjeta(TarjetaFigura t)
        {
            if (EstadoActual != Estado.Jugando) return;
            fuente.PlayOneShot(sonidoSeleccion, 0.4f);
            ActualizarInfo();
            int sel = enUso.FindAll(x => x.Seleccionada).Count;
            if (sel >= correctas.Count) StartCoroutine(Revisar());
        }

        IEnumerator Revisar()
        {
            EstadoActual = Estado.Revisando;
            foreach (var t in enUso) t.AceptaDisparos = false;
            yield return new WaitForSeconds(0.6f);

            int bien = 0, mal = 0;
            foreach (var t in enUso)
            {
                if (t.Seleccionada && t.EsCorrecta) { bien++; t.ColorMarco(colorCorrecto); }
                else if (t.Seleccionada) { mal++; t.ColorMarco(colorIncorrecto); }
                else if (t.EsCorrecta) t.ColorMarco(colorFalto);
            }

            bool perfecto = bien == correctas.Count && mal == 0;
            if (perfecto) perfectas++;
            fuente.PlayOneShot(perfecto ? sonidoBien : sonidoMal, 0.6f);

            Texto(textoInstruccion, perfecto ? "¡Excelente! ¡Esas son!"
                : bien > 0 ? $"¡Bien! Encontraste {bien} de {correctas.Count}" : "¡Buen intento!");
            int faltaron = correctas.Count - bien;
            Texto(textoInfo, perfecto ? $"Ronda {ronda} de {rondasPorPartida}"
                : faltaron > 0 ? "Las de marco azul son las que faltaban" : "Las de marco rojo no eran");

            Debug.Log($"[Figuras] Nivel {nivel} ronda {ronda}: correctas={correctas.Count} bien={bien} mal={mal}");
            yield return new WaitForSeconds(segundosResultado);

            if (ronda >= rondasPorPartida) Terminar();
            else SiguienteRonda();
        }

        void Terminar()
        {
            EstadoActual = Estado.Fin;
            partidas++;
            float segundos = Time.time - inicioPartida;
            OcultarTarjetas();
            Texto(textoInstruccion, perfectas == rondasPorPartida ? "¡Increíble! ¡Todas perfectas!" : "¡Terminaste!");
            Texto(textoInfo, $"Rondas perfectas: {perfectas} de {rondasPorPartida}    Tiempo: {segundos:0} s");
            botonComenzar.Configurar("OTRA VEZ", true);
            botonNivel.Configurar($"NIVEL {nivel}", true);
            Debug.Log($"[Figuras] Partida {partidas}: nivel={nivel} perfectas={perfectas}/{rondasPorPartida} tiempo={segundos:0.0}s");
        }

        void DibujarResultado()
        {
            var defs = new List<DefinicionPieza>();
            var mats = new List<Material>();
            foreach (var p in correctas) { defs.Add(p.def); mats.Add(materialesColores[p.color]); }
            tarjetaResultado.Dibujar(defs, mats);
        }

        void OcultarTarjetas()
        {
            foreach (var t in tarjetas)
            {
                t.Limpiar();
                t.Reiniciar();
                t.AceptaDisparos = false;
                t.gameObject.SetActive(false);
            }
            enUso.Clear();
        }

        // ---------------- Generación de rondas ----------------

        /// <summary>
        /// Elige las piezas correctas y los distractores. Devuelve todas las piezas revueltas.
        /// Reglas para que no haya trampas:
        ///  - Cada pieza correcta debe verse en el resultado (que no quede tapada por las otras).
        ///  - Piezas de distinto color casi no se enciman (si no, no se distinguiría qué color va abajo).
        ///  - Un distractor siempre "cambiaría" la figura si se agregara (no puede estar escondido dentro de ella).
        /// </summary>
        bool GenerarRonda(out List<Pieza> todas)
        {
            todas = new List<Pieza>();
            var biblioteca = nivel == 3 ? GeometriaFiguras.Lineas : GeometriaFiguras.Rellenas;
            int nColores = Mathf.Min(nombresColores.Length, materialesColores.Length);
            int nCorrectas = nivel == 1 ? 2 : Random.Range(2, 4);
            int nTarjetas = Mathf.Min(nivel == 1 ? 4 : 6, tarjetas.Length);

            for (int intento = 0; intento < 400; intento++)
            {
                correctas.Clear();
                var defs = Barajar(new List<DefinicionPieza>(biblioteca));
                defs = defs.GetRange(0, nCorrectas);
                var colores = AsignarColores(defs, nColores);
                if (colores == null) continue;
                // en el nivel 2 queremos al menos dos colores distintos
                if (nivel == 2 && new HashSet<int>(colores).Count < 2) continue;
                for (int i = 0; i < nCorrectas; i++)
                    correctas.Add(new Pieza { def = defs[i], color = colores[i] });

                if (!CorrectasValidas()) continue;

                var distractores = GenerarDistractores(biblioteca, nColores, nTarjetas - nCorrectas);
                if (distractores.Count < nTarjetas - nCorrectas) continue;

                todas.AddRange(correctas);
                todas.AddRange(distractores);
                Barajar(todas);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Nivel 1: todas del mismo color. Otros niveles: si dos piezas se enciman mucho deben ser del mismo color;
        /// si no, se prefiere un color nuevo.
        /// </summary>
        List<int> AsignarColores(List<DefinicionPieza> defs, int nColores)
        {
            var colores = new List<int>();
            if (nivel == 1)
            {
                int c = Random.Range(0, nColores);
                foreach (var _ in defs) colores.Add(c);
                return colores;
            }
            for (int i = 0; i < defs.Count; i++)
            {
                var permitidos = new List<int>();
                for (int c = 0; c < nColores; c++)
                {
                    bool ok = true;
                    for (int j = 0; j < i && ok; j++)
                    {
                        if (colores[j] == c) continue;
                        float limite = defs[i].linea ? 0.25f : 0.05f;
                        if (GeometriaFiguras.Traslape(defs[i], defs[j]) > limite * Mathf.Min(defs[i].Area, defs[j].Area)) ok = false;
                    }
                    if (ok) permitidos.Add(c);
                }
                if (permitidos.Count == 0) return null;
                var nuevos = permitidos.FindAll(c => !colores.Contains(c));
                var lista = nuevos.Count > 0 ? nuevos : permitidos;
                colores.Add(lista[Random.Range(0, lista.Count)]);
            }
            return colores;
        }

        bool CorrectasValidas()
        {
            for (int i = 0; i < correctas.Count; i++)
            {
                var a = correctas[i];
                if (a.def.Area == 0) return false;

                // Cuánto de la pieza queda visible (no cubierto por otras correctas)
                var otras = new bool[a.def.Mascara.Length];
                for (int j = 0; j < correctas.Count; j++)
                {
                    if (j == i) continue;
                    var mb = correctas[j].def.Mascara;
                    for (int k = 0; k < otras.Length; k++) otras[k] |= mb[k];

                    if (correctas[j].color != a.color)
                    {
                        int tras = GeometriaFiguras.Traslape(a.def, correctas[j].def);
                        float limite = a.def.linea ? 0.25f : 0.05f;
                        if (tras > limite * Mathf.Min(a.def.Area, correctas[j].def.Area)) return false;
                    }
                }
                int propias = 0;
                for (int k = 0; k < otras.Length; k++) if (a.def.Mascara[k] && !otras[k]) propias++;
                if (propias < 0.25f * a.def.Area) return false;
            }
            return true;
        }

        List<Pieza> GenerarDistractores(DefinicionPieza[] biblioteca, int nColores, int cuantos)
        {
            var usados = new HashSet<string>();
            foreach (var c in correctas) usados.Add(c.Clave);

            var trampasColor = new List<Pieza>();   // misma forma, otro color
            var trampasForma = new List<Pieza>();   // otra forma, color del resultado
            var otras = new List<Pieza>();          // otra forma, cualquier color

            foreach (var c in correctas)
                for (int col = 0; col < nColores; col++)
                    if (col != c.color) trampasColor.Add(new Pieza { def = c.def, color = col });

            foreach (var def in biblioteca)
            {
                if (correctas.Exists(c => c.def == def)) continue;
                for (int col = 0; col < nColores; col++)
                {
                    var p = new Pieza { def = def, color = col };
                    if (correctas.Exists(c => c.color == col)) trampasForma.Add(p);
                    else otras.Add(p);
                }
            }
            Barajar(trampasColor); Barajar(trampasForma); Barajar(otras);

            var resultado = new List<Pieza>();
            void Intentar(List<Pieza> fuenteLista, int maximo)
            {
                foreach (var p in fuenteLista)
                {
                    if (resultado.Count >= cuantos || maximo <= 0) return;
                    if (usados.Contains(p.Clave) || !DistractorValido(p)) continue;
                    // no repetir la misma forma dos veces entre distractores
                    if (resultado.Exists(r => r.def == p.def)) continue;
                    resultado.Add(p);
                    usados.Add(p.Clave);
                    maximo--;
                }
            }

            Intentar(trampasColor, 1);                 // al menos una trampa de color (como el triángulo rosa)
            Intentar(trampasForma, cuantos);           // formas parecidas del mismo color
            Intentar(otras, cuantos);
            Intentar(trampasColor, cuantos);
            return resultado;
        }

        /// <summary>Un distractor es válido si, al agregarlo, la figura cambiaría visiblemente.</summary>
        bool DistractorValido(Pieza p)
        {
            var union = new bool[p.def.Mascara.Length];
            foreach (var c in correctas)
            {
                if (c.color != p.color) continue;
                var m = c.def.Mascara;
                for (int k = 0; k < union.Length; k++) union[k] |= m[k];
            }
            int fuera = 0;
            for (int k = 0; k < union.Length; k++) if (p.def.Mascara[k] && !union[k]) fuera++;
            return fuera >= 0.2f * p.def.Area;
        }

        static List<T> Barajar<T>(List<T> lista)
        {
            for (int i = 0; i < lista.Count; i++)
            {
                int j = Random.Range(i, lista.Count);
                (lista[i], lista[j]) = (lista[j], lista[i]);
            }
            return lista;
        }

        static void Texto(TextMeshPro tmp, string s)
        {
            if (tmp != null) tmp.text = s;
        }
    }
}
