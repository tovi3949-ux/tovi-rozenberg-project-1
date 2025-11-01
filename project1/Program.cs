using System.CommandLine;
using System.IO;
using System.Text;

// --- bundle command options ---
var languageOption = new Option<string[]>(
    aliases: new[] { "--language", "-l" },
    description: "List of programming languages (or 'all')")
{
    IsRequired = true
};

var outputOption = new Option<string>(
    aliases: new[] { "--output", "-o" },
    description: "Bundle file name");

var noteOption = new Option<bool>(
    aliases: new[] { "--note", "-n" },
    description: "Include source code as comment");

var sortOption = new Option<string>(
    aliases: new[] { "--sort", "-s" },
    getDefaultValue: () => "name",
    description: "File copy order: 'name' or 'type'");

var removeEmptyLinesOption = new Option<bool>(
    aliases: new[] { "--remove-empty-lines", "-r" },
    description: "Remove empty lines");

var authorOption = new Option<string>(
    aliases: new[] { "--author", "-a" },
    description: "File author");

// --- bundle command ---
var bundleCommand = new Command("bundle", "Package code files into a single file");
bundleCommand.AddOption(languageOption);
bundleCommand.AddOption(outputOption);
bundleCommand.AddOption(noteOption);
bundleCommand.AddOption(sortOption);
bundleCommand.AddOption(removeEmptyLinesOption);
bundleCommand.AddOption(authorOption);

bundleCommand.SetHandler((string[] language, string? output, bool note, string sort, bool removeEmptyLines, string? author) =>
{
    string currentDir = Directory.GetCurrentDirectory();

    string[]? exts = language.Contains("all") ? null : language.Select(l => l.ToLower() switch
    {
        "csharp" or "cs" => ".cs",
        "javascript" or "js" => ".js",
        "python" or "py" => ".py",
        _ => throw new ArgumentException($"Unsupported language: {l}")
    }).ToArray();

    var files = Directory.GetFiles(currentDir, "*.*", SearchOption.AllDirectories)
        .Where(f => !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar) &&
                    !f.Contains(Path.DirectorySeparatorChar + "debug" + Path.DirectorySeparatorChar) &&
                    (exts == null || exts.Contains(Path.GetExtension(f).ToLower())))
        .ToList();

    if (sort.ToLower() == "name")
        files.Sort();
    else if (sort.ToLower() == "type")
        files.Sort((f1, f2) => Path.GetExtension(f1).CompareTo(Path.GetExtension(f2)));

    string outputPath = string.IsNullOrEmpty(output) ? Path.Combine(currentDir, "bundle.txt") : output;

    try
    {
        using var writer = new StreamWriter(outputPath, false, Encoding.UTF8);

        if (!string.IsNullOrEmpty(author))
            writer.WriteLine($"// Author: {author}");

        foreach (var file in files)
        {
            if (note)
                writer.WriteLine($"// Source: {Path.GetRelativePath(currentDir, file)}");

            var lines = File.ReadAllLines(file);
            if (removeEmptyLines)
                lines = lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();

            foreach (var line in lines)
                writer.WriteLine(line);
        }

        Console.WriteLine($"File saved successfully to {outputPath}");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error saving file: {ex.Message}");
    }
}, languageOption, outputOption, noteOption, sortOption, removeEmptyLinesOption, authorOption);

// --- create-rsp command ---
var createRspCommand = new Command("create-rsp", "Create a response file with a ready-made command");
createRspCommand.SetHandler(() =>
{
    Console.Write("Enter list of languages (or 'all'): ");
    string languages = Console.ReadLine() ?? "";

    Console.Write("Enter output file name: ");
    string output = Console.ReadLine() ?? "";

    Console.Write("Do you want to include source comments? (y/n): ");
    bool note = (Console.ReadLine()?.ToLower() == "y");

    Console.Write("File order ('name' or 'type'): ");
    string sort = Console.ReadLine() ?? "name";

    Console.Write("Remove empty lines? (y/n): ");
    bool removeEmpty = (Console.ReadLine()?.ToLower() == "y");

    Console.Write("Enter file author: ");
    string author = Console.ReadLine() ?? "";

    string rspCommand = $"bundle -l {languages} -o \"{output}\"" +
                        (note ? " -n" : "") +
                        $" -s {sort}" +
                        (removeEmpty ? " -r" : "") +
                        (!string.IsNullOrEmpty(author) ? $" -a \"{author}\"" : "");

    File.WriteAllText("bundle.rsp", rspCommand);
    Console.WriteLine("bundle.rsp file created successfully!");
});

// --- root command ---
var rootCommand = new RootCommand("CLI for bundling files");
rootCommand.AddCommand(bundleCommand);
rootCommand.AddCommand(createRspCommand);

await rootCommand.InvokeAsync(args);
