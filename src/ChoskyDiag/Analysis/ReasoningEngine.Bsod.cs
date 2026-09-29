using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed partial class ReasoningEngine
{
    private static IReadOnlyList<BsodInsight> BuildBsodIntelligence(ReasoningContext c)
    {
        var insights = new List<BsodInsight>();
        AddBsod(insights, c, "nvlddmkm", "Driver NVIDIA", "nvlddmkm.sys pertenece al driver NVIDIA.", new[] { "driver defectuoso", "GPU inestable", "OC/undervolt", "temperatura", "overlay" });
        AddBsod(insights, c, "amdkmdag", "Driver AMD", "amdkmdag.sys pertenece al driver AMD Radeon.", new[] { "driver AMD", "Adrenalin", "GPU inestable", "OC/undervolt", "temperatura" });
        AddBsod(insights, c, "atikmdag", "Driver AMD", "atikmdag.sys pertenece al driver AMD Radeon.", new[] { "driver AMD", "Adrenalin", "GPU inestable", "OC/undervolt", "temperatura" });
        AddBsod(insights, c, "igdkmd64", "Driver Intel Graphics", "igdkmd64.sys pertenece al driver Intel Graphics.", new[] { "driver Intel iGPU/Arc", "driver OEM", "salida de vídeo" });
        AddBsod(insights, c, "vgk.sys", "Riot Vanguard", "vgk.sys pertenece a Riot Vanguard.", new[] { "anticheat", "juegos", "driver kernel de Vanguard" });
        AddBsod(insights, c, "vgm.exe", "Riot Vanguard", "vgm.exe está relacionado con Riot Vanguard.", new[] { "anticheat", "juegos", "servicio/proceso Vanguard" });
        AddBsod(insights, c, "BEDaisy", "BattlEye", "BEDaisy.sys pertenece a BattlEye.", new[] { "anticheat", "juegos", "driver kernel BattlEye" });
        AddBsod(insights, c, "EasyAntiCheat", "Easy Anti Cheat", "EasyAntiCheat está relacionado con Easy Anti Cheat.", new[] { "anticheat", "juegos", "driver/servicio EAC" });
        AddBsod(insights, c, "memory_corruption", "Memoria/corrupción", "memory_corruption es compatible con RAM/XMP inestable o drivers escribiendo mal memoria.", new[] { "RAM/XMP", "driver kernel", "anticheat", "GPU/driver" });
        AddBsod(insights, c, "ntoskrnl", "Kernel Windows genérico", "ntoskrnl.exe suele aparecer como componente central del sistema y no identifica por sí solo la causa raíz.", new[] { "módulo genérico", "requiere minidump completo", "no culpar directamente a Windows" });
        return insights;
    }
}
