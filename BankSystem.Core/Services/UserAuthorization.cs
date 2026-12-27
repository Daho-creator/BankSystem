using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BankSystem.Models;
using System;
namespace BankSystem.Services;

public static class UserAuthorization
{
    public static void EnsureRole(ICurrentUserSession session, UserRole requiredRole)
    {
        if (!session.IsSignedIn)
        {
            throw new UnauthorizedAccessException("Сначала выполните вход.");
        }

        if (session.Role != requiredRole)
        {
            throw new UnauthorizedAccessException(
                $"Операция доступна только для роли «{GetRoleName(requiredRole)}».");
        }
    }

    public static void EnsureActor(ICurrentUserSession session, string actorId, UserRole requiredRole)
    {
        EnsureRole(session, requiredRole);

        if (!string.Equals(session.UserId, actorId, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Идентификатор не совпадает с текущей сессией.");
        }
    }

    public static string GetRoleName(UserRole role) =>
        role switch
        {
            UserRole.Client => "Клиент",
            UserRole.Manager => "Менеджер",
            UserRole.Administrator => "Администратор",
            _ => role.ToString()
        };

    public static StaffRole ToStaffRole(UserRole role) =>
        role switch
        {
            UserRole.Manager => StaffRole.Manager,
            UserRole.Administrator => StaffRole.Administrator,
            _ => throw new ArgumentException("Роль не является сотрудником банка.", nameof(role))
        };
}