using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace AccSaber.Tests
{
    /// <summary>
    /// Tests to verify that all classes in the Models directory implement IModel
    /// and use the [UsedImplicitly] annotation.
    /// Note: These tests analyze source code directly since loading the assembly requires Unity dependencies.
    /// </summary>
    public class ModelInterfaceTests
    {
        [Fact]
        public void All_Models_Classes_Should_Implement_IModel()
        {
            List<ModelDeclaration> declarations = ReadModelDeclarations(FindModelsDirectory());

            string[] violations = [.. declarations
                .Where(declaration => declaration.IsClass && !ImplementsIModel(declaration, declarations, new HashSet<string>()))
                .Select(declaration => $"{declaration.FullName} does not implement IModel, inherit from a class that does, or implement an interface derived from IModel")];

            Assert.True(violations.Length == 0,
                "Found model classes that do not implement IModel:\n" + string.Join("\n", violations));
        }

        private static List<ModelDeclaration> ReadModelDeclarations(string modelsDirectory)
        {
            List<ModelDeclaration> declarations = [];
            foreach (string? file in Directory.GetFiles(modelsDirectory, "*.cs", SearchOption.AllDirectories))
            {
                string source = StripCommentsAndStrings(File.ReadAllText(file));
                string namespaceName = Regex.Match(source, @"\bnamespace\s+([\w.]+)").Groups[1].Value;
                string[] usings = [.. Regex.Matches(source, @"\busing\s+([\w.]+)\s*;")
                    .Cast<Match>().Select(match => match.Groups[1].Value)];
                Regex declarationPattern = new(@"\b(class|interface)\s+(\w+)(?:\s*<[^>{}]*>)?");

                foreach (Match match in declarationPattern.Matches(source))
                {
                    int previousSemicolon = source.LastIndexOf(';', match.Index);
                    int previousOpenBrace = source.LastIndexOf('{', match.Index);
                    int previousCloseBrace = source.LastIndexOf('}', match.Index);
                    int previousBoundary = Math.Max(previousSemicolon, Math.Max(previousOpenBrace, previousCloseBrace));
                    string priorText = source.Substring(previousBoundary + 1, match.Index - previousBoundary - 1);

                    // A generic constraint such as `where T : class` is not a type declaration.
                    if (match.Groups[1].Value == "class" && priorText.LastIndexOf("where", StringComparison.Ordinal) >= 0)
                        continue;

                    int headerStart = match.Index + match.Length;
                    int headerEnd = FindDeclarationBodyStart(source, headerStart);
                    if (headerEnd < 0) continue;
                    string header = source[headerStart..headerEnd];
                    int colon = header.IndexOf(':');
                    int where = header.IndexOf("where", StringComparison.Ordinal);
                    string basesText = colon < 0 ? string.Empty : header.Substring(colon + 1, (where < 0 ? header.Length : where) - colon - 1);
                    string[] bases = [.. SplitBaseTypes(basesText).Select(RemoveGenericArguments)];
                    string name = match.Groups[2].Value;
                    string fullName = string.IsNullOrEmpty(namespaceName) ? name : namespaceName + "." + name;
                    ModelDeclaration declaration = new(fullName, name, Path.GetFileName(file), match.Groups[1].Value == "class", bases, usings);
                    // A generic and non-generic type can share a name. Keep all the
                    // declarations so lookup can consider each arity.
                    declarations.Add(declaration);
                }
            }
            return declarations;
        }

        private static IEnumerable<string> SplitBaseTypes(string baseTypes)
        {
            int start = 0;
            int genericDepth = 0;
            for (int index = 0; index < baseTypes.Length; index++)
            {
                if (baseTypes[index] == '<')
                    genericDepth++;
                else if (baseTypes[index] == '>')
                    genericDepth--;
                else if (baseTypes[index] == ',' && genericDepth == 0)
                {
                    yield return baseTypes[start..index].Trim();
                    start = index + 1;
                }
            }

            if (start < baseTypes.Length)
                yield return baseTypes[start..].Trim();
        }

        private static string RemoveGenericArguments(string typeName)
        {
            int genericStart = typeName.IndexOf('<');
            return (genericStart < 0 ? typeName : typeName[..genericStart]).Trim();
        }

        private static string StripCommentsAndStrings(string source)
        {
            const string pattern = @"//[^\r\n]*|/\*[\s\S]*?\*/|@""(?:""""|[^""])*""|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'";
            static string evaluator(Match match) => string.Concat(match.Value.Select(character => character is '\r' or '\n' ? character : ' '));

            return Regex.Replace(source, pattern, evaluator);
        }

        private static int FindDeclarationBodyStart(string source, int start)
        {
            int genericDepth = 0;
            for (int index = start; index < source.Length; index++)
            {
                if (source[index] == '<')
                    genericDepth++;
                else if (source[index] == '>')
                    genericDepth--;
                else if (source[index] == '{' && genericDepth == 0)
                    return index;
            }

            return -1;
        }

        private static bool ImplementsIModel(ModelDeclaration declaration, IReadOnlyCollection<ModelDeclaration> declarations, ISet<string> visited)
        {
            string visitKey = declaration.FullName + "|" + string.Join(",", declaration.Bases);
            if (!visited.Add(visitKey))
                return false;

            foreach (string baseType in declaration.Bases)
            {
                string baseName = baseType.Trim();
                if (baseName == "IModel" || baseName.EndsWith(".IModel", StringComparison.Ordinal))
                    return true;

                int separator = declaration.FullName.LastIndexOf('.');
                string namespaceName = separator >= 0 ? declaration.FullName[..separator] : string.Empty;
                string qualifiedName = string.IsNullOrEmpty(namespaceName) ? baseName : namespaceName + "." + baseName;
                if (declarations.Any(candidate => candidate.FullName == qualifiedName && ImplementsIModel(candidate, declarations, new HashSet<string>(visited, StringComparer.Ordinal))))
                    return true;

                ModelDeclaration resolvedUsingBase = declaration.Usings.Select(usingName => usingName + "." + baseName)
                    .Select(candidateName => declarations.FirstOrDefault(candidate => candidate.FullName == candidateName))
                    .FirstOrDefault(candidate => candidate != null);
                if (resolvedUsingBase != null && ImplementsIModel(resolvedUsingBase, declarations, new HashSet<string>(visited, StringComparer.Ordinal)))
                    return true;
            }

            return false;
        }

        private sealed class ModelDeclaration
        {
            public ModelDeclaration(string fullName, string name, string fileName, bool isClass, string[] bases, string[] usings)
            {
                FullName = fullName;
                Name = name;
                IsClass = isClass;
                Bases = bases;
                FileName = fileName;
                Usings = usings;
            }

            public string FullName { get; }
            public string Name { get; }
            public bool IsClass { get; }
            public string[] Bases { get; }
            public string FileName { get; }
            public string[] Usings { get; }
        }
        private static string FindModelsDirectory()
        {
            string[] searchRoots =
            [
                AppContext.BaseDirectory,
                Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location),
                Directory.GetCurrentDirectory()
            ];

            foreach (string? root in searchRoots.Where(path => !string.IsNullOrEmpty(path)))
            {
                DirectoryInfo directory = new(root!);
                while (directory != null)
                {
                    string candidate = Path.Combine(directory.FullName, "AccSaber", "Models");
                    if (Directory.Exists(candidate))
                        return candidate;

                    candidate = Path.Combine(directory.FullName, "Models");
                    if (Path.GetFileName(directory.FullName).Equals("AccSaber", StringComparison.OrdinalIgnoreCase) && Directory.Exists(candidate))
                        return candidate;

                    directory = directory.Parent;
                }
            }

            throw new DirectoryNotFoundException("Could not locate the AccSaber/Models source directory.");
        }

        [Fact]
        public void All_Models_Classes_Should_Have_UsedImplicitly()
        {
            // Get all C# files in the Models directory
            string[] modelFiles = Directory.GetFiles(FindModelsDirectory(), "*.cs", SearchOption.AllDirectories);
            List<string> violations = [];

            foreach (string? file in modelFiles)
            {
                string source = StripCommentsAndStrings(File.ReadAllText(file));
                Regex declarationPattern = new(@"\b(class|interface)\s+(\w+)(?:\s*<[^>{}]*>)?");
                foreach (Match declaration in declarationPattern.Matches(source))
                {
                    if (declaration.Groups[1].Value != "class")
                        continue;

                    int headerStart = declaration.Index;
                    int previousBoundary = Math.Max(source.LastIndexOf(';', headerStart),
                        Math.Max(source.LastIndexOf('{', headerStart), source.LastIndexOf('}', headerStart)));
                    string prefix = source[(previousBoundary + 1)..headerStart];
                    if (Regex.IsMatch(prefix, @"\babstract\s+$"))
                        continue;

                    if (!Regex.IsMatch(prefix, @"\[\s*UsedImplicitly(?:Attribute)?\b"))
                        violations.Add($"{Path.GetFileName(file)}: Class '{declaration.Groups[2].Value}' missing [UsedImplicitly] attribute");
                }
            }

            if (violations.Any())
            {
                string message = "Found Model classes missing [UsedImplicitly] attribute:\n" + string.Join("\n", violations);
                Assert.Fail(message);
            }
        }
    }
}

