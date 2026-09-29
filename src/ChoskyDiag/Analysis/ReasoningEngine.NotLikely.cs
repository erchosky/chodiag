using ChoskyDiag.Models;

namespace ChoskyDiag.Analysis;

public sealed partial class ReasoningEngine
{
    private static IReadOnlyList<string> BuildNotLikelyProblems(ReasoningContext c)
    {
        var lines = new List<string>();
        if (c.Codes.Contains("ISSUE_GPU_TEMP_OK")) lines.Add("✓ Temperaturas GPU actuales correctas.");
        if (c.Codes.Contains("ISSUE_GPU_HOTSPOT_DELTA_OK")) lines.Add("✓ Delta GPU Core/Hotspot normal en esta lectura.");
        if (c.Codes.Contains("ISSUE_SSD_TEMP_OK")) lines.Add("✓ Temperaturas SSD disponibles correctas.");
        if (c.Network.Health.Score >= 75 && c.Network.PacketLossPercent == 0 && c.Network.JitterMs < 15) lines.Add("✓ Red estable en los tests ejecutados.");
        if (c.Codes.Contains("ISSUE_GPU_DRIVER_RECENT")) lines.Add("✓ Driver GPU parece reciente.");
        if (c.WheaCount == 0) lines.Add("✓ No hay evidencia WHEA reciente en los eventos leídos.");
        if (c.Codes.Contains("ISSUE_RAM_OK")) lines.Add("✓ RAM detectada/configurada sin alerta clara en esta lectura.");
        if (c.Streaming.GeneralScore >= 75) lines.Add($"✓ El PC parece capaz para streaming en el perfil {c.Streaming.RecommendedSetup.Resolution} según Streaming Health.");
        return lines.Count == 0 ? new[] { "No hay descartes fuertes con los datos disponibles." } : lines;
    }
}
