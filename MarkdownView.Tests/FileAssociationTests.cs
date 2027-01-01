using System.IO;
using MarkdownView.Services;
using Microsoft.Win32;

namespace MarkdownView.Tests;

/// <summary>The .md association, in a registry key of its own.</summary>
public sealed class FileAssociationTests : IDisposable
{
    private const string Classes = @"Software\Classes\", OldCommand = Classes + @"MDLightView.Markdown\shell\open\command";
    private const string Choice = @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.md\UserChoice";
    private readonly string _path = @"Software\MarkdownView.Tests." + Guid.NewGuid().ToString("N");
    private readonly RegistryKey _root;

    public FileAssociationTests()
    {
        _root = Registry.CurrentUser.CreateSubKey(_path);
        FileAssociation.Root = _root;
    }

    public void Dispose()
    {
        FileAssociation.Root = Registry.CurrentUser;
        _root.Dispose();
        Registry.CurrentUser.DeleteSubKeyTree(_path);
    }

    private void Set(string key, string name, string value)
    {
        using var k = _root.CreateSubKey(key);
        k.SetValue(name, value);
    }

    private string? Value(string key, string name)
    {
        using var k = _root.OpenSubKey(key);
        return k?.GetValue(name) as string;
    }

    private static string ThisExe => $"\"{Environment.ProcessPath}\" \"%1\"";

    /// <summary>What MD LightView 1.0.10 wrote, for an exe that is gone as after the update.</summary>
    private void RegisterOld(string command)
    {
        Set(OldCommand, "", command);
        Set(Classes + @"Applications\MDLightView.exe\shell\open\command", "", command);
        Set(Classes + @".md\OpenWithProgids", "MDLightView.Markdown", "");
        Set(Classes + ".md", "", "MDLightView.Markdown");
        Set(@"Software\MDLightView\Capabilities", "ApplicationName", "MD LightView");
        Set(@"Software\RegisteredApplications", "MD LightView", @"Software\MDLightView\Capabilities");
    }

    [Fact]
    public void Registering_and_removing_leaves_nothing_behind()
    {
        Assert.Equal(AssociationState.NotRegistered, FileAssociation.State);
        Assert.True(FileAssociation.Register());
        Assert.Equal(AssociationState.Default, FileAssociation.State);
        Assert.Equal(ThisExe, Value(Classes + @"MarkdownView.Markdown\shell\open\command", ""));

        FileAssociation.Unregister();
        Assert.Equal(AssociationState.NotRegistered, FileAssociation.State);
        Assert.Null(Value(@"Software\RegisteredApplications", "Markdown View"));
    }

    [Fact]
    public void The_file_type_of_MD_LightView_is_taken_over_by_the_update()
    {
        RegisterOld("\"C:\\Gone\\MDLightView.exe\" \"%1\"");
        FileAssociation.RefreshIfRegistered();

        Assert.Equal(AssociationState.Default, FileAssociation.State);
        Assert.Equal("MarkdownView.Markdown", Value(Classes + ".md", ""));
        Assert.Null(Value(Classes + @".md\OpenWithProgids", "MDLightView.Markdown"));
        Assert.Null(Value(@"Software\RegisteredApplications", "MD LightView"));
        Assert.Equal(@"Software\MarkdownView\Capabilities", Value(@"Software\RegisteredApplications", "Markdown View"));

        FileAssociation.Unregister();
        using var classes = _root.OpenSubKey(@"Software\Classes")!;
        Assert.DoesNotContain(classes.GetSubKeyNames(), n => n.Contains("LightView") || n.Contains("MarkdownView"));
    }

    [Theory, InlineData("MDLightView.Markdown"), InlineData(@"Applications\MDLightView.exe")]
    public void A_default_the_user_chose_under_the_old_name_opens_this_app(string chosen)
    {
        RegisterOld("\"C:\\Gone\\MDLightView.exe\" \"%1\"");
        Set(Choice, "ProgId", chosen);
        FileAssociation.RefreshIfRegistered();

        Assert.Equal(AssociationState.Default, FileAssociation.State);
        Assert.Equal(ThisExe, Value(Classes + chosen + @"\shell\open\command", ""));
    }

    [Fact]
    public void An_MD_LightView_that_is_still_installed_is_left_alone()
    {
        string command = $"\"{Path.Combine(Environment.SystemDirectory, "notepad.exe")}\" \"%1\""; // any other program that exists
        RegisterOld(command);
        FileAssociation.RefreshIfRegistered();
        Assert.Equal(AssociationState.NotRegistered, FileAssociation.State);

        FileAssociation.Register();
        FileAssociation.Unregister();
        Assert.Equal(command, Value(OldCommand, ""));
        Assert.Equal("MDLightView.Markdown", Value(Classes + ".md", ""));
    }
}
