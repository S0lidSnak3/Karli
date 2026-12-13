using System.Collections.Generic;
using System.IO;
using System.Linq;
using Karli.MenuPrincipal;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Karli.MenuPrincipal.EditorTools
{
    /// <summary>
    /// Menú: Karli > Crear menú principal
    /// - Genera las escenas de los juegos que falten.
    /// - Crea Assets/Scenes/Menu.unity con una estación por juego.
    /// - Pone el Menú como primera escena en Build Settings (es la que abre la app).
    /// </summary>
    public static class MenuSceneBuilder
    {
        const string RutaMenu = "Assets/Scenes/Menu.unity";
        const string RutaMemorama = "Assets/Scenes/Memorama.unity";
        const string RutaCalculo = "Assets/Scenes/CalculoEncadenado.unity";
        const string RutaFiguras = "Assets/Scenes/Figuras.unity";
        const string CarpetaMateriales = "Assets/MenuPrincipal/Materials";
        const string RutaXROrigin = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        [MenuItem("Karli/Crear menú principal", priority = 0)]
        public static void Crear()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // 1) Generar los juegos que todavía no existan
            if (!File.Exists(RutaMemorama)) Karli.Memorama.EditorTools.MemoramaSceneBuilder.Crear();
            if (!File.Exists(RutaCalculo)) Karli.Calculo.EditorTools.CalculoSceneBuilder.Crear();
            if (!File.Exists(RutaFiguras)) Karli.Figuras.EditorTools.FigurasSceneBuilder.Crear();

            if (File.Exists(RutaMenu) &&
                !EditorUtility.DisplayDialog("Menú principal", $"{RutaMenu} ya existe. ¿Reemplazarla?", "Reemplazar", "Cancelar"))
            {
                OrdenarBuildSettings();
                return;
            }

            // 2) Escena del menú
            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var matPiso = Mat("Piso", new Color(0.4f, 0.6f, 0.55f));
            var matPanel = Mat("Panel", new Color(0.08f, 0.1f, 0.2f));
            var matBlanco = Mat("Blanco", new Color(0.97f, 0.97f, 0.95f));
            var matRojo = Mat("Rojo", new Color(0.95f, 0.2f, 0.2f));
            var matAzul = Mat("Azul", new Color(0.2f, 0.45f, 1f));
            var matAmarillo = Mat("Amarillo", new Color(1f, 0.85f, 0.1f));
            var matNaranja = Mat("Naranja", new Color(1f, 0.6f, 0.2f));
            var matNegro = Mat("Negro", new Color(0.05f, 0.05f, 0.08f));
            var matVerde = Mat("Verde", new Color(0.15f, 0.65f, 0.2f));
            var matRosa = Mat("Rosa", new Color(0.95f, 0.3f, 0.6f));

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

            var raiz = new GameObject("Menu");

            // Título
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(raiz.transform);
            panel.transform.position = new Vector3(0f, 2.3f, 2.8f);
            panel.transform.localScale = new Vector3(2.2f, 0.75f, 1f);
            Pintar(panel, matPanel);

            var titulo = CrearTexto("Titulo", raiz.transform, new Vector3(0f, 2.47f, 2.79f), Quaternion.identity, new Vector2(2f, 0.3f));
            titulo.text = "Karli";
            titulo.fontStyle = FontStyles.Bold;
            titulo.color = new Color(1f, 0.85f, 0.3f);
            var subtitulo = CrearTexto("Subtitulo", raiz.transform, new Vector3(0f, 2.23f, 2.79f), Quaternion.identity, new Vector2(2f, 0.14f));
            subtitulo.text = "¿A qué quieres jugar?";
            var estado = CrearTexto("TextoEstado", raiz.transform, new Vector3(0f, 2.06f, 2.79f), Quaternion.identity, new Vector2(2f, 0.1f));
            estado.color = new Color(0.8f, 0.9f, 1f);

            // Estaciones
            var opciones = new List<OpcionMenu>
            {
                CrearEstacion(raiz.transform, -38f, "Memorama", "Memorama", "Recuerda dónde van los tubos",
                              new Color(0.55f, 0.4f, 0.95f), icono => IconoMemorama(icono, matBlanco, matRojo, matAzul, matAmarillo)),
                CrearEstacion(raiz.transform, 0f, "CalculoEncadenado", "Cálculo", "Suma, resta y avienta el pez",
                              new Color(1f, 0.55f, 0.2f), icono => IconoPez(icono, matNaranja, matNegro)),
                CrearEstacion(raiz.transform, 38f, "Figuras", "Figuras", "Dispara a las piezas correctas",
                              new Color(0.2f, 0.7f, 0.65f), icono => IconoFiguras(icono, matRojo, matBlanco, matVerde, matRosa)),
            };

            var manager = new GameObject("MenuManager").AddComponent<MenuManager>();
            manager.opciones = opciones.ToArray();
            manager.textoEstado = estado;

            Karli.EditorUtil.KarliEditorUtil.SincronizarTextos();
            Directory.CreateDirectory(Path.GetDirectoryName(RutaMenu));
            EditorSceneManager.SaveScene(escena, RutaMenu);

            // 3) Build Settings: Menú primero
            OrdenarBuildSettings();
            Selection.activeGameObject = manager.gameObject;
            Debug.Log("[Menú] Menú principal creado. Es la primera escena en Build Settings.");
        }

        [MenuItem("Karli/Regenerar todas las escenas", priority = 1)]
        public static void RegenerarTodo()
        {
            if (!EditorUtility.DisplayDialog("Regenerar todo",
                    "Se van a volver a crear el Menú y los 3 juegos (se pierden cambios hechos a mano en esas escenas). ¿Continuar?",
                    "Regenerar", "Cancelar"))
                return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach (var ruta in new[] { RutaMenu, RutaMemorama, RutaCalculo, RutaFiguras })
                if (File.Exists(ruta)) AssetDatabase.DeleteAsset(ruta);
            Crear();
        }

        static void OrdenarBuildSettings()
        {
            string[] orden = { RutaMenu, RutaMemorama, RutaCalculo, RutaFiguras };
            var lista = orden.Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToList();
            lista.AddRange(EditorBuildSettings.scenes.Where(s => !orden.Contains(s.path)));
            EditorBuildSettings.scenes = lista.ToArray();
        }

        // ================= estaciones =================

        static OpcionMenu CrearEstacion(Transform padre, float angulo, string escena, string titulo, string descripcion,
                                        Color color, System.Action<Transform> construirIcono)
        {
            const float radio = 1.5f;
            float rad = angulo * Mathf.Deg2Rad;
            var pos = new Vector3(Mathf.Sin(rad) * radio, 0f, Mathf.Cos(rad) * radio);

            var go = new GameObject($"Estacion_{escena}");
            go.transform.SetParent(padre);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(pos)); // el frente mira al niño

            var matPedestal = Mat($"Pedestal_{escena}", color);
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            Object.DestroyImmediate(pedestal.GetComponent<Collider>());
            pedestal.transform.SetParent(go.transform, false);
            pedestal.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            pedestal.transform.localScale = new Vector3(0.45f, 0.4f, 0.45f);
            Pintar(pedestal, matPedestal);

            var icono = new GameObject("Icono");
            icono.transform.SetParent(go.transform, false);
            icono.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            construirIcono(icono.transform);
            icono.AddComponent<IconoGiratorio>();

            var t = CrearTexto("Titulo", go.transform, Vector3.zero, Quaternion.identity, new Vector2(0.8f, 0.14f));
            t.transform.localPosition = new Vector3(0f, 1.52f, 0f);
            t.transform.localRotation = Quaternion.identity;
            t.text = titulo;
            t.fontStyle = FontStyles.Bold;
            var d = CrearTexto("Descripcion", go.transform, Vector3.zero, Quaternion.identity, new Vector2(0.8f, 0.07f));
            d.transform.localPosition = new Vector3(0f, 1.41f, 0f);
            d.transform.localRotation = Quaternion.identity;
            d.text = descripcion;
            d.color = new Color(0.9f, 0.95f, 1f);

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(0.7f, 1.6f, 0.6f);

            go.AddComponent<XRSimpleInteractable>();
            var opcion = go.AddComponent<OpcionMenu>();
            opcion.escena = escena;
            opcion.titulo = titulo;
            opcion.icono = icono.transform;
            opcion.pedestal = pedestal.GetComponent<Renderer>();
            opcion.colorPedestal = color;
            return opcion;
        }

        static GameObject Pieza(Transform padre, PrimitiveType tipo, Vector3 pos, Vector3 escala, Quaternion rot, Material mat)
        {
            var x = GameObject.CreatePrimitive(tipo);
            Object.DestroyImmediate(x.GetComponent<Collider>());
            x.transform.SetParent(padre, false);
            x.transform.localPosition = pos;
            x.transform.localRotation = rot;
            x.transform.localScale = escala;
            Pintar(x, mat);
            return x;
        }

        static void IconoMemorama(Transform icono, Material blanco, Material rojo, Material azul, Material amarillo)
        {
            Pieza(icono, PrimitiveType.Cube, Vector3.zero, new Vector3(0.3f, 0.03f, 0.3f), Quaternion.identity, blanco);
            Pieza(icono, PrimitiveType.Cylinder, new Vector3(-0.08f, 0.06f, 0.08f), new Vector3(0.06f, 0.06f, 0.06f), Quaternion.identity, rojo);
            Pieza(icono, PrimitiveType.Cylinder, new Vector3(0.08f, 0.06f, 0f), new Vector3(0.06f, 0.06f, 0.06f), Quaternion.identity, azul);
            Pieza(icono, PrimitiveType.Cylinder, new Vector3(-0.02f, 0.06f, -0.09f), new Vector3(0.06f, 0.06f, 0.06f), Quaternion.identity, amarillo);
        }

        static void IconoPez(Transform icono, Material cuerpo, Material ojo)
        {
            Pieza(icono, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.3f, 0.17f, 0.1f), Quaternion.identity, cuerpo);
            Pieza(icono, PrimitiveType.Cube, new Vector3(-0.18f, 0f, 0f), new Vector3(0.11f, 0.11f, 0.03f), Quaternion.Euler(0f, 0f, 45f), cuerpo);
            Pieza(icono, PrimitiveType.Sphere, new Vector3(0.09f, 0.03f, 0.04f), Vector3.one * 0.03f, Quaternion.identity, ojo);
            Pieza(icono, PrimitiveType.Sphere, new Vector3(0.09f, 0.03f, -0.04f), Vector3.one * 0.03f, Quaternion.identity, ojo);
        }

        static void IconoFiguras(Transform icono, Material rojo, Material blanco, Material verde, Material rosa)
        {
            float[] radios = { 0.3f, 0.2f, 0.1f };
            Material[] mats = { rojo, blanco, rojo };
            for (int i = 0; i < radios.Length; i++)
            {
                // diana de dos caras: anillos hacia adelante y hacia atrás
                Pieza(icono, PrimitiveType.Cylinder, Vector3.zero, new Vector3(radios[i], 0.01f + 0.006f * i, radios[i]),
                      Quaternion.Euler(90f, 0f, 0f), mats[i]);
            }
            Pieza(icono, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.09f, 0.09f, 0.02f), Quaternion.Euler(0f, 0f, 45f), verde);
            Pieza(icono, PrimitiveType.Sphere, new Vector3(0.2f, 0.16f, 0f), Vector3.one * 0.07f, Quaternion.identity, rosa);
        }

        // ================= utilidades =================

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
            else Debug.LogWarning("[Menú] No encontré el prefab 'XR Origin (XR Rig)'. Agrégalo a mano a la escena.");
        }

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
            tmp.fontSizeMax = 20f;
            tmp.color = Color.white;
            return tmp;
        }

        static void Pintar(GameObject go, Material m)
        {
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = m;
        }

        static Material Mat(string nombre, Color color)
        {
            if (!AssetDatabase.IsValidFolder("Assets/MenuPrincipal")) AssetDatabase.CreateFolder("Assets", "MenuPrincipal");
            if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets/MenuPrincipal", "Materials");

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
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
