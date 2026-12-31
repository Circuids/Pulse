using System.Diagnostics.CodeAnalysis;
using Circuids.Pulse.Internal;
using Microsoft.Extensions.DependencyInjection;

namespace Circuids.Pulse;

/// <summary>
/// Configuration surface for Pulse, supplied to
/// <see cref="Extensions.PulseServiceCollectionExtensions.AddPulse"/>.
/// </summary>
public sealed class PulseBuilder
{
    private readonly List<SuiteRegistration> _suites = new();

    /// <summary>
    /// Initializes a new <see cref="PulseBuilder"/>. Consumers normally do not construct this
    /// directly; Pulse's DI registration creates it and passes it to the configuration delegate.
    /// </summary>
    public PulseBuilder(IServiceCollection services)
    {
        Services = services ?? throw new ArgumentNullException(nameof(services));
    }

    /// <summary>The service collection Pulse is registering into.</summary>
    public IServiceCollection Services { get; }

    /// <summary>
    /// Optional freeform label written verbatim to <see cref="TestRunReport.AssignedPlatform"/>.
    /// Pulse does not interpret this value. If left <see langword="null"/>, the report carries
    /// the literal string <c>"(unassigned)"</c>.
    /// </summary>
    public string? AssignedPlatform { get; set; }

    /// <summary>
    /// Optional writable directory for Microsoft.Testing.Platform results. Embedded hosts whose
    /// application directory is read-only should provide an absolute path owned by the app.
    /// When unset, the host keeps Microsoft.Testing.Platform's default results directory.
    /// </summary>
    public string? ResultsDirectory { get; set; }

    /// <summary>
    /// Default cooperative timeout applied to tests that don't set
    /// <see cref="PulseCaseAttribute.TimeoutMs"/> or <see cref="PulseMatrixAttribute.TimeoutMs"/>.
    /// <see langword="null"/> (the default) means "no clock". Enforcement requires the test
    /// method to accept a trailing <see cref="CancellationToken"/> parameter and honor it.
    /// </summary>
    public TimeSpan? DefaultTestTimeout { get; set; }

    /// <summary>
    /// Registers a suite type that Pulse will resolve at run time (via <see cref="ActivatorUtilities"/>)
    /// from a per-suite DI scope created over the host's <see cref="IServiceProvider"/>. Scoped
    /// services injected into the suite are distinct per suite and disposed when the suite finishes.
    /// The suite type's public methods and constructors are preserved for IL trimming.
    /// </summary>
    public PulseBuilder AddSuite<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicConstructors)] TSuite>() where TSuite : class
    {
        _suites.Add(new SuiteRegistration(typeof(TSuite), null));
        return this;
    }

    /// <summary>
    /// Registers a suite type with an explicit factory. Use this when the suite has dependencies
    /// that aren't (or shouldn't be) registered in the host's <see cref="IServiceProvider"/>.
    /// The factory receives the per-suite scoped <see cref="IServiceProvider"/>, so services it
    /// resolves share the suite's lifetime and are disposed when the suite finishes.
    /// The suite type's public methods and constructors are preserved for IL trimming.
    /// </summary>
    public PulseBuilder AddSuite<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicConstructors)] TSuite>(Func<IServiceProvider, TSuite> factory) where TSuite : class
    {
        if (factory is null) throw new ArgumentNullException(nameof(factory));
        _suites.Add(new SuiteRegistration(typeof(TSuite), sp => factory(sp)));
        return this;
    }

    /// <summary>
    /// Registers a suite by <see cref="Type"/> with an explicit factory. The factory must return
    /// an instance assignable to <paramref name="suiteType"/> and receives the per-suite scoped
    /// <see cref="IServiceProvider"/>. The suite type's public methods and constructors are
    /// preserved for IL trimming.
    /// </summary>
    public PulseBuilder AddSuite(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicConstructors)] Type suiteType,
        Func<IServiceProvider, object> factory)
    {
        if (suiteType is null) throw new ArgumentNullException(nameof(suiteType));
        if (factory is null) throw new ArgumentNullException(nameof(factory));
        _suites.Add(new SuiteRegistration(suiteType, factory));
        return this;
    }

    internal IReadOnlyList<SuiteRegistration> Suites => _suites;
}
