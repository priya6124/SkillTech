using System.Reflection;
using SkillTech.Server.Shared.Contracts;

namespace SkillTech.UnitTests.Architecture;

public class ModuleBoundaryTests
{
    private static readonly Assembly ServerAssembly = typeof(IModuleInstaller).Assembly;

    [Fact]
    public void AllElevenModules_ShouldHaveAnIModuleInstaller()
    {
        var expectedModules = new[]
        {
            "Identity", "Catalog", "Trainer", "Student", "Location",
            "Scheduling", "Booking", "Payments", "Billing", "Communication", "Reporting"
        };

        var installerNamespaces = ServerAssembly.GetTypes()
            .Where(t => typeof(IModuleInstaller).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract)
            .Select(t => t.Namespace ?? string.Empty)
            .ToHashSet();

        foreach (var module in expectedModules)
        {
            Assert.Contains($"SkillTech.Server.Modules.{module}.API", installerNamespaces);
        }
    }

    [Fact]
    public void Modules_ShouldNotDirectlyReferenceOtherModules()
    {
        const string modulePrefix = "SkillTech.Server.Modules.";
        var moduleTypes = ServerAssembly.GetTypes()
            .Where(t => (t.Namespace ?? string.Empty).StartsWith(modulePrefix, StringComparison.Ordinal))
            .ToList();

        foreach (var type in moduleTypes)
        {
            var ownModule = ExtractModuleName(type.Namespace!, modulePrefix);
            var referencedTypes = GetDirectlyReferencedTypes(type);

            foreach (var referenced in referencedTypes)
            {
                var refNs = referenced.Namespace ?? string.Empty;
                if (!refNs.StartsWith(modulePrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                var targetModule = ExtractModuleName(refNs, modulePrefix);
                Assert.True(
                    string.Equals(ownModule, targetModule, StringComparison.Ordinal),
                    $"{type.FullName} in module '{ownModule}' must not reference {referenced.FullName} in module '{targetModule}'.");
            }
        }
    }

    [Fact]
    public void ModuleDomainTypes_ShouldNotDependOnInfrastructureApiOrAspNetCore()
    {
        var domainTypes = ServerAssembly.GetTypes()
            .Where(t => (t.Namespace ?? string.Empty).Contains(".Modules.", StringComparison.Ordinal)
                     && (t.Namespace ?? string.Empty).EndsWith(".Domain", StringComparison.Ordinal))
            .ToList();

        foreach (var type in domainTypes)
        {
            var referencedTypes = GetDirectlyReferencedTypes(type);
            foreach (var referenced in referencedTypes)
            {
                var refNs = referenced.Namespace ?? string.Empty;
                var isAllowedIdentityBase =
                    (type.Namespace ?? string.Empty).StartsWith("SkillTech.Server.Modules.Identity.Domain", StringComparison.Ordinal) &&
                    string.Equals(refNs, "Microsoft.AspNetCore.Identity", StringComparison.Ordinal);

                Assert.False(
                    refNs.Contains(".Infrastructure", StringComparison.Ordinal) ||
                    refNs.Contains(".API", StringComparison.Ordinal) ||
                    (!isAllowedIdentityBase && refNs.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)),
                    $"Domain type {type.FullName} must not depend on {referenced.FullName}.");
            }
        }
    }

    private static string ExtractModuleName(string ns, string prefix)
    {
        var remainder = ns[prefix.Length..];
        var dotIndex = remainder.IndexOf('.');
        return dotIndex >= 0 ? remainder[..dotIndex] : remainder;
    }

    private static IEnumerable<Type> GetDirectlyReferencedTypes(Type type)
    {
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var results = new HashSet<Type>();

        if (type.BaseType is not null)
        {
            results.Add(type.BaseType);
        }

        foreach (var iface in type.GetInterfaces())
        {
            results.Add(iface);
        }

        foreach (var field in type.GetFields(flags))
        {
            results.Add(field.FieldType);
        }

        foreach (var prop in type.GetProperties(flags))
        {
            results.Add(prop.PropertyType);
        }

        foreach (var method in type.GetMethods(flags))
        {
            results.Add(method.ReturnType);
            foreach (var param in method.GetParameters())
            {
                results.Add(param.ParameterType);
            }
        }

        return results;
    }
}
