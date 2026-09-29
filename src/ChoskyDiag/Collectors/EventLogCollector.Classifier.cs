using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using ChoskyDiag.Logging;
using ChoskyDiag.Models;


namespace ChoskyDiag.Collectors;

public sealed partial class EventLogCollector
{
    internal static (string Category, string SuspectedArea, string Recommendation) Classify(string log, string provider, int? eventId, string message)
    {
        var logIsSystem = log.Equals("System", StringComparison.OrdinalIgnoreCase);
        var providerLower = provider.ToLowerInvariant();
        var messageLower = message.ToLowerInvariant();

        if (logIsSystem && providerLower.Contains("kernel-power") && eventId == 41)
        {
            return ("Power", "Kernel-Power 41", "Windows se reinició sin apagado limpio. Compatible con corte de luz, fuente, bloqueo duro, temperatura, OC/XMP inestable o reinicio forzado.");
        }

        if (logIsSystem && providerLower.Contains("eventlog") && eventId == 6008)
        {
            return ("Power", "EventLog 6008", "Windows registró que el apagado anterior fue inesperado.");
        }

        if (logIsSystem && providerLower.Contains("kernel-general") && eventId == 12)
        {
            return ("Boot", "Arranque del sistema", "Kernel-General 12 indica que el sistema arrancó.");
        }

        if (logIsSystem && providerLower.Contains("kernel-general") && eventId == 13)
        {
            return ("Shutdown", "Apagado del sistema", "Kernel-General 13 indica apagado del sistema.");
        }

        if (logIsSystem && providerLower.Contains("kernel-boot"))
        {
            if (eventId == 153 &&
                (messageLower.Contains("virtualization-based security") ||
                 messageLower.Contains("vbs") ||
                 messageLower.Contains("security based virtualization")))
            {
                return ("Security/Virtualization", "VBS desactivado", "Kernel-Boot 153 informa estado de VBS/virtualization-based security. No es evento de disco.");
            }

            return ("Boot", "Kernel-Boot", "Evento de arranque/kernel boot. Requiere contexto; aislado suele ser informativo.");
        }

        if (providerLower.Contains("distributedcom"))
        {
            return ("DistributedCOM", "DistributedCOM", "DistributedCOM aislado suele ser ruido de permisos/componentes COM. Solo importa si coincide con síntomas concretos.");
        }

        if (providerLower.Contains("tpm") || messageLower.Contains("trusted platform module"))
        {
            return ("TPM", "TPM", "TPM aislado suele ser informativo o ruido salvo que coincida con BitLocker, arranque seguro o login.");
        }

        if (logIsSystem && providerLower.Contains("user32") && eventId == 1074)
        {
            return ("Shutdown", "Apagado/reinicio iniciado", "User32 1074 indica apagado o reinicio iniciado por usuario o proceso.");
        }

        if (logIsSystem && (providerLower.Contains("bugcheck") || providerLower.Contains("wer-systemerrorreporting")) && eventId == 1001)
        {
            return ("BSOD", "Pantallazo azul", "Hay pantallazo azul registrado. Revisar código, drivers recientes, RAM/XMP, GPU y almacenamiento.");
        }

        if (logIsSystem && providerLower.Contains("whea") && eventId is 17 or 18 or 19)
        {
            return ("Hardware", "Error hardware/WHEA", "Hay eventos WHEA. Puede estar relacionado con estabilidad hardware: CPU, RAM/XMP, PCIe, GPU o voltajes.");
        }

        if (logIsSystem && providerLower.Contains("kernel-processor-power") && eventId == 37)
        {
            return ("CPU Throttling", "Kernel-Processor-Power 37", "El procesador ha sido limitado por firmware/energía/temperatura. Compatible con bajones de FPS tras un rato jugando.");
        }

        if (providerLower.Contains("resource-exhaustion") && eventId == 2004 ||
            messageLower.Contains("resource-exhaustion") ||
            messageLower.Contains("virtual memory") ||
            messageLower.Contains("low virtual memory") ||
            messageLower.Contains("memoria virtual"))
        {
            return ("Memory/OOM", "Resource Exhaustion / memoria virtual", "Windows ha cerrado o limitado programas porque faltaba RAM o archivo de paginación suficiente.");
        }

        if (logIsSystem && IsRealDiskEvent(providerLower, eventId, messageLower))
        {
            return ("Disk", "Disco o sistema de archivos", "Hay eventos de disco/sistema de archivos. Revisar salud profunda de discos manualmente y hacer copia de seguridad si se repiten.");
        }

        if (logIsSystem && providerLower.Contains("display") && eventId == 4123 &&
            (messageLower.Contains("hdr") || messageLower.Contains("high dynamic range")))
        {
            return ("Display/HDR", "HDRSuggestion", "Windows informa que HDR puede activarse. Es informativo y no indica fallo de GPU/driver.");
        }

        if (logIsSystem && providerLower.Contains("display") &&
            (messageLower.Contains("monitor") ||
             messageLower.Contains("display device") ||
             messageLower.Contains("capture") ||
             messageLower.Contains("edid")) &&
            !LooksLikeGpuDriverFailure(providerLower, messageLower))
        {
            return ("Display/Monitor", "Cambio de pantalla/capturadora", "Evento de pantalla/capturadora. No se cuenta como fallo de driver salvo que haya reset/error de driver.");
        }

        if (logIsSystem && LooksLikeGpuTdr(providerLower, eventId, messageLower))
        {
            return ("GPU/Driver TDR", "Driver GPU reset / TDR", "La pantalla negra de 1-2 segundos suele ser Windows reiniciando el driver gráfico porque la GPU/driver tardó demasiado en responder.");
        }

        if (logIsSystem && LooksLikeGpuDriverFailure(providerLower, messageLower))
        {
            return ("GPU/Driver", "GPU o driver gráfico", "Hay eventos relacionados con driver gráfico NVIDIA/GPU. Conviene revisar driver, temperaturas, undervolt/OC y estabilidad.");
        }

        if (log.Contains("WindowsUpdate", StringComparison.OrdinalIgnoreCase) || providerLower.Contains("windowsupdate"))
        {
            return ("Windows Update", "Windows Update", "Windows Update está registrando eventos relevantes. Revisar código de error y últimos updates.");
        }

        if (providerLower.Contains("defender") || log.Contains("Defender", StringComparison.OrdinalIgnoreCase))
        {
            return ("Defender/Security", "Seguridad/Defender", "Windows Defender reporta eventos relevantes. Revisar si son amenazas, errores o solo información.");
        }

        if (providerLower.Contains("windows error reporting") || providerLower.Contains("wer") || eventId == 1001 && log.Equals("Application", StringComparison.OrdinalIgnoreCase))
        {
            return ("Windows Error Reporting", "Windows Error Reporting", "Windows Error Reporting registró un fallo o informe. Importa si se repite o apunta a una app concreta.");
        }

        if ((providerLower.Contains("application error") || eventId == 1000 && log.Equals("Application", StringComparison.OrdinalIgnoreCase)) &&
            (messageLower.Contains("vgm.exe") || messageLower.Contains("riot vanguard") || messageLower.Contains("vanguard")))
        {
            return ("Anticheat Crash", "Riot Vanguard / vgm.exe", "Riot Vanguard / vgm.exe está fallando repetidamente. Es sospechoso habitual para crashes, anticheat y juegos.");
        }

        if (providerLower.Contains("application error") || eventId == 1000 && log.Equals("Application", StringComparison.OrdinalIgnoreCase))
        {
            return ("Application Crash", "Aplicación fallando", "Una aplicación está fallando. Revisar si se repite y actualizar/reparar esa app.");
        }

        if (providerLower.Contains("service control manager") && logIsSystem)
        {
            return ("Service", "Servicio de Windows", "Hay errores de servicios. Revisar si son repetidos y qué servicio los produce.");
        }

        return ("Unknown", "Sin clasificar", "Evento relevante sin clasificación específica. Revisar mensaje y repetición.");
    }


