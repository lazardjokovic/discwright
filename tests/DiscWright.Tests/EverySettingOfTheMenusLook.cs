using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DiscWright.Core;
using DiscWright.Menu;

namespace DiscWright.Tests;

/// <summary>
/// Every setting of the menu's look, gone down one after another, and the same
/// four things proved of each: it is saved, it comes back, a file without it
/// opens as the menu comes, and it reaches the page a disc carries.
/// </summary>
/// <remarks>
/// <para>
/// A setting of the menu is named in several places: the look, the file's
/// writer, the file's reader, the menu's writer and the page. Each setting had
/// tests of its own for some of those, written when it was added, and nothing
/// said that all of them had all of it. A setting added to the look and
/// forgotten in the reader would be chosen, saved, and gone the next time the
/// project was opened, with no test red.
/// </para>
/// <para>
/// So nothing here names a setting. The settings are read off
/// <see cref="MenuLook"/> itself, and a new one is gone down with the rest the
/// day it is added. A setting of a kind this does not know how to change
/// fails, and says so, which is the point: it cannot be added without being
/// brought under the same four proofs.
/// </para>
/// </remarks>
public partial class EverySettingOfTheMenusLook
{
    /// <summary>
    /// Every setting with every value it can be given other than the one it
    /// comes with: the other values of a choice, yes for a tick, and for words
    /// somebody types, some words.
    /// </summary>
    public static TheoryData<string, string> EverySettingChanged()
    {
        TheoryData<string, string> all = [];

        foreach (ParameterInfo setting in TheSettings())
        {
            foreach (string value in WhatItCanBeChangedTo(setting))
            {
                all.Add(setting.Name!, value);
            }
        }

        return all;
    }

    [Fact]
    public void There_are_settings_to_go_down()
    {
        // A list read off the look that came back empty would pass every
        // theory here by running none of them.
        Assert.True(TheSettings().Length >= 16, "The look has lost its settings, or this no longer finds them.");
        Assert.True(EverySettingChanged().Count >= 30);
    }

    [Fact]
    public void Every_setting_comes_with_a_value_and_all_of_them_together_are_the_menu_as_it_comes()
    {
        // The value a setting comes with is what an older file gets. One with
        // none would have to be given by every file ever written.
        Assert.All(TheSettings(), setting => Assert.True(setting.HasDefaultValue, $"{setting.Name} comes with no value of its own."));
        Assert.Equal(MenuLook.Plain, With(null, null));
    }

    [Theory]
    [MemberData(nameof(EverySettingChanged))]
    public void A_setting_changed_is_no_longer_the_menu_as_it_comes(string setting, string value)
    {
        Assert.NotEqual(MenuLook.Plain, With(setting, value));
    }

    [Theory]
    [MemberData(nameof(EverySettingChanged))]
    public void A_setting_comes_back_as_it_was_saved(string setting, string value)
    {
        MenuLook chosen = With(setting, value);

        Assert.Equal(chosen, TheLookAsJson.Read(JsonDocument.Parse(Saved(chosen)).RootElement));
    }

    [Theory]
    [MemberData(nameof(EverySettingChanged))]
    public void A_file_written_before_a_setting_opens_as_the_menu_comes(string setting, string value)
    {
        // What the file says differently for this setting, taken out again:
        // that is the file an older version wrote, before the setting was.
        JsonObject saved = JsonNode.Parse(Saved(With(setting, value)))!.AsObject();
        JsonObject plain = JsonNode.Parse(Saved(MenuLook.Plain))!.AsObject();
        JsonObject look = saved["MenuLook"]!.AsObject();
        JsonObject asItComes = plain["MenuLook"]!.AsObject();

        string[] itsOwn = [.. look.Where(each => !JsonNode.DeepEquals(each.Value, asItComes[each.Key])).Select(each => each.Key)];

        Assert.True(itsOwn.Length > 0, $"{setting} set to {value} is written nowhere in the project file.");

        foreach (string name in itsOwn)
        {
            look.Remove(name);
        }

        // Nothing at all is what the reader gives for the menu as it comes.
        Assert.Null(TheLookAsJson.Read(JsonDocument.Parse(saved.ToJsonString()).RootElement));
    }

    [Theory]
    [MemberData(nameof(EverySettingChanged))]
    public void A_setting_reaches_the_page_a_disc_carries(string setting, string value)
    {
        Assert.NotEqual(MenuWriter.MenuPage(AMenu(MenuLook.Plain)), MenuWriter.MenuPage(AMenu(With(setting, value))));
    }

