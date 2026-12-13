using System.IO;
using System.Linq;
using Karli.Calculo;
using Karli.Memorama;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Karli.Calculo.EditorTools
{
    /// <summary>
    /// Menú: Karli > Crear escena Cálculo encadenado
    /// Genera Assets/Scenes/CalculoEncadenado.unity con XR Origin, mesa con 10 peces, cubeta, botones y panel.
    /// </summary>
    public static class CalculoSceneBuilder
    {
        const string RutaEscena = "Assets/Scenes/CalculoEncadenado.unity";
        const string CarpetaMateriales = "Assets/CalculoEncadenado/Materials";
        const string RutaXROrigin = "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        // Medidas en metros (ajústalas a la altura de los niños)
        const float AlturaMesa = 0.65f;
        const float ZMesa = 0.5f;
        const float ZCubeta = 1.15f;        // distancia de la cubeta al niño
        const float RadioCubeta = 0.24f;
        const float AltoCubeta = 0.3f;
        const float ZPanel = 1.6f;

        static readonly Color[] ColoresPeces =
        {
            new Color(1f, 0.6f, 0.55f), new Color(1f, 0.8f, 0.45f), new Color(1f, 0.95f, 0.5f),
            new Color(0.65f, 0.95f, 0.6f), new Color(0.55f, 0.9f, 0.9f), new Color(0.6f, 0.75f, 1f),
            new Color(0.8f, 0.65f, 1f), new Color(1f, 0.65f, 0.9f), new Color(0.85f, 0.85f, 0.85f),
            new Color(1f, 0.7f, 0.4f),
        };

        [MenuItem("Karli/Crear escena Cálculo encadenado")]
        public static void Crear()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(RutaEscena) &&
                !EditorUtility.DisplayDialog("Cálculo encadenado", $"{RutaEscena} ya existe. ¿Reemplazarla?", "Reemplazar", "Cancelar"))
                return;

            var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Materiales ----------
            var matPiso = Mat("Piso", new Color(0.45f, 0.65f, 0.75f));
            var matMesa = Mat("Mesa", new Color(0.75f, 0.55f, 0.35f));
            var matCubeta = Mat("Cubeta", new Color(0.2f, 0.55f, 0.95f));
            var matOjo = Mat("Ojo", new Color(0.05f, 0.05f, 0.08f));
            var matBoton = Mat("Boton", new Color(0.15f, 0.6f, 1f));
            var matPanel = Mat("Panel", new Color(0.08f, 0.1f, 0.2f));
            var matBarraFondo = Mat("BarraFondo", new Color(0.25f, 0.28f, 0.4f));
            var matBarra = Mat("Barra", new Color(0.2f, 0.9f, 0.4f));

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

            var raiz = new GameObject("CalculoEncadenado");

            var mesa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesa.name = "Mesa";
            mesa.transform.SetParent(raiz.transform);
            mesa.transform.position = new Vector3(0f, AlturaMesa / 2f, ZMesa);
            mesa.transform.localScale = new Vector3(1.4f, AlturaMesa, 0.5f);
            Pintar(mesa, matMesa);

            // ---------- Lugares y peces (2 filas de 5) ----------
            var lugares = new Transform[10];
            var peces = new PezNumero[10];
            for (int i = 0; i < 10; i++)
            {
                int fila = i / 5, col = i % 5;
                var l = new GameObject($"Lugar_{i + 1}");
                l.transform.SetParent(raiz.transform);
                l.transform.SetPositionAndRotation(
                    new Vector3((col - 2) * 0.19f, AlturaMesa + 0.023f, ZMesa - 0.11f + fila * 0.21f),
                    Quaternion.Euler(90f, 0f, 0f)); // acostado, con el número hacia arriba
                lugares[i] = l.transform;

                var matPez = Mat($"Pez_{i + 1}", ColoresPeces[i % ColoresPeces.Length]);
                peces[i] = CrearPez(i + 1, raiz.transform, l.transform, matPez, matOjo);
            }

            // ---------- Cubeta ----------
            var cubetaGO = new GameObject("Cubeta");
            cubetaGO.transform.SetParent(raiz.transform);
            cubetaGO.transform.position = new Vector3(0f, 0f, ZCubeta);

            var partes = new System.Collections.Generic.List<Renderer>();
            var fondo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            fondo.name = "Fondo";
            Object.DestroyImmediate(fondo.GetComponent<Collider>());
            fondo.transform.SetParent(cubetaGO.transform, false);
            fondo.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            fondo.transform.localScale = new Vector3(RadioCubeta * 2.05f, 0.01f, RadioCubeta * 2.05f);
            fondo.AddComponent<BoxCollider>();
            Pintar(fondo, matCubeta);
            partes.Add(fondo.GetComponent<Renderer>());

            const int tablas = 16;
            float anchoTabla = 2f * RadioCubeta * Mathf.Tan(Mathf.PI / tablas) * 1.15f;
            for (int i = 0; i < tablas; i++)
            {
                float ang = i * 360f / tablas;
                float rad = ang * Mathf.Deg2Rad;
                var tabla = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tabla.name = $"Pared_{i}";
                tabla.transform.SetParent(cubetaGO.transform, false);
                tabla.transform.localPosition = new Vector3(Mathf.Sin(rad) * RadioCubeta, AltoCubeta / 2f, Mathf.Cos(rad) * RadioCubeta);
                tabla.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                tabla.transform.localScale = new Vector3(anchoTabla, AltoCubeta, 0.015f);
                Pintar(tabla, matCubeta);
                partes.Add(tabla.GetComponent<Renderer>());
            }

            var boca = new GameObject("Boca");
            boca.transform.SetParent(cubetaGO.transform, false);
            boca.transform.localPosition = new Vector3(0f, AltoCubeta, 0f);

            var zona = cubetaGO.AddComponent<BoxCollider>();
            zona.isTrigger = true;
            zona.center = new Vector3(0f, 0.12f, 0f);
            zona.size = new Vector3(RadioCubeta * 1.5f, 0.2f, RadioCubeta * 1.5f);

            var cubeta = cubetaGO.AddComponent<CubetaRespuesta>();
            cubeta.boca = boca.transform;
            cubeta.partes = partes.ToArray();

            // ---------- Botones ----------
            var botonPrincipal = CrearBoton("BotonPrincipal", raiz.transform,
                new Vector3(0.6f, AlturaMesa + 0.025f, ZMesa - 0.11f), "COMENZAR", matBoton);
            var botonNivel = CrearBoton("BotonNivel", raiz.transform,
                new Vector3(0.6f, AlturaMesa + 0.025f, ZMesa + 0.1f), "NIVEL 1", matBoton);

            // ---------- Panel ----------
            float yPanel = 1.28f;
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Panel";
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            panel.transform.SetParent(raiz.transform);
            panel.transform.position = new Vector3(0f, yPanel, ZPanel);
            panel.transform.localScale = new Vector3(1.25f, 0.55f, 1f);
            Pintar(panel, matPanel);

            var textoOperacion = CrearTexto("TextoOperacion", raiz.transform,
                new Vector3(0f, yPanel + 0.13f, ZPanel - 0.01f), Quaternion.identity, new Vector2(1.15f, 0.26f));
            textoOperacion.fontStyle = FontStyles.Bold;
            textoOperacion.text = "Cálculo encadenado";
            var textoCamino = CrearTexto("TextoCamino", raiz.transform,
                new Vector3(0f, yPanel - 0.05f, ZPanel - 0.01f), Quaternion.identity, new Vector2(1.15f, 0.07f));
            textoCamino.color = new Color(0.8f, 0.9f, 1f);
            var textoInfo = CrearTexto("TextoInfo", raiz.transform,
                new Vector3(0f, yPanel - 0.21f, ZPanel - 0.01f), Quaternion.identity, new Vector2(1.15f, 0.07f));
            textoInfo.color = new Color(0.85f, 0.9f, 1f);

            // Barra de progreso
            const float anchoBarra = 1f;
            var barraFondo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barraFondo.name = "BarraFondo";
            Object.DestroyImmediate(barraFondo.GetComponent<Collider>());
            barraFondo.transform.SetParent(raiz.transform);
            barraFondo.transform.position = new Vector3(0f, yPanel - 0.13f, ZPanel - 0.012f);
            barraFondo.transform.localScale = new Vector3(anchoBarra, 0.035f, 0.005f);
            Pintar(barraFondo, matBarraFondo);

            var ancla = new GameObject("BarraAncla");
            ancla.transform.SetParent(raiz.transform);
            ancla.transform.position = new Vector3(-anchoBarra / 2f, yPanel - 0.13f, ZPanel - 0.018f);
            var relleno = GameObject.CreatePrimitive(PrimitiveType.Cube);
            relleno.name = "BarraRelleno";
            Object.DestroyImmediate(relleno.GetComponent<Collider>());
            relleno.transform.SetParent(ancla.transform, false);
            relleno.transform.localScale = new Vector3(0.001f, 0.035f, 0.005f);
            Pintar(relleno, matBarra);

            // ---------- Manager ----------
            var manager = new GameObject("CalculoManager").AddComponent<CalculoManager>();
            manager.peces = peces;
            manager.lugares = lugares;
            manager.cubeta = cubeta;
            manager.botonPrincipal = botonPrincipal;
            manager.botonNivel = botonNivel;
            manager.textoOperacion = textoOperacion;
            manager.textoCamino = textoCamino;
            manager.textoInfo = textoInfo;
            manager.barraRelleno = relleno.transform;
            manager.anchoBarra = anchoBarra;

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
            Debug.Log($"[Cálculo] Escena creada en {RutaEscena}");
        }

        // ================= piezas =================

        static PezNumero CrearPez(int numero, Transform padre, Transform lugar, Material matCuerpo, Material matOjo)
        {
            var raiz = new GameObject($"Pez_{numero}");
            raiz.transform.SetParent(padre);
            raiz.transform.SetPositionAndRotation(lugar.position, lugar.rotation);

            // Cuerpo (óvalo), la cabeza mira hacia +X
            var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cuerpo.name = "Cuerpo";
            Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
            cuerpo.transform.SetParent(raiz.transform, false);
            cuerpo.transform.localScale = new Vector3(0.12f, 0.065f, 0.04f);
            Pintar(cuerpo, matCuerpo);

            // Cola (rombo)
            var cola = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cola.name = "Cola";
            Object.DestroyImmediate(cola.GetComponent<Collider>());
            cola.transform.SetParent(raiz.transform, false);
            cola.transform.localPosition = new Vector3(-0.072f, 0f, 0f);
            cola.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            cola.transform.localScale = new Vector3(0.042f, 0.042f, 0.012f);
            Pintar(cola, matCuerpo);

            // Aleta de arriba
            var aleta = GameObject.CreatePrimitive(PrimitiveType.Cube);
            aleta.name = "Aleta";
            Object.DestroyImmediate(aleta.GetComponent<Collider>());
            aleta.transform.SetParent(raiz.transform, false);
            aleta.transform.localPosition = new Vector3(-0.005f, 0.03f, 0f);
            aleta.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
            aleta.transform.localScale = new Vector3(0.04f, 0.02f, 0.008f);
            Pintar(aleta, matCuerpo);

            // Ojos (uno de cada lado)
            foreach (float lado in new[] { -1f, 1f })
            {
                var ojo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ojo.name = "Ojo";
                Object.DestroyImmediate(ojo.GetComponent<Collider>());
                ojo.transform.SetParent(raiz.transform, false);
                ojo.transform.localPosition = new Vector3(0.038f, 0.01f, 0.016f * lado);
                ojo.transform.localScale = Vector3.one * 0.012f;
                Pintar(ojo, matOjo);
            }

            // Número en ambos lados
            for (int lado = 0; lado < 2; lado++)
            {
                float z = lado == 0 ? -0.0205f : 0.0205f;
                var rot = lado == 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                var tmp = CrearTexto(lado == 0 ? "NumeroA" : "NumeroB", raiz.transform, Vector3.zero, Quaternion.identity,
                                     new Vector2(0.065f, 0.05f));
                tmp.transform.localPosition = new Vector3(-0.008f, 0f, z);
                tmp.transform.localRotation = rot;
                tmp.text = numero.ToString();
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = new Color(0.1f, 0.1f, 0.18f);
            }

            var col = raiz.AddComponent<BoxCollider>();
            col.center = new Vector3(-0.015f, 0f, 0f);
            col.size = new Vector3(0.17f, 0.065f, 0.04f);

            var rb = raiz.AddComponent<Rigidbody>();
            rb.mass = 0.15f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var grab = raiz.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.throwOnDetach = true;

            var pez = raiz.AddComponent<PezNumero>();
            pez.numero = numero;
            pez.alturaMinima = 0.2f;
            return pez;
        }

        static BotonMemorama CrearBoton(string nombre, Transform padre, Vector3 posicion, string texto, Material mat)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre);
            go.transform.position = posicion;
            var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cuerpo.name = "Cuerpo";
            cuerpo.transform.SetParent(go.transform, false);
            cuerpo.transform.localScale = new Vector3(0.15f, 0.05f, 0.09f);
            Pintar(cuerpo, mat);
            var etiqueta = CrearTexto("Etiqueta", go.transform, Vector3.zero, Quaternion.identity, new Vector2(0.14f, 0.08f));
            etiqueta.transform.localPosition = new Vector3(0f, 0.0265f, 0f);
            etiqueta.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            etiqueta.text = texto;
            etiqueta.fontStyle = FontStyles.Bold;
            go.AddComponent<XRSimpleInteractable>();
            var boton = go.AddComponent<BotonMemorama>();
            boton.etiqueta = etiqueta;
            boton.cuerpo = cuerpo.GetComponent<Renderer>();
            return boton;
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
            else Debug.LogWarning("[Cálculo] No encontré el prefab 'XR Origin (XR Rig)'. Agrégalo a mano a la escena.");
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

        static Material Mat(string nombre, Color color)
        {
            if (!AssetDatabase.IsValidFolder("Assets/CalculoEncadenado")) AssetDatabase.CreateFolder("Assets", "CalculoEncadenado");
            if (!AssetDatabase.IsValidFolder(CarpetaMateriales)) AssetDatabase.CreateFolder("Assets/CalculoEncadenado", "Materials");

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
