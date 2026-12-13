using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Karli.Memorama
{
    /// <summary>
    /// Mini juego 1: Memorama de tubos.
    /// 1) Aparecen N tubos de colores en hoyos al azar de un tablero de 4x4.
    /// 2) El niño los observa durante X segundos.
    /// 3) Los tubos desaparecen y aparecen revueltos en la bandeja.
    /// 4) El niño los regresa al hoyo correcto con el color correcto y presiona REVISAR.
    /// </summary>
    public class MemoramaManager : MonoBehaviour
    {
        public enum Fase { Inicio, Memorizar, Transicion, Recordar, Resultado }

        [Header("Reglas del juego")]
        [Range(1, 6)] public int cantidadTubos = 3;
        [Min(1f)] public float tiempoMemorizar = 10f;
        [Tooltip("Segundos en que el tablero queda vacío antes de que aparezcan los tubos en la bandeja.")]
        public float pausaAntesDeRecordar = 1f;

        [Header("Dificultad adaptativa (opcional)")]
        public bool dificultadAdaptativa = false;
        [Tooltip("Rondas perfectas seguidas para agregar un tubo.")]
        public int perfectosParaSubir = 2;
        [Tooltip("Rondas con 0 aciertos seguidas para quitar un tubo.")]
        public int fallosParaBajar = 2;

        [Header("Colores de los tubos")]
        public Color[] colores =
        {
            new Color(0.95f, 0.2f, 0.2f),   // rojo
            new Color(0.2f, 0.45f, 1f),     // azul
            new Color(1f, 0.85f, 0.1f),     // amarillo
            new Color(0.2f, 0.8f, 0.3f),    // verde
            new Color(0.65f, 0.3f, 0.9f),   // morado
            new Color(1f, 0.55f, 0.1f),     // naranja
        };

        [Header("Colores de retroalimentación (anillo del hoyo)")]
        public Color colorCorrecto = new Color(0.1f, 0.9f, 0.3f);
        public Color colorLugarBien = new Color(1f, 0.8f, 0.1f);
        public Color colorIncorrecto = new Color(0.95f, 0.15f, 0.15f);

        [Header("Referencias (las llena el generador de escena)")]
        public HoyoMemorama[] hoyos;
        public TuboMemorama[] tubos;
        public Transform[] lugaresBandeja;
        public BotonMemorama boton;
        public TextMeshPro textoPrincipal;
        public TextMeshPro textoInfo;

        public Fase FaseActual { get; private set; } = Fase.Inicio;

        int[] objetivo;          // índice de color esperado por hoyo (-1 = vacío)
        int tubosRonda;
        float inicioRecordar;
        int rondas, perfectosSeguidos, fallosSeguidos;
        Coroutine rondaEnCurso;

        int MaxTubos => Mathf.Min(tubos.Length, lugaresBandeja.Length, colores.Length, hoyos.Length);

        void Start()
        {
            objetivo = new int[hoyos.Length];
            for (int i = 0; i < hoyos.Length; i++)
            {
                hoyos[i].indice = i;
                hoyos[i].Cambio += AlCambiarHoyo;
                hoyos[i].ActivarSocket(false);
            }
            if (boton != null) boton.Presionado += AlPresionarBoton;
            PrepararInicio();
        }

        void Update()
        {
#if ENABLE_INPUT_SYSTEM
            // Atajo para probar en PC: Enter = presionar el botón
            // (no usamos Espacio ni números porque el XR Device Simulator ya los ocupa)
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && boton != null)
                boton.Presionar();
#endif
        }

        void PrepararInicio()
        {
            FaseActual = Fase.Inicio;
            foreach (var t in tubos) t.gameObject.SetActive(false);
            Texto(textoPrincipal, "¡Hola!\nMira bien dónde quedan los tubos");
            Texto(textoInfo, "Presiona COMENZAR");
            boton.Configurar("COMENZAR", true);
        }

        void AlPresionarBoton()
        {
            switch (FaseActual)
            {
                case Fase.Inicio:
                case Fase.Resultado:
                    if (rondaEnCurso == null) rondaEnCurso = StartCoroutine(Ronda());
                    break;
                case Fase.Recordar:
                    if (ContarColocados() >= tubosRonda) Revisar();
                    break;
            }
        }

        IEnumerator Ronda()
        {
            tubosRonda = Mathf.Clamp(cantidadTubos, 1, MaxTubos);

            // Limpiar tablero
            foreach (var h in hoyos) { h.Liberar(); h.ColorNormal(); }
            for (int i = 0; i < objetivo.Length; i++) objetivo[i] = -1;

            // Elegir hoyos y colores al azar (sin repetir)
            var hoyosElegidos = ElegirAlAzar(hoyos.Length, tubosRonda);
            var coloresElegidos = ElegirAlAzar(colores.Length, tubosRonda);

            for (int i = 0; i < tubos.Length; i++)
            {
                bool usar = i < tubosRonda;
                tubos[i].gameObject.SetActive(usar);
                if (!usar) continue;
                int h = hoyosElegidos[i];
                int c = coloresElegidos[i];
                objetivo[h] = c;
                tubos[i].PonerColor(c, colores[c]);
                tubos[i].Congelar(hoyos[h].PuntoTubo);
            }

            // Fase memorizar
            FaseActual = Fase.Memorizar;
            boton.Configurar("...", false);
            Texto(textoInfo, $"Recuerda el lugar y el color de los {tubosRonda} tubos");
            float t = tiempoMemorizar;
            while (t > 0f)
            {
                Texto(textoPrincipal, $"¡Memoriza!\n<size=150%>{Mathf.CeilToInt(t)}</size>");
                t -= Time.deltaTime;
                yield return null;
            }

            // Desaparecen los tubos
            FaseActual = Fase.Transicion;
            for (int i = 0; i < tubosRonda; i++) tubos[i].gameObject.SetActive(false);
            Texto(textoPrincipal, "¿Dónde estaban?");
            Texto(textoInfo, "");
            yield return new WaitForSeconds(pausaAntesDeRecordar);

            // Aparecen revueltos en la bandeja
            var orden = ElegirAlAzar(tubosRonda, tubosRonda);
            for (int i = 0; i < tubosRonda; i++)
            {
                tubos[i].gameObject.SetActive(true);
                tubos[i].IrACasa(lugaresBandeja[orden[i]], true);
            }
            yield return new WaitForFixedUpdate();
            foreach (var h in hoyos) h.ActivarSocket(true);

            FaseActual = Fase.Recordar;
            inicioRecordar = Time.time;
            ActualizarRecordar();
            rondaEnCurso = null;
        }

        void AlCambiarHoyo(HoyoMemorama hoyo)
        {
            if (FaseActual == Fase.Recordar) ActualizarRecordar();
        }

        void ActualizarRecordar()
        {
            int colocados = ContarColocados();
            Texto(textoPrincipal, "¡Ahora tú!\nPon cada tubo en su lugar");
            Texto(textoInfo, $"Colocados: {colocados} de {tubosRonda}");
            bool listo = colocados >= tubosRonda;
            boton.Configurar(listo ? "REVISAR" : "...", listo);
        }

        void Revisar()
        {
            FaseActual = Fase.Resultado;
            rondas++;
            float segundos = Time.time - inicioRecordar;

            int correctos = 0, soloLugar = 0;
            for (int i = 0; i < hoyos.Length; i++)
            {
                var tubo = hoyos[i].Tubo;
                int esperado = objetivo[i];
                if (esperado >= 0)
                {
                    if (tubo != null && tubo.ColorIndice == esperado) { correctos++; hoyos[i].PonerColor(colorCorrecto); }
                    else if (tubo != null) { soloLugar++; hoyos[i].PonerColor(colorLugarBien); }
                    else hoyos[i].PonerColor(colorIncorrecto);
                }
                else if (tubo != null) hoyos[i].PonerColor(colorIncorrecto);
            }

            string mensaje;
            if (correctos == tubosRonda) mensaje = "¡Excelente!\n¡Todo perfecto!";
            else if (correctos > 0) mensaje = $"¡Muy bien!\nAcertaste {correctos} de {tubosRonda}";
            else mensaje = "¡Buen intento!\nVamos otra vez";

            string nivel = ActualizarDificultad(correctos);

            Texto(textoPrincipal, mensaje);
            Texto(textoInfo, $"<color=#2EE65A>Lugar y color: {correctos}</color>   " +
                             $"<color=#FFCC1A>Solo lugar: {soloLugar}</color>   Tiempo: {segundos:0} s" + nivel);
            boton.Configurar("OTRA VEZ", true);

            Debug.Log($"[Memorama] Ronda {rondas}: tubos={tubosRonda} correctos={correctos} soloLugar={soloLugar} tiempo={segundos:0.0}s");
        }

        string ActualizarDificultad(int correctos)
        {
            if (!dificultadAdaptativa) return "";
            if (correctos == tubosRonda) { perfectosSeguidos++; fallosSeguidos = 0; }
            else if (correctos == 0) { fallosSeguidos++; perfectosSeguidos = 0; }
            else { perfectosSeguidos = 0; fallosSeguidos = 0; }

            if (perfectosSeguidos >= perfectosParaSubir && cantidadTubos < MaxTubos)
            {
                cantidadTubos++; perfectosSeguidos = 0;
                return $"\n¡Subes de nivel! Ahora con {cantidadTubos} tubos";
            }
            if (fallosSeguidos >= fallosParaBajar && cantidadTubos > 1)
            {
                cantidadTubos--; fallosSeguidos = 0;
                return $"\nAhora con {cantidadTubos} tubos";
            }
            return "";
        }

        int ContarColocados()
        {
            int n = 0;
            foreach (var h in hoyos) if (h.Tubo != null) n++;
            return n;
        }

        static List<int> ElegirAlAzar(int total, int cantidad)
        {
            var lista = new List<int>(total);
            for (int i = 0; i < total; i++) lista.Add(i);
            for (int i = 0; i < total; i++)
            {
                int j = Random.Range(i, total);
                (lista[i], lista[j]) = (lista[j], lista[i]);
            }
            return lista.GetRange(0, Mathf.Min(cantidad, total));
        }

        static void Texto(TextMeshPro tmp, string s)
        {
            if (tmp != null) tmp.text = s;
        }
    }
}
