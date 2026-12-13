using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Karli.Figuras
{
    /// <summary>Cualquier cosa a la que se le puede disparar con la pistola.</summary>
    public interface IDisparable
    {
        void RecibirDisparo();
    }

    /// <summary>Utilidades compartidas (colores de material y sonidos sintetizados).</summary>
    public static class UtilFiguras
    {
        public static void PonerColor(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        /// <summary>Genera un sonido sencillo con tonos seguidos (no necesita archivos de audio).</summary>
        public static AudioClip CrearTonos(string nombre, float[] frecuencias, float duracionTono, bool barrido = false)
        {
            const int rate = 44100;
            int porTono = Mathf.RoundToInt(rate * duracionTono);
            var datos = new float[porTono * frecuencias.Length];
            for (int t = 0; t < frecuencias.Length; t++)
            {
                double fase = 0;
                for (int i = 0; i < porTono; i++)
                {
                    float k = (float)i / porTono;
                    float f = barrido ? Mathf.Lerp(frecuencias[t], frecuencias[t] * 0.4f, k) : frecuencias[t];
                    fase += 2.0 * Math.PI * f / rate;
                    float env = Mathf.Min(1f, i / (rate * 0.004f)) * (1f - k);
                    datos[t * porTono + i] = (float)Math.Sin(fase) * env * 0.6f;
                }
            }
            var clip = AudioClip.Create(nombre, datos.Length, 1, rate, false);
            clip.SetData(datos, 0);
            return clip;
        }
    }
}
