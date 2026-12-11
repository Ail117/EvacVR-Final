using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace EvacVR
{
    public enum TipoDispositivoEntrada
    {
        PC,
        VR
    }

    /// <summary>
    /// Detecta automáticamente si el usuario ejecuta EvacVR en PC (teclado y mouse)
    /// o en un visor de Realidad Virtual con mandos (ej. Meta Quest 3S / OpenXR),
    /// usando exclusivamente las APIs nativas de UnityEngine.XR (sin XR Interaction Toolkit).
    /// </summary>
    public static class DetectorDispositivoVR
    {
        private static readonly List<InputDevice> bufferDispositivos = new List<InputDevice>();

        public static bool EsModoVR
        {
            get
            {
                if (XRSettings.isDeviceActive) return true;

                bufferDispositivos.Clear();
                InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, bufferDispositivos);
                if (bufferDispositivos.Count > 0) return true;

                bufferDispositivos.Clear();
                InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.Controller, bufferDispositivos);
                return bufferDispositivos.Count > 0;
            }
        }

        public static TipoDispositivoEntrada DispositivoActivo =>
            EsModoVR ? TipoDispositivoEntrada.VR : TipoDispositivoEntrada.PC;

        public static string NombreDispositivoDetectado
        {
            get
            {
                if (!EsModoVR) return "PC · Teclado y Mouse";

                bufferDispositivos.Clear();
                InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, bufferDispositivos);
                if (bufferDispositivos.Count > 0 && !string.IsNullOrWhiteSpace(bufferDispositivos[0].name))
                    return "VR · " + bufferDispositivos[0].name;

                if (!string.IsNullOrWhiteSpace(XRSettings.loadedDeviceName))
                    return "VR · " + XRSettings.loadedDeviceName;

                return "VR · Meta Quest / OpenXR";
            }
        }

        public static string ObtenerTablaControles(TipoDispositivoEntrada tipo)
        {
            if (tipo == TipoDispositivoEntrada.VR)
            {
                return
                    "<b>CONTROLES EN REALIDAD VIRTUAL (Meta Quest 3S / Mandos Touch)</b>\n\n" +
                    "• <b>Joystick izquierdo:</b> Caminar por la casa y zona de evacuación\n" +
                    "• <b>Joystick derecho:</b> Girar la cámara suavemente (Snap Turn)\n" +
                    "• <b>Gatillo o Grip derecho (mantener):</b> Agarrar objeto apuntado\n" +
                    "• <b>Acercar mano a la mochila y soltar:</b> Guardar objeto en la mochila\n" +
                    "• <b>Botón A / X:</b> Equipar o dejar la Mochila de Vida\n" +
                    "• <b>Botón B / Y:</b> Encender/apagar luces o finalizar preparación\n" +
                    "• <b>Botón Menú (mando izquierdo):</b> Pausar simulación";
            }

            return
                "<b>CONTROLES EN PC (Teclado y Mouse)</b>\n\n" +
                "• <b>W A S D / Flechas:</b> Caminar por los cuartos de la casa\n" +
                "• <b>Mouse:</b> Mirar alrededor y apuntar a objetos\n" +
                "• <b>Clic izquierdo (mantener):</b> Agarrar objeto\n" +
                "• <b>Arrastrar hacia la mochila y soltar Clic:</b> Guardar objeto automáticamente\n" +
                "• <b>Tecla E:</b> Equipar o dejar la Mochila de Vida (toggle)\n" +
                "• <b>Tecla G:</b> Confirmar mochila lista e ir a Evacuación (Escena 1)\n" +
                "• <b>Tecla L:</b> Encender o apagar luces junto a un apagador\n" +
                "• <b>Tecla Esc:</b> Abrir menú de pausa";
        }

        public static string ObtenerDescripcionAplicacion()
        {
            return
                "<b>Simulador de Preparación y Evacuación en Emergencia (EvacVR)</b>\n\n" +
                "<b>Finalidad:</b> Entrenar de forma práctica e inmersiva la preparación de la " +
                "<b>Mochila de Vida</b> conforme a las guías oficiales de la <b>SGIRPC CDMX</b> y el " +
                "<b>CENAPRED</b> para las primeras 72 horas ante un desastre o contingencia.\n\n" +
                "<b>Flujo del simulador:</b>\n" +
                "1. <b>Escena 1 · Preparación en casa:</b> Explora los cuartos, identifica los suministros esenciales " +
                "(agua, botiquín, linterna, pilas, comida, cinta, encendedor, papel, ropa) evitando distractores, " +
                "guárdalos en tu mochila y confírmala.\n" +
                "2. <b>Escena 2 · Evacuación:</b> Toma tu mochila ya preparada y evacua hasta la zona segura " +
                "para recibir tu porcentaje final de efectividad de supervivencia.";
        }
    }
}
