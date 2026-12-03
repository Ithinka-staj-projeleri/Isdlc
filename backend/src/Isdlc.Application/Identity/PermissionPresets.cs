using Isdlc.Domain.Identity;

namespace Isdlc.Application.Identity;

/// <summary>
/// Ready-made permission sets: the usual jobs, so the user form can tick the boxes with one click. Never saved. Since Faz 8 ·
/// B9 only three jobs need a permission; developers, testers and sales people do their work in work items, which every user
/// can, so "Ekip üyesi" clears the boxes (docs/work-items.md → Kim ne yapabilir).
/// </summary>
public static class PermissionPresets
{
    public static readonly IReadOnlyList<(string Name, IReadOnlyList<Permission> Permissions)> All =
    [
        ("İş Analisti", [Permission.Analysis]),
        ("Proje Yöneticisi", [Permission.ProjectManagement]),
        ("Yazılım Departman Yöneticisi", [Permission.Approval]),
        ("Ekip üyesi", []),
    ];
}
