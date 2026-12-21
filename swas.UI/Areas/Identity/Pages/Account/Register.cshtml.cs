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
            [StringLength(100,
       ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.",
       MinimumLength = 6)]
            [RegularExpression(@"^[a-zA-Z0-9_@]+$",
       ErrorMessage = "Only letters, numbers, underscore (_) and @ are allowed.")]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }


            [Required(ErrorMessage = "Confirm password is required.")]
            [RegularExpression(@"^[a-zA-Z0-9_@]+$",
                ErrorMessage = "Only letters, numbers, underscore (_) and @ are allowed.")]
            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare(nameof(Password),
                ErrorMessage = "The password and confirmation password do not match.")]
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

            // ✅ Model validation
          
            TempData["Tabshift"] = 0;
            ViewData["unitdtl"] = _context.tbl_mUnitBranch.ToList();
            ViewData["Command"] = _context.mCommand.ToList();
            ViewData["Corps"] = _context.mCorps.ToList();
            await LoadAppointments();
            ViewData["roles"] = _roleManager.Roles
                .Where(a => a.Name == "Unit" || a.Name == "Dte")
                .Select(a => a)
                .ToList();

           
            returnUrl ??= Url.Content("~/Identity/Account/Register");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            
            var userName = Environment.GetEnvironmentVariable("CommonUserNamePass__userName")??"";
          
            //var pass = Environment.GetEnvironmentVariable("CommonUserNamePass__Pass") ?? "";
            var pass = Input.Password;
            if (Input.RoleName == null)
            {
                Input.RoleName = userName;
                //Input.Password = pass;
                Input.Password = Input.Password;
            }
            else
            {
                //Input.Password = pass;
                Input.Password = Input.Password;
            }

            var role = await _roleManager.FindByIdAsync(Input.RoleName);

            if (Input.RoleName != null && Input.Password != null && Input.unitId > 0 && Input.UserName != null && Input.Rank != null && Input.OfficerName != null && Input.Tele_Army != null)
            {
                var adminUserName = User.Identity.Name; // You might need to adjust this based on how you get the admin's UserName

                var rankId = _context.mRank.FirstOrDefault(x => x.RankName == Input.Rank).Id;
                bool flg = true;
                ApplicationUser inputModel = new ApplicationUser();

                inputModel = new ApplicationUser();

                var list = (from a in _userManager.Users
                            where a.unitid == Input.unitId
                            select new ApplicationUser()
                            {
                                UserName = a.UserName,
                            }).ToList();

                if (list.Count > 0)
                {
                    inputModel = await _userManager.Users
                        .Where(a => a.unitid == Input.unitId)
                        .Select(a => a)
                        .FirstOrDefaultAsync();

                    if (inputModel != null)
                    {
                        flg = true;
                    }
                    else
                    {
                        flg = false;
                    }
                }
                else
                {
                    flg = true;
                }

                if (flg == true)
                {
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
                    await _userStore.SetUserNameAsync(user, Input.UserName, CancellationToken.None);
                    await _emailStore.SetEmailAsync(user, Input.UserName, CancellationToken.None);

                    string pwd = pass;
                    var result = await _userManager.CreateAsync(user, pwd);

                    if (result.Succeeded)
                    {
                        _logger.LogInformation("User created a new account with password.");

                        await _userManager.AddToRoleAsync(user, "Unit");

                        var userId = await _userManager.GetUserIdAsync(user);

                        TempData["SuccessMessage"] = "User successfully Registered!";

                        return LocalRedirect("~/Identity/Account/Register");
                    }
                    else
                    {
                        TempData["FailureMessage"] = "Registration Failed!";
                        return LocalRedirect("~/Identity/Account/Register");
                    }
                }
                else
                {
                    TempData["FailureMessage"] = "Existing Regn ID Incorrect!";
                    return LocalRedirect("~/Identity/Account/Register");
                }
            }
            else
            {
                TempData["FailureMessage"] = "One of the important input missing!";
                return LocalRedirect("~/Identity/Account/Register");
            }
            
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


        public async Task<IActionResult> OnPostAddOrEdit(UnitDtl UnitData)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress.MapToIPv4().ToString();
            var currentDatetime = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");
            var watermarkText = $" {ipAddress}\n  {currentDatetime}";

            TempData["ipadd"] = watermarkText;
            List<UnitDtl> udtl = new List<UnitDtl>();



            Login Logins = SessionHelper.GetObjectFromJson<Login>(HttpContext.Session, "User");
            if (Logins.IsNotNull())
            {
                UnitData.UpdatedBy = Logins.ActualUserName + "(" + Logins.Unit + ")";
                UnitData.UpdatedDate = DateTime.Now;


             
                UnitData.UnitSusNo = UnitData.UnitSusNo;
                int result = await _unitRepository.Save(UnitData);


                var newunit = await _unitRepository.GetUnitDtlwithname(UnitData.UnitName);


                if (result == 1)
                {
                    TempData["SuccessMessage"] = "Unit successfully created!";
                }
                else
                {
                    TempData["FailureMessage"] = "Unit Already Exist... Check SUS No or Unit Name!";
                }

                udtl = await _unitRepository.GetAllUnitAsync();

                ViewData["corpsId"] = 0;
                List<mCommand> cl = new List<mCommand>();
                cl = await _DdlRepostory.ddlCommand();
                cl.Insert(0, new mCommand { comdid = 0, Command_Name = "--Select--" });
                ViewData["cl"] = cl.ToList();

                List<Types> ty = new List<Types>();
                ty = await _DdlRepostory.ddlType();
                ty.Insert(0, new Types { Id = 0, Name = "--Select--" });
                ViewData["ty"] = ty.ToList();

                if (UnitData.Updatecde == 1)
                {
                    return Redirect("OnPostAsync");
                }
                else
                {
                    return LocalRedirect("~/Identity/Account/Register");
                }
            }
            else
            {


                UnitData.UpdatedBy = HttpContext.Session.GetString("UserName");
                UnitData.UpdatedDate = DateTime.Now;

                UnitData.UnitSusNo = UnitData.UnitSusNo;

                int result = await _unitRepository.Save(UnitData);

                var newunit = await _unitRepository.GetUnitDtlwithname(UnitData.UnitName);

                if (result == 1)
                {
                    TempData["SuccessMessage"] = "Unit successfully created!";
                }
                else
                {
                    TempData["FailureMessage"] = "Unit Already Exist... Check SUS No or Unit Name!";
                }

                udtl = await _unitRepository.GetAllUnitAsync();

                ViewData["corpsId"] = 0;
                List<mCommand> cl = new List<mCommand>();
                cl = await _DdlRepostory.ddlCommand();
                cl.Insert(0, new mCommand { comdid = 0, Command_Name = "--Select--" });
                ViewData["cl"] = cl.ToList();

                List<Types> ty = new List<Types>();
                ty = await _DdlRepostory.ddlType();
                ty.Insert(0, new Types { Id = 0, Name = "--Select--" });
                ViewData["ty"] = ty.ToList();

                if (UnitData.Updatecde == 1)
                {
                    return LocalRedirect("~/Identity/Account/Register");
                }
                else
                {
                    return LocalRedirect("~/Identity/Account/Register");
                }
            }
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
