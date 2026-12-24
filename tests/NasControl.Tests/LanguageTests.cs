using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NasControl.Localization;
using Xunit;

namespace NasControl.Tests;

/// <summary>Keeps the per-language dictionaries complete and consistent with each other.</summary>
public class LanguageTests
{
    public static TheoryData<string> Codes()
    {
        var data = new TheoryData<string>();
        foreach (var language in L.Languages)
            data.Add(language.Code);
        return data;
    }

    [Fact]
    public void LanguageList_IsValid()
    {
        Assert.NotEmpty(L.Languages);
        Assert.Equal(L.Languages.Count, L.Languages.Select(l => l.Code).Distinct().Count());
        Assert.All(L.Languages, l => Assert.False(string.IsNullOrWhiteSpace(l.Name)));
        Assert.True(L.IsSupported(L.FallbackCode));
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void Dictionary_HasSameKeysAsFallback(string code)
    {
        var reference = L.LoadDictionary(L.FallbackCode);
        var dictionary = L.LoadDictionary(code);

        Assert.Empty(reference.Keys.Except(dictionary.Keys));   // missing in this language
        Assert.Empty(dictionary.Keys.Except(reference.Keys));   // unknown extra keys
        Assert.All(dictionary, kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), $"{code}: empty text for {kv.Key}"));
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void Dictionary_HasSamePlaceholdersAsFallback(string code)
    {
        var reference = L.LoadDictionary(L.FallbackCode);
        var dictionary = L.LoadDictionary(code);

        foreach (var (key, text) in reference)
        {
            if (!dictionary.TryGetValue(key, out var translated))
                continue; // reported by the key test
            Assert.True(Placeholders(text).SetEquals(Placeholders(translated)),
                $"{code}: placeholders of '{key}' differ from {L.FallbackCode}");
        }
    }

    [Theory]
    [MemberData(nameof(Codes))]
    public void EveryTextProperty_HasAKey(string code)
    {
        var previous = L.Current;
        try
        {
            L.Current = code;
            var properties = typeof(L)
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(p => p.PropertyType == typeof(string) && p.Name is not (nameof(L.Current) or nameof(L.FallbackCode)));
            foreach (var property in properties)
            {
                var text = (string)property.GetValue(null)!;
                Assert.False(text.StartsWith('[') && text.EndsWith(']'), $"{code}: missing key {property.Name}");
            }
        }
        finally
        {
            L.Current = previous;
        }
    }

    [Fact]
    public void EveryTextInXaml_HasAKey()
    {
        var views = Path.Combine(SourceFolder(), "..", "..", "src", "NasControl", "Views");
        var keys = Directory.GetFiles(views, "*.xaml")
            .SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\{loc:T (\w+)\}"))
            .Select(m => m.Groups[1].Value).ToHashSet();
        Assert.NotEmpty(keys);
        Assert.Empty(keys.Except(L.LoadDictionary(L.FallbackCode).Keys));
    }

    private static string SourceFolder([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    private static HashSet<string> Placeholders(string text) =>
        Regex.Matches(text, @"\{(\w+)\}").Select(m => m.Groups[1].Value).ToHashSet();
}
