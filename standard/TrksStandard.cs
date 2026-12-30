// The TRKS standard: checks a mod, or brings its shared files up to date. Start it from this folder:
//   dotnet run --file TrksStandard.cs -- check  <folder of the mod>
//   dotnet run --file TrksStandard.cs -- update <folder of the mod>
//   dotnet run --file TrksStandard.cs -- release            after a change in files/, gives the standard a new number
// It only reads text files of the mod. The answers are in German, because they are for Alex and Kjano.

#:property PublishAot=false

using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

Console.OutputEncoding = new UTF8Encoding(false);
var standard = new Standard(ToolFolder());
try
{
    return args switch
    {
        ["check", var folder] => new ModCheck(standard, new ModFolder(folder)).Run(),
        ["update", var folder] => standard.Update(new ModFolder(folder)),
        ["release"] => standard.Release(),
        _ => Usage()
    };
}
catch (StandardException e)
{
    Console.Error.WriteLine($"Fehler: {e.Message}");
    return 2;
}

static int Usage()
{
    Console.Error.WriteLine("Aufruf: dotnet run --file TrksStandard.cs -- check <Mod-Ordner> | update <Mod-Ordner> | release");
    return 2;
}

static string ToolFolder([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

/// <summary>Something that stops the tool, with a text for the user.</summary>
class StandardException(string message) : Exception(message);

/// <summary>A mod and its names. In the files of the standard the mod is called TrksNewMod.</summary>
class ModFolder
{
    private const string IdPrefix = "trks";

    public string Root { get; }
    public string Id { get; }
    public string ProjectName { get; }
    public string Slug { get; }
    public JsonObject Info { get; }
    public XDocument Project { get; }

    public ModFolder(string folder)
    {
        Root = Path.GetFullPath(folder);
        if (Read("modinfo.json") is not { } info) throw new StandardException($"In {Root} liegt keine modinfo.json.");
        Info = Json.Object(info, "modinfo.json");
        Id = Info["modid"]?.ToString() ?? "";
        if (!Regex.IsMatch(Id, "^trks[a-z0-9]+$")) throw new StandardException($"Die modid \"{Id}\" muss mit \"{IdPrefix}\" anfangen und darf nur Kleinbuchstaben und Ziffern haben.");

        string[] projects = Directory.GetFiles(Root, "Trks*.csproj");
        if (projects.Length != 1) throw new StandardException("Im Hauptordner muss genau eine Projektdatei Trks….csproj liegen.");
        ProjectName = Path.GetFileNameWithoutExtension(projects[0]);
        try
        {
            Project = XDocument.Load(projects[0]);
        }
        catch (System.Xml.XmlException e)
        {
            throw new StandardException($"{ProjectName}.csproj ist nicht lesbar: {e.Message}");
        }

        // "trks_quick_map" for the mod id "trksquickmap".
        var zip = Regex.Match(Project.ToString(), @"Releases/(trks_[a-z0-9_]+)_v\$\(Version\)\.zip");
        Slug = zip.Success ? zip.Groups[1].Value : $"trks_{Id[IdPrefix.Length..]}";
    }

    public string LangFolder => $"assets/{Id}/lang";

    public string? Read(string file)
    {
        string path = Path.Combine(Root, file);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    public void Write(string file, string text)
    {
        string path = Path.Combine(Root, file);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>Puts the names of this mod into a file of the standard.</summary>
    public string ToMod(string text) => text.Replace("TrksNewMod", ProjectName).Replace("trks_newmod", Slug).Replace("trksnewmod", Id);

    public string ToStandard(string text) => text.Replace(ProjectName, "TrksNewMod").Replace(Slug, "trks_newmod").Replace(Id, "trksnewmod");
}

/// <summary>The files in "files", and the hashes of all versions in history.json.</summary>
class Standard
{
    private readonly string filesFolder;
    private readonly string historyFile;
    private readonly SortedDictionary<int, Dictionary<string, string>> history;

    /// <summary>Path and text of the files that are the same in every mod.</summary>
    public SortedDictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

    /// <summary>Shared texts by language, which each mod has in its own language files.</summary>
    public Dictionary<string, JsonObject> Texts { get; } = new();

    public Standard(string folder)
    {
        filesFolder = Path.Combine(folder, "files");
        historyFile = Path.Combine(folder, "history.json");
        foreach (string path in Directory.EnumerateFiles(filesFolder, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0 }))
        {
            string name = Path.GetRelativePath(filesFolder, path).Replace('\\', '/');
            if (name.StartsWith("lang/")) Texts[Path.GetFileNameWithoutExtension(name)] = Json.Object(File.ReadAllText(path), name);
            else Files[name] = File.ReadAllText(path);
        }
        history = File.Exists(historyFile) ? JsonSerializer.Deserialize<SortedDictionary<int, Dictionary<string, string>>>(File.ReadAllText(historyFile))! : new();
    }

    public int Version => history.Count == 0 ? 0 : history.Keys.Max();

    public bool IsReleased => Version > 0 && Hashes().OrderBy(file => file.Key).SequenceEqual(history[Version].OrderBy(file => file.Key));

    /// <summary>The newest version that had exactly this text, or null if it was never in the standard.</summary>
    public int? VersionOf(string file, string text)
    {
        string hash = Hash(text);
        foreach (var (version, hashes) in history.Reverse())
        {
            if (hashes.GetValueOrDefault(file) == hash) return version;
        }
        return null;
    }

    public static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(text))))[..16];

    /// <summary>Line ends and empty lines at the end do not count.</summary>
    public static string Normalize(string text) => text.TrimStart('\uFEFF').Replace("\r\n", "\n").TrimEnd();

    public int Release()
    {
        if (IsReleased)
        {
            Console.WriteLine($"Nichts geändert, der Standard bleibt bei Version {Version}.");
            return 0;
        }
        history[Version + 1] = Hashes();
        File.WriteAllText(historyFile, JsonSerializer.Serialize(history, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        Console.WriteLine($"Der Standard hat jetzt Version {Version}.");
        return 0;
    }

    public int Update(ModFolder mod)
    {
        var changed = new List<string>();
        foreach (var (file, text) in Files)
        {
            string wanted = mod.ToMod(text);
            if (mod.Read(file) is { } current && Normalize(current) == Normalize(wanted)) continue;
            mod.Write(file, wanted);
            changed.Add(file);
        }

        foreach (var (language, shared) in Texts)
        {
            string file = $"{mod.LangFolder}/{language}.json";
            var texts = Json.Object(mod.Read(file) ?? "{}", file);
            bool isChanged = false;
            foreach (var (key, value) in shared)
            {
                if (texts[key]?.ToString() == value!.ToString()) continue;
                texts[key] = value.DeepClone();
                isChanged = true;
            }
            if (!isChanged) continue;
            mod.Write(file, texts.ToJsonString(Json.Readable) + "\n");
            changed.Add(file);
        }

        Console.WriteLine(changed.Count == 0 ? "Alles war schon aktuell." : $"Aktualisiert:\n  {string.Join("\n  ", changed)}");
        return 0;
    }

    private Dictionary<string, string> Hashes() => Files.ToDictionary(file => file.Key, file => Hash(file.Value));
}

/// <summary>Everything the standard asks for. A missing or changed part is an error, an outdated one only a warning.</summary>
class ModCheck(Standard standard, ModFolder mod)
{
    private const string Discord = "https://discord.gg/jAdVBVCfq", Website = "https://trks-collective.dev";

    // What the mod has to call itself, because the shared files alone do nothing.
    private static readonly (string Call, string Part)[] Calls =
    [
        (@"new\s+ConsoleReport\s*\(", "Die Startmeldung in der Konsole wird nicht gestartet (ConsoleReport)."),
        (@"new\s+ActiveModsMessage\s*\(", "Die Chatmeldung für Admins wird nicht gestartet (ActiveModsMessage)."),
        (@"new\s+UpdateCheck\s*\(", "Die Update-Prüfung wird nicht gestartet (UpdateCheck)."),
        (@"new\s+ModCommands\s*\(", "Der Hauptbefehl /trks-… fehlt (ModCommands)."),
        (@"DebugCommand\s*\.\s*Register\s*\(", "Der Testmodus /op-trks debug fehlt (DebugCommand.Register)."),
        (@"ReloadCommand\s*\.\s*Register\s*\(", "Der Befehl /op-trks reload fehlt (ReloadCommand.Register)."),
        (@"new\s+CommandHelp\s*\(", "Die Hilfe /help fehlt (CommandHelp).")
    ];

    private static readonly (string Name, string Type, string Default)[] Settings =
    [
        ("JoinMessage", "bool", "true"),
        ("UpdateCheck", "bool", "true"),
        ("ConsoleReport", "bool", "true"),
        ("ConsoleLogo", "string", "\"auto\""),
        ("UpdatePopup", "string", "\"admins\"")
    ];

    private readonly List<(bool IsError, string File, string Text)> findings = new();

    public int Run()
    {
        if (!standard.IsReleased) throw new StandardException("Die Dateien des Standards wurden geändert, haben aber noch keine neue Nummer. Bitte \"release\" ausführen.");

        CheckFiles();
        CheckCode();
        CheckTexts();
        CheckVersion();
        CheckReadmes();
        return Report();
    }

    private void Error(string file, string text) => findings.Add((true, file, text));

    private void Warn(string file, string text) => findings.Add((false, file, text));

    private void CheckFiles()
    {
        foreach (var (file, _) in standard.Files)
        {
            if (mod.Read(file) is not { } text)
            {
                Error(file, "Diese Datei des Standards fehlt.");
                continue;
            }

            int? version = standard.VersionOf(file, mod.ToStandard(text));
            if (version == null) Error(file, "Diese Datei wurde nur in dieser Mod geändert. Änderungen am Standard gehören nach TRKS-Collective/.github.");
            else if (Standard.Hash(mod.ToStandard(text)) != Standard.Hash(standard.Files[file])) Warn(file, $"Veraltet: Stand {version}, aktuell ist {standard.Version}.");
        }
        if (mod.Read("modicon.png") == null) Error("modicon.png", "Das Mod-Symbol fehlt.");
    }

    private void CheckCode()
    {
        string code = string.Join('\n', OwnCode().Select(path => WithoutComments(File.ReadAllText(path))));
        string main = $"{mod.ProjectName}ModSystem.cs";

        foreach (var (call, part) in Calls)
        {
            if (!Regex.IsMatch(code, call)) Error(main, part);
        }

        if (Regex.IsMatch(code, @"ChatCommands\s*\.\s*(Get)?(Or)?Create\s*\(\s*""")) Warn("", "Ein Befehl wird direkt angelegt. Mit ModCommands bekommt er auch den langen Namen und die Prüfung auf doppelte Namen.");

        const string popup = @"UpdatePopup\s*\.\s*Start\s*\(";
        int inClient = Bodies(code, "StartClientSide").Sum(body => Regex.Count(body, popup));
        if (inClient == 0) Error(main, "Das Update-Popup startet nicht beim Spieler (UpdatePopup.Start in StartClientSide).");
        if (Regex.Count(code, popup) - inClient == 0) Error(main, "Das Update-Popup startet nicht auf dem Server (UpdatePopup.Start in StartServerSide).");

        foreach (var (name, type, value) in Settings)
        {
            var setting = Regex.Match(code, $@"public\s+{type}\??\s+{name}\s*\{{\s*get;\s*set;\s*\}}\s*(=\s*(?<value>[^;]+);)?");
            if (!setting.Success) Error("", $"Die Einstellung {name} fehlt.");
            else if (setting.Groups["value"].Value.Trim() != value) Error("", $"Die Einstellung {name} braucht den Standardwert {value}.");
        }
    }

    private IEnumerable<string> OwnCode()
    {
        string[] skipped = ["Shared", "bin", "obj", "tools"];
        return Directory.EnumerateFiles(mod.Root, "*.cs", SearchOption.AllDirectories)
            .Where(path => !skipped.Contains(Path.GetRelativePath(mod.Root, path).Split('/', '\\')[0]));
    }

    // Strings are matched first, because an address in one also contains two slashes.
    private static string WithoutComments(string code)
        => Regex.Replace(code, """("(?:\\.|[^"\\\n])*")|//[^\n]*|/\*.*?\*/""", match => match.Groups[1].Value, RegexOptions.Singleline);

    private static IEnumerable<string> Bodies(string code, string method)
    {
        foreach (Match start in Regex.Matches(code, $@"\boverride\s+void\s+{method}\s*\([^)]*\)\s*(\{{|=>)"))
        {
            int from = start.Index + start.Length, end = from;
            if (start.Groups[1].Value == "=>") end = code.IndexOf(';', from);
            else for (int depth = 1; end < code.Length && depth > 0; end++) depth += code[end] switch { '{' => 1, '}' => -1, _ => 0 };
            yield return code[from..(end < 0 ? code.Length : end)];
        }
    }

    private void CheckTexts()
    {
        string FileOf(string language) => $"{mod.LangFolder}/{language}.json";
        var texts = new Dictionary<string, JsonObject>();
        foreach (var (language, shared) in standard.Texts)
        {
            string file = FileOf(language);
            if (mod.Read(file) is not { } json)
            {
                Error(file, "Die Sprachdatei fehlt.");
                continue;
            }
            texts[language] = Json.Object(json, file);
            var missing = shared.Where(text => texts[language][text.Key] == null).Select(text => text.Key).ToList();
            var different = shared.Where(text => texts[language][text.Key] is { } own && own.ToString() != text.Value!.ToString()).Select(text => text.Key).ToList();
            if (missing.Count > 0) Error(file, $"Texte des Standards fehlen: {string.Join(", ", missing)}");
            if (different.Count > 0) Warn(file, $"Texte weichen vom Standard ab: {string.Join(", ", different)}");
        }
        if (!texts.TryGetValue("de", out var german) || !texts.TryGetValue("en", out var english)) return;

        var onlyEnglish = english.Select(text => text.Key).Except(german.Select(text => text.Key)).ToList();
        var onlyGerman = german.Select(text => text.Key).Except(english.Select(text => text.Key)).ToList();
        if (onlyEnglish.Count > 0) Error(FileOf("de"), $"Nur auf Englisch da: {string.Join(", ", onlyEnglish)}");
        if (onlyGerman.Count > 0) Error(FileOf("en"), $"Nur auf Deutsch da: {string.Join(", ", onlyGerman)}");
        foreach (var (key, text) in german)
        {
            if (english[key] is { } other && !Placeholders(text!.ToString()).SetEquals(Placeholders(other.ToString()))) Error(FileOf("de"), $"Die Platzhalter wie {{0}} sind bei \"{key}\" in beiden Sprachen verschieden.");
        }
    }

    private static HashSet<string> Placeholders(string text) => Regex.Matches(text, @"\{\d+").Select(match => match.Value).ToHashSet();

    private void CheckVersion()
    {
        string project = $"{mod.ProjectName}.csproj";
        string version = mod.Info["version"]?.ToString() ?? "";
        string? Property(string name) => mod.Project.Descendants(name).FirstOrDefault()?.Value;

        if (!Regex.IsMatch(version, @"^\d+\.\d+\.\d+(-(dev|pre|rc)\.\d+)?$")) Error("modinfo.json", $"Die Version \"{version}\" passt nicht zum Muster 1.2.3.");
        if (Property("Version") != version) Error(project, $"Hier steht Version {Property("Version") ?? "(keine)"}, in modinfo.json steht {version}.");
        if (Property("AssemblyName") != $"{mod.ProjectName}-$(Version)") Error(project, $"AssemblyName muss {mod.ProjectName}-$(Version) sein, sonst braucht ein Update einen Neustart des Spiels.");
        if (!mod.Project.ToString().Contains($"Releases/{mod.Slug}_v$(Version).zip") || mod.Slug.Replace("_", "") != mod.Id)
            Error(project, "Die Zip muss trks_<mod>_v$(Version).zip heißen und ohne Unterstriche die modid ergeben, sonst findet die Update-Prüfung sie nicht.");
        if (!Regex.IsMatch(mod.Read("CHANGELOG.md") ?? "", $@"^## {Regex.Escape(version)}\s*$", RegexOptions.Multiline)) Error("CHANGELOG.md", $"Der Abschnitt \"## {version}\" fehlt.");
        if (mod.Info["authors"] is not JsonArray authors || authors.All(author => author?.ToString() != "TRKS-Collective")) Error("modinfo.json", "Bei authors fehlt TRKS-Collective.");
    }

    private void CheckReadmes()
    {
        // In the template itself they wait in this folder until a new mod is set up.
        const string waiting = "tools/readme/";
        foreach (string name in new[] { "README.md", "README.de.md" })
        {
            string file = mod.Read(waiting + name) == null ? name : waiting + name;
            if (mod.Read(file) is not { } text)
            {
                Error(file, "Die README fehlt.");
                continue;
            }
            foreach (string part in new[] { Discord, Website }.Concat(Settings.Select(setting => setting.Name)).Append("/op-trks debug"))
            {
                if (!text.Contains(part)) Warn(file, $"{part} kommt nicht vor.");
            }
        }
    }

    private int Report()
    {
        int errors = findings.Count(finding => finding.IsError);
        string result = findings.Count == 0
            ? $"{mod.Info["name"]} erfüllt den TRKS-Standard {standard.Version}."
            : $"{mod.Info["name"]}, TRKS-Standard {standard.Version}: {errors} Fehler, {findings.Count - errors} Hinweise.";
        string help = "So holst du den aktuellen Stand in die Mod: https://github.com/TRKS-Collective/.github/tree/main/standard";

        bool isGitHub = Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
        foreach (var (isError, file, text) in findings.OrderByDescending(finding => finding.IsError))
        {
            string place = file == "" ? "" : $"{file}: ";
            Console.WriteLine(isGitHub
                ? $"::{(isError ? "error" : "warning")} title=TRKS-Standard{(file == "" ? "" : $",file={Escape(file, true)}")}::{Escape(text, false)}"
                : $"{(isError ? "FEHLER " : "HINWEIS")} {place}{text}");
        }
        Console.WriteLine(result);
        if (findings.Count > 0) Console.WriteLine(help);

        if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
        {
            // As code, so texts from the mod cannot bring their own markup.
            var lines = findings.OrderByDescending(finding => finding.IsError)
                .Select(finding => $"- {(finding.IsError ? "❌" : "⚠️")} `{$"{finding.File} {finding.Text}".Trim().Replace("`", "'").ReplaceLineEndings(" ")}`");
            File.AppendAllText(summary, $"### {(errors > 0 ? "❌" : "✅")} `{result.Replace("`", "'").ReplaceLineEndings(" ")}`\n\n{string.Join('\n', lines)}\n{(findings.Count > 0 ? $"\n{help}\n" : "")}");
        }
        return errors > 0 ? 1 : 0;
    }

    // GitHub reads these characters as part of its command.
    private static string Escape(string text, bool isProperty)
    {
        text = text.Replace("%", "%25").Replace("\r", "%0D").Replace("\n", "%0A");
        return isProperty ? text.Replace(":", "%3A").Replace(",", "%2C") : text;
    }
}

static class Json
{
    // Keeps umlauts and quotes readable, the files are not used in web pages.
    public static readonly JsonSerializerOptions Readable = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static JsonObject Object(string text, string file)
    {
        try
        {
            return JsonNode.Parse(text) as JsonObject ?? throw new StandardException($"{file} ist kein JSON-Objekt.");
        }
        catch (JsonException e)
        {
            throw new StandardException($"{file} ist nicht lesbar: {e.Message}");
        }
    }
}