    [Fact]
    public void Every_word_of_the_look_the_page_is_given_is_read_by_one_of_the_menus_scripts()
    {
        // The other end of the same thing. A word written into the page for
        // each disc that no script reads is a setting that reaches the disc
        // and does nothing there.
        string page = MenuWriter.MenuPage(AMenu(MenuLook.Plain));
        string given = Assert.Single(page.Split('\n'), line => line.StartsWith("    look: ", StringComparison.Ordinal));
        string[] words = [.. AWordOfTheLook().Matches(given["    look: ".Length..]).Select(found => found.Groups[1].Value)];

        Assert.True(words.Length >= 9, "The look the page is given has lost its words: " + given);

        string scripts = string.Concat(TheMenusScripts.Select(name => File.ReadAllText(TheMenusFiles.AsBuilt(name))));

        Assert.All(words, word => Assert.Contains("look." + word, scripts, StringComparison.Ordinal));
    }

    private static readonly string[] TheMenusScripts = ["menu.js", "menu.hta.template", "design.js", "editor.js"];

    [GeneratedRegex("(?:^\\{ ?|, )([A-Za-z]+): ")]
    private static partial Regex AWordOfTheLook();

    private static ParameterInfo[] TheSettings() =>
        typeof(MenuLook).GetConstructors().OrderByDescending(each => each.GetParameters().Length).First().GetParameters();

    private static IEnumerable<string> WhatItCanBeChangedTo(ParameterInfo setting)
    {
        Type kind = Nullable.GetUnderlyingType(setting.ParameterType) ?? setting.ParameterType;

        if (kind == typeof(bool))
        {
            return [(!(bool)setting.DefaultValue!).ToString()];
        }

        if (kind.IsEnum)
        {
            object comesWith = Enum.ToObject(kind, setting.DefaultValue!);

            return [.. Enum.GetValues(kind).Cast<object>().Where(each => !each.Equals(comesWith)).Select(each => each.ToString()!)];
        }

        if (kind == typeof(string))
        {
            // Words somebody types. A colour where the name says it is one,
            // because anything else is tidied away to nothing on its way in.
            return [setting.Name!.Contains("Ink", StringComparison.Ordinal) ? "#aa3322" : "A heading of my own"];
        }

        throw new Xunit.Sdk.XunitException(
            $"{setting.Name} is a {kind.Name}, and nothing here says what a setting of that kind can be changed to. "
                + "Say it in WhatItCanBeChangedTo, so the setting is gone down with the rest.");
    }

    /// <summary>The menu as it comes, with one setting changed, or with none.</summary>
    private static MenuLook With(string? setting, string? value)
    {
        ParameterInfo[] settings = TheSettings();
        object?[] given = [.. settings.Select(each => each.DefaultValue is not null && each.ParameterType.IsEnum
            ? Enum.ToObject(each.ParameterType, each.DefaultValue)
            : each.DefaultValue)];

        if (setting is not null)
        {
            int at = Array.FindIndex(settings, each => each.Name == setting);
            Type kind = Nullable.GetUnderlyingType(settings[at].ParameterType) ?? settings[at].ParameterType;

            given[at] = kind == typeof(bool) ? bool.Parse(value!)
                : kind.IsEnum ? Enum.Parse(kind, value!)
                : value;
        }

        return (MenuLook)Activator.CreateInstance(typeof(MenuLook), given)!;
    }

    private static string Saved(MenuLook look)
    {
        using MemoryStream into = new();

        using (Utf8JsonWriter writing = new(into))
        {
            writing.WriteStartObject();
            TheLookAsJson.Write(writing, look);
            writing.WriteEndObject();
        }

        return Encoding.UTF8.GetString(into.ToArray());
    }

    // With music and both sounds, so that how loud they are is on the page,
    // and two games, so that the main menu and its heading are.
    private static MenuFacts AMenu(MenuLook look) =>
        new(
            "Hollow Knight",
            "DiscWright.Test",
            1,
            1,
            "Install",
            ["Install", "Exit"],
            OnlyOneAtATime: true,
            Games: [new MenuGame("Hollow Knight", string.Empty, string.Empty), new MenuGame("Hollow Road", string.Empty, string.Empty)],
            Music: "music.mp3",
            Look: look,
            MoveSound: "move.wav",
            PressSound: "press.wav");
}
