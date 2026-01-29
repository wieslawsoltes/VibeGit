using System.Text.RegularExpressions;
using Ledger.Core;
using Microsoft.Extensions.Logging;

namespace Ledger.Insights;

public sealed class ErdParserService
{
    private readonly ILogger<ErdParserService> _logger;

    public ErdParserService(ILogger<ErdParserService> logger)
    {
        _logger = logger;
    }

    public async Task<ErdSchema?> ParseAsync(string repoPath, CancellationToken cancellationToken = default)
    {
        var file = FindMermaidFile(repoPath);
        if (file is null)
        {
            _logger.LogInformation("No Mermaid ERD file found.");
            return null;
        }

        var content = await File.ReadAllTextAsync(file, cancellationToken);
        return ParseMermaid(content, file);
    }

    private ErdSchema ParseMermaid(string content, string source)
    {
        var entities = new List<ErdEntity>();
        var relationships = new List<ErdRelationship>();

        var entityMatches = Regex.Matches(content, @"(\w+)\s*\{([^}]*)\}", RegexOptions.Multiline);
        foreach (Match match in entityMatches)
        {
            var name = match.Groups[1].Value;
            var body = match.Groups[2].Value;
            var attributes = new List<ErdAttribute>();
            foreach (var line in body.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    var type = parts[0];
                    var attrName = parts[1];
                    var constraints = parts.Skip(2).ToList();
                    attributes.Add(new ErdAttribute(attrName, type, constraints));
                }
            }

            entities.Add(new ErdEntity(name, attributes));
        }

        var relationshipMatches = Regex.Matches(content, @"(\w+)\s+([|}o.{-]+)\s+(\w+)\s*:?\s*(.*)", RegexOptions.Multiline);
        foreach (Match match in relationshipMatches)
        {
            var from = match.Groups[1].Value;
            var cardinality = match.Groups[2].Value.Trim();
            var to = match.Groups[3].Value;
            var label = match.Groups[4].Value.Trim();
            relationships.Add(new ErdRelationship(from, to, cardinality, label));
        }

        return new ErdSchema("mermaid", source, entities, relationships);
    }

    private static string? FindMermaidFile(string repoPath)
    {
        var patterns = new[] { "*.mmd", "*.mermaid", "*.erd.md" };
        foreach (var pattern in patterns)
        {
            var files = Directory.GetFiles(repoPath, pattern, SearchOption.AllDirectories);
            if (files.Length > 0)
            {
                return files[0];
            }
        }

        return null;
    }
}
