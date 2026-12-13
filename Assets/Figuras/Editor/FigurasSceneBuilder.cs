using System.IO;
using System.Linq;
using Karli.Figuras;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Karli.Figuras.EditorTools
{
    /// <summary>
    /// Menú: Karli > Crear escena Figuras
    /// Genera Assets/Scenes/Figuras.unity: XR Origin, mesa con pistola, figura resultado, 6 tarjetas y botones diana.
    /// </summary>
    public static class FigurasSceneBuilder
    {
        const string RutaEscena = "Assets/Scenes/Figuras.unity";
        const string CarpetaMateriales = "Assets/Figuras/Materials";
        const string RutaXROrigin = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        const float AlturaMesa = 0.65f;
        const float ZResultado = 3.0f;
        const float YResultado = 1.7f;
        const float TamResultado = 0.55f;
        const float ZTarjetas = 2.2f;
        const float YTarjetas = 1.0f;
        const float TamTarjeta = 0.32f;
        const float SeparacionTarjetas = 0.42f;

        static readonly (string nombre, Color color)[] ColoresPiezas =
        {
            ("verde", new Color(0.15f, 0.65f, 0.2f)),
            ("rosa", new Color(0.95f, 0.3f, 0.6f)),
            ("azul", new Color(0.2f, 0.45f, 0.95f)),
            ("naranja", new Color(1f, 0.55f, 0.1f)),
            ("morado", new Color(0.6f, 0.3f, 0.85f)),
        };

        [MenuItem("Karli/Crear escena Figuras")]
        public static void Crear()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(RutaEscena) &&
                !EditorUtility.DisplayDialog("Figuras", $"{RutaEscena} ya existe. ¿Reemplazarla?", "Reemplazar", "Cancelar"))
                return;

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materiales ----------
            var matPiso = Mat("Piso", new Color(0.5f, 0.55f, 0.65f));
            var matMesa = Mat("Mesa", new Color(0.75f, 0.55f, 0.35f));
            var matPanel = Mat("Panel", new Color(0.08f, 0.1f, 0.2f));
            var matFondoTarjeta = Mat("FondoTarjeta", new Color(0.97f, 0.97f, 0.95f));
            var matMarco = Mat("Marco", new Color(0.2f, 0.22f, 0.3f));
            var matPistola = Mat("Pistola", new Color(1f, 0.5f, 0.1f));
            var matPistolaGris = Mat("PistolaGris", new Color(0.3f, 0.32f, 0.36f));
            var matDianaRoja = Mat("DianaRoja", new Color(0.9f, 0.15f, 0.15f));
            var matDianaBlanca = Mat("DianaBlanca", Color.white);
            var matLaser = Mat("Laser", new Color(1f, 0.2f, 0.2f), unlit: true);
            var matColores = ColoresPiezas.Select(c => Mat("Pieza_" + c.nombre, c.color, dobleCara: true)).ToArray();

            // ---------- Básicos ----------
            var luzGO = new GameObject("Directional Light");
            var luz = luzGO.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.2f;
            luz.shadows = LightShadows.Soft;
            luzGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();
            InstanciarXROrigin();

            var piso = GameObject.CreatePrimitive(PrimitiveType.Plane);
            piso.name = "Piso";
            piso.transform.localScale = new Vector3(2f, 1f, 2f);
            Pintar(piso, matPiso);

            var raiz = new GameObject("Figuras");

            // ---------- Mesa y pistola ----------
            var mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "Mesa";
            mesa.transform.SetParent(raiz.transform);
            mesa.transform.position = new Vector3(0f, AlturaMesa / 2f, 0.45f);
            mesa.transform.localScale = new Vector3(0.6f, AlturaMesa, 0.35f);
            Pintar(mesa, matMesa);

            var base_ = GameObject.CreatePrimitive(PrimitiveType.Cube);
            base_.name = "BasePistola";
            base_.transform.SetParent(raiz.transform);
            base_.transform.position = new Vector3(0f, AlturaMesa + 0.04f, 0.42f);
            base_.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
            Pintar(base_, matPistolaGris);

            CrearPistola(raiz.transform, new Vector3(0f, AlturaMesa + 0.16f, 0.42f), matPistola, matPistolaGris, matLaser);

            // ---------- Panel con la figura resultado ----------
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(raiz.transform);
            panel.transform.position = new Vector3(0f, YResultado + 0.05f, ZResultado + 0.03f);
            panel.transform.localScale = new Vector3(2.3f, 1.1f, 1f);
            Pintar(panel, matPanel);

            var resultado = CrearTarjeta("TarjetaResultado", raiz.transform, new Vector3(0f, YResultado, ZResultado),
                                         Quaternion.identity, TamResultado, matFondoTarjeta, matMarco, conCollider: false);
            resultado.esCandidata = false;
            resultado.amplitudFlotar = 0f;

            var textoInstruccion = CrearTexto("TextoInstruccion", raiz.transform,
                new Vector3(0f, YResultado + 0.43f, ZResultado - 0.01f), Quaternion.identity, new Vector2(2.1f, 0.2f));
            textoInstruccion.fontStyle = FontStyles.Bold;
            textoInstruccion.text = "Dispara a las piezas que forman la figura";
            var textoInfo = CrearTexto("TextoInfo", raiz.transform,
                new Vector3(0f, YResultado - 0.39f, ZResultado - 0.01f), Quaternion.identity, new Vector2(2.1f, 0.16f));
            textoInfo.color = new Color(0.85f, 0.9f, 1f);

            // ---------- Tarjetas candidatas ----------
            var tarjetas = new TarjetaFigura[6];
            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * SeparacionTarjetas;
                var pos = new Vector3(x, YTarjetas, ZTarjetas);
                var haciaFuera = new Vector3(x, 0f, ZTarjetas);   // la tarjeta mira hacia el niño (en el origen)
                tarjetas[i] = CrearTarjeta($"Tarjeta_{i + 1}", raiz.transform, pos, Quaternion.LookRotation(haciaFuera),
                                           TamTarjeta, matFondoTarjeta, matMarco, conCollider: true);
            }

            // ---------- Botones diana ----------
            var botonComenzar = CrearDiana("DianaComenzar", raiz.transform, new Vector3(-0.4f, YTarjetas, ZTarjetas),
                                           "COMENZAR", matDianaRoja, matDianaBlanca);
            var botonNivel = CrearDiana("DianaNivel", raiz.transform, new Vector3(0.4f, YTarjetas, ZTarjetas),
                                        "NIVEL 1", matDianaRoja, matDianaBlanca);

            // ---------- Manager ----------
            var manager = new GameObject("FigurasManager").AddComponent<FigurasManager>();
            manager.tarjetaResultado = resultado;
            manager.tarjetas = tarjetas;
            manager.botonComenzar = botonComenzar;
            manager.botonNivel = botonNivel;
            manager.textoInstruccion = textoInstruccion;
            manager.textoInfo = textoInfo;
            manager.materialesColores = matColores;
            manager.nombresColores = ColoresPiezas.Select(c => c.nombre).ToArray();

            // ---------- Guardar ----------
            Karli.EditorUtil.KarliEditorUtil.SincronizarTextos();
            Directory.CreateDirectory(Path.GetDirectoryName(RutaEscena));
            EditorSceneManager.SaveScene(escena, RutaEscena);

            var escenas = EditorBuildSettings.scenes.ToList();
            if (!escenas.Any(s => s.path == RutaEscena))
            {
                escenas.Add(new EditorBuildSettingsScene(RutaEscena, true));
                EditorBuildSettings.scenes = escenas.ToArray();
            }

            Selection.activeGameObject = manager.gameObject;
            Debug.Log($"[Figuras] Escena creada en {RutaEscena}");
        }

        // ================= piezas de la escena =================

        static TarjetaFigura CrearTarjeta(string nombre, Transform padre, Vector3 pos, Quaternion rot, float tam,
                                          Material matFondo, Material matMarco, bool conCollider)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre);
            go.transform.SetPositionAndRotation(pos, rot);

            var fondo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fondo.name = "Fondo";
            Object.DestroyImmediate(fondo.GetComponent<Collider>());
            fondo.transform.SetParent(go.transform, false);
            fondo.transform.localPosition = new Vector3(0f, 0f, 0.002f);
            fondo.transform.localScale = new Vector3(tam, tam, 1f);
            Pintar(fondo, matFondo);

            const float m = 0.02f;
            var marcos = new Renderer[4];
            Vector3[] posiciones = { new Vector3(0, tam / 2f, 0), new Vector3(0, -tam / 2f, 0), new Vector3(-tam / 2f, 0, 0), new Vector3(tam / 2f, 0, 0) };
            Vector3[] escalas = { new Vector3(tam + m, m, 0.012f), new Vector3(tam + m, m, 0.012f), new Vector3(m, tam + m, 0.012f), new Vector3(m, tam + m, 0.012f) };
            for (int i = 0; i < 4; i++)
            {
                var lado = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lado.name = "Marco";
                Object.DestroyImmediate(lado.GetComponent<Collider>());
                lado.transform.SetParent(go.transform, false);
                lado.transform.localPosition = posiciones[i];
                lado.transform.localScale = escalas[i];
                Pintar(lado, matMarco);
                marcos[i] = lado.GetComponent<Renderer>();
            }

            var dibujo = new GameObject("Dibujo");
            dibujo.transform.SetParent(go.transform, false);
            dibujo.transform.localPosition = new Vector3(0f, 0f, -0.003f);

            if (conCollider)
            {
                var col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(tam + m, tam + m, 0.03f);
            }

            var tarjeta = go.AddComponent<TarjetaFigura>();
            tarjeta.tamano = tam;
            tarjeta.contenedorDibujo = dibujo.transform;
            tarjeta.marco = marcos;
            return tarjeta;
        }

        static BotonDiana CrearDiana(string nombre, Transform padre, Vector3 pos, string texto, Material matRojo, Material matBlanco)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(pos.x, 0f, pos.z)));

            float[] radios = { 0.3f, 0.22f, 0.14f };
            Material[] mats = { matRojo, matBlanco, matRojo };
            Renderer fondo = null;
            for (int i = 0; i < radios.Length; i++)
            {
                var anillo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                anillo.name = $"Anillo_{i}";
                Object.DestroyImmediate(anillo.GetComponent<Collider>());
                anillo.transform.SetParent(go.transform, false);
                anillo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                anillo.transform.localPosition = new Vector3(0f, 0f, -0.004f * i);
                anillo.transform.localScale = new Vector3(radios[i], 0.005f, radios[i]);
                Pintar(anillo, mats[i]);
                if (i == 0) fondo = anillo.GetComponent<Renderer>();
            }

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.3f, 0.3f, 0.04f);

            var etiqueta = CrearTexto("Etiqueta", go.transform, Vector3.zero, Quaternion.identity, new Vector2(0.28f, 0.08f));
            etiqueta.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            etiqueta.transform.localRotation = Quaternion.identity;
            etiqueta.fontStyle = FontStyles.Bold;
            etiqueta.text = texto;
            etiqueta.color = new Color(0.05f, 0.05f, 0.1f);

            var boton = go.AddComponent<BotonDiana>();
            boton.etiqueta = etiqueta;
            boton.fondo = fondo;
            return boton;
        }

        static void CrearPistola(Transform padre, Vector3 pos, Material matCuerpo, Material matGris, Material matLaser)
        {
            var go = new GameObject("Pistola");
            go.transform.SetParent(padre);
            go.transform.SetPositionAndRotation(pos, Quaternion.identity);

            GameObject Parte(string n, PrimitiveType t, Vector3 p, Vector3 e, Quaternion r, Material mat)
            {
                var x = GameObject.CreatePrimitive(t);
                x.name = n;
                Object.DestroyImmediate(x.GetComponent<Collider>());
                x.transform.SetParent(go.transform, false);
                x.transform.localPosition = p;
                x.transform.localRotation = r;
                x.transform.localScale = e;
                Pintar(x, mat);
                return x;
            }

            Parte("Cuerpo", PrimitiveType.Cube, new Vector3(0f, 0.025f, 0.04f), new Vector3(0.04f, 0.05f, 0.16f), Quaternion.identity, matCuerpo);
            Parte("Canon", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0.14f), new Vector3(0.025f, 0.035f, 0.025f), Quaternion.Euler(90f, 0f, 0f), matGris);
            Parte("Mango", PrimitiveType.Cube, new Vector3(0f, -0.035f, -0.015f), new Vector3(0.035f, 0.09f, 0.04f), Quaternion.Euler(-15f, 0f, 0f), matCuerpo);
            Parte("Gatillo", PrimitiveType.Cube, new Vector3(0f, -0.01f, 0.02f), new Vector3(0.01f, 0.025f, 0.01f), Quaternion.identity, matGris);

            var boca = new GameObject("Boca");
            boca.transform.SetParent(go.transform, false);
            boca.transform.localPosition = new Vector3(0f, 0.025f, 0.19f);

            var agarre = new GameObject("Agarre");
            agarre.transform.SetParent(go.transform, false);
            agarre.transform.localPosition = new Vector3(0f, -0.02f, -0.015f);

            var laser = boca.AddComponent<LineRenderer>();
            laser.sharedMaterial = matLaser;
            laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            laser.receiveShadows = false;
            laser.positionCount = 2;
            laser.useWorldSpace = true;
            laser.startWidth = laser.endWidth = 0.004f;

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0f, 0.03f);
            col.size = new Vector3(0.05f, 0.14f, 0.2f);

            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var grab = go.AddComponent<XRGrabInteractable>();
            grab.attachTransform = agarre.transform;
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = false;

            var pistola = go.AddComponent<PistolaDiana>();
            pistola.boca = boca.transform;
            pistola.laser = laser;
        }

        static void InstanciarXROrigin()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaXROrigin);
            if (prefab == null)
            {
                var guid = AssetDatabase.FindAssets("t:Prefab XR Origin")
                    .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == "XR Origin (XR Rig)");
                if (guid != null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            }
            if (prefab != null)
            {
                var xr = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                xr.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            else Debug.LogWarning("[Figuras] No encontré el prefab 'XR Origin (XR Rig)'. Agrégalo a mano a la escena.");
        }

        // ================= utilidades =================

        static TextMeshPro CrearTexto(string nombre, Transform padre, Vector3 posicion, Quaternion rotacion, Vector2 tam)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, true);
            var tmp = go.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = tam;
            go.transform.SetPositionAndRotation(posicion, rotacion);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.02f;
            tmp.fontSizeMax = 20f; // el auto-tamaño lo ajusta al rectángulo
            tmp.color = Color.white;
            return tmp;
        }

        static void Pintar(GameObject go, Material m)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = m;
        }

        static Material Mat(string nombre, Color color, bool dobleCara = false, bool unlit = false)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Figuras")) AssetDatabase.CreateFolder("Assets", "Figuras");
            if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets/Figuras", "Materials");

            string ruta = $"{CarpetaMateriales}/{nombre}.mat";
            var shader = unlit
                ? (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"))
                : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (dobleCara && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // se ve por ambos lados
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
