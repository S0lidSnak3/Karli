using System.Collections;
using UnityEngine;

namespace Karli.MenuPrincipal
{
    /// <summary>
    /// Recalcula la luz ambiental y los reflejos a partir del cielo cuando se carga una escena.
    /// Sin esto, las escenas que se abren desde el menú se ven oscuras porque no traen la iluminación generada.
    /// </summary>
    public class ActualizarIluminacion : MonoBehaviour
    {
        IEnumerator Start()
        {
            // Esperar un cuadro para que la escena ya sea la activa
            yield return null;
            DynamicGI.UpdateEnvironment();
            Destroy(gameObject);
        }
    }
}
