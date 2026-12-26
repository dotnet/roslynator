// Assembles files in 'changelog_unreleased' into a new version section of the changelogs.
//
// dotnet run release_changelog.cs -- --check
// dotnet run release_changelog.cs -- --version X.Y.Z [--date YYYY-MM-DD] [--dry-run]

// No packages are needed without AOT, so the script does not depend on NuGet sources.
#:property PublishAot=false

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

const string Repository = "dotnet/roslynator";
const string Maintainer = "josefpihrt";
const string EntriesDirectory = "changelog_unreleased";
const string DocsUrl = "https://josefpihrt.github.io/docs/roslynator";

// Also defines the order of categories in the changelog.
string[] categories = ["Added", "Breaking", "Changed", "Deprecated", "Removed", "Fixed", "Security"];

var pullRequestLinkRegex = new Regex(
    @"\(\[[^\]]+\]\(https://github\.com/" + Regex.Escape(Repository) + @"/pull/(?<number>\d+)\)(?<author> by @[^)]+)?\)$");

var authors = new Dictionary<int, string?>();

try
{
    return Run();
}
catch (Exception ex) when (ex is ChangelogException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

int Run()
{
    string? version = null;
    string date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    var check = false;
    var dryRun = false;

    for (int i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "--check":
                check = true;
                break;
            case "--dry-run":
                dryRun = true;
                break;
            case "--version" when i + 1 < args.Length:
                version = args[++i];
                break;
            case "--date" when i + 1 < args.Length:
                date = args[++i];
                break;
            default:
                throw new ChangelogException($"Unknown or incomplete argument '{args[i]}'.");
        }
    }

    if (check == (version is not null))
        throw new ChangelogException("Specify either --check or --version X.Y.Z.");

    string root = Execute("git", "rev-parse", "--show-toplevel");
    List<EntryFile> files = ReadEntryFiles(Path.Combine(root, EntriesDirectory));

    if (check)
    {
        Console.WriteLine($"{files.Count} file(s) in '{EntriesDirectory}' OK.");
        return 0;
    }

    if (!Regex.IsMatch(version!, @"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$"))
        throw new ChangelogException($"Invalid version '{version}'.");

    if (!DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        throw new ChangelogException($"Invalid date '{date}', expected YYYY-MM-DD.");

    // The tag is created on GitHub so it does not have to exist locally.
    if (Execute("git", "ls-remote", "--tags", $"https://github.com/{Repository}", $"refs/tags/v{version}").Length > 0)
        throw new ChangelogException($"Version {version} is already released (tag 'v{version}' exists).");

    if (files.Count > 0 && Execute("git", "rev-parse", "--is-shallow-repository") == "true")
        throw new ChangelogException("Full git history is required to find pull requests. Run 'git fetch --unshallow'.");

    var changelog = new Changelog(Path.Combine(root, "CHANGELOG.md"), version!);
    var vsCodeChangelog = new Changelog(Path.Combine(root, "src/VisualStudioCode/package/CHANGELOG.md"), version!);

    if (vsCodeChangelog.Unreleased.Length > 0)
        throw new ChangelogException($"{vsCodeChangelog.Path}: section [Unreleased] must be empty.");

    // Entries that are already in the changelog are kept as they are.
    // An entry can be both there and in a file if the previous run failed before the file was deleted.
    List<Entry> entries =
    [
        .. ParseSection(changelog.Current, $"CHANGELOG.md [{version}]"),
        .. ParseSection(changelog.Unreleased, "CHANGELOG.md [Unreleased]"),
        .. ResolveEntries(files)
    ];

    entries = [.. entries.Distinct()];

    if (entries.Count == 0)
        throw new ChangelogException("There are no unreleased changes.");

    var sb = new StringBuilder($"## [{version}] - {date}\n");

    foreach (string category in categories)
    {
        List<Entry> group = entries.FindAll(f => f.Category == category);

        if (group.Count > 0)
            sb.Append($"\n### {category}\n\n{string.Join('\n', group.Select(f => f.Text))}\n");
    }

    var section = sb.ToString();

    Console.WriteLine(section);

    if (dryRun)
    {
        Console.WriteLine("Dry run, nothing was changed.");
        return 0;
    }

    changelog.Write(section);
    vsCodeChangelog.Write(section);

    foreach (EntryFile file in files)
        File.Delete(file.Path);

    Console.WriteLine($"Changelogs updated, {files.Count} file(s) deleted from '{EntriesDirectory}'.");
    return 0;
}

List<EntryFile> ReadEntryFiles(string directory)
{
    var files = new List<EntryFile>();
    var errors = new List<string>();

    foreach (string path in Directory.EnumerateFileSystemEntries(directory).Order(StringComparer.Ordinal))
    {
        string name = Path.GetFileName(path);

        if (name is "README.md" or ".DS_Store")
            continue;

        if (Directory.Exists(path) || Path.GetExtension(name) != ".md")
        {
            errors.Add($"{name}: only .md files are allowed in '{EntriesDirectory}'.");
            continue;
        }

        List<Entry> entries = Parse(File.ReadAllText(path).ReplaceLineEndings("\n"), name, errors);

        foreach (Entry entry in entries)
        {
            string[] lines = entry.Text.Split('\n');

            if (entry.Text.Contains($"github.com/{Repository}/pull/", StringComparison.OrdinalIgnoreCase)
                && !pullRequestLinkRegex.IsMatch(lines[FindParagraphEnd(lines)]))
            {
                errors.Add($"{name}: a pull request link must be at the end of the first paragraph of the entry "
                    + $"and have the form '([PR](https://github.com/{Repository}/pull/1234))'. It can be left out.");
            }
        }

        files.Add(new EntryFile(path, entries));
    }

    ThrowIfAny(errors);
    return files;
}

List<Entry> ParseSection(string text, string source)
{
    if (text.Length == 0)
        return [];

    var errors = new List<string>();
    List<Entry> entries = Parse(text, source, errors);
    ThrowIfAny(errors);

    return entries;
}

List<Entry> Parse(string text, string source, List<string> errors)
{
    var entries = new List<Entry>();
    string? category = null;
    var hasCategory = false;
    var isCategoryEmpty = false;
    List<string>? lines = null;

    string[] allLines = text.Split('\n');

    for (int i = 0; i < allLines.Length; i++)
    {
        string line = allLines[i].TrimEnd();

        if (line.StartsWith('#'))
        {
            EndCategory();
            category = Array.Find(categories, f => line == $"### {f}");

            if (category is null)
            {
                errors.Add($"{source}({i + 1}): unknown heading '{line}', expected one of: "
                    + string.Join(", ", categories.Select(f => $"'### {f}'")) + ".");

                return entries;
            }

            hasCategory = true;
            isCategoryEmpty = true;
        }
        else if (line.Length == 0)
        {
            lines?.Add(line);
        }
        else if (category is null)
        {
            errors.Add($"{source}({i + 1}): the first line must be a heading such as '### Fixed'.");
            return entries;
        }
        else if (line.StartsWith("- ", StringComparison.Ordinal))
        {
            EndEntry();
            lines = [line];
            isCategoryEmpty = false;
        }
        else if (lines is not null && line.StartsWith("  ", StringComparison.Ordinal))
        {
            lines.Add(line);
        }
        else
        {
            errors.Add($"{source}({i + 1}): a line must start with '- ' or be indented under an entry.");
        }
    }

    EndCategory();

    if (!hasCategory)
        errors.Add($"{source}: the file is empty.");

    return entries;

    void EndEntry()
    {
        if (lines is not null)
            entries.Add(new Entry(category!, string.Join('\n', lines).TrimEnd()));

        lines = null;
    }

    void EndCategory()
    {
        EndEntry();

        if (isCategoryEmpty)
            errors.Add($"{source}: there is no entry under '### {category}'.");

        isCategoryEmpty = false;
    }
}

List<Entry> ResolveEntries(List<EntryFile> files)
{
    var resolved = new List<(int Number, Entry Entry)>();
    var errors = new List<string>();

    foreach (EntryFile file in files)
    {
        int? fileNumber = null;

        foreach (Entry entry in file.Entries)
        {
            try
            {
                string[] lines = entry.Text.Split('\n');
                int index = FindParagraphEnd(lines);
                Match match = pullRequestLinkRegex.Match(lines[index]);

                int number = match.Success
                    ? int.Parse(match.Groups["number"].Value, CultureInfo.InvariantCulture)
                    : fileNumber ??= FindPullRequest(file.Path);

                if (!match.Groups["author"].Success)
                {
                    string? author = GetAuthor(number);
                    string text = match.Success ? lines[index][..match.Index].TrimEnd() : lines[index];

                    lines[index] = $"{text} ([PR](https://github.com/{Repository}/pull/{number})"
                        + (author is null ? ")" : $" by @{author})");
                }

                resolved.Add((number, entry with { Text = AddDocsLinks(string.Join('\n', lines)) }));
            }
            catch (ChangelogException ex)
            {
                errors.Add($"{Path.GetFileName(file.Path)}: {ex.Message}");
                break;
            }
        }
    }

    ThrowIfAny(errors);
    return [.. resolved.OrderBy(f => f.Number).Select(f => f.Entry)];
}

// Returns index of the last line of the first paragraph, which is where the pull request link belongs.
// The paragraph ends before a blank line, a nested list or a code block.
static int FindParagraphEnd(string[] lines)
{
    int index = Array.FindIndex(lines, 1, f => f.Length == 0 || Regex.IsMatch(f, @"^\s*([-*+]\s|\d+[.)]\s|```|~~~)"));

    return (index == -1 ? lines.Length : index) - 1;
}

int FindPullRequest(string path)
{
    const string Hint = $"End the entry with '([PR](https://github.com/{Repository}/pull/1234))'.";

    string commit = Execute("git", "log", "-1", "--diff-filter=A", "--format=%H %s", "--", path);

    if (commit.Length == 0)
        throw new ChangelogException($"the file is not committed. {Hint}");

    // Subject of a squashed commit ends with the number of the pull request.
    Match match = Regex.Match(commit, @"\(#(\d+)\)$");

    if (match.Success)
        return int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);

    string number;

    try
    {
        number = Execute("gh", "api", $"repos/{Repository}/commits/{commit[..40]}/pulls", "--jq", ".[0].number // empty");
    }
    catch (ChangelogException ex)
    {
        throw new ChangelogException($"{ex.Message}\n  {Hint}");
    }

    if (number.Length == 0)
        throw new ChangelogException($"no pull request found for commit {commit[..9]}. {Hint}");

    return int.Parse(number, CultureInfo.InvariantCulture);
}

