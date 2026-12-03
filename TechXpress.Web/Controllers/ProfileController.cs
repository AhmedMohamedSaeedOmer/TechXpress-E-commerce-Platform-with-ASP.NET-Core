using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TechXpress.Data.Entities;
using TechXpress.Services.Interfaces;
using TechXpress.Services.Models;
using TechXpress.Web.ViewModels;

namespace TechXpress.Web.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly IProfileService _profiles;
    private readonly IOrderService _orders;
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;

    public ProfileController(
        IProfileService profiles, IOrderService orders,
        UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
    {
        _profiles = profiles;
        _orders = orders;
        _users = users;
        _signIn = signIn;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /Profile
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var profile = await _profiles.GetProfileAsync(UserId);
        if (profile is null) return NotFound();

        return View(new ProfilePageViewModel
        {
            Email = profile.Email,
            ProfileForm = new ProfileFormViewModel
            {
                FullName = profile.FullName,
                Address = profile.Address,
                PhoneNumber = profile.PhoneNumber
            }
        });
    }

    // POST /Profile/Update
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(ProfileFormViewModel profileForm)
    {
        if (!ModelState.IsValid)
            return await RedisplayAsync(profileForm);

        var result = await _profiles.UpdateProfileAsync(UserId, new UpdateProfileRequest
        {
            FullName = profileForm.FullName,
            Address = profileForm.Address,
            PhoneNumber = profileForm.PhoneNumber
        });

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Could not update your profile.");
            return await RedisplayAsync(profileForm);
        }

        TempData["Success"] = "Your profile was updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Profile/ChangePassword
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel passwordForm)
    {
        var profile = await _profiles.GetProfileAsync(UserId);
        if (profile is null) return NotFound();

        if (!ModelState.IsValid)
            return await RedisplayAsync(new ProfileFormViewModel
            {
                FullName = profile.FullName,
                Address = profile.Address,
                PhoneNumber = profile.PhoneNumber
            });

        var user = await _users.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _users.ChangePasswordAsync(user, passwordForm.CurrentPassword, passwordForm.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return await RedisplayAsync(new ProfileFormViewModel
            {
                FullName = profile.FullName,
                Address = profile.Address,
                PhoneNumber = profile.PhoneNumber
            });
        }

        await _signIn.RefreshSignInAsync(user);   // keep the customer logged in
        TempData["Success"] = "Your password was changed.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Profile/Orders
    [HttpGet("Profile/Orders")]
    public async Task<IActionResult> Orders() =>
        View(await _orders.GetOrdersByUserAsync(UserId));

    // GET /Profile/Orders/5   (404 if the order belongs to someone else)
    [HttpGet("Profile/Orders/{id:int}")]
    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await _orders.GetOrderForUserAsync(id, UserId);
        if (order is null) return NotFound();

        return View(order);
    }

    // POST /Profile/Orders/5/Cancel   (customers can only cancel a Pending order)
    [HttpPost("Profile/Orders/{id:int}/Cancel"), ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int id)
    {
        var order = await _orders.GetOrderForUserAsync(id, UserId);
        if (order is null) return NotFound();

        if (order.Status != OrderStatus.Pending)
        {
            TempData["Error"] = $"An order that is {order.Status} cannot be cancelled here.";
            return RedirectToAction(nameof(OrderDetails), new { id });
        }

        var result = await _orders.CancelOrderAsync(id, UserId);
        if (result.Succeeded) TempData["Success"] = "Your order was cancelled.";
        else TempData["Error"] = result.Error;

        return RedirectToAction(nameof(OrderDetails), new { id });
    }

    private async Task<IActionResult> RedisplayAsync(ProfileFormViewModel form)
    {
        var profile = await _profiles.GetProfileAsync(UserId);
        if (profile is null) return NotFound();

        return View("Index", new ProfilePageViewModel
        {
            Email = profile.Email,
            ProfileForm = form
        });
    }
}
