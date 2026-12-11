using TaskManager.Core.Entities;

namespace TaskManager.Api.Services;

public static class RoleAccess
{
    private static readonly IReadOnlyDictionary<string, int> Ranks = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["Applicant"] = 0,
        ["Developer"] = 1,
        ["Manager"] = 2,
        ["Director"] = 3,
        ["Admin"] = 4
    };

    public static bool CanManageWork(User? user) => user != null && Rank(user.Role?.Name) >= Rank("Manager");

    public static bool CanReviewApplications(User? user) => CanManageWork(user);

    public static bool CanAssignRole(User actor, string roleName)
    {
        var actorRank = Rank(actor.Role?.Name);
        var targetRank = Rank(roleName);
        return actorRank >= Rank("Manager") && targetRank >= Rank("Developer") && targetRank < actorRank;
    }

    public static bool CanManageMember(User actor, User member) =>
        actor.OrganizationId != null
        && actor.OrganizationId == member.OrganizationId
        && Rank(actor.Role?.Name) > Rank(member.Role?.Name);

    private static int Rank(string? roleName) =>
        roleName != null && Ranks.TryGetValue(roleName, out var rank) ? rank : -1;
}