// Returns null if the author should not be mentioned.
string? GetAuthor(int number)
{
    if (!authors.TryGetValue(number, out string? author))
    {
        author = Execute(
            "gh", "pr", "view", number.ToString(CultureInfo.InvariantCulture), "--repo", Repository,
            "--json", "author", "--jq", "if .author.is_bot then \"\" else .author.login end");

        if (author.Length == 0 || string.Equals(author, Maintainer, StringComparison.OrdinalIgnoreCase))
            author = null;

        authors[number] = author;
    }

    return author;
}

// Inline code, existing links and URLs are matched first so that ids inside them are left alone.
static string AddDocsLinks(string text)
{
    return Regex.Replace(
        text,
        @"(?<code>`+).+?\k<code>|\[[^\]]*\]\([^)]*\)|https?://[^\s)>]+|\b(?<id>(?<prefix>RCS|RR)\d{4})\b",
        m => m.Groups["id"].Success
            ? $"[{m.Value}]({DocsUrl}/{(m.Groups["prefix"].Value == "RCS" ? "analyzers" : "refactorings")}/{m.Value})"
            : m.Value,
        RegexOptions.Singleline);
}

static void ThrowIfAny(List<string> errors)
{
    if (errors.Count > 0)
        throw new ChangelogException(string.Join('\n', errors));
}

