using Microsoft.AspNetCore.Identity;
using TechXpress.Data.Entities;
using TechXpress.Services.Common;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;

namespace TechXpress.Services.Implementations;

public class ProfileService : IProfileService
{
    private readonly UserManager<ApplicationUser> _users;

    public ProfileService(UserManager<ApplicationUser> users) => _users = users;

    public async Task<ProfileInfo?> GetProfileAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null) return null;

        return new ProfileInfo
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Address = user.Address
        };
    }

    public async Task<ServiceResult> UpdateProfileAsync(string userId, UpdateProfileRequest request)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null) return ServiceResult.Fail("User not found.");

        var fullName = request.FullName?.Trim() ?? string.Empty;
        if (fullName.Length == 0) return ServiceResult.Fail("Full name is required.");
        if (fullName.Length > 150) return ServiceResult.Fail("Full name must be 150 characters or less.");

        var address = request.Address?.Trim();
        if (address is { Length: > 500 }) return ServiceResult.Fail("Address must be 500 characters or less.");

        var phone = request.PhoneNumber?.Trim();
        if (phone is { Length: > 30 }) return ServiceResult.Fail("Phone number is too long.");

        user.FullName = fullName;
        user.Address = string.IsNullOrEmpty(address) ? null : address;
        user.PhoneNumber = string.IsNullOrEmpty(phone) ? null : phone;

        var result = await _users.UpdateAsync(user);
        return result.Succeeded
            ? ServiceResult.Ok()
            : ServiceResult.Fail(string.Join(" ", result.Errors.Select(e => e.Description)));
    }
}
