#nullable disable

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Configuration;
using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using ASPNetCoreIdentityCustomFields.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Utilities;
using swas.BAL;
using swas.BAL.DTO;
using swas.BAL.Helpers;
using swas.BAL.Interfaces;
using swas.BAL.Repository;
using swas.BAL.Utility;
using swas.DAL;
using swas.DAL.Models;
using swas.UI.Helpers;


namespace swas.Areas.Identity.Pages.Account
{
    [Route("Identity/Account/Register")]
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> _userManager;
        private readonly Microsoft.AspNetCore.Identity.IUserStore<ApplicationUser> _userStore;
        private readonly Microsoft.AspNetCore.Identity.IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly ApplicationDbContext _context;
        private readonly Microsoft.AspNetCore.Identity.RoleManager<IdentityRole> _roleManager;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly IUnitRepository _unitRepository;
        private readonly IDdlRepository _DdlRepostory;
        private readonly IUnitStatusMapping _unitStatusMapping;
        private readonly IConfiguration _configuration;
        private readonly Appointmentservice _appointmentservice;
        public RegisterModel(Appointmentservice appointmentservice,
            Microsoft.AspNetCore.Identity.UserManager<ApplicationUser> userManager,
            Microsoft.AspNetCore.Identity.IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            ApplicationDbContext context,
             Microsoft.AspNetCore.Identity.RoleManager<IdentityRole> roleManager,
            IHttpContextAccessor httpContextAccessor,
            IUnitRepository unitRepository, IDdlRepository ddlRepository, IUnitStatusMapping unitStatusMapping, IConfiguration configuration)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _context = context;
            _roleManager = roleManager;
            _contextAccessor = httpContextAccessor;
            _unitRepository = unitRepository;
            _DdlRepostory = ddlRepository;
            _unitStatusMapping = unitStatusMapping;
            _configuration = configuration;
            _appointmentservice = appointmentservice;

        }
        public Microsoft.AspNetCore.Identity.PasswordOptions
    RegistrationPasswordOptions => _userManager.Options.Password;
        [BindProperty]

        public InputModel Input { get; set; }

        public string ReturnUrl { get; set; }

        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        [NotMapped]
        public string Command { get; set; }

        [NotMapped]
        public string Corps { get; set; }
        public List<SelectListItem> AppointmentList { get; set; } = new();
        public List<SelectListItem> SusNoList { get; set; } = new();
        [AllowAnonymous]
        public class InputModel
        {
            [Required(ErrorMessage = "UserName is required.")]

            [Display(Name = "UserName")]
            public string UserName { get; set; }

            [Required(ErrorMessage = "Password is required.")]
            [StringLength(15, ErrorMessage = "Password cannot exceed 15 characters.")]
            [RegularExpression(
       @"^[A-Za-z0-9_@]+$",
       ErrorMessage = "Only alphabets, numbers, _ and @ are allowed.")]
            [DataType(DataType.Password)]
            public string Password { get; set; }


            [Required(ErrorMessage = "Confirm Password is required.")]
            [DataType(DataType.Password)]
            [Display(Name = "Confirm Password")]
            [Compare(nameof(Password),
                ErrorMessage = "Password and Confirm Password do not match.")]
            public string ConfirmPassword { get; set; }

            [Required(ErrorMessage = "RoleName is required.")]
            [Display(Name = "RoleName")]
            public string RoleName { get; set; }

            [Required(ErrorMessage = "OfficerName is required.")]

            [Display(Name = "OfficerName")]
            public string OfficerName { get; set; }

            [Display(Name = "IAM User ID")]
            public string domain_iam { get; set; }

            [Display(Name = "Description IAM")]
            public string description_iam { get; set; }

            [Display(Name = "Role IAM")]
            public string RoleName_IAM { get; set; }

            [Display(Name = "Unit")]
            public int unitId { get; set; }

          
            [Display(Name = "Appointment")]
            public int appointment { get; set; }

    

            [Required(ErrorMessage = "Rank is required.")]
            [RegularExpression(@"^[a-zA-Z]*$", ErrorMessage = "Rank should contain only letters.")]
            [Display(Name = "Rank")]
            public string Rank { get; set; }


            [Display(Name = "Tele No (Army)")]
            public string Tele_Army { get; set; }

            [NotMapped]
            [Display(Name = "Existing Regn Id of the unit(If already Regd)")]
            public string ExRegnId { get; set; }

            public DateTime? CreatedDate { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(string returnUrl = null)
        {
            Login Logins = SessionHelper.GetObjectFromJson<Login>(HttpContext.Session, "User");
            string userName = HttpContext.Session.GetString("UserName");

            if (Logins.IsNotNull())
            {

                ReturnUrl = returnUrl;
                ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

                if (!ModelState.IsValid)
                {
                    return Page();
                }
                var addlroles = from Users in _userManager.Users
                                select new
                                {
                                    domain = Users.UserName,
                                    Name = Users.UserName
                                };
                List<AddlTask> tasks = new List<AddlTask>();
                foreach (var item in addlroles)
                {
                    AddlTask dt = new AddlTask();
                    dt.Id = item.domain;
                    dt.Name = item.Name;
                    tasks.Add(dt);
                }
                ViewData["unitdtl"] = _context.tbl_mUnitBranch.ToList();
                ViewData["AppointmentList"] = await _appointmentservice.LoadAppointments();
                ViewData["Unit"] = _context.tbl_mUnitBranch.ToList();
                await LoadAppointments();
                SusNoList = await _appointmentservice.LoadSusNo();
                Input = new InputModel();

                ViewData["IAMUser"] = tasks.ToList();

                if (Logins.unitid == 1)
                {
                    ViewData["roles"] = _roleManager.Roles
                            .Where(a => a.Name == "Unit" || a.Name == "Dte")
                            .Select(a => a)
                            .ToList();
                }
                else
                {
                    ViewData["roles"] = _roleManager.Roles
                           .Where(a => a.Name == "Unit")
                           .Select(a => a)
                           .ToList();
                }


                ViewData["rank"] = _context.mRank.ToList();


                List<mCommand> cl = new List<mCommand>();
                cl = await _DdlRepostory.ddlCommand();
                cl.Insert(0, new mCommand { comdid = 0, Command_Name = "--Select--" });
                ViewData["cl"] = _context.mCommand.ToList();

                ViewData["ty"] = _context.tbl_Type.ToList();
                List<Types> ty = new List<Types>();
                ty = await _DdlRepostory.ddlType();
                ty.Insert(0, new Types { Id = 0, Name = "--Select--" });



                List<UnitDtl> udtl = new List<UnitDtl>();

                udtl = await _unitRepository.GetAllUnitAsync();

                return Page();
            }

            else
            {
                ReturnUrl = returnUrl;
                ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

                SusNoList = await _appointmentservice.LoadSusNo();
                ViewData["AppointmentList"] = await _appointmentservice.LoadAppointments();
                ViewData["unitdtl"] = _context.tbl_mUnitBranch.ToList();
                await Task.Delay(1000);
                Input = new InputModel();
                Input.UserName = userName;


                var addlroles = from Users in _userManager.Users
                                select new
                                {
                                    domain = Users.UserName,
                                    Name = Users.UserName
                                };


                List<AddlTask> tasks = new List<AddlTask>();
                foreach (var item in addlroles)
                {
                    AddlTask dt = new AddlTask();
                    dt.Id = item.domain;
                    dt.Name = item.Name;
                    tasks.Add(dt);
                }

                ViewData["rank"] = _context.mRank.ToList();


                ViewData["Unit"] = _context.tbl_mUnitBranch.ToList();
                ViewData["IAMUser"] = tasks.ToList();

                ViewData["Corps"] = _context.mCorps.ToList();


                ViewData["corpsId"] = 0;
                List<mCommand> cl = new List<mCommand>();
                cl = await _DdlRepostory.ddlCommand();
                cl.Insert(0, new mCommand { comdid = 0, Command_Name = "--Select--" });
                ViewData["cl"] = _context.mCommand.ToList();

                ViewData["ty"] = _context.tbl_Type.ToList();


                List<Types> ty = new List<Types>();
                ty = await _DdlRepostory.ddlType();
                ty.Insert(0, new Types { Id = 0, Name = "--Select--" });



                List<UnitDtl> udtl = new List<UnitDtl>();

                udtl = await _unitRepository.GetAllUnitAsync();


                ViewData["roles"] = _roleManager.Roles.ToList();

                return Page();
            }

        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            // ==================================================
            // 1. Load All Dropdown Data
            // ==================================================

            TempData["Tabshift"] = 0;

            ViewData["unitdtl"] =
                await _context.tbl_mUnitBranch.ToListAsync();

            ViewData["Command"] =
                await _context.mCommand.ToListAsync();

            ViewData["Corps"] =
                await _context.mCorps.ToListAsync();

            await LoadAppointments();

            ViewData["roles"] = await _roleManager.Roles
                .Where(a => a.Name == "Unit" || a.Name == "Dte")
                .ToListAsync();

            returnUrl ??= Url.Content("~/Identity/Account/Register");

            ExternalLogins = (await _signInManager
                .GetExternalAuthenticationSchemesAsync()).ToList();


            // ==================================================
            // 2. Check Input Model
            // ==================================================

            if (Input == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid registration request.");

                return Page();
            }


            // ==================================================
            // 3. Validate Mandatory Fields
            // ==================================================

            if (string.IsNullOrWhiteSpace(Input.UserName))
            {
                ModelState.AddModelError(
                    "Input.UserName",
                    "Registration ID is required.");
            }

            if (string.IsNullOrWhiteSpace(Input.Rank))
            {
                ModelState.AddModelError(
                    "Input.Rank",
                    "Please select Rank.");
            }

            if (string.IsNullOrWhiteSpace(Input.OfficerName))
            {
                ModelState.AddModelError(
                    "Input.OfficerName",
                    "Officer Name is required.");
            }

            if (string.IsNullOrWhiteSpace(Input.Tele_Army))
            {
                ModelState.AddModelError(
                    "Input.Tele_Army",
                    "Telephone Number is required.");
            }

            if (Input.unitId <= 0)
            {
                ModelState.AddModelError(
                    "Input.unitId",
                    "Please select Unit.");
            }


            // ==================================================
            // 4. Password Validation
            // ==================================================

            if (string.IsNullOrWhiteSpace(Input.Password))
            {
                ModelState.AddModelError(
                    "Input.Password",
                    "Password is required.");
            }

            if (string.IsNullOrWhiteSpace(Input.ConfirmPassword))
            {
                ModelState.AddModelError(
                    "Input.ConfirmPassword",
                    "Confirm Password is required.");
            }

            if (!string.IsNullOrEmpty(Input.Password) &&
                !string.IsNullOrEmpty(Input.ConfirmPassword) &&
                !string.Equals(
                    Input.Password,
                    Input.ConfirmPassword,
                    StringComparison.Ordinal))
            {
                ModelState.AddModelError(
                    "Input.ConfirmPassword",
                    "Password and Confirm Password do not match.");
            }


            // ==================================================
            // 5. Role Validation
            // ==================================================

            if (string.IsNullOrWhiteSpace(Input.RoleName))
            {
                Input.RoleName = Environment.GetEnvironmentVariable(
                    "CommonUserNamePass__userName");
            }

            if (string.IsNullOrWhiteSpace(Input.RoleName))
            {
                ModelState.AddModelError(
                    "Input.RoleName",
                    "Please select Role.");
            }


            // ==================================================
            // 6. Check Complete Model Validation
            // ==================================================

            if (!ModelState.IsValid)
            {
                return Page();
            }


            // ==================================================
            // 7. Validate Selected Role
            // ==================================================

            var role = await _roleManager.FindByIdAsync(
                Input.RoleName
            );

            if (role == null ||
                (role.Name != "Unit" && role.Name != "Dte"))
            {
                ModelState.AddModelError(
                    "Input.RoleName",
                    "Please select a valid Role.");

                return Page();
            }


            // ==================================================
            // 8. Validate Selected Rank
            // ==================================================

            var rank = await _context.mRank
                .FirstOrDefaultAsync(
                    x => x.RankName == Input.Rank
                );

            if (rank == null)
            {
                ModelState.AddModelError(
                    "Input.Rank",
                    "Please select a valid Rank.");

                return Page();
            }

            var rankId = rank.Id;


            // ==================================================
            // 9. Existing Unit Registration Validation
            // ==================================================

            bool flg = true;

            bool unitUserExists = await _userManager.Users
                .AnyAsync(a => a.unitid == Input.unitId);

            if (unitUserExists)
            {
                var inputModel = await _userManager.Users
                    .FirstOrDefaultAsync(
                        a => a.unitid == Input.unitId
                    );

                flg = inputModel != null;
            }

            if (!flg)
            {
                ModelState.AddModelError(
                    "Input.UserName",
                    "Existing Regn ID Incorrect!");

                return Page();
            }


            // ==================================================
            // 10. Create Application User
            // ==================================================

            var user = CreateUser();

            user.EmailConfirmed = true;
            user.RoleName = Input.RoleName;
            user.domain_iam = Input.UserName;
            user.appointment = Input.appointment;
            user.unitid = Input.unitId;
            user.UserName = Input.UserName;
            user.Rank = rankId;
            user.Offr_Name = Input.OfficerName;
            user.Tele_Army = Input.Tele_Army;
            user.CreatedDate = DateTime.Now;
            user.Flag = true;

            await _userStore.SetUserNameAsync(
                user,
                Input.UserName,
                CancellationToken.None
            );

            await _emailStore.SetEmailAsync(
                user,
                Input.UserName,
                CancellationToken.None
            );


            // ==================================================
            // 11. Register User
            // ==================================================

            var result = await _userManager.CreateAsync(
                user,
                Input.Password
            );


            // ==================================================
            // 12. Registration Failed
            // ==================================================

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description
                    );
                }

                return Page();
            }


            // ==================================================
            // 13. Assign User Role
            // ==================================================

            var roleResult = await _userManager.AddToRoleAsync(
                user,
                "Unit"
            );

            if (!roleResult.Succeeded)
            {
                _logger.LogWarning(
                    "User account created but role assignment failed."
                );

                ModelState.AddModelError(
                    string.Empty,
                    "Account was created, but role assignment failed. " +
                    "Please contact the administrator before retrying."
                );

                return Page();
            }


            // ==================================================
            // 14. Registration Successful
            // ==================================================

            _logger.LogInformation(
                "User successfully registered."
            );

            TempData["SuccessMessage"] =
                "User successfully Registered!";

            return LocalRedirect("~/Identity/Account/Register");
        }
        private async Task LoadAppointments()
        {
            AppointmentList = await _context.MAppointments
                .Where(x => x.IsActive)
                .OrderBy(x => x.AppointmentName)
                .Select(x => new SelectListItem
                {
                    Value = x.ApptId.ToString(),
                    Text = x.AppointmentName
                })
                .ToListAsync();
        }
        [AllowAnonymous]
        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(ApplicationUser)}'. " +
                    $"Ensure that '{nameof(ApplicationUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }
        private Microsoft.AspNetCore.Identity.IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (Microsoft.AspNetCore.Identity.IUserEmailStore<ApplicationUser>)_userStore;
        }



        [HttpPost]


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> OnPostAddOrEdit(UnitDtl UnitData)
        {
            // =====================================================
            // 1. PREPARE WATERMARK
            // =====================================================

            var ipAddress = HttpContext.Connection.RemoteIpAddress?
                .MapToIPv4()
                .ToString();

            var currentDatetime = DateTime.Now
                .ToString("dd-MM-yyyy HH:mm:ss");

            var watermarkText = $" {ipAddress}\n  {currentDatetime}";

            TempData["ipadd"] = watermarkText;

            // =====================================================
            // 2. GET SESSION USER
            // =====================================================

            Login Logins = SessionHelper.GetObjectFromJson<Login>(
                HttpContext.Session, "User");

            bool isLoggedIn = Logins.IsNotNull();

            // =====================================================
            // 3. SET UPDATED USER DETAILS
            // =====================================================

            UnitData.UpdatedBy = isLoggedIn
                ? Logins.ActualUserName + "(" + Logins.Unit + ")"
                : HttpContext.Session.GetString("UserName");

            UnitData.UpdatedDate = DateTime.Now;

            // =====================================================
            // 4. SAVE UNIT DETAILS
            // =====================================================

            int result = await _unitRepository.Save(UnitData);

            var newunit = await _unitRepository
                .GetUnitDtlwithname(UnitData.UnitName);

            // =====================================================
            // 5. PREPARE RESPONSE MESSAGE
            // =====================================================

            bool isSuccess = result == 1;

            string message = isSuccess
                ? "Unit successfully created!"
                : "Unit Already Exist... Check SUS No or Unit Name!";

            // =====================================================
            // 6. LOAD EXISTING UNIT DETAILS
            // =====================================================

            List<UnitDtl> udtl = await _unitRepository.GetAllUnitAsync();

            ViewData["corpsId"] = 0;

            // =====================================================
            // 7. PREPARE COMMAND DROPDOWN
            // =====================================================

            List<mCommand> cl = await _DdlRepostory.ddlCommand();

            cl.Insert(0, new mCommand
            {
                comdid = 0,
                Command_Name = "--Select--"
            });

            ViewData["cl"] = cl.ToList();

            // =====================================================
            // 8. PREPARE TYPE DROPDOWN
            // =====================================================

            List<Types> ty = await _DdlRepostory.ddlType();

            ty.Insert(0, new Types
            {
                Id = 0,
                Name = "--Select--"
            });

            ViewData["ty"] = ty.ToList();

            // =====================================================
            // 9. RETURN JSON FOR AJAX REQUEST
            // =====================================================

            bool isAjaxRequest =
                Request.Headers["X-Requested-With"] == "XMLHttpRequest";

            if (isAjaxRequest)
            {
                return new JsonResult(new
                {
                    status = isSuccess,
                    message = message,
                    data = newunit
                });
            }

            // =====================================================
            // 10. EXISTING NORMAL FORM SUBMISSION
            // =====================================================

            if (isSuccess)
            {
                TempData["SuccessMessage"] = message;
            }
            else
            {
                TempData["FailureMessage"] = message;
            }

            if (isLoggedIn && UnitData.Updatecde == 1)
            {
                return Redirect("OnPostAsync");
            }

            return LocalRedirect("~/Identity/Account/Register");
        }

        public async Task<IActionResult> OnPostCheckUserName()
        {
            Login Logins = SessionHelper.GetObjectFromJson<Login>(HttpContext.Session, "User");
            string userName = HttpContext.Session.GetString("UserName");


            var user = _userManager.Users.FirstOrDefault(u => u.UserName == userName);

            if (user != null)
            {
                return LocalRedirect("/Identity/Account/Login");
            }
            else
            {
                TempData["Message"] = "Please register yourself first.";

                var addlroles = from Users in _userManager.Users
                                select new
                                {
                                    domain = Users.UserName,
                                    Name = Users.UserName
                                };
                List<AddlTask> tasks = new List<AddlTask>();
                foreach (var item in addlroles)
                {
                    AddlTask dt = new AddlTask();
                    dt.Id = item.domain;
                    dt.Name = item.Name;
                    tasks.Add(dt);
                }
                ViewData["unitdtl"] = _context.tbl_mUnitBranch.ToList();
                ViewData["Unit"] = _context.tbl_mUnitBranch.ToList();
                Input = new InputModel();
                Input.UserName = userName;

                ViewData["IAMUser"] = tasks.ToList();

                List<mCommand> cl = new List<mCommand>();
                cl = await _DdlRepostory.ddlCommand();
                cl.Insert(0, new mCommand { comdid = 0, Command_Name = "--Select--" });
                ViewData["cl"] = _context.mCommand.ToList();

                ViewData["ty"] = _context.tbl_Type.ToList();
                List<Types> ty = new List<Types>();
                ty = await _DdlRepostory.ddlType();
                ty.Insert(0, new Types { Id = 0, Name = "--Select--" });

                List<UnitDtl> udtl = new List<UnitDtl>();

                udtl = await _unitRepository.GetAllUnitAsync();

                return Page();
            }

        }

    }
}