static string Execute(string fileName, params string[] arguments)
{
    var startInfo = new ProcessStartInfo(fileName, arguments)
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        StandardOutputEncoding = Encoding.UTF8,
    };

    try
    {
        using Process process = Process.Start(startInfo)!;
        Task<string> error = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
            throw new ChangelogException($"'{fileName} {string.Join(' ', arguments)}' failed: {error.Result.Trim()}");

        return output.Trim();
    }
    catch (System.ComponentModel.Win32Exception)
    {
        throw new ChangelogException($"'{fileName}' is not installed.");
    }
}

record Entry(string Category, string Text);

record EntryFile(string Path, List<Entry> Entries);

class ChangelogException(string message) : Exception(message);

class Changelog
{
    private const string UnreleasedHeader = "## [Unreleased]\n";

    private readonly string _newLine;
    private readonly string _before;
    private readonly string _after;

    public Changelog(string path, string version)
    {
        Path = path;

        string text = File.ReadAllText(path);
        _newLine = text.Contains("\r\n") ? "\r\n" : "\n";
        text = text.ReplaceLineEndings("\n");

        int start = text.IndexOf("\n" + UnreleasedHeader, StringComparison.Ordinal);

        if (start == -1)
            throw new ChangelogException($"{path}: section [Unreleased] not found.");

        start += 1 + UnreleasedHeader.Length;
        int end = FindNextSection(text, start);

        _before = text[..start];
        Unreleased = text[start..end].Trim('\n');

        string versionHeader = $"## [{version}]";

        // The version is already there if the script is run again before the release.
        if (text.AsSpan(end).StartsWith(versionHeader))
        {
            int bodyStart = text.IndexOf('\n', end) + 1;
            end = FindNextSection(text, bodyStart);
            Current = text[bodyStart..end].Trim('\n');
        }
        else if (text.Contains("\n" + versionHeader))
        {
            throw new ChangelogException($"{path}: version {version} already exists and it is not the latest one.");
        }

        _after = text[end..];

        Match latest = Regex.Match(_after, @"^## \[(\d+\.\d+\.\d+)");

        if (latest.Success && System.Version.Parse(version.Split('-')[0]) < System.Version.Parse(latest.Groups[1].Value))
            throw new ChangelogException($"{path}: version {version} is lower than the latest version {latest.Groups[1].Value}.");
    }

    public string Path { get; }

    public string Unreleased { get; }

    public string Current { get; } = "";

    public void Write(string section)
    {
        string text = $"{_before}\n{section}\n{_after}";

        File.WriteAllText(Path, text.ReplaceLineEndings(_newLine), new UTF8Encoding(false));
    }

    private static int FindNextSection(string text, int start)
    {
        int index = text.IndexOf("\n## ", start - 1, StringComparison.Ordinal);

        return (index == -1) ? text.Length : index + 1;
    }
}
