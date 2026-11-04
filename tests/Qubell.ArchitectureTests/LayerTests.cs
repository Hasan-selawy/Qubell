using System.Reflection;
using Microsoft.AspNetCore.Mvc;
using Qubell.Application;
using Qubell.Infrastructure.Context;
using Xunit;
namespace Qubell.ArchitectureTests;

public sealed class LayerTests
{
    [Fact]
    public void Controllers_depend_only_on_application_services()
    {
        var controllers = typeof(Program).Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t));
        foreach (var type in controllers)
        {
            foreach (var parameter in type.GetConstructors().SelectMany(c => c.GetParameters())) { Assert.StartsWith("Qubell.Application.Services.Abstractions", parameter.ParameterType.Namespace); }
            Assert.DoesNotContain(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), f => f.FieldType == typeof(QubellDbContext) || f.FieldType.Namespace?.StartsWith("Qubell.Infrastructure.Models", StringComparison.Ordinal) == true);
        }
    }
    [Fact]
    public void Application_has_no_http_types()
    {
        var types = typeof(Startup).Assembly.GetTypes();
        foreach (var type in types)
        {
            var signatures = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)).Concat(type.GetConstructors().SelectMany(c => c.GetParameters().Select(p => p.ParameterType)));
            foreach (var signature in signatures) { Assert.False(UsesHttp(signature), $"{type.FullName} exposes {signature.FullName}"); }
        }
    }
    private static bool UsesHttp(Type t) => t.Namespace?.StartsWith("Microsoft.AspNetCore.Http", StringComparison.Ordinal) == true || t.Namespace?.StartsWith("Microsoft.AspNetCore.Mvc", StringComparison.Ordinal) == true || t.GetGenericArguments().Any(UsesHttp);
    [Fact] public void Infrastructure_never_references_application() => Assert.DoesNotContain(typeof(QubellDbContext).Assembly.GetReferencedAssemblies(), a => a.Name == "Qubell.Application");
}
