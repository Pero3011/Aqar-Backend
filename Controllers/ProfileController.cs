using System.Security.Claims;
using Aqar.API.DTOs;
using Aqar.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Aqar.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;

    public ProfileController(IProfileService profileService)
    {
        _profileService = profileService;
    }

    // GET api/profile
    [HttpGet]
    public ActionResult<UserProfileDto> GetProfile()
    {
        var profile = _profileService.GetProfile(GetUserId());

        if (profile == null)
            return NotFound("User not found.");

        return Ok(profile);
    }

    // PUT api/profile
    [HttpPut]
    public ActionResult<UserProfileDto> UpdateProfile([FromBody] UpdateProfileDto model)
    {
        var userId = GetUserId();

        if (_profileService.GetProfile(userId) == null)
            return NotFound("User not found.");

        var profile = _profileService.UpdateProfile(userId, model);

        if (profile == null)
            return BadRequest("Email is already in use.");

        return Ok(profile);
    }

    // PUT api/profile/password
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest model)
    {
        var (succeeded, error) = await _profileService.ChangePasswordAsync(GetUserId(), model);

        if (!succeeded)
            return BadRequest(new { message = error ?? "Could not change password." });

        return Ok(new { message = "Password updated successfully." });
    }

    // رقم اليوزر بييجي من التوكن مش من الريكوست
    private Guid GetUserId()
    {
        return Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
    }
}

