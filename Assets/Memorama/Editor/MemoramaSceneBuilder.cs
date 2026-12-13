using System.IO;
using System.Linq;
using Karli.Memorama;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Karli.Memorama.EditorTools
{
    /// <summary>
    /// Menú: Karli > Crear escena Memorama
    /// Genera Assets/Scenes/Memorama.unity con el XR Origin, mesa, tablero 4x4, tubos, bandeja, botón y textos.
    /// </summary>
    public static class MemoramaSceneBuilder
    {
        const string RutaEscena = "Assets/Scenes/Memorama.unity";
        const string CarpetaMateriales = "Assets/Memorama/Materials";
        const string RutaXROrigin = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        // Medidas en metros (ajústalas a la altura de los niños)
        const float AlturaMesa = 0.65f;
        const float ZMesa = 0.55f;
        const float ZTablero = 0.62f;
        const float TamTablero = 0.38f;
        const float SeparacionHoyos = 0.085f;
        const float RadioTubo = 0.045f;      // diámetro
        const float AltoTubo = 0.12f;
        const float ZBandeja = 0.33f;
        const int MaxTubos = 6;

        [MenuItem("Karli/Crear escena Memorama")]
        public static void Crear()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(RutaEscena) &&
                !EditorUtility.DisplayDialog("Memorama", $"{RutaEscena} ya existe. ¿Reemplazarla?", "Reemplazar", "Cancelar"))
                return;

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materiales ----------
            var matPiso = Mat("Piso", new Color(0.55f, 0.6f, 0.65f));
            var matMesa = Mat("Mesa", new Color(0.75f, 0.55f, 0.35f));
            var matTablero = Mat("Tablero", new Color(0.95f, 0.95f, 0.92f));
            var matHoyo = Mat("Hoyo", new Color(0.12f, 0.12f, 0.15f));
            var matTubo = Mat("Tubo", Color.white);
            var matBandeja = Mat("Bandeja", new Color(0.35f, 0.4f, 0.5f));
            var matBoton = Mat("Boton", new Color(0.15f, 0.6f, 1f));
            var matPanel = Mat("Panel", new Color(0.08f, 0.1f, 0.2f));
            var matFantasma = Mat("Fantasma", new Color(1f, 1f, 1f, 0.35f), transparente: true);
            var matNoPuede = Mat("NoPuede", new Color(1f, 0.2f, 0.2f, 0.3f), transparente: true);

            // ---------- Básicos ----------
            var luzGO = new GameObject("Directional Light");
            var luz = luzGO.AddComponent<Light>();
            luz.type = LightType.Directional;
            luz.intensity = 1.2f;
            luz.shadows = LightShadows.Soft;
            luzGO.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            new GameObject("XR Interaction Manager").AddComponent<XRInteractionManager>();

            var prefabXR = AssetDatabase.LoadAssetAtPath<GameObject>(RutaXROrigin);
            if (prefabXR == null)
            {
                var guid = AssetDatabase.FindAssets("t:Prefab XR Origin")
                    .FirstOrDefault(g => Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)) == "XR Origin (XR Rig)");
                if (guid != null) prefabXR = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            }
            if (prefabXR != null)
            {
                var xr = (GameObject)PrefabUtility.InstantiatePrefab(prefabXR);
                xr.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            else Debug.LogWarning("[Memorama] No encontré el prefab 'XR Origin (XR Rig)'. Agrégalo a mano a la escena.");

            var piso = GameObject.CreatePrimitive(PrimitiveType.Plane);
            piso.name = "Piso";
            piso.transform.localScale = new Vector3(2f, 1f, 2f);
            Pintar(piso, matPiso);

            var raiz = new GameObject("Memorama");

            var mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "Mesa";
            mesa.transform.SetParent(raiz.transform);
            mesa.transform.position = new Vector3(0f, AlturaMesa / 2f, ZMesa);
            mesa.transform.localScale = new Vector3(0.9f, AlturaMesa, 0.6f);
            Pintar(mesa, matMesa);

            // ---------- Tablero 4x4 ----------
            const float altoTablero = 0.03f;
            float topeTablero = AlturaMesa + altoTablero;
            var tablero = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tablero.name = "Tablero";
            tablero.transform.SetParent(raiz.transform);
            tablero.transform.position = new Vector3(0f, AlturaMesa + altoTablero / 2f, ZTablero);
            tablero.transform.localScale = new Vector3(TamTablero, altoTablero, TamTablero);
            Pintar(tablero, matTablero);

            var hoyos = new HoyoMemorama[16];
            for (int fila = 0; fila < 4; fila++)
            {
                for (int col = 0; col < 4; col++)
                {
                    int i = fila * 4 + col;
                    float x = (col - 1.5f) * SeparacionHoyos;
                    float z = ZTablero + (1.5f - fila) * SeparacionHoyos;

                    var hoyoGO = new GameObject($"Hoyo_{i:00}");
                    hoyoGO.transform.SetParent(raiz.transform);
                    // centro del tubo: un poco hundido en el tablero
                    hoyoGO.transform.position = new Vector3(x, topeTablero + AltoTubo / 2f - 0.015f, z);

                    var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    disco.name = "Indicador";
                    Object.DestroyImmediate(disco.GetComponent<Collider>());
                    disco.transform.SetParent(hoyoGO.transform);
                    disco.transform.position = new Vector3(x, topeTablero + 0.001f, z);
                    disco.transform.localScale = new Vector3(0.065f, 0.002f, 0.065f);
                    Pintar(disco, matHoyo);

                    var attach = new GameObject("Attach");
                    attach.transform.SetParent(hoyoGO.transform, false);

                    var trigger = hoyoGO.AddComponent<SphereCollider>();
                    trigger.isTrigger = true;
                    trigger.radius = 0.035f;

                    var socket = hoyoGO.AddComponent<XRSocketInteractor>();
                    socket.attachTransform = attach.transform;
                    socket.showInteractableHoverMeshes = true;
                    socket.interactableHoverMeshMaterial = matFantasma;
                    socket.interactableCantHoverMeshMaterial = matNoPuede;
                    socket.socketActive = false;

                    var hoyo = hoyoGO.AddComponent<HoyoMemorama>();
                    hoyo.indice = i;
                    hoyo.indicador = disco.GetComponent<Renderer>();
                    hoyos[i] = hoyo;
                }
            }

            // ---------- Bandeja ----------
            var bandeja = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bandeja.name = "Bandeja";
            bandeja.transform.SetParent(raiz.transform);
            bandeja.transform.position = new Vector3(0f, AlturaMesa + 0.0075f, ZBandeja);
            bandeja.transform.localScale = new Vector3(0.42f, 0.015f, 0.09f);
            Pintar(bandeja, matBandeja);

            var lugares = new Transform[MaxTubos];
            for (int i = 0; i < MaxTubos; i++)
            {
                var l = new GameObject($"Lugar_{i}");
                l.transform.SetParent(bandeja.transform.parent);
                l.transform.position = new Vector3((i - (MaxTubos - 1) / 2f) * 0.065f,
                                                   AlturaMesa + 0.015f + AltoTubo / 2f + 0.003f, ZBandeja);
                lugares[i] = l.transform;
            }

            // ---------- Tubos ----------
            var tubos = new TuboMemorama[MaxTubos];
            for (int i = 0; i < MaxTubos; i++)
            {
                var tubo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tubo.name = $"Tubo_{i}";
                tubo.transform.SetParent(raiz.transform);
                tubo.transform.position = lugares[i].position;
                tubo.transform.localScale = new Vector3(RadioTubo, AltoTubo / 2f, RadioTubo);
                Object.DestroyImmediate(tubo.GetComponent<Collider>());
                tubo.AddComponent<BoxCollider>(); // base plana: se para derecho en la bandeja
                Pintar(tubo, matTubo);

                var rb = tubo.AddComponent<Rigidbody>();
                rb.mass = 0.1f;
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

                var grab = tubo.AddComponent<XRGrabInteractable>();
                grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
                grab.throwOnDetach = false;

                var t = tubo.AddComponent<TuboMemorama>();
                t.cuerpo = tubo.GetComponent<Renderer>();
                t.alturaMinima = AlturaMesa - 0.25f;
                tubos[i] = t;
            }

            // ---------- Botón ----------
            var botonGO = new GameObject("Boton");
            botonGO.transform.SetParent(raiz.transform);
            botonGO.transform.position = new Vector3(0.33f, AlturaMesa + 0.025f, 0.36f);
            var cuerpoBoton = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cuerpoBoton.name = "Cuerpo";
            cuerpoBoton.transform.SetParent(botonGO.transform, false);
            cuerpoBoton.transform.localScale = new Vector3(0.15f, 0.05f, 0.09f);
            Pintar(cuerpoBoton, matBoton);
            var etiqueta = CrearTexto("Etiqueta", botonGO.transform, new Vector3(0f, 0.0265f, 0f),
                                      Quaternion.Euler(90f, 0f, 0f), new Vector2(0.14f, 0.08f));
            etiqueta.text = "COMENZAR";
            etiqueta.fontStyle = FontStyles.Bold;
            botonGO.AddComponent<XRSimpleInteractable>();
            var boton = botonGO.AddComponent<BotonMemorama>();
            boton.etiqueta = etiqueta;
            boton.cuerpo = cuerpoBoton.GetComponent<Renderer>();

            // ---------- Panel de textos ----------
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(raiz.transform);
            panel.transform.position = new Vector3(0f, AlturaMesa + 0.47f, 0.97f);
            panel.transform.localScale = new Vector3(0.95f, 0.42f, 1f);
            Pintar(panel, matPanel);

            var textoPrincipal = CrearTexto("TextoPrincipal", raiz.transform, new Vector3(0f, AlturaMesa + 0.56f, 0.96f),
                                            Quaternion.identity, new Vector2(0.85f, 0.22f));
            textoPrincipal.text = "¡Hola!";
            var textoInfo = CrearTexto("TextoInfo", raiz.transform, new Vector3(0f, AlturaMesa + 0.36f, 0.96f),
                                       Quaternion.identity, new Vector2(0.85f, 0.14f));
            textoInfo.color = new Color(0.85f, 0.9f, 1f);
            textoInfo.text = "Presiona COMENZAR";

            // ---------- Manager ----------
            var manager = new GameObject("MemoramaManager").AddComponent<MemoramaManager>();
            manager.hoyos = hoyos;
            manager.tubos = tubos;
            manager.lugaresBandeja = lugares;
            manager.boton = boton;
            manager.textoPrincipal = textoPrincipal;
            manager.textoInfo = textoInfo;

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
            Debug.Log($"[Memorama] Escena creada en {RutaEscena}");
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
            tmp.fontSizeMin = 0.05f;
            tmp.fontSizeMax = 20f; // el auto-tamaño lo ajusta al rectángulo
            tmp.color = Color.white;
            return tmp;
        }

        static void Pintar(GameObject go, Material m)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = m;
        }

        static Material Mat(string nombre, Color color, bool transparente = false)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Memorama")) AssetDatabase.CreateFolder("Assets", "Memorama");
            if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets/Memorama", "Materials");

            string ruta = $"{CarpetaMateriales}/{nombre}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                m = new Material(shader);
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.shader = shader;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);

            if (transparente)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
