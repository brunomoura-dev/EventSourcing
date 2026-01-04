using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace OrderHubPoc.Aspire.Extensions;

internal static class PostgresContainerImageTags
{
    public const string Registry = "docker.io";
    public const string Image = "postgres";
    public const string Tag = "16.2";
}

public sealed class PostgresResource(string name, ParameterResource? username, ParameterResource password)
    : ContainerResource(ThrowIfNull(name)), IResourceWithServiceDiscovery
{
    private const string DefaultUser = "root";
    internal const string PrimaryEndpointName = "tcp";

    private ParameterResource? UserNameParameter { get; } = username;

    internal ReferenceExpression UserReference => UserNameParameter is not null
            ? ReferenceExpression.Create($"{UserNameParameter}")
            : ReferenceExpression.Create($"{DefaultUser}");

    public ParameterResource PasswordParameter { get; } = ThrowIfNull(password);

    private static T ThrowIfNull<T>([NotNull] T? argument,
        [CallerArgumentExpression(nameof(argument))]
        string? paramName = null)
    {
        return argument ?? throw new ArgumentNullException(paramName);
    }
}

public static class PostgresExtensions
{
    private const string UserEnvVarName = "root";
    private const string PasswordEnvVarName = "secret";
    private const int DefaultContainerPort = 5432;
    private const string DataDirectory = "/var/lib/postgresql/data";

    public static IResourceBuilder<PostgresResource> AddPostgres(
        this IDistributedApplicationBuilder builder,
        string name,
        int? port = null,
        IResourceBuilder<ParameterResource>? username = null,
        IResourceBuilder<ParameterResource>? password = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(name);

        var passwordParameter = password?.Resource ??
                              ParameterResourceBuilderExtensions.CreateDefaultPasswordParameter(builder,
                                  $"{name}-password");

        var resource = new PostgresResource(name, username?.Resource, passwordParameter);

        var postgres = builder
            .AddResource(resource)
            .WithImage(PostgresContainerImageTags.Image)
            .WithImageRegistry(PostgresContainerImageTags.Registry)
            .WithImageTag(PostgresContainerImageTags.Tag)
            .WithEndpoint(port: port, targetPort: DefaultContainerPort)
            .WithEnvironment(context =>
            {
                context.EnvironmentVariables[UserEnvVarName] = resource.UserReference;
                context.EnvironmentVariables[PasswordEnvVarName] = resource.PasswordParameter;
            });

        return postgres;
    }

    public static IResourceBuilder<PostgresResource> WithDataVolume(
        this IResourceBuilder<PostgresResource> builder,
        string? name = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.WithVolume(name ?? VolumeNameGenerator.Generate(builder, "data"), DataDirectory);
    }

    public static IResourceBuilder<PostgresResource> WithDataBindMount(
        this IResourceBuilder<PostgresResource> builder,
        string source)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrEmpty(source);

        return builder.WithBindMount(source, DataDirectory);
    }
}