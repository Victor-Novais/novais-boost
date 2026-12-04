namespace NovaisBoost.Core;

/// <summary>One MDM enrollment under HKLM\SOFTWARE\Microsoft\Enrollments.</summary>
/// <param name="State">EnrollmentState (1 = enrolled).</param>
/// <param name="ProviderId">ProviderID, for example "MS DM Server" for Microsoft Intune.</param>
public sealed record MdmEnrollment(int? State, string? ProviderId);

/// <summary>
/// Whether an organization manages this PC (F29.9): joined to an Active Directory domain, joined to Microsoft Entra ID,
/// or enrolled in an MDM such as Intune. Group Policy and MDM can overwrite the same settings the app changes, so a
/// managed PC stays read-only: diagnosis, metrics and preview work, nothing is applied.
/// </summary>
public sealed record ManagedPc(bool DomainJoined, bool EntraJoined, int MdmEnrollments, bool ReadFailed = false)
{
    public static ManagedPc NotManaged { get; } = new(false, false, 0);

    public bool IsManaged => DomainJoined || EntraJoined || MdmEnrollments > 0;

    /// <summary>Names of the management sources found, for the explanation.</summary>
    public IReadOnlyList<string> Sources =>
    [
        .. DomainJoined ? [Strings.T("managed.domain")] : Array.Empty<string>(),
        .. EntraJoined ? [Strings.T("managed.entra")] : Array.Empty<string>(),
        .. MdmEnrollments > 0 ? [Strings.T("managed.mdm")] : Array.Empty<string>()
    ];

    /// <summary>Null when the PC may be optimized; otherwise why every tweak is blocked.</summary>
    public string? BlockReason => IsManaged ? Strings.T("managed.readOnly", string.Join(", ", Sources)) : null;

    /// <summary>Counts only active enrollments that name a provider; leftovers of removed enrollments do not count.</summary>
    public static int ActiveEnrollments(IEnumerable<MdmEnrollment> enrollments) =>
        enrollments.Count(item => item.State == 1 && !string.IsNullOrWhiteSpace(item.ProviderId));
}
