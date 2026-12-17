#nullable enable
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace Quill.Domain.Tests;

public class ArchitectureTests
{
    private static readonly string[] Forbidden =
    {
        "PresentationCore", "PresentationFramework", "WindowsBase",
        "Microsoft.EntityFrameworkCore", "Microsoft.Data.Sqlite",
        "Quill.Application", "Quill.Infrastructure", "Quill.Desktop"
    };

    [Fact]
    public void Domain_project_declares_no_forbidden_dependencies()
    {
        var elements = XDocument.Load(FindDomainProject()).Descendants().ToList();

        Assert.DoesNotContain(elements, e => e.Name.LocalName == "ProjectReference");
        Assert.DoesNotContain(elements, e => e.Name.LocalName == "FrameworkReference");
        Assert.DoesNotContain(elements, e =>
            e.Name.LocalName is "PackageReference" or "Reference" &&
            IsForbidden((string?)e.Attribute("Include")));
        Assert.DoesNotContain(elements, e =>
            e.Name.LocalName == "UseWPF" &&
            e.Value.Trim().Equals("true", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(elements, e =>
            e.Name.LocalName is "TargetFramework" or "TargetFrameworks" &&
            e.Value.Contains("-windows", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Domain_assembly_uses_no_forbidden_assemblies()
    {
        var references = Assembly.Load("Quill.Domain")
            .GetReferencedAssemblies()
            .Select(a => a.Name);

        Assert.DoesNotContain(references, name => IsForbidden(name));
    }

    private static bool IsForbidden(string? name) =>
        name is not null &&
        Forbidden.Any(f => name.StartsWith(f, StringComparison.OrdinalIgnoreCase));

    private static string FindDomainProject()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Quill.slnx")))
                return Path.Combine(dir.FullName, "src", "Quill.Domain", "Quill.Domain.csproj");
        }

        throw new FileNotFoundException("Quill.slnx not found above the test output folder.");
    }
}
