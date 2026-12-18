using System.Security.Cryptography;

namespace IskoLink.Models;

public static class SubmissionDocuments
{
    public static async Task<string?> CheckAsync(Application application, string webRoot, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(webRoot, "uploads", "applications", application.ApplicationId.ToString());
        var seen = new Dictionary<string, string>();
        foreach (var requirement in application.Scholarship.Requirements)
        {
            var document = application.Documents.FirstOrDefault(d => d.RequirementId == requirement.RequirementId);
            if (document == null) return $"Attach a file for {requirement.Name} before submitting.";
            try
            {
                var path = Path.Combine(folder, Path.GetFileName(document.FilePath));
                await using var stream = File.OpenRead(path);
                var hash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
                if (seen.TryGetValue(hash, out var previous))
                    return $"“{previous}” and “{requirement.Name}” use the same file. Replace one with a different document, then submit again.";
                seen.Add(hash, requirement.Name);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return $"We couldn't read the file for {requirement.Name}. Upload it again before submitting.";
            }
        }
        return null;
    }
}
