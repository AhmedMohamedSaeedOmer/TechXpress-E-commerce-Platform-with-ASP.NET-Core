using TechXpress.Services.Common;
using TechXpress.Services.Models;

namespace TechXpress.Services.Interfaces;

public interface IProfileService
{
    Task<ProfileInfo?> GetProfileAsync(string userId);
    Task<ServiceResult> UpdateProfileAsync(string userId, UpdateProfileRequest request);
}
