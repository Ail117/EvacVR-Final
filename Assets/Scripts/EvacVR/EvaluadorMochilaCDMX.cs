using System;
using System.Collections.Generic;
using UnityEngine;

namespace EvacVR
{
    /// <summary>
    /// Resultado inmutable de la evaluación de una Mochila de Vida
    /// conforme a las guías oficiales de SGIRPC CDMX y CENAPRED (supervivencia 72 h).
    /// </summary>
    [Serializable]
    public sealed class ResultadoEvaluacion
    {
        public int Puntos;
        public int UtilesGuardados;
        public int TotalUtilesEscena;
        public int DistractoresGuardados;
        public float PorcentajeEfectividad;
        public string NivelPreparacion;
        public string RecomendacionOficial;
        public List<string> GuardadosUtiles = new List<string>();
        public List<string> OlvidadosUtiles = new List<string>();
        public List<string> DistractoresElegidos = new List<string>();
    }

    /// <summary>
    /// Calcula el puntaje, inventario detallado y porcentaje de efectividad (0-100%)
    /// leyendo directamente el estado real de <see cref="Mochila"/> sin duplicarlo.
    /// </summary>
    public static class EvaluadorMochilaCDMX
    {
        /// <summary>
        /// Penalización porcentual por cada objeto distractor guardado (peso/volumen innecesario).
        /// </summary>
        public const float PenalizacionPorDistractor = 10f;

        /// <summary>
        /// Lista oficial resumida de referencia (SGIRPC CDMX / CENAPRED) para la pantalla inicial.
        /// </summary>
        public static readonly string[] ListaOficialResumen =
        {
            "Agua embotellada (sin gas, 72 h)",
            "Alimentos no perecederos (enlatados, barras energéticas)",
            "Linterna y pilas de repuesto",
            "Radio portátil de pilas y batería externa (power bank)",
            "Silbato de emergencia y navaja multiusos",
            "Botiquín de primeros auxilios y artículos de aseo",
            "Documentos importantes en bolsa impermeable y efectivo",
            "Cobija térmica / muda de ropa resistente"
        };

        public static ResultadoEvaluacion Evaluar(Mochila mochila, IReadOnlyList<ObjetoRecogible> catalogoEscena)
        {
            var resultado = new ResultadoEvaluacion();
            if (mochila == null)
            {
                resultado.NivelPreparacion = "Sin mochila";
                resultado.RecomendacionOficial = "Debes llevar tu Mochila de Vida al evacuar.";
                return resultado;
            }

            resultado.Puntos = mochila.Puntos;
            resultado.UtilesGuardados = mochila.Utiles;
            resultado.DistractoresGuardados = mochila.Distractores;

            // Clasificar lo que el jugador guardó leyendo directamente de Mochila.Contenido
            foreach (ObjetoRecogible item in mochila.Contenido)
            {
                if (item == null) continue;
                string etiqueta = string.IsNullOrWhiteSpace(item.Nombre) ? item.gameObject.name : item.Nombre;
                if (item.EsUtil)
                    resultado.GuardadosUtiles.Add(etiqueta);
                else
                    resultado.DistractoresElegidos.Add(etiqueta);
            }

            // Detectar útiles disponibles en la escena y cuáles se olvidaron
            int totalUtiles = 0;
            if (catalogoEscena != null)
            {
                foreach (ObjetoRecogible item in catalogoEscena)
                {
                    if (item == null || !item.EsUtil) continue;
                    totalUtiles++;
                    if (!mochila.Contiene(item))
                    {
                        string etiqueta = string.IsNullOrWhiteSpace(item.Nombre) ? item.gameObject.name : item.Nombre;
                        resultado.OlvidadosUtiles.Add(etiqueta);
                    }
                }
            }

            // Respaldo si no se pasó catálogo: usar los guardados como base mínima
            resultado.TotalUtilesEscena = Mathf.Max(totalUtiles, resultado.UtilesGuardados);

            float cobertura = resultado.TotalUtilesEscena > 0
                ? (resultado.UtilesGuardados / (float)resultado.TotalUtilesEscena) * 100f
                : 0f;

            float penalizacion = resultado.DistractoresGuardados * PenalizacionPorDistractor;
            resultado.PorcentajeEfectividad = Mathf.Clamp(Mathf.Round(cobertura - penalizacion), 0f, 100f);

            resultado.NivelPreparacion = ClasificarNivel(resultado.PorcentajeEfectividad);
            resultado.RecomendacionOficial = GenerarRecomendacion(resultado);
            return resultado;
        }

        private static string ClasificarNivel(float porcentaje)
        {
            if (porcentaje >= 85f) return "Óptima (Preparado 72 h)";
            if (porcentaje >= 60f) return "Aceptable";
            if (porcentaje >= 30f) return "Insuficiente";
            return "Crítica";
        }

        private static string GenerarRecomendacion(ResultadoEvaluacion r)
        {
            if (r.OlvidadosUtiles.Count == 0 && r.DistractoresGuardados == 0 && r.TotalUtilesEscena > 0)
                return "Excelente preparación conforme a la guía de Mochila de Vida (SGIRPC CDMX).";

            if (r.DistractoresGuardados > 0 && r.OlvidadosUtiles.Count > 0)
                return "Evita objetos distractores que añaden peso y prioriza los suministros esenciales faltantes.";

            if (r.DistractoresGuardados > 0)
                return "Incluiste todos los esenciales, pero cargaste distractores que restan movilidad.";

            return "Faltaron suministros clave para las primeras 72 horas; revisa la lista SGIRPC CDMX.";
        }
    }
}
