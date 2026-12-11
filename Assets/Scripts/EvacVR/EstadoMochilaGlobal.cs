using System;

namespace EvacVR
{
    /// <summary>
    /// Instantánea serializable del estado de la mochila al finalizar la Escena 1 (Casa),
    /// lista para ser consultada en la Escena 2 (Evacuación / Apocalipsis).
    /// </summary>
    [Serializable]
    public sealed class SnapshotMochila
    {
        public ResultadoEvaluacion Evaluacion;
        public float TiempoPreparacionSegundos;
        public string SalidaUtilizada;
    }

    /// <summary>
    /// Almacenamiento estático ligero entre escenas para persistir el contenido
    /// y la efectividad de la mochila sin duplicar objetos ni depender de toolkits externos.
    /// </summary>
    public static class EstadoMochilaGlobal
    {
        public static SnapshotMochila UltimoSnapshot { get; private set; }
        public static bool TieneDatos => UltimoSnapshot != null && UltimoSnapshot.Evaluacion != null;

        public static void Guardar(ResultadoEvaluacion evaluacion, float tiempoSegundos, string salida)
        {
            UltimoSnapshot = new SnapshotMochila
            {
                Evaluacion = evaluacion,
                TiempoPreparacionSegundos = tiempoSegundos,
                SalidaUtilizada = salida
            };
        }

        public static void Limpiar()
        {
            UltimoSnapshot = null;
        }
    }
}
