using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SnapForge.Core.Capture;

namespace SnapForge.Core.FileNaming;

/// <summary>
/// Renders ShareX-inspired filename templates such as
/// <c>{date:yyyy-MM-dd}_{time:HHmmss}_{counter}</c>.
/// </summary>
/// <remarks>
/// Supported tokens:
/// <list type="bullet">
///   <item><c>{date}</c> / <c>{date:&lt;format&gt;}</c> — capture timestamp (local).</item>
///   <item><c>{time}</c> / <c>{time:&lt;format&gt;}</c> — same as date with default <c>HHmmss</c>.</item>
///   <item><c>{datetime}</c> — ISO-8601-ish <c>yyyy-MM-ddTHH-mm-ss</c>.</item>
///   <item><c>{counter}</c> / <c>{counter:000}</c> — monotonic counter.</item>
///   <item><c>{mode}</c> — <see cref="CaptureMode"/> name.</item>
///   <item><c>{window}</c> — captured window title (or empty).</item>
///   <item><c>{process}</c> — owning process name (or empty).</item>
///   <item><c>{width}</c> / <c>{height}</c> — capture pixel dimensions.</item>
///   <item><c>{user}</c> / <c>{machine}</c> — environment user / machine name.</item>
///   <item><c>{guid}</c> — short 8-hex-character guid (per render).</item>
/// </list>
/// Unknown tokens are left untouched.
/// All produced segments are sanitized so no path-invalid characters leak through.
/// </remarks>
public sealed class FileNameTemplate
{
    private static readonly Regex TokenRegex = new(
        @"\{(?<name>[a-zA-Z][a-zA-Z0-9_]*)(?::(?<format>[^{}]*))?\}",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public string Template { get; }

    public FileNameTemplate(string template)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            throw new ArgumentException("Template must not be empty.", nameof(template));
        }

        Template = template;
    }

    public string Render(FileNameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return TokenRegex.Replace(Template, match =>
        {
            string name = match.Groups["name"].Value.ToLowerInvariant();
            string? format = match.Groups["format"].Success ? match.Groups["format"].Value : null;
            string? value = ResolveToken(name, format, context);
            return value is null ? match.Value : Sanitize(value);
        });
    }

    private static string? ResolveToken(string name, string? format, FileNameContext context)
    {
        return name switch
        {
            "date" => context.TimestampLocal.ToString(format ?? "yyyy-MM-dd", CultureInfo.InvariantCulture),
            "time" => context.TimestampLocal.ToString(format ?? "HHmmss", CultureInfo.InvariantCulture),
            "datetime" => context.TimestampLocal.ToString(format ?? "yyyy-MM-ddTHH-mm-ss", CultureInfo.InvariantCulture),
            "counter" => RenderCounter(context.Counter, format),
            "mode" => context.Mode.ToString(),
            "window" => context.WindowTitle ?? string.Empty,
            "process" => context.ProcessName ?? string.Empty,
            "width" => context.Width.ToString(CultureInfo.InvariantCulture),
            "height" => context.Height.ToString(CultureInfo.InvariantCulture),
            "user" => context.UserName ?? string.Empty,
            "machine" => context.MachineName ?? string.Empty,
            "guid" => Guid.NewGuid().ToString("N").Substring(0, 8),
            _ => null,
        };
    }

    private static string RenderCounter(int counter, string? format)
    {
        if (string.IsNullOrEmpty(format))
        {
            return counter.ToString(CultureInfo.InvariantCulture);
        }

        // ShareX uses zero-padding patterns like "0000".
        return counter.ToString(format, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Replaces characters that are invalid in Windows file names (and a few
    /// unfriendly ones like newlines) with underscores. Trims trailing dots
    /// and spaces, which Windows silently strips.
    /// </summary>
    /// <remarks>
    /// Uses a Windows-specific invalid-character set rather than
    /// <see cref="System.IO.Path.GetInvalidFileNameChars"/> so that templates
    /// rendered on a non-Windows build host (e.g. CI Linux for tests) still
    /// produce names that are safe to write on Windows at runtime.
    /// </remarks>
    public static string Sanitize(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }

        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            if (IsInvalidWindowsFileNameChar(c))
            {
                sb.Append('_');
            }
            else
            {
                sb.Append(c);
            }
        }

        // Windows trims trailing dots and spaces; do it explicitly so the file
        // name survives a round-trip through Path.GetFileName.
        string result = sb.ToString().TrimEnd(' ', '.');
        return result.Length == 0 ? "_" : result;
    }

    private static bool IsInvalidWindowsFileNameChar(char c)
    {
        // Matches the Windows file-name reserved set: < > : " / \ | ? *
        // plus any control character (U+0000–U+001F) and U+007F.
        return c switch
        {
            '<' or '>' or ':' or '"' or '/' or '\\' or '|' or '?' or '*' => true,
            _ => c < 0x20 || c == 0x7F,
        };
    }
}
