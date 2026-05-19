using APPA.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace APPA.Pages
{
    [Authorize]
    public class SettingsModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public SettingsModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [BindProperty]
        public InputModel Input { get; set; }

        public string Email { get; set; }
        public string SuccessMessage { get; set; }
        public string ErrorMessage { get; set; }

        public class InputModel
        {
            [Display(Name = "Name")]
            [StringLength(100)]
            public string Name { get; set; }

            [Required]
            [Display(Name = "City")]
            [StringLength(100)]
            public string City { get; set; }

            [Required]
            [Display(Name = "Gender")]
            public string Gender { get; set; }

            [Required]
            [Display(Name = "Birthday")]
            [DataType(DataType.Date)]
            public DateOnly Birthday { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "New Password")]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
            public string NewPassword { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Confirm New Password")]
            [Compare("NewPassword", ErrorMessage = "The new password and confirmation password do not match.")]
            public string ConfirmNewPassword { get; set; }

            [DataType(DataType.Password)]
            [Display(Name = "Current Password")]
            public string CurrentPassword { get; set; }

        }

        public async Task OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                RedirectToPage("/Index");
                return;
            }

            Email = user.Email;
            Input = new InputModel
            {
                Name = user.Name,
                City = user.City,
                Gender = user.Gender,
                Birthday = user.Birthday
            };
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToPage("/Index");
            }

            if (string.IsNullOrEmpty(Input.NewPassword))
            {
                ModelState.Remove("Input.NewPassword");
                ModelState.Remove("Input.ConfirmNewPassword");
                ModelState.Remove("Input.CurrentPassword");
            }

            if (!ModelState.IsValid)
            {
                Email = user.Email;
                return Page();
            }

           
            user.Name = Input.Name;
            user.City = Input.City;
            user.Gender = Input.Gender;
            user.Birthday = Input.Birthday;

            if (!string.IsNullOrEmpty(Input.NewPassword))
            {
                if (string.IsNullOrEmpty(Input.CurrentPassword))
                {
                    ModelState.AddModelError(string.Empty, "Current password is required to change your password.");
                    Email = user.Email;
                    return Page();
                }

                var changePasswordResult = await _userManager.ChangePasswordAsync(user, Input.CurrentPassword, Input.NewPassword);
                if (!changePasswordResult.Succeeded)
                {
                    foreach (var error in changePasswordResult.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                    Email = user.Email;
                    return Page();
                }

                
            }

            
            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);
                SuccessMessage = "Your profile has been updated successfully!";
                Email = user.Email;
                Input = new InputModel
                {
                    Name = user.Name,
                    City = user.City,
                    Gender = user.Gender,
                    Birthday = user.Birthday
                };
                return Page();
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            Email = user.Email;
            return Page();
        }
    }
}