    private static bool IsRealDiskEvent(string providerLower, int? eventId, string messageLower)
    {
        if (providerLower.Contains("kernel-boot"))
        {
            return false;
        }

        if (providerLower.Contains("disk") ||
            providerLower.Contains("ntfs") ||
            providerLower.Contains("storahci") ||
            providerLower.Contains("stornvme") ||
            providerLower.Contains("nvme") ||
            providerLower.Contains("volmgr"))
        {
            return true;
        }

        return eventId is 7 or 11 or 51 or 153 or 157 &&
               (messageLower.Contains("disk") ||
                messageLower.Contains("ntfs") ||
                messageLower.Contains("storage") ||
                messageLower.Contains("storahci") ||
                messageLower.Contains("stornvme") ||
                messageLower.Contains("nvme") ||
                messageLower.Contains("volume") ||
                messageLower.Contains("i/o") ||
                messageLower.Contains("bad block"));
    }


    private static bool LooksLikeGpuDriverFailure(string providerLower, string messageLower)
    {
        if (providerLower.Contains("nvlddmkm") || messageLower.Contains("nvlddmkm"))
        {
            return true;
        }

        if (!providerLower.Contains("display"))
        {
            return false;
        }

        return messageLower.Contains("driver stopped responding") ||
               messageLower.Contains("display driver") && messageLower.Contains("recovered") ||
               messageLower.Contains("display driver") && messageLower.Contains("failed") ||
               messageLower.Contains("tdr") ||
               messageLower.Contains("reset") && messageLower.Contains("driver");
    }


    private static bool LooksLikeGpuTdr(string providerLower, int? eventId, string messageLower)
    {
        return providerLower.Contains("nvlddmkm") ||
               providerLower.Contains("amdkmdag") ||
               providerLower.Contains("atikmdag") ||
               providerLower.Contains("igdkmd64") ||
               messageLower.Contains("nvlddmkm") ||
               messageLower.Contains("amdkmdag") ||
               messageLower.Contains("atikmdag") ||
               messageLower.Contains("igdkmd64") ||
               eventId == 4101 && providerLower.Contains("display") ||
               messageLower.Contains("display driver stopped responding") ||
               messageLower.Contains("tdr") ||
               messageLower.Contains("driver timeout") ||
               messageLower.Contains("driver reset");
    }


}
