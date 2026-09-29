using ChoskyDiag.Analysis;

namespace ChoskyDiag.Personality;

public sealed class TemplateRenderer
{
    public string Render(Issue issue, PersonalityMode mode)
    {
        if (!LocalTemplates.Templates.TryGetValue(issue.Code, out var modes) || !modes.TryGetValue(mode, out var template))
        {
            template = issue.Message;
        }

        foreach (var pair in issue.Data)
        {
            template = template.Replace("{" + pair.Key + "}", pair.Value, StringComparison.OrdinalIgnoreCase);
        }

        return template;
    }
}
