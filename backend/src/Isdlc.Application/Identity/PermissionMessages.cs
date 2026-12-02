using Isdlc.Application.Common;
using Isdlc.Domain.Identity;
using Isdlc.Domain.Projects;

namespace Isdlc.Application.Identity;

/// <summary>
/// What a user without the needed permission is told, and whom to ask (karar 2b). Pure, so every wording is tested
/// without a database. The same text goes to the screen (BlockedReason) and to the 403.
/// Contract: docs/configurability.md → Yetkisi olmayan kullanıcı.
/// </summary>
public static class PermissionMessages
{
    public static string ForStep(Permission permission, IReadOnlyList<string> admins) =>
        $"Bu adım için «{permission.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    public static string ForApproval(IReadOnlyList<string> admins) =>
        $"Bu adımı onaylamak için «{Permission.Approval.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    public static string ForDecision(IReadOnlyList<string> admins) =>
        $"Talep hakkında karar vermek için «{Permission.Approval.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    public static string ForNewRequest(IReadOnlyList<string> admins) =>
        $"Talep açmak için «{Permission.Analysis.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    /// <summary>A work item marked "Onay gerekir" is moved to Done (Faz 8, karar 21).</summary>
    public static string ForCompletingWorkItem(IReadOnlyList<string> admins) =>
        $"Bu görevi tamamlamak için «{Permission.Approval.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    public static string ForApprovalFlag(IReadOnlyList<string> admins) =>
        $"«Onay gerekir» işaretini değiştirmek için «{Permission.Approval.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    /// <summary>Adding or removing a waiting link between work items (Faz 8, karar 7b).</summary>
    public static string ForWorkItemLinks(IReadOnlyList<string> admins) =>
        $"Görevler arasında bekleme bağlantısı kurmak ya da kaldırmak için «{Permission.ProjectManagement.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    /// <summary>Adding, editing, ordering or deactivating a project's milestones (Faz 8, docs/work-items.md → 3.7).</summary>
    public static string ForMilestones(IReadOnlyList<string> admins) =>
        $"Aşama eklemek ve düzenlemek için «{Permission.ProjectManagement.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    /// <summary>Moving a project into or out of a status that needs a permission (Faz 8, karar 17b).</summary>
    public static string ForProjectStatus(Permission permission, ProjectStatus from, ProjectStatus to, IReadOnlyList<string> admins) =>
        $"Projeyi «{from.ToDisplayName()}» durumundan «{to.ToDisplayName()}» durumuna almak için «{permission.ToDisplayName()}» yetkisi gerekir. {AskAdmins(admins)}";

    /// <summary>400 when the chosen analyst or project manager lacks the permission.</summary>
    public static string SelectedUserLacks(Permission permission) =>
        $"Seçilen kişinin «{permission.ToDisplayName()}» yetkisi yok.";

    /// <summary>"Şirket yöneticinizden isteyin: Deniz Aydın, Mert Kaya." — without names when the company has none.</summary>
    public static string AskAdmins(IReadOnlyList<string> admins) =>
        admins.Count == 0 ? "Şirket yöneticinizden isteyin." : $"Şirket yöneticinizden isteyin: {string.Join(", ", admins)}.";
}
