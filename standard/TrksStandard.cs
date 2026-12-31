// The TRKS standard: checks a mod, or brings its shared files up to date. Start it from this folder:
//   dotnet run --file TrksStandard.cs -- check  <folder of the mod> [folder with one standard per open pull request]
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
        ["check", var folder] => ModCheck.Run(standard, new ModFolder(folder)),
        ["check", var folder, var pending] => ModCheck.Run(standard, new ModFolder(folder), pending),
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
    Console.Error.WriteLine("Aufruf: dotnet run --file TrksStandard.cs -- check <Mod-Ordner> [Ordner mit offenen Standards] | update <Mod-Ordner> | release");
    return 2;
}

static string ToolFolder([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

/// <summary>Something that stops the tool, with a text for the user.</summary>
class StandardException(string message) : Exception(message);

/// <summary>A mod and its names. In the files of the standard the mod is called TrksNewMod.</summary>
class ModFolder
{
    private const string IdPrefix = "trks", CoreId = "trkscore";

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

    /// <summary>TRKS Core itself, which holds the shared code for all mods.</summary>
    public bool IsCore => Id == CoreId;

    /// <summary>A mod that names TRKS Core as a dependency. The others still have a copy of the shared code.</summary>
    public bool UsesCore => (Info["dependencies"] as JsonObject)?.ContainsKey(CoreId) == true;

    /// <summary>Whether this file of the standard belongs into this mod.</summary>
    public bool Needs(string file) => !(IsCore || UsesCore) || !IsCopy(file);

    /// <summary>A copy of the shared code or its texts, which TRKS Core replaces.</summary>
    public static bool IsCopy(string file) => file.StartsWith("Shared/") || file.StartsWith("assets/trks/");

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
    public string ToMod(string text) => IsCore || UsesCore ? text : text.Replace("TrksNewMod", ProjectName).Replace("trks_newmod", Slug).Replace("trksnewmod", Id);

    public string ToStandard(string text) => IsCore || UsesCore ? text : text.Replace(ProjectName, "TrksNewMod").Replace(Slug, "trks_newmod").Replace(Id, "trksnewmod");
}

/// <summary>German and English are always there. Every other language is a translation, which may be incomplete.</summary>
static class Languages
{
    public static readonly string[] Required = ["de", "en"];

    // From assets/game/lang/languages.json of Vintage Story 1.23.0-pre.5. The game ignores files with any other name.
    public static readonly string[] Codes =
    [
        "ar", "be", "cs", "da", "de", "en", "eo", "es-419", "es-es", "fi", "fr", "hu", "is", "it", "ja", "ko", "lt", "nl", "no", "pl",
        "pt-br", "pt-pt", "ru", "sk", "sr", "sv-se", "th", "tr", "uk", "vi", "zh-cn", "zh-tw"
    ];

    /// <summary>True for "assets/trks/lang/fr.json", not for the German and English files.</summary>
    public static bool IsTranslation(string file) => file.Contains("/lang/") && !Required.Contains(Path.GetFileNameWithoutExtension(file));

    /// <summary>The codes that could be meant by a wrong file name like "RU-ru" or "pt".</summary>
    public static string[] Similar(string name)
    {
        string start = Regex.Match(name.ToLowerInvariant(), "^[a-z]{2}(?![a-z])").Value;
        return start == "" ? [] : Codes.Where(code => code.Split('-')[0] == start).ToArray();
    }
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
            if (!mod.Needs(file)) continue;
            string wanted = mod.ToMod(text);
            if (mod.Read(file) is { } current && Normalize(current) == Normalize(wanted)) continue;
            mod.Write(file, wanted);
            changed.Add(file);
        }

        foreach (var (language, shared) in Texts)
        {
            if (mod.IsCore || mod.UsesCore) break;
            string file = $"{mod.LangFolder}/{language}.json";
            // A mod without this translation does not get one that only has the shared texts.
            if (Languages.IsTranslation(file) && mod.Read(file) == null) continue;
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
    private const string SharedLangFolder = "assets/trks/lang";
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

    // The same for mods that use TRKS Core, and for Core itself.
    private static readonly (string Call, string Part)[] CoreCalls =
    [
        (@"TrksMod\s*\.\s*Register\s*\(", "Die Mod meldet sich nicht bei TRKS Core an (TrksMod.Register)."),
        (@"new\s+ModCommands\s*\(", "Der Hauptbefehl /trks-… fehlt (ModCommands)."),
        (@"\.\s*UseSettings\s*\(", "Die Einstellungen sind nicht bei TRKS Core angemeldet (ModCommands.UseSettings). Hat die Mod keine, melde dich kurz im Discord.")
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

    /// <param name="pendingFolder">Has one folder per open pull request of the standard, named after its number. A mod that fits one of them only has to wait.</param>
    public static int Run(Standard standard, ModFolder mod, string? pendingFolder = null)
    {
        if (!standard.IsReleased) throw new StandardException("Die Dateien des Standards wurden geändert, haben aber noch keine neue Nummer. Bitte \"release\" ausführen.");

        var check = new ModCheck(standard, mod);
        check.CheckAll();
        if (!check.HasErrors || !Directory.Exists(pendingFolder)) return check.Report();

        foreach (string folder in Directory.GetDirectories(pendingFolder).Order())
        {
            if (Pending(folder) is not { IsReleased: true } pending || pending.Version <= standard.Version) continue;
            var next = new ModCheck(pending, mod);
            next.CheckAll();
            if (next.HasErrors) continue;
            next.Warn("", $"Die Mod passt schon zum Standard {pending.Version}, der noch nicht auf main ist. Bitte zuerst zusammenführen: https://github.com/TRKS-Collective/.github/pull/{Path.GetFileName(folder)}");
            return next.Report();
        }
        return check.Report();
    }

    /// <summary>The standard of an open pull request, or null if it is not usable yet.</summary>
    private static Standard? Pending(string folder)
    {
        try
        {
            var pending = new Standard(folder);
            return Languages.Required.All(pending.Texts.ContainsKey) ? pending : null;
        }
        catch (Exception e) when (e is StandardException or JsonException or IOException)
        {
            return null;
        }
    }

    private bool HasErrors => findings.Exists(finding => finding.IsError);

    private void CheckAll()
    {
        CheckFiles();
        CheckCode();
        CheckTexts();
        CheckTranslations();
        CheckVersion();
        CheckReadmes();
    }

    private void Error(string file, string text) => findings.Add((true, file, text));

    private void Warn(string file, string text) => findings.Add((false, file, text));

    private void CheckFiles()
    {
        foreach (var (file, _) in standard.Files)
        {
            if (!mod.Needs(file))
            {
                if (mod.UsesCore && mod.Read(file) != null) Error(file, "Diese Kopie ersetzt TRKS Core, bitte löschen.");
                continue;
            }

            if (mod.Read(file) is not { } text)
            {
                if (Languages.IsTranslation(file)) Warn(file, "Diese Übersetzung gibt es im Standard, aber noch nicht in dieser Mod.");
                else Error(file, "Diese Datei des Standards fehlt.");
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

        foreach (var (call, part) in mod.IsCore || mod.UsesCore ? CoreCalls : Calls)
        {
            if (!Regex.IsMatch(code, call)) Error(main, part);
        }

        if (!mod.IsCore && Regex.IsMatch(code, @"ChatCommands\s*\.\s*(Get)?(Or)?Create\s*\(\s*""")) Warn("", "Ein Befehl wird direkt angelegt. Mit ModCommands bekommt er auch den langen Namen und die Prüfung auf doppelte Namen.");

        if (!mod.IsCore && !mod.UsesCore) CheckPopup(code, main);
        // Core has these settings for all mods that use it.
        if (!mod.UsesCore) CheckSettings(code);
    }

    private void CheckPopup(string code, string main)
    {
        const string popup = @"UpdatePopup\s*\.\s*Start\s*\(";
        int inClient = Bodies(code, "StartClientSide").Sum(body => Regex.Count(body, popup));
        if (inClient == 0) Error(main, "Das Update-Popup startet nicht beim Spieler (UpdatePopup.Start in StartClientSide).");
        if (Regex.Count(code, popup) - inClient == 0) Error(main, "Das Update-Popup startet nicht auf dem Server (UpdatePopup.Start in StartServerSide).");
    }

    private void CheckSettings(string code)
    {
        foreach (var (name, type, value) in Settings)
        {
            var setting = Regex.Match(code, $@"public\s+{type}\??\s+{name}\s*\{{\s*get;\s*set;\s*\}}\s*(=\s*(?<value>[^;]+);)?");
            if (!setting.Success) Error("", $"Die Einstellung {name} fehlt.");
            else if (setting.Groups["value"].Value.Trim() != value) Error("", $"Die Einstellung {name} braucht den Standardwert {value}.");
        }
    }

    private IEnumerable<string> OwnCode()
    {
        string[] skipped = mod.UsesCore ? ["bin", "obj", "tools", "examples"] : ["Shared", "bin", "obj", "tools", "examples"];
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

    /// <summary>The texts that this mod has to share with the others. With TRKS Core there are none.</summary>
    private JsonObject SharedTexts(string language) => mod.IsCore || mod.UsesCore ? new JsonObject() : standard.Texts[language];

    private void CheckTexts()
    {
        string FileOf(string language) => $"{mod.LangFolder}/{language}.json";
        var texts = new Dictionary<string, JsonObject>();
        foreach (string language in Languages.Required)
        {
            var shared = SharedTexts(language);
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

    /// <summary>All languages besides German and English. Missing texts are only a warning, because the game shows them in English.</summary>
    private void CheckTranslations()
    {
        foreach (string folder in new[] { mod.LangFolder, SharedLangFolder })
        {
            string path = Path.Combine(mod.Root, folder);
            if (!Directory.Exists(path)) continue;
            foreach (string file in Directory.GetFiles(path).Select(file => $"{folder}/{Path.GetFileName(file)}").Order())
            {
                if (Languages.IsTranslation(file)) CheckTranslation(file, folder);
            }
        }
    }

    private void CheckTranslation(string file, string folder)
    {
        string name = Path.GetFileName(file), language = Path.GetFileNameWithoutExtension(file);
        if (!Languages.Codes.Any(code => name == $"{code}.json"))
        {
            string[] similar = Languages.Similar(language);
            Error(file, similar.Length > 0
                ? $"So findet das Spiel die Datei nicht. Gemeint ist wohl: {string.Join(" oder ", similar.Select(code => $"{code}.json"))}"
                : $"So findet das Spiel die Datei nicht. Möglich sind diese Kürzel: {string.Join(", ", Languages.Codes)}");
            return;
        }

        JsonObject texts;
        try
        {
            texts = Json.Object(mod.Read(file)!, file);
        }
        catch (StandardException e)
        {
            Error(file, e.Message);
            return;
        }

        if (mod.Read($"{folder}/en.json") is not { } json) return;
        var english = Json.Object(json, $"{folder}/en.json");
        foreach (var (key, value) in texts)
        {
            if (english[key] is not { } original) continue;
            if (value is not JsonValue || value.GetValueKind() != JsonValueKind.String) Error(file, $"Bei \"{key}\" steht kein Text.");
            else if (string.IsNullOrWhiteSpace(value.ToString())) Error(file, $"\"{key}\" ist leer. Ohne diese Zeile zeigt das Spiel den englischen Text.");
            else if (Problem(value.ToString(), original.ToString()) is { } problem) Error(file, $"\"{key}\": {problem}");
        }

        var missing = english.Select(text => text.Key).Where(key => !texts.ContainsKey(key)).ToList();
        var unknown = texts.Select(text => text.Key).Where(key => !english.ContainsKey(key)).ToList();
        if (missing.Count > 0) Warn(file, $"{english.Count - missing.Count} von {english.Count} Texten sind übersetzt, der Rest erscheint auf Englisch. Es fehlen: {string.Join(", ", missing)}");
        if (unknown.Count > 0) Warn(file, $"Diese Texte gibt es auf Englisch nicht mehr: {string.Join(", ", unknown)}");

        if (mod.IsCore || mod.UsesCore) return;
        if (folder == SharedLangFolder)
        {
            if (!standard.Files.ContainsKey(file)) Warn(file, "Diese Datei ist in allen TRKS-Mods gleich. Bitte auch nach TRKS-Collective/.github unter standard/files übernehmen.");
        }
        else if (standard.Texts.TryGetValue(language, out var shared))
        {
            var different = shared.Where(text => texts[text.Key] is { } own && own.ToString() != text.Value!.ToString()).Select(text => text.Key).ToList();
            if (different.Count > 0) Warn(file, $"Texte weichen vom Standard ab: {string.Join(", ", different)}");
        }
        else Warn(file, "Die gemeinsamen Texte dieser Sprache fehlen im Standard. Bitte nach TRKS-Collective/.github unter standard/files/lang übernehmen.");
    }

    /// <summary>What would break the text in the game, or null. Translations come from outside, so they also must not bring their own links.</summary>
    private static string? Problem(string text, string english)
    {
        if (!Placeholders(text).SetEquals(Placeholders(english)))
        {
            string wanted = string.Join(", ", Placeholders(english).Order().Select(start => start + "}"));
            return wanted == "" ? "Hier darf kein Platzhalter wie {0} stehen." : $"Diese Platzhalter müssen genau so vorkommen: {wanted}";
        }
        try
        {
            _ = string.Format(text, Enumerable.Repeat<object>("", 100).ToArray());
        }
        catch (FormatException)
        {
            return "Eine geschweifte Klammer ist zu viel oder fehlt.";
        }

        static IEnumerable<string> Markup(string text) => Regex.Matches(text, @"</?[a-zA-Z][^>]*>?|\w+://[^\s""<>]+").Select(match => match.Value).Order();
        return Markup(text).SequenceEqual(Markup(english)) ? null : "Links und Formatierungen in spitzen Klammern müssen genau wie im Englischen sein.";
    }

    private static HashSet<string> Placeholders(string text) => Regex.Matches(text, @"\{\d+").Select(match => match.Value).ToHashSet();

    private void CheckVersion()
    {
        string project = $"{mod.ProjectName}.csproj";
        string version = mod.Info["version"]?.ToString() ?? "";
        string? Property(string name) => mod.Project.Descendants(name).FirstOrDefault()?.Value;

        if (!Regex.IsMatch(version, @"^\d+\.\d+\.\d+(-(dev|pre|rc)\.\d+)?$")) Error("modinfo.json", $"Die Version \"{version}\" passt nicht zum Muster 1.2.3.");
        if (Property("Version") != version) Error(project, $"Hier steht Version {Property("Version") ?? "(keine)"}, in modinfo.json steht {version}.");
        if (mod.IsCore)
        {
            if (Property("AssemblyName") != mod.ProjectName) Error(project, $"AssemblyName muss immer {mod.ProjectName} bleiben, sonst finden die anderen Mods die DLL nicht.");
        }
        else if (Property("AssemblyName") != $"{mod.ProjectName}-$(Version)") Error(project, $"AssemblyName muss {mod.ProjectName}-$(Version) sein, sonst braucht ein Update einen Neustart des Spiels.");
        if (!mod.Project.ToString().Contains($"Releases/{mod.Slug}_v$(Version).zip") || mod.Slug.Replace("_", "") != mod.Id)
            Error(project, "Die Zip muss trks_<mod>_v$(Version).zip heißen und ohne Unterstriche die modid ergeben, sonst findet die Update-Prüfung sie nicht.");
        if (!Regex.IsMatch(mod.Read("CHANGELOG.md") ?? "", $@"^## {Regex.Escape(version)}\s*$", RegexOptions.Multiline)) Error("CHANGELOG.md", $"Der Abschnitt \"## {version}\" fehlt.");
        if (mod.Info["authors"] is not JsonArray authors || authors.All(author => author?.ToString() != "TRKS-Collective")) Error("modinfo.json", "Bei authors fehlt TRKS-Collective.");
    }

    private void CheckReadmes()
    {
        // In the template itself they wait in this folder until a new mod is set up.
        const string waiting = "tools/readme/";
        string[] parts = mod.UsesCore ? [Discord, Website, "TRKS Core"] : [Discord, Website, .. Settings.Select(setting => setting.Name), "/op-trks debug"];
        foreach (string name in new[] { "README.md", "README.de.md" })
        {
            string file = mod.Read(waiting + name) == null ? name : waiting + name;
            if (mod.Read(file) is not { } text)
            {
                Error(file, "Die README fehlt.");
                continue;
            }
            foreach (string part in parts)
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
            var json = JsonNode.Parse(text) as JsonObject ?? throw new StandardException($"{file} ist kein JSON-Objekt.");
            // Reads all keys now, because a key that is there twice only fails at the first access.
            _ = json.Count;
            return json;
        }
        catch (ArgumentException e)
        {
            throw new StandardException($"{file} hat einen Schlüssel doppelt: {e.Message}");
        }
        catch (JsonException e)
        {
            throw new StandardException($"{file} ist nicht lesbar: {e.Message}");
        }
    }
}
