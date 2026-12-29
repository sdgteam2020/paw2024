using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Timers;
using ASPNetCoreIdentityCustomFields.Data;
using iText.IO.Font.Constants;
using iText.Kernel.Font;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Annot;
using iText.Kernel.Pdf.Canvas;
using iText.Kernel.Pdf.Extgstate;
using iText.Kernel.Pdf.Xobject;
using iText.Layout;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using swas.BAL.Constants;
using swas.BAL.DTO;
using swas.BAL.Helpers;
using swas.BAL.Interfaces;

using swas.BAL.Utility;
using swas.DAL;
using swas.DAL.Models;
using swas.UI.Helpers;

using swas.UI.Models;
using static swas.DAL.Models.LegacyHistory;
using Path = System.IO.Path;

namespace swas.UI.Controllers
{
    [Authorize]
    public class ProjectsController : Controller
    {
        // ── Dependencies ──────────────────────────────────────────────────────────
        private readonly IProjectsRepository _projectsRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IDdlRepository _DDLRepository;
        private readonly IDdlRepository _dlRepository;
        private readonly IProjStakeHolderMovRepository _psmRepository;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IAttHistoryRepository _attHistoryRepository;
        private readonly IWebHostEnvironment _environment;
        private readonly IDataProtector _dataProtector;
        private readonly ICommentRepository _commentRepository;
        private readonly IActionsRepository _actionsRepository;
        private readonly IProjComments _projComments;
        private readonly IProjStakeHolderMovRepository _projStakeHolderMovRepository;
        private readonly ApplicationDbContext _dbContext;
        private readonly IWebHostEnvironment webHostEnvironment;
        private readonly IStkCommentRepository _stkCommentRepository;
        private readonly IProjStakeHolderMovRepository _stkholdmove;
        private readonly IProjStakeHolderCcMovRepository _projStakeHolderCcMovRepository;
        private readonly IUnitRepository _unitRepository;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ProjectsController> _logger;
        private readonly ILegacyHistoryRepository _legacyHistoryRepository;
        private readonly IRemainder _Remainder;
        private readonly LoginCryptoKeyService _loginCryptoKeyService;

        // ── Constructor ───────────────────────────────────────────────────────────
        public ProjectsController(IProjectsRepository projectsRepository,IDdlRepository ddlRepository,IProjStakeHolderMovRepository psmRepository,IHttpContextAccessor httpContextAccessor,IDdlRepository DDLRepository,
            IAttHistoryRepository attHistoryRepository,IWebHostEnvironment environment,IProjStakeHolderMovRepository stkholdmove,IDataProtectionProvider DataProtector,IWebHostEnvironment _webHostEnvironment,
            ICommentRepository commentRepository,IActionsRepository actionsRepository,IProjComments projComments,IStkCommentRepository stkCommentRepository,IProjStakeHolderMovRepository projStakeHolderMovRepository,
            UserManager<ApplicationUser> userManager,IUnitRepository unitRepository,IConfiguration configuration,ApplicationDbContext context,ILogger<ProjectsController> logger, ILegacyHistoryRepository legacyHistoryRepository,
            IProjStakeHolderCcMovRepository projStakeHolderCcMovRepository,IRemainder Remainder,LoginCryptoKeyService loginCryptoKeyService)
        {
            _projectsRepository = projectsRepository;
            _dlRepository = ddlRepository;
            _psmRepository = psmRepository;
            _httpContextAccessor = httpContextAccessor;
            webHostEnvironment = _webHostEnvironment;
            _DDLRepository = ddlRepository;
            _stkholdmove = stkholdmove;
            _attHistoryRepository = attHistoryRepository;
            _environment = environment;
            _commentRepository = commentRepository;
            _actionsRepository = actionsRepository;
            _dataProtector = DataProtector.CreateProtector("swas.UI.Controllers.ProjectsController");
            _projComments = projComments;
            _stkCommentRepository = stkCommentRepository;
            _projStakeHolderMovRepository = projStakeHolderMovRepository;
            _userManager = userManager;
            _unitRepository = unitRepository;
            _configuration = configuration;
            _dbContext = context;
            _logger = logger;
            _legacyHistoryRepository = legacyHistoryRepository;
            _projStakeHolderCcMovRepository = projStakeHolderCcMovRepository;
            _Remainder = Remainder;
            _loginCryptoKeyService = loginCryptoKeyService;
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Retrieves the session Login object. Returns null if session is missing.
        /// </summary>
        private Login? GetSessionLogin()
            => SessionHelper.GetObjectFromJson<Login>(
                _httpContextAccessor.HttpContext?.Session, "User");

        /// <summary>
        /// Returns a watermark string composed of client IP and current datetime.
        /// </summary>
        private string BuildWatermarkText()
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";
            var now = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");
            return $" {ip}\n  {now}";
        }

        // ═════════════════════════════════════════════════════════════════════════
        // INDEX
        // ═════════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            CommonDTO dto = new CommonDTO();
            dto.Projects = await _projectsRepository.GetAllProjectsAsync();
            return View(dto);
        }

        // ═════════════════════════════════════════════════════════════════════════
        // DETAILS
        // ═════════════════════════════════════════════════════════════════════════

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return BadRequest("Invalid project id");

            var project = await _projectsRepository.GetProjectByIdAsync(id);
            if (project == null)
                return NotFound();

            return Ok(new { success = true, project });
        }

        // ═════════════════════════════════════════════════════════════════════════
        // PROJ STAT DASHBOARD VIEW
        // ═════════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> ProjStatDashBdView(string? id, string? status)
        {
            var Logins = GetSessionLogin();
            if (Logins?.UserName == null || id == null)
                return Redirect("~/Identity/Account/Login");

            TempData["ipadd"] = BuildWatermarkText();

            try
            {
                string decryptedValue = _dataProtector.Unprotect(id);
                // dataProjId used for business routing — assigned but current view does not need it further
                _ = int.Parse(decryptedValue);
            }
            catch (Exception ex)
            {
                Error.ExceptionHandle(ex.Message);
                return Redirect("~/Home/Error");
            }

            MailBox mbx = new MailBox { SendItems = null };
            return View(mbx);
        }

        // ═════════════════════════════════════════════════════════════════════════
        // PROJ DETAILS
        // ═════════════════════════════════════════════════════════════════════════
            
        [HttpGet]
        [AuthorizePermission("InboxPermission")]
        public async Task<IActionResult> ProjDetails()
        {
            try
            {
                var Logins = GetSessionLogin();
                if (Logins == null)
                    return LocalRedirect("~/Identity/Account/Login");

                TempData["ipadd"] = BuildWatermarkText();
                ViewBag.SubmitCde = "0";
                ViewBag.tbl_mUnitBranch = _dbContext.tbl_mUnitBranch.ToList();

            

                var notificationContent = _configuration
                    .GetSection("NotificationContent")
                    .Get<NotificationContent>();
                ViewBag.NotificationContent = notificationContent;

                var projectTypes = await _projectsRepository.GetProjectSearchTypesAsync();

                var Projoptions = projectTypes
                .Select(x => new SelectListItem
                {
                    Text = x.ProjectSearchTypeName,
                    Value = x.ProjectSearchTypeId.ToString(),
                    Selected = x.ProjectSearchTypeCode == "ALL"
                })
                .ToList();
                
                Projoptions.Insert(0, new SelectListItem
                {
                    Text = "--Select--",
                    Value = "",
                    Disabled = true,
                    Selected = false
                });

                ViewBag.ProjectTypeOptions = Projoptions;

                if (Logins != null && Logins.unitid != null)
                {
                    ViewBag.unitid = Logins.unitid;
                }



                return View();
            }
            catch (Exception ex)
            {
                Error.ExceptionHandle(ex.Message);
                return Redirect("/Home/Error");
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // GET CC PROJECTS
        // ═════════════════════════════════════════════════════════════════════════

        [HttpPost]
        public async Task<IActionResult> GetActCcProject()
            => Json(await _projectsRepository.GetActCcItemsAsync());

        // ═════════════════════════════════════════════════════════════════════════
        // GET ALL STATUS
        // ═════════════════════════════════════════════════════════════════════════

        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GetAllStatus()
        {
            var ss = await _dlRepository.ddlStatus();
            return View(ss);
        }

        // ═════════════════════════════════════════════════════════════════════════
        // CREATE PROJECT
        // ═════════════════════════════════════════════════════════════════════════

        #region CreateProject

        [HttpGet]
        [AuthorizePermission("AddNewProject")]
        public async Task<IActionResult> Create(string id)
        {
            try
            {
                // Populate dropdowns
                ViewBag.WhitelistOptions = await _projectsRepository.GetDropdown("WhitelistStatusOptions");
                ViewBag.IsAI_ML = await _projectsRepository.GetDropdown("IsAIMLProj");
                ViewBag.SecurityClassifications = await _projectsRepository.GetDropdown("SecurityClassification");
                ViewBag.TypeofSWOption = await _projectsRepository.GetDropdown("TypeofSWOptions");
                ViewBag.BeingDevpInhouseOption = await _projectsRepository.GetDropdown("BeingDevpInhouseOptions");
                ViewBag.EndorsmentbyHeadofOption = await _projectsRepository.GetDropdown("EndorsmentbyHeadofOptions");
                ViewBag.ProposedArchitecture = await _projectsRepository.GetDropdown("Proposed_Architecture");

                ViewBag.NotificationContent = _configuration
                    .GetSection("NotificationContent")
                    .Get<NotificationContent>();

                var proposalTypes = _dbContext.mProposals
                    .Where(x => x.IsActive)
                    .OrderBy(x => x.OrderBy)
                    .Select(x => new SelectListItem
                    {
                        Value = x.ProposalId.ToString(),
                        Text = x.ProposalType
                    })
                    .ToList();

                proposalTypes.Insert(0, new SelectListItem
                {
                    Value = "",
                    Text = "-- Select --",
                    Disabled = true,
                    Selected = true
                });

                ViewBag.ProposalTypes = proposalTypes;
                var logins = GetSessionLogin();
                if (id != null)
                {
                    string decryptedValue = _dataProtector.Unprotect(id);
                    int ids = int.Parse(decryptedValue);

                    tbl_Projects proj = await _projectsRepository.GetProjectByPsmIdAsync(ids);

                    if(proj.StakeHolderId != logins?.unitid)
                    {
                        TempData["FailureMessage"] = "You are Not Authorized Unit To Edit This project";
                        return Redirect("/Projects/Create");
                    }

                    if (proj == null)
                    {
                        TempData["FailureMessage"] = "Project not found.";
                        return RedirectToAction("/Projects/Create"); // Change if your project-list action has another name.
                    }

                    if (proj.IsProcess)
                    {
                        TempData["FailureMessage"] =
                            "This project is currently being processed and cannot be edited.";

                        return Redirect("/Projects/Create"); // Change if your project-list action has another name.
                    }

                    ViewBag.issubmit = proj.IsSubmited;

                    proj.Aim ??= string.Empty;
                    proj.Scope ??= string.Empty;
                    proj.Puropose ??= string.Empty;
                    proj.ReqmtJustification ??= string.Empty;
                    proj.DetlsofUserBase ??= string.Empty;
                    proj.EnvisagedCost ??= string.Empty;
                    proj.TechStackProposed ??= string.Empty;
                    proj.NWBandWidthReqmt ??= string.Empty;
                    proj.Detlsof_OS ??= string.Empty;
                    proj.ProposedDB_Engine ??= string.Empty;
                    proj.operation_system_hosting_env ??= string.Empty;
                    proj.Technology_dependencies ??= string.Empty;
                    proj.InitialRemark ??= string.Empty;
                    proj.Background ??= string.Empty;
                    proj.DecisionSoughtWayForward ??= string.Empty;
                    proj.Sponsor ??= string.Empty;
                    proj.ProjName ??= string.Empty;

                    ViewBag.IsSpecialForm = proj.ProposalId == (int)ProposalEnum.AgendaPointsOtherThanDevp || proj.ProposalId == (int)ProposalEnum.COTSWhitelisting;
                    ViewBag.ProjectEncyId = id;
                    ViewBag.Projects = await _projectsRepository.GetMyProjects();

                    return View(proj);
                }

                TempData["SubCde"] = false;
                TempData.Keep("SubCde");

                var Logins = GetSessionLogin();
                if (Logins == null)
                    return Redirect("/Identity/Account/login");

                ViewBag.Projects = await _projectsRepository.GetMyProjects();
                ViewBag.IsSpecialForm = false;   // new project → normal form by default

                return View(new tbl_Projects());
            }
            catch (Exception ex)
            {
                Error.ExceptionHandle(ex.Message);
                return Redirect("/Home/Error");
            }
        }

        // ── Upload attachment ─────────────────────────────────────────────────────


        [HttpPost]
        [RequestFormLimits(MultipartBodyLengthLimit = 83_886_080)]
        public async Task<IActionResult> UploadMultiFile(
    [FromForm] IFormFile uploadfile,
    [FromForm] string encrypted_payload)
        {
            try
            {
                // EXISTING: File must exist and be <= 10 MB
                if (uploadfile == null ||
                    uploadfile.Length == 0 ||
                    uploadfile.Length > 10 * 1024 * 1024)
                {
                    return Json(-5);
                }

                // EXISTING: Validate PDF extension
                var ext = Path.GetExtension(uploadfile.FileName)
                              .ToLowerInvariant();

                if (ext != ".pdf")
                {
                    return Json(-2);
                }

                // NEW: Validate encrypted payload
                if (string.IsNullOrWhiteSpace(encrypted_payload))
                {
                    _logger.LogWarning(
                        "UploadMultiFile: Empty encrypted payload.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // EXISTING: Validate session
                var Logins = GetSessionLogin();

                if (Logins == null)
                {
                    return Json(-401);
                }

                // NEW: Get session encryption key
                var cryptoKey = Logins.CryptoKey;

                // NEW: Validate encryption key
                if (string.IsNullOrWhiteSpace(cryptoKey))
                {
                    _logger.LogError(
                        "UploadMultiFile: CryptoKey is missing.");

                    return StatusCode(500, new
                    {
                        success = false,
                        message = "Unable to process the request."
                    });
                }

                // NEW: Variables for decrypted data
                string? Reamarks;
                int PsmId;
                int DocumentTypeId;

                try
                {
                    // NEW: Reject plaintext and invalid encrypted format
                    if (!CryptoHelper.IsCryptoJs(encrypted_payload))
                    {
                        throw new CryptographicException(
                            "Invalid request data.");
                    }

                    // NEW: Decrypt complete metadata
                    string decrypted = CryptoHelper.SafeDecrypt(
                        encrypted_payload,
                        cryptoKey);

                    if (string.IsNullOrWhiteSpace(decrypted))
                    {
                        throw new CryptographicException(
                            "Invalid request data.");
                    }

                    // NEW: Deserialize decrypted JSON
                    var data =
                        JsonConvert.DeserializeObject<UploadFilePayload>(
                            decrypted);

                    if (data == null)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid request data."
                        });
                    }

                    // NEW: Restore existing parameter values
                    Reamarks = data.Reamarks;
                    PsmId = data.PsmId;
                    DocumentTypeId = data.DocumentTypeId;
                }
                catch (CryptographicException)
                {
                    _logger.LogWarning(
                        "UploadMultiFile: Invalid encrypted request.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }
                catch (Newtonsoft.Json.JsonException)
                {
                    _logger.LogWarning(
                        "UploadMultiFile: Invalid decrypted JSON.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }
                catch (FormatException)
                {
                    _logger.LogWarning(
                        "UploadMultiFile: Invalid payload format.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // EXISTING: Validate PsmId
                if (PsmId <= 0)
                {
                    return Json(-1);
                }

                // EXISTING: Generate unique file name
                string uniqueFileName =
                    $"Swas_{Guid.NewGuid()}{ext}";

                // EXISTING: File storage path
                string filePath = Path.Combine(
                    _environment.ContentRootPath,
                    "wwwroot/Uploads/",
                    uniqueFileName);

                // EXISTING: Save uploaded file
                using (var stream = new FileStream(
                    filePath, FileMode.Create))
                {
                    await uploadfile.CopyToAsync(stream);
                }

                // EXISTING: Prepare attachment history
                var atthis = new tbl_AttHistory
                {
                    ActionId = 0,
                    AttPath = uniqueFileName,
                    Reamarks = Reamarks,
                    PsmId = PsmId,
                    UpdatedByUserId = Logins.unitid,
                    IsDeleted = false,
                    IsActive = true,
                    EditDeleteBy = Logins.unitid,
                    EditDeleteDate = DateTime.Now,
                    TimeStamp = DateTime.Now,
                    ActFileName = uploadfile.FileName
                };

                // EXISTING: Assign DocumentTypeId
                if (DocumentTypeId > 0)
                {
                    atthis.DocumentTypeId = DocumentTypeId;
                }

                // EXISTING: Insert attachment history
                await _attHistoryRepository.AddAttHistoryAsync(atthis);

                // EXISTING: Success response
                return Json(1);
            }
            catch (IOException ex)
            {
                // NEW: Handle file read/write errors
                _logger.LogError(
                    ex, "UploadMultiFile: File operation failed.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to upload file. Please try again."
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                // NEW: Handle folder permission errors
                _logger.LogError(
                    ex, "UploadMultiFile: File access denied.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to save the uploaded file."
                });
            }
            catch (Exception ex)
            {
                // NEW: Handle unexpected errors
                _logger.LogError(
                    ex, "Unexpected error in UploadMultiFile.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to upload file at this time."
                });
            }
        }


        // ── Add / Edit Project ────────────────────────────────────────────────────


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProject(string encrypted_payload)
        {
            try
            {

               
                    // NEW: Validate encrypted request and session before model binding.
                    if (string.IsNullOrWhiteSpace(encrypted_payload))
                    { 
                        TempData["FailureMessage"] = "PayLoad is Null";
                    return Redirect("/Projects/Create");
                    }

                

                var encryptionLogin = GetSessionLogin();
                if (encryptionLogin == null)
                    return Unauthorized(new { success = false, message = "Session expired. Please login again." });

                if (string.IsNullOrWhiteSpace(encryptionLogin.CryptoKey))
                {
                    _logger.LogError("AddProject: Session encryption key is missing.");
                    return StatusCode(500, new { success = false, message = "Unable to process the request." });
                }

                tbl_Projects Data = new tbl_Projects();
                string? RequestRemarks = null;

                // NEW: Only bind fields supplied by the existing normal/special forms.
                var allowedFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
                "Aim", "Apptype", "AsconNo", "BeingDevpInhouse",
                "ContentofSWApp", "CurrentPslmId", "DataSecurity_backup", "Database_reqmts",
                "Date_type", "Detlsof_OS", "DetlsofProposed_Architecture", "DetlsofSw_Architecture",
                "DetlsofUserBase", "Details_licensing", "Devlopment_Language", "Enhancement_upgradation",
                "EndorsmentbyHeadof", "EnvisagedCost", "HQandITinfraReqd", "HostTypeID",
                "InitialRemark", "Is_AI_ML", "IsWhitelisted", "MajTimeLines",
                "MobileNo", "NWBandWidthReqmt", "OldPsmid", "operation_system_hosting_env",
                "ProposalId", "ProjCode", "ProjId", "ProjName",
                "ProposedDB_Engine", "ReqmtJustification", "Scope", "Security_Classification",
                "Sponsor", "StakeHolderId", "TechStackProposed", "Technology_dependencies",
                "TypeofSW", "UsabilityofProposedAppln", "InitiatedDate", "CompletionDate",
                "Background", "DecisionSoughtWayForward", "Proposal_for_title", "RequestRemarks"
        };

                var formValues = new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>(
                    StringComparer.OrdinalIgnoreCase);

                try
                {
                    if (!CryptoHelper.IsCryptoJs(encrypted_payload))
                        throw new CryptographicException("Invalid encrypted request.");

                    string decrypted = CryptoHelper.SafeDecrypt(
                        encrypted_payload, encryptionLogin.CryptoKey);

                    var settings = new JsonLoadSettings
                    {
                        DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
                    };

                    // Support a JSON object or an existing double-serialized JSON string.
                    JToken token = JToken.Parse(decrypted, settings);
                    if (token.Type == JTokenType.String)
                        token = JToken.Parse(token.Value<string>() ?? "", settings);

                    if (token is not JObject payload || !payload.HasValues)
                        throw new Newtonsoft.Json.JsonException("Invalid project payload.");

                    var seenFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    foreach (var property in payload.Properties())
                    {
                        if (!allowedFields.Contains(property.Name) ||
                            !seenFields.Add(property.Name))
                            throw new Newtonsoft.Json.JsonException("Invalid project field.");

                        if (property.Value.Type != JTokenType.String && property.Value.Type != JTokenType.Integer &&  property.Value.Type != JTokenType.Float && property.Value.Type != JTokenType.Boolean &&
                            property.Value.Type != JTokenType.Null)
                            throw new Newtonsoft.Json.JsonException("Invalid project field value.");

                        // Preserve the original form-post binding behavior for strings,
                        // numbers, booleans and empty/null fields.
                        string value = property.Value.Type == JTokenType.Null
                            ? string.Empty
                            : property.Value.Type == JTokenType.String
                                ? property.Value.Value<string>() ?? string.Empty
                                : property.Value.ToString(Newtonsoft.Json.Formatting.None);

                        if (string.Equals(property.Name, "RequestRemarks", StringComparison.OrdinalIgnoreCase))
                            RequestRemarks = string.IsNullOrWhiteSpace(value) ? null : value;

                        formValues.Add(property.Name, new Microsoft.Extensions.Primitives.StringValues(value));
                    }
                }
                catch (CryptographicException)
                {
                    _logger.LogWarning("AddProject: Invalid encrypted request.");
                    return BadRequest(new { success = false, message = "Invalid request data." });
                }
                catch (Newtonsoft.Json.JsonException)
                {
                    _logger.LogWarning("AddProject: Invalid decrypted project payload.");
                    return BadRequest(new { success = false, message = "Invalid request data." });
                }
                catch (FormatException)
                {
                    _logger.LogWarning("AddProject: Invalid encrypted request format.");
                    return BadRequest(new { success = false, message = "Invalid request data." });
                }

                // NEW: Bind only decrypted values, using MVC's original form conversion
                // and validation rules (including dates, numbers and data annotations).
                var valueProvider = new FormValueProvider(
                    BindingSource.Form,
                    new FormCollection(formValues),
                    CultureInfo.CurrentCulture);

                // Do not return immediately on false: the original code removes
                // validation errors for special forms and locked dates below.
                await TryUpdateModelAsync(Data, string.Empty, valueProvider,
                    metadata => metadata.PropertyName != null && allowedFields.Contains(metadata.PropertyName));

                // EXISTING BUSINESS LOGIC STARTS HERE.

                if (Data == null)
                    return BadRequest(new { success = false, message = "Invalid project data." });

                bool isSpecialForm = Data.ProposalId == (int) ProposalEnum.AgendaPointsOtherThanDevp || Data.ProposalId == (int)ProposalEnum.COTSWhitelisting || Data.ProposalId == (int)ProposalEnum.Waiver;
                bool isEdit = Data.ProjId != 0;
                bool datesLocked = false;
                tbl_Projects? existingProject = null;

                if (isEdit)
                {
                    existingProject = await _projectsRepository.GetProjectByIdAsync(Data.ProjId);

                    if (existingProject == null)
                        return NotFound(new { success = false, message = "Project not found." });

                    var logins = GetSessionLogin();

                    if (logins == null || logins.unitid == null ||
                        existingProject.StakeHolderId != logins.unitid.Value)
                    {
                        TempData["FailureMessage"] =
                            "You are not authorized to edit this project.";

                        return Redirect("/Projects/Create");
                    }

                    if (existingProject.IsProcess)
                    {
                        return Conflict(new
                        {
                            success = false,
                            message = "This project is currently being processed and cannot be edited."
                        });
                    }

                    _dbContext.Entry(existingProject).State = EntityState.Detached;

                    Data.IsSubmited = existingProject.IsSubmited;
                    Data.IsProcess = existingProject.IsProcess;

                    datesLocked = existingProject.IsSubmited == true &&
                                  existingProject.IsProcess != true;
                }
                else
                {
                    Data.IsSubmited = false;
                }

                if (datesLocked)
                {
                    ModelState.Remove(nameof(Data.InitiatedDate));
                    ModelState.Remove(nameof(Data.CompletionDate));
                }

                if (isSpecialForm)
                {
                    string[] fieldsToIgnore = new[]
                    {
        nameof(Data.InitiatedDate), nameof(Data.CompletionDate), nameof(Data.Is_AI_ML),
        nameof(Data.Security_Classification), nameof(Data.TypeofSW), nameof(Data.BeingDevpInhouse),
        nameof(Data.Apptype), nameof(Data.HostTypeID), nameof(Data.EnvisagedCost), nameof(Data.Aim),
        nameof(Data.Puropose), nameof(Data.Scope), nameof(Data.ReqmtJustification),
        nameof(Data.DetlsofUserBase), nameof(Data.TechStackProposed), nameof(Data.Detlsof_OS),
        nameof(Data.ProposedDB_Engine), nameof(Data.DetlsofSw_Architecture),
        nameof(Data.operation_system_hosting_env),
       nameof(Data.Technology_dependencies),
        nameof(Data.NWBandWidthReqmt)
    };
                    foreach (var field in fieldsToIgnore) ModelState.Remove(field);
                }
                else
                {
                    ModelState.Remove(nameof(Data.Background));
                    ModelState.Remove(nameof(Data.DecisionSoughtWayForward));
                    ModelState.Remove(nameof(Data.Proposal_for_title));
                }

                if (!ModelState.IsValid)
                {
                    foreach (var item in ModelState)
                        foreach (var error in item.Value.Errors)
                        {
                            var msg = string.IsNullOrWhiteSpace(error.ErrorMessage) ? "(exception)" : error.ErrorMessage;
                            _logger.LogWarning("AddProject ModelState error — Field: {Field}, Error: {Error}", item.Key, msg);
                        }

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid submitted data.",
                        errors = ModelState.Where(x => x.Value != null && x.Value.Errors.Count > 0).ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e => e.ErrorMessage).ToArray())
                    });
                }

                var httpContext = _httpContextAccessor.HttpContext;
                if (httpContext == null)
                    return Unauthorized(new { success = false, message = "Session expired. Please login again." });

                var Logins = SessionHelper.GetObjectFromJson<Login>(httpContext.Session, "User");
                if (Logins == null)
                    return Unauthorized(new { success = false, message = "Session expired. Please login again." });

                if (isSpecialForm)
                {
                    Data.Aim = "N/A"; Data.Scope = "N/A"; Data.Puropose = "N/A";
                    Data.ReqmtJustification = "N/A"; Data.DetlsofUserBase = "N/A"; Data.EnvisagedCost = "N/A";
                    Data.TechStackProposed = "N/A"; Data.NWBandWidthReqmt = "N/A"; Data.Detlsof_OS = "N/A";
                    Data.ProposedDB_Engine = "N/A"; Data.operation_system_hosting_env = "N/A";

                    Data.Technology_dependencies = "N/A";
                    Data.Security_Classification = "N/A"; Data.TypeofSW = "N/A"; Data.BeingDevpInhouse = "N/A";
                    Data.HQandITinfraReqd = "N/A"; Data.ContentofSWApp = "N/A"; Data.UsabilityofProposedAppln = "N/A";
                    Data.MajTimeLines = "N/A"; Data.DataSecurity_backup = "N/A"; Data.EndorsmentbyHeadof = "N/A";
                    Data.DetlsofSw_Architecture = "N/A"; Data.DetlsofProposed_Architecture = "N/A";
                    Data.DetlsPki_IAM = "N/A"; Data.Database_reqmts = "N/A"; Data.Enhancement_upgradation = "N/A";
                    Data.Details_licensing = "N/A";

                    Data.Is_AI_ML = false;
                    Data.HostTypeID = (int) HostTypeEnum.ADN;
                    Data.Apptype = (int) AppTypeEnum.WebApplication;
                    Data.InitiatedDate = DateTime.Now;
                    Data.CompletionDate = DateTime.Now;
                }
                else
                {
                    Data.Background = "N/A";
                    Data.DecisionSoughtWayForward = "N/A";
                    Data.Proposal_for_title = "N/A";
                }

                Data.StakeHolderId = Logins.unitid ?? 0;
                Data.IsActive = true;
                Data.EditDeleteDate = DateTime.Now;
                Data.EditDeleteBy = 0;
                Data.IsDeleted = false;
                Data.Field_In_STC = false;
                Data.UpdatedByUserId = Logins.UserIntId;
                Data.Comments = Data.InitialRemark;

                // ---------- Dates ----------
                if (datesLocked)
                {
                    Data.InitiatedDate = existingProject!.InitiatedDate;
                    Data.CompletionDate = existingProject.CompletionDate;
                    Data.DateTimeOfUpdate = existingProject.DateTimeOfUpdate;
                    Data.Date_type = existingProject.Date_type;
                }
                else
                {
                    if (Data.Date_type == 1)
                    {
                        Data.DateTimeOfUpdate = Data.InitiatedDate;
                    }
                    else
                    {
                        Data.InitiatedDate = DateTime.Now;
                        Data.DateTimeOfUpdate = DateTime.Now;
                    }

                    if (!isSpecialForm)
                    {
                        if (!Data.InitiatedDate.HasValue || !Data.CompletionDate.HasValue)
                            return Json(-7);

                        if (Data.CompletionDate.Value.Date < Data.InitiatedDate.Value.Date)
                            return Json(-6);

                        bool completionChanged = !isEdit
                            || existingProject!.CompletionDate?.Date != Data.CompletionDate.Value.Date;

                        if (completionChanged && Data.CompletionDate.Value.Date < DateTime.Today)
                            return Json(-8);
                    }
                }

                // ---------- Name / re-vetting checks ----------
                if (!isEdit)
                {
                    if (Data.ProposalId == (int)ProposalEnum.ReWhitelisting)
                        Data.ProjName = await GetReVettedProjectName(Data);

                    if (await _projectsRepository.ProjectNameExists(Data))
                        return Json(-3);
                }
                else
                {
                    if (Data.ProposalId == (int)ProposalEnum.ReWhitelisting && existingProject!.ProposalId != (int)ProposalEnum.ReWhitelisting)
                    {
                        Data.ProjName = await GetReVettedProjectName(Data);
                        if (await _projectsRepository.ProjectNameExists(Data))
                            return Json(-3);
                    }
                    else if (Data.ProposalId == 3 && existingProject!.ProposalId == 3)
                    {
                        if (string.IsNullOrWhiteSpace(Data.ProjName))
                            return Json(-5);
                    }
                }

                // ---------- Save ----------
                int projid;

                if (Data.ProjId == 0)
                {
                    Data.CurrentPslmId = 0;
                    projid = await _projectsRepository.AddProjectAsync(Data, RequestRemarks);
                    Data = await _projectsRepository.GetProjectByIdAsync(projid);

                    if (Data == null)
                        return StatusCode(500, new { success = false, message = "Project was saved but could not be retrieved." });
                }
                else
                {
                    Data.EditDeleteDate = DateTime.Now;
                    await _projectsRepository.UpdateProjectAsync(Data, RequestRemarks, datesLocked);
                    Data = await _projectsRepository.GetProjectByIdAsync(Data.ProjId);

                    if (Data == null)
                        return StatusCode(500, new { success = false, message = "Project was updated but could not be retrieved." });
                }

                // ---------- Copy old attachments (re-vetted) ----------
                if (Data.OldPsmid != 0)
                {
                    var oldAttachments = await _dbContext.AttHistory
                        .Where(x => x.PsmId == Data.OldPsmid)
                        .AsNoTracking()
                        .ToListAsync();

                    if (oldAttachments.Any())
                    {
                        foreach (var old in oldAttachments)
                        {
                            await _dbContext.AttHistory.AddAsync(new tbl_AttHistory
                            {
                                PsmId = Data.CurrentPslmId,
                                ActionId = old.ActionId,
                                TimeStamp = old.EditDeleteDate,
                                IsDeleted = false,
                                IsActive = true,
                                EditDeleteBy = old.EditDeleteBy,
                                AttPath = old.AttPath,
                                EditDeleteDate = DateTime.Now,
                                UpdatedByUserId = old.UpdatedByUserId,
                                ActFileName = old.ActFileName,
                                Reamarks = old.Reamarks,
                                DateTimeOfUpdate = old.DateTimeOfUpdate
                            });
                        }
                        await _dbContext.SaveChangesAsync();
                    }
                }

                return Json(Data);
            }
            catch (Exception ex)
            {
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "AddProjectError");
                _logger.LogError(eventId, ex, "An error occurred while adding/updating a project in ProjectsController.");
                Error.ExceptionHandle("Add Project failed in ProjectsController.");

                return StatusCode(500, new { success = false, message = "Unable to add project at this time. Please try again later." });
            }
        }

        // ── Attachment history ────────────────────────────────────────────────────

        public async Task<IActionResult> GetAtthHistoryByProjectId(int PslmId)
        {
            try
            {
                return Json(await _attHistoryRepository.GetAttHistoryByIdAsync(PslmId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetAtthHistoryByProjectId for PslmId {PslmId}", PslmId);
                return Json(-1);
            }
        }

        // ── Delete project ────────────────────────────────────────────────────────

        public async Task<IActionResult> DeleteProjects(int ProjectId)
        {
            var ret = await _projectsRepository.DeleteProjectAsync(ProjectId);
            return Json(ret ? 1 : 0);
        }

        // ── Submit project ────────────────────────────────────────────────────────


        [HttpPost]
        public async Task<IActionResult> ProjectSubmited(string encrypted_payload)
        {
            try
            {
                // NEW: Validate encrypted payload
                if (string.IsNullOrWhiteSpace(encrypted_payload))
                {
                    _logger.LogWarning(
                        "ProjectSubmited: Empty encrypted payload.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // NEW: Validate session
                var Logins = GetSessionLogin();

                if (Logins == null)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Session expired. Please login again."
                    });
                }

                // NEW: Get session encryption key
                var cryptoKey = Logins.CryptoKey;

                // NEW: Validate encryption key
                if (string.IsNullOrWhiteSpace(cryptoKey))
                {
                    _logger.LogError(
                        "ProjectSubmited: CryptoKey is missing.");

                    return StatusCode(500, new
                    {
                        success = false,
                        message = "Unable to process the request."
                    });
                }

                // NEW: Variables for decrypted data
                int projid;
                int type;
                string Remarks;

                try
                {
                    // NEW: Validate encrypted format
                    if (!CryptoHelper.IsCryptoJs(encrypted_payload))
                    {
                        throw new CryptographicException(
                            "Invalid request data.");
                    }

                    // NEW: Decrypt complete payload
                    string decrypted = CryptoHelper.SafeDecrypt(
                        encrypted_payload,
                        cryptoKey);

                    // NEW: Validate decrypted data
                    if (string.IsNullOrWhiteSpace(decrypted))
                    {
                        throw new CryptographicException(
                            "Invalid request data.");
                    }

                    // NEW: Parse decrypted JSON
                    JToken jsonToken = JToken.Parse(decrypted);

                    // NEW: Support double-serialized JSON
                    if (jsonToken.Type == JTokenType.String)
                    {
                        jsonToken = JToken.Parse(
                            jsonToken.Value<string>() ?? string.Empty);
                    }

                    // NEW: Validate JSON object
                    if (jsonToken is not JObject data)
                    {
                        throw new Newtonsoft.Json.JsonException(
                            "Invalid request data.");
                    }

                    // NEW: Validate Project ID
                    var projectIdToken = data["projid"];

                    if (projectIdToken == null ||
                        (projectIdToken.Type != JTokenType.Integer &&
                         projectIdToken.Type != JTokenType.String) ||
                        !int.TryParse(projectIdToken.ToString(), out projid) ||
                        projid <= 0)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid project details."
                        });
                    }

                    // NEW: Validate submission type
                    var typeToken = data["type"];

                    if (typeToken == null ||
                        (typeToken.Type != JTokenType.Integer &&
                         typeToken.Type != JTokenType.String) ||
                        !int.TryParse(typeToken.ToString(), out type) ||
                        (type != 1 && type != 2))
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid request data."
                        });
                    }

                    // NEW: Validate remarks data type
                    var remarksToken = data["Remarks"];

                    if (remarksToken != null &&
                        remarksToken.Type != JTokenType.String &&
                        remarksToken.Type != JTokenType.Null)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid remarks."
                        });
                    }

                    // NEW: Restore remarks
                    Remarks = remarksToken?.Value<string>() ?? string.Empty;
                }
                catch (CryptographicException)
                {
                    _logger.LogWarning(
                        "ProjectSubmited: Invalid encrypted request.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }
                catch (Newtonsoft.Json.JsonException)
                {
                    _logger.LogWarning(
                        "ProjectSubmited: Invalid decrypted JSON.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }
                catch (FormatException)
                {
                    _logger.LogWarning(
                        "ProjectSubmited: Invalid payload format.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // ==========================================
                // EXISTING BUSINESS LOGIC STARTS HERE
                // ==========================================

                var project = await _projectsRepository
                    .GetProjectByIdAsync(projid);

                if (project == null)
                    return Json(-1);

                // EXISTING: Read BEFORE IsSubmited is changed
                bool datesLocked =
                    project.IsSubmited == true &&
                    project.IsProcess != true;

                if (type == 1)
                {
                    // EXISTING: Get required document IDs
                    var requiredDocIds = await _dbContext.DocumentTypes
                        .Where(d => d.IsRequired && d.IsActive)
                        .Select(d => d.Id)
                        .ToListAsync();

                    // EXISTING: Get uploaded document IDs
                    var uploadedDocIds = await _dbContext.AttHistory
                        .Where(a => a.PsmId == project.CurrentPslmId)
                        .Select(a => a.DocumentTypeId)
                        .Distinct()
                        .ToListAsync();

                    // EXISTING: Find missing required documents
                    var missingDocIds = requiredDocIds
                        .Except(uploadedDocIds
                            .Where(x => x.HasValue)
                            .Select(x => x!.Value))
                        .ToList();

                    // EXISTING: Required documents validation
                    if (missingDocIds.Any())
                    {
                        return Json(new
                        {
                            type = 404,
                            message = "Please upload all required documents."
                        });
                    }

                    // EXISTING: Final submission
                    project.IsSubmited = true;
                }
                else
                {
                    // EXISTING: Save as draft
                    project.IsSubmited = false;
                }

                // EXISTING: Update project
                await _projectsRepository.UpdateProjectAsync(
                    project,
                    Remarks,
                    datesLocked);

                // EXISTING: Return project ID
                return Json(project.ProjId);
            }
            catch (Exception ex)
            {
                // EXISTING: Exception logging
                var eventId = new EventId(
                    DateTime.UtcNow.Ticks.GetHashCode(),
                    "ProjectSubmited");

                _logger.Log(
                    LogLevel.Error,
                    eventId,
                    "An error occurred while Project Submited in ProjectsController.",
                    ex,
                    (s, e) => $"{s} - {e?.Message}");

                return Json(-1);
            }
        }


        // ── Forward confirm ───────────────────────────────────────────────────────

        [HttpPost]
        public async Task<IActionResult> FwdProjConfirm(int PslmId)
        {
            try
            {
                var Logins = GetSessionLogin();
                if (Logins == null)
                    return Redirect("/Identity/Account/login");

                try
                {
                    var psmove = await _projectsRepository.GettXNByPsmIdAsync(PslmId);
                    psmove.IsComplete = true;
                    await _projectsRepository.UpdateTxnAsync(psmove);
                    return Json(4);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in ProjectsController FwdProjConfirm Function.");
                    return StatusCode(500, new { success = false, message = "Something went wrong. Please try again later." });
                }
            }
            catch (Exception ex)
            {
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "FwdProjConfirm");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while Fwd Proj Confirm in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(-1);
            }
        }

        // ── Is-Read inbox ─────────────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
      
        public async Task<IActionResult> IsReadInbox(string encrypted_data)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(encrypted_data))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request."
                    });
                }

                var Logins = GetSessionLogin();

                if (Logins == null)
                    return Redirect("/Identity/Account/login");

                var cryptoKey = Logins.CryptoKey;

                if (string.IsNullOrWhiteSpace(cryptoKey))
                {
                    _logger.LogError("Crypto key not configured");

                    return StatusCode(500, new
                    {
                        success = false,
                        message = "Server configuration error."
                    });
                }

                int PsmId = 0;

                // Decrypt and validate request data
                try
                {
                    var decryptedJson = CryptoHelper.SafeDecrypt(
                        encrypted_data, cryptoKey);

                    if (string.IsNullOrWhiteSpace(decryptedJson))
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid request data."
                        });
                    }

                    var json = JObject.Parse(decryptedJson);

                    if (!int.TryParse(json["PsmId"]?.ToString(), out PsmId))
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid PsmId."
                        });
                    }
                }
                catch (JsonReaderException ex)
                {
                    _logger.LogError(ex, "JSON parsing failed in IsReadInbox");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid data format."
                    });
                }
                catch (CryptographicException ex)
                {
                    _logger.LogError(ex, "Decryption failed in IsReadInbox");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Decryption failed."
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Unexpected error during decryption in IsReadInbox");

                    return StatusCode(500, new
                    {
                        success = false,
                        message = "Error processing request."
                    });
                }

                // Existing validation
                if (PsmId <= 0)
                    ModelState.AddModelError(nameof(PsmId), "Invalid PsmId.");

                if (!ModelState.IsValid)
                {
                    return Json(new
                    {
                        type = 400,
                        message = "Invalid request data.",
                        errors = ModelState
                            .Where(x => x.Value.Errors.Count > 0)
                            .ToDictionary(
                                x => x.Key,
                                x => x.Value.Errors
                                    .Select(e => e.ErrorMessage).ToList())
                    });
                }

                // Existing business logic - unchanged
                try
                {
                    var psmove = await _projectsRepository
                        .GettXNByPsmIdwithUnitId(
                            PsmId, Convert.ToInt32(Logins.unitid));

                    if (psmove != null)
                    {
                        psmove.IsRead = true;

                        await _projectsRepository.UpdateTxnAsync(psmove);

                        return Json(PsmId);
                    }

                    var psCcmove = await _projStakeHolderCcMovRepository
                        .GetdataBuPsmiandTounitId(
                            PsmId, Convert.ToInt32(Logins.unitid));

                    if (psCcmove != null)
                    {
                        psCcmove.IsRead = true;
                        psCcmove.ReadDate = DateTime.Now;
                        psCcmove.UserDetails = Helper.LoginDetails(Logins);

                        await _projStakeHolderCcMovRepository.Update(psCcmove);

                        return Json(PsmId);
                    }

                    return Json(0);
                }
                catch (Exception ex)
                {
                    Error.ExceptionHandle(ex.ToString());

                    return Json(new
                    {
                        success = false,
                        message = "Something went wrong."
                    });
                }
            }
            catch (Exception ex)
            {
                var eventId = new EventId(
                    DateTime.UtcNow.Ticks.GetHashCode(), "IsReadInbox");

                _logger.Log(
                    LogLevel.Error,
                    eventId,
                    "An error occurred while IsRead Inbox in ProjectsController.",
                    ex,
                    (s, e) => $"{s} - {e?.Message}");

                return Json(-1);
            }
        }

        // ── Is-Process confirm ────────────────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IsProcessProjConfirm(string ProjId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ProjId))
                    ModelState.AddModelError(nameof(ProjId), "Invalid Project Id.");

                if (!ModelState.IsValid)
                {
                    return Json(new
                    {
                        type = 400,
                        message = "Invalid request data.",
                        errors = ModelState
                            .Where(x => x.Value.Errors.Count > 0)
                            .ToDictionary(
                                x => x.Key,
                                x => x.Value.Errors.Select(e => e.ErrorMessage).ToList())
                    });
                }

                var Logins = GetSessionLogin();
                if (Logins == null)
                    return Redirect("/Identity/Account/login");

                TempData["ipadd"] = BuildWatermarkText();

                int Projid = Convert.ToInt32(_dataProtector.Unprotect(ProjId));

                try
                {
                    var proj = await _projectsRepository.GetProjectByIdAsync(Projid);
                    proj.DateTimeOfUpdate = DateTime.Now;
                    proj.IsProcess = true;
                    _dbContext.Entry(proj).State = EntityState.Modified;
                    await _dbContext.SaveChangesAsync();
                    return Json(ProjId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in IsProcessProjConfirm ProjectsController.");
                    return StatusCode(500, new { success = false, message = "An unexpected error occurred. Please try again later." });
                }
            }
            catch (Exception ex)
            {
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "IsProcessProjConfirm");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while Process Project Confirm in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(-1);
            }
        }

        // ── Delete attachment ─────────────────────────────────────────────────────


        [HttpPost]
        public async Task<IActionResult> DeleteAttech(
            string encrypted_payload)
        {
            try
            {
                // EXISTING: Validate session
                var Logins = GetSessionLogin();

                if (Logins == null)
                {
                    return Redirect("/Identity/Account/login");
                }

                // NEW: Validate encrypted payload
                if (string.IsNullOrWhiteSpace(encrypted_payload))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // NEW: Get session crypto key
                var cryptoKey = Logins.CryptoKey;

                if (string.IsNullOrWhiteSpace(cryptoKey))
                {
                    _logger.LogError(
                        "DeleteAttech: CryptoKey is missing.");

                    return StatusCode(500, new
                    {
                        success = false,
                        message = "Unable to process the request."
                    });
                }

                // NEW: Variable for decrypted attachment ID
                int AttechId;

                try
                {
                    // NEW: Reject invalid encrypted format
                    if (!CryptoHelper.IsCryptoJs(encrypted_payload))
                    {
                        throw new CryptographicException(
                            "Invalid request data.");
                    }

                    // NEW: Decrypt payload
                    string decrypted = CryptoHelper.SafeDecrypt(
                        encrypted_payload,
                        cryptoKey);

                    if (string.IsNullOrWhiteSpace(decrypted))
                    {
                        throw new CryptographicException(
                            "Invalid request data.");
                    }

                    // NEW: Parse decrypted JSON
                    JToken jsonToken = JToken.Parse(decrypted);

                    // NEW: Support double-serialized JSON if received
                    if (jsonToken.Type == JTokenType.String)
                    {
                        jsonToken = JToken.Parse(
                            jsonToken.Value<string>() ?? string.Empty);
                    }

                    // NEW: Validate JSON object
                    if (jsonToken is not JObject data)
                    {
                        throw new Newtonsoft.Json.JsonException(
                            "Invalid request data.");
                    }

                    // NEW: Extract and validate attachment ID
                    var idToken = data["AttechId"];

                    if (idToken == null ||
                        (idToken.Type != JTokenType.Integer &&
                         idToken.Type != JTokenType.String) ||
                        !int.TryParse(idToken.ToString(), out AttechId) ||
                        AttechId <= 0)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid request data."
                        });
                    }
                }
                catch (CryptographicException)
                {
                    _logger.LogWarning(
                        "DeleteAttech: Invalid encrypted request.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }
                catch (Newtonsoft.Json.JsonException)
                {
                    _logger.LogWarning(
                        "DeleteAttech: Invalid decrypted JSON.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }
                catch (FormatException)
                {
                    _logger.LogWarning(
                        "DeleteAttech: Invalid encrypted format.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // ==========================================
                // EXISTING BUSINESS LOGIC - UNCHANGED
                // ==========================================

                var ret = await _attHistoryRepository
                    .DeleteAttHistoryAsync(AttechId);

                return Json(ret == null ? 0 : 1);
            }
            catch (Exception ex)
            {
                // EXISTING: Exception handling
                Error.ExceptionHandle(ex.Message);

                return Redirect("/Home/Error");
            }
        }


        #endregion

        // ═════════════════════════════════════════════════════════════════════════
        // PDF WATERMARK
        // ═════════════════════════════════════════════════════════════════════════

        public byte[]? generate2(string filePath, string ip)
        {
            try
            {
              

                /*
                ============================================================
                NEW CODE
                Adds the watermark as a Stamp annotation in append mode.
                ============================================================
                */

                using var memoryStream = new MemoryStream();

                using var reader = new PdfReader(filePath);
                using var writer = new PdfWriter(memoryStream);

                using var pdfDoc = new PdfDocument(
                    reader,
                    writer,
                    new StampingProperties().UseAppendMode());

                string watermarkText =
                    $"{ip} {DateTime.Now:yyyy-MM-dd HH:mm:ss}";

                PdfFont font = PdfFontFactory.CreateFont(
                    StandardFonts.TIMES_ROMAN);

                const float fontSize = 80;
                const float appearanceSize = 700;

                /*
                 * Create the visual watermark appearance.
                 */
                var watermarkAppearance = new PdfFormXObject(
                    new Rectangle(
                        appearanceSize,
                        appearanceSize));

                var appearanceCanvas = new PdfCanvas(
                    watermarkAppearance,
                    pdfDoc);

                double angle = Math.PI / 4;

                float cos = (float)Math.Cos(angle);
                float sin = (float)Math.Sin(angle);

                float textWidth = font.GetWidth(
                    watermarkText,
                    fontSize);

                appearanceCanvas.SaveState();

                appearanceCanvas.SetExtGState(
                    new PdfExtGState()
                        .SetFillOpacity(0.20f));

                appearanceCanvas.BeginText();

                appearanceCanvas.SetFontAndSize(
                    font,
                    fontSize);

                /*
                 * Rotate the watermark by 45 degrees.
                 */
                appearanceCanvas.ConcatMatrix(
                    cos,
                    sin,
                    -sin,
                    cos,
                    appearanceSize / 2,
                    appearanceSize / 2);

                appearanceCanvas.MoveText(
                    -textWidth / 2,
                    0);

                appearanceCanvas.ShowText(
                    watermarkText);

                appearanceCanvas.EndText();

                appearanceCanvas.RestoreState();

                /*
                 * Add the watermark annotation on every page.
                 */
                for (int pageNumber = 1;
                     pageNumber <= pdfDoc.GetNumberOfPages();
                     pageNumber++)
                {
                    PdfPage page = pdfDoc.GetPage(pageNumber);

                    Rectangle pageSize = page.GetPageSize();

                    float annotationSize =
                        Math.Min(
                            pageSize.GetWidth(),
                            pageSize.GetHeight()) * 0.70f;

                    float x =
                        (pageSize.GetWidth() - annotationSize) / 2;

                    float y =
                        (pageSize.GetHeight() - annotationSize) / 2;

                    var annotationRectangle = new Rectangle(
                        x,
                        y,
                        annotationSize,
                        annotationSize);

                    var watermarkAnnotation =
                        new PdfStampAnnotation(
                            annotationRectangle);

                    watermarkAnnotation.SetStampName(
                        new PdfName("IP_WATERMARK"));

                    /*
                     * Do not use SetContents().
                     * It creates a message/comment box in the viewer.
                     */

                    watermarkAnnotation.SetFlags(
                        PdfAnnotation.PRINT |
                        PdfAnnotation.READ_ONLY |
                        PdfAnnotation.NO_ZOOM |
                        PdfAnnotation.NO_ROTATE);

                    /*
                     * Attach the Form XObject directly.
                     */
                    watermarkAnnotation.SetNormalAppearance(
                        watermarkAppearance.GetPdfObject());

                    page.AddAnnotation(
                        watermarkAnnotation);
                }

                pdfDoc.Close();

                return memoryStream.ToArray();
            }
            catch (Exception ex)
            {
                Error.ExceptionHandle(ex.Message);
                return null;
            }
        }
        // ═════════════════════════════════════════════════════════════════════════
        // PROJECT MOVEMENT — PROCESS / FORWARD / PULLBACK
        // ═════════════════════════════════════════════════════════════════════════

        #region Project Movement For Process / Comment

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessMail(string encrypted_data)
        {
            if (string.IsNullOrWhiteSpace(encrypted_data))
            {
                _logger.LogWarning("ProcessMail called with empty encrypted_data");
                return BadRequest(new { success = false, message = "Invalid request." });
            }

            int ProjId = 0;
            DateTime FwdDateForComment;
            int unitid = 0;

            var Logins = GetSessionLogin();
            if (Logins == null)
                return Unauthorized(new { success = false, message = "Session expired. Please login again." });

            var cryptoKey = Logins.CryptoKey;
            if (string.IsNullOrWhiteSpace(cryptoKey))
            {
                _logger.LogError("Crypto key not configured");
                return StatusCode(500, new { success = false, message = "Server configuration error." });
            }

            try
            {
                var decryptedJson = CryptoHelper.SafeDecrypt(encrypted_data, cryptoKey);
                if (string.IsNullOrWhiteSpace(decryptedJson))
                {
                    _logger.LogWarning("Decryption returned empty result");
                    return BadRequest(new { success = false, message = "Invalid request data." });
                }

                var json = JObject.Parse(decryptedJson);

                if (!int.TryParse(json["ProjId"]?.ToString(), out ProjId) ||
                    !DateTime.TryParse(json["FwdDateForComment"]?.ToString(), out FwdDateForComment) ||
                    !int.TryParse(json["unitid"]?.ToString(), out unitid))
                {
                    _logger.LogWarning("Invalid decrypted payload: {Payload}", decryptedJson);
                    return BadRequest(new { success = false, message = "Invalid identifier." });
                }
            }
            catch (JsonReaderException ex)
            {
                _logger.LogError(ex, "JSON parsing failed in ProcessMail");
                return BadRequest(new { success = false, message = "Invalid data format." });
            }
            catch (CryptographicException ex)
            {
                _logger.LogError(ex, "Decryption failed in ProcessMail");
                return BadRequest(new { success = false, message = "Decryption failed." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during decryption in ProcessMail");
                return StatusCode(500, new { success = false, message = "Error processing request." });
            }

            if (ProjId <= 0)
                return BadRequest(new { success = false, message = "Invalid project id." });

            try
            {
                var login = GetSessionLogin();
                if (login == null)
                    return Unauthorized(new { success = false, message = "Session expired. Please login again." });

                var project = await _projectsRepository.GetProjectByIdAsync(ProjId);

                if (project == null)
                    return NotFound(new { success = false, message = "Project not found." });

                if (project.InitiatedDate > FwdDateForComment)
                    return NotFound(new { success = false, message = "Process Date Cannot Less Than Initiated Date" });

                bool legacy = _dbContext.DateApproval?.Find(ProjId)?.DDGIT_approval == true;

                // IDOR protection — only unit 1 may call ProcessMail
                if (login.unitid is not (1 or 2))
                {
                    return Forbid();
                }

                unitid = project.StakeHolderId;

                int[] statusIds = { 26, 31, 37, 21, 21, 144, 149, 154 };
                int[] unitIds = { 4, 3, 5, 1, unitid, 2, 2255, 2256 }; 
                int[] skipUnitIds = { 4, 3, 5, 1, 2, 2255, 2256 };

                for (int i = 0; i < statusIds.Length; i++)
                {
                    if (i == 4 && skipUnitIds.Contains(unitid) && statusIds[i] == 21)
                        continue;

                    var psmove = new tbl_ProjStakeHolderMov
                    {
                        ProjId = ProjId,
                        StatusActionsMappingId = statusIds[i],
                        Remarks = "",
                        FromUnitId = login.unitid ?? 0,
                        UserDetails = Helper1.LoginDetails(login),
                        UpdatedByUserId = login.unitid,
                        DateTimeOfUpdate = DateTime.Now,
                        IsActive = true,
                        EditDeleteDate = DateTime.Now,
                        EditDeleteBy = login.unitid,
                        TimeStamp = legacy ? FwdDateForComment : DateTime.Now,
                        IsComplete = false,
                        ToUnitId = unitIds[i],
                        IsComment = true
                    };

                    await _psmRepository.AddProjStakeHolderMovAsync(psmove);
                }

                return Ok(new { success = true, message = "Process mail executed successfully." });
            }
            catch (Exception ex)
            {
                var eventId = new EventId(Guid.NewGuid().GetHashCode(), "ProcessMail");
                _logger.LogError(eventId, ex, "Error occurred in ProjectsController.ProcessMail");
                return StatusCode(500, new { success = false, message = "Internal server error." });
            }
        }

        // ── Check forward condition ───────────────────────────────────────────────

        public async Task<IActionResult> CheckFwdCondition(string encrypted_payload)
        {
            if (string.IsNullOrWhiteSpace(encrypted_payload))
                return BadRequest(new { success = false, message = "Invalid request." });

            int ProjId = 0, StatusId = 0;
            string Actionsname = "";
             DateTime timestamp ;

            var Logins = GetSessionLogin();
            if (Logins == null)
                return Unauthorized(new { success = false, message = "Session expired." });

            var cryptoKey = Logins.CryptoKey;
            if (string.IsNullOrWhiteSpace(cryptoKey))
                return StatusCode(500, new { success = false, message = "Server configuration error." });

            try
            {
                string decrypted = CryptoHelper.SafeDecrypt(encrypted_payload, cryptoKey);
                if (string.IsNullOrWhiteSpace(decrypted))
                    return BadRequest(new { success = false, message = "Invalid request data." });

                var obj = JsonConvert.DeserializeObject<dynamic>(decrypted.Trim('"'));
                Actionsname = obj?.Actionsname;
             
          
                if (obj == null
                    || !int.TryParse((string?)obj.ProjId, out ProjId)
                    || !int.TryParse((string?)obj.StatusId, out StatusId))
                {
                    return BadRequest(new { success = false, message = "Invalid identifier." });
                }
            }
            catch (CryptographicException)
            {
                return BadRequest(new { success = false, message = "Invalid encrypted data." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CheckFwdCondition");
                return StatusCode(500, new { success = false, message = "Internal server error."});
            }

            var Ret = await _psmRepository.CheckFwdCondition(ProjId, StatusId, Actionsname);
            return Json(Ret);
        }

        // ── Forward project ───────────────────────────────────────────────────────


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FwdToProject(
 [FromForm] string encryptedData,
 [FromForm] string currentpsmid)
        {
            try
            {

                // Read uploaded PDFs directly from the multipart request.
                // Both prefixed and unprefixed attachment field names are supported.
                var form = await Request.ReadFormAsync();
                var attachments = new List<AttachmentModel>();
                var attachmentIndexes = new HashSet<int>();

                foreach (var file in form.Files)
                {
                    var match = System.Text.RegularExpressions.Regex.Match(
                        file.Name,
                        @"^(?:psmove\.)?Attachments\[(\d+)\]\.File$",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                    if (!match.Success ||
                        !int.TryParse(match.Groups[1].Value, out int index) ||
                        !attachmentIndexes.Add(index))
                    {
                        return Json(-11);
                    }

                    attachments.Add(new AttachmentModel
                    {
                        File = file
                    });
                }

                var psmove = new tbl_ProjStakeHolderMov
                {
                    Attachments = attachments
                };

              

                // 1. Basic request validation
                if (string.IsNullOrWhiteSpace(encryptedData))
                    ModelState.AddModelError(
                        nameof(encryptedData), "Invalid encrypted data.");

                if (string.IsNullOrWhiteSpace(currentpsmid))
                    ModelState.AddModelError(
                        nameof(currentpsmid), "Invalid current PSM Id.");

                // Remove collection-level validation entries (attachments are required above).
                ModelState.Remove("Attachments");
                ModelState.Remove("psmove.Attachments");
                ModelState.Remove("Attachments.File");
                ModelState.Remove("psmove.Attachments.File");

                // These fields will be populated after decryption.
                // Remove premature validation errors for these fields.
                string[] encryptedFields =
                {
            "ProjId",
            "StatusActionsMappingId",
            "Remarks",
            "ToUnitId",
            "TimeStamp",
            "CcId"
        };

                foreach (var field in encryptedFields)
                {
                    ModelState.Remove(field);
                    ModelState.Remove($"psmove.{field}");
                }

                // Attachment remarks will also be decrypted.
                foreach (var key in ModelState.Keys.ToList())
                {
                    if (System.Text.RegularExpressions.Regex.IsMatch(
                        key,
                        @"^(psmove\.)?Attachments\[\d+\]\.Remarks$",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                    {
                        ModelState.Remove(key);
                    }
                }

                if (!ModelState.IsValid)
                {
                    return Json(new
                    {
                        type = 400,
                        message = "Invalid request data.",

                        errors = ModelState
                            .Where(x => x.Value.Errors.Count > 0)
                            .ToDictionary(
                                x => x.Key,
                                x => x.Value.Errors
                                    .Select(e => e.ErrorMessage)
                                    .ToList())
                    });
                }
                // 2. DECRYPT COMPLETE REQUEST DATA
                var cryptoKey =
                    _loginCryptoKeyService.GetLoginCryptoKey(HttpContext);

                // Validate encryption key
                if (string.IsNullOrWhiteSpace(cryptoKey))
                {
                    _logger.LogError(
                        "FwdToProject: CryptoKey is missing.");

                    return Json(-500);
                }

                try
                {
                    // Validate encrypted format
                    if (!CryptoHelper.IsCryptoJs(encryptedData) ||
                        !CryptoHelper.IsCryptoJs(currentpsmid))
                    {
                        throw new CryptographicException(
                            "Invalid request data.");
                    }

                    // Decrypt complete project payload
                    var decryptedJson = CryptoHelper.SafeDecrypt(
                        encryptedData,
                        cryptoKey);

                    // Decrypt current PSM ID
                    currentpsmid = CryptoHelper.SafeDecrypt(
                        currentpsmid,
                        cryptoKey).Trim('"');

                    if (string.IsNullOrWhiteSpace(decryptedJson))
                        return Json(-500);

                    // Parse decrypted JSON
                    JToken jsonToken = JToken.Parse(decryptedJson);

                    // Handle double-serialized JSON
                    if (jsonToken.Type == JTokenType.String)
                    {
                        jsonToken = JToken.Parse(
                            jsonToken.Value<string>() ?? string.Empty);
                    }

                    // Validate JSON object
                    if (jsonToken is not JObject payload)
                        return Json(-500);
                    // Extract encrypted CC IDs
                    if (payload["CcId"] is not JArray ccArray)
                        return Json(-500);

                    var ccIds = new List<int>();

                    foreach (var cc in ccArray)
                    {
                        if ((cc.Type != JTokenType.Integer &&
                             cc.Type != JTokenType.String) ||
                            !int.TryParse(cc.ToString(), out int ccId) ||
                            ccId <= 0)
                        {
                            return Json(-500);
                        }

                        ccIds.Add(ccId);
                    }
                    // Extract encrypted attachment remarks
                    if (payload["AttachmentRemarks"]
                        is not JObject attachmentRemarks)
                    {
                        return Json(-500);
                    }

                    foreach (var property in attachmentRemarks.Properties())
                    {
                        if (!System.Text.RegularExpressions.Regex.IsMatch(
                                property.Name,
                                @"^Attachments\[\d+\]\.Remarks$",
                                System.Text.RegularExpressions.RegexOptions.IgnoreCase) ||
                            (property.Value.Type != JTokenType.String &&
                             property.Value.Type != JTokenType.Null))
                        {
                            return Json(-500);
                        }
                    }

                    // Only deserialize required movement properties
                    var movementPayload = new JObject
                    {
                        ["ProjId"] =
                            payload["ProjId"]?.DeepClone(),

                        ["StatusActionsMappingId"] =
                            payload["StatusActionsMappingId"]?.DeepClone(),

                        ["Remarks"] =
                            payload["Remarks"]?.DeepClone(),

                        ["ToUnitId"] =
                            payload["ToUnitId"]?.DeepClone(),

                        ["TimeStamp"] =
                            payload["TimeStamp"]?.DeepClone()
                    };

                    var decryptedModel =
                        movementPayload.ToObject<tbl_ProjStakeHolderMov>();

                    if (decryptedModel == null)
                        return Json(-500);

                    // Get project details
                    var project = await _projectsRepository
                        .GetProjectByIdAsync(decryptedModel.ProjId);

                    // Validate forward date
                    if (project != null &&
                        decryptedModel.TimeStamp < project.InitiatedDate)
                    {
                        return Json(new
                        {
                            status = false,
                            message = "You cannot select a forward date earlier than the initiated date."
                        });
                    }

                    // Restore decrypted movement values
                    psmove.ProjId = decryptedModel.ProjId;

                    psmove.StatusActionsMappingId =
                        decryptedModel.StatusActionsMappingId;

                    psmove.Remarks = decryptedModel.Remarks;

                    psmove.ToUnitId = decryptedModel.ToUnitId;

                    psmove.TimeStamp = decryptedModel.TimeStamp;

                    // Restore decrypted CC IDs
                    psmove.CcId = ccIds.ToArray();

                    // Restore decrypted attachment remarks
                    if (psmove.Attachments != null &&
                        psmove.Attachments.Count > 0)
                    {
                        foreach (var attachment in psmove.Attachments)
                        {
                            if (attachment == null)
                                return Json(-11);

                            if (attachment.File == null)
                                continue;

                            string fileFieldName =
                                System.Text.RegularExpressions.Regex.Replace(
                                    attachment.File.Name,
                                    @"^psmove\.",
                                    "",
                                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                            string remarksFieldName =
                                System.Text.RegularExpressions.Regex.Replace(
                                    fileFieldName,
                                    @"\.File$",
                                    ".Remarks",
                                    System.Text.RegularExpressions.RegexOptions.IgnoreCase);

                            attachment.Remarks =
                                attachmentRemarks.GetValue(
                                    remarksFieldName,
                                    StringComparison.OrdinalIgnoreCase)
                                ?.Value<string>();
                        }
                    }
                }
                catch (CryptographicException)
                {
                    _logger.LogWarning(
                        "FwdToProject: Invalid encrypted request.");

                    return Json(-500);
                }
                catch (Newtonsoft.Json.JsonException)
                {
                    _logger.LogWarning(
                        "FwdToProject: Invalid decrypted JSON.");

                    return Json(-500);
                }
                catch (FormatException)
                {
                    _logger.LogWarning(
                        "FwdToProject: Invalid encrypted format.");

                    return Json(-500);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex, "FwdToProject: Decryption failed.");

                    return Json(-500);
                }

                // Validate the model after restoring encrypted fields.
                // Initial form-binding errors were checked above.
                ModelState.Clear();

                TryValidateModel(psmove);

                // Remove collection-level validation entries (attachments are required above).
                ModelState.Remove("Attachments");
                ModelState.Remove("psmove.Attachments");
                ModelState.Remove("Attachments.File");
                ModelState.Remove("psmove.Attachments.File");

                if (!ModelState.IsValid)
                {
                    return Json(new
                    {
                        type = 400,
                        message = "Invalid request data.",

                        errors = ModelState
                            .Where(x => x.Value.Errors.Count > 0)
                            .ToDictionary(
                                x => x.Key,
                                x => x.Value.Errors
                                    .Select(e => e.ErrorMessage)
                                    .ToList())
                    });
                }
                // 3. SESSION VALIDATION
                var Logins = GetSessionLogin();

                if (Logins == null ||
                    Logins.unitid == null ||
                    Logins.unitid <= 0)
                {
                    return Json(-401);
                }
                // 4. VALIDATE DECRYPTED PSM ID
                if (string.IsNullOrWhiteSpace(currentpsmid) ||
                    !int.TryParse(currentpsmid, out int currentPsmId) ||
                    currentPsmId <= 0)
                {
                    return Json(-999);
                }
                // 5. VALIDATE MANDATORY BUSINESS FIELDS
                if (psmove.ProjId <= 0)
                    return Json(-999);

                if (psmove.StatusActionsMappingId <= 0)
                    return Json(-999);

                if (psmove.ToUnitId == 0)
                    return Json(-7);
                // 6. EXISTING FILE VALIDATION
                const long MAX_FILE_SIZE_BYTES = 10 * 1024 * 1024;

                var allowedExtensions =
                    new HashSet<string>(
                        StringComparer.OrdinalIgnoreCase)
                    {
                ".pdf"
                    };

                if (psmove.Attachments != null &&
                    psmove.Attachments.Count > 0)
                {
                    foreach (var attachment in psmove.Attachments)
                    {
                        if (attachment == null)
                            return Json(-11);

                        if (attachment.File == null ||
                            attachment.File.Length == 0)
                        {
                            continue;
                        }

                        if (attachment.File.Length >
                            MAX_FILE_SIZE_BYTES)
                        {
                            return Json(-10);
                        }

                        var fileExt =
                            Path.GetExtension(attachment.File.FileName)
                                ?.ToLowerInvariant();

                        if (string.IsNullOrEmpty(fileExt) ||
                            !allowedExtensions.Contains(fileExt))
                        {
                            return Json(-11);
                        }

                        if (!await HasValidFileSignatureAsync(
                            attachment.File, fileExt))
                        {
                            return Json(-12);
                        }
                    }
                }
                // 8. EXISTING: CHECK TO UNIT AND CC UNIT
                bool toUnitAlsoInCc =
                    psmove.CcId != null &&
                    psmove.CcId.Contains(psmove.ToUnitId);

                int psmid = currentPsmId;
                // 8. GET CURRENT MOVEMENT RECORD
                var currentMove = _dbContext.ProjStakeHolderMov
                    .FirstOrDefault(x => x.PsmId == psmid);

                if (currentMove == null)
                    return Json(-4);

                var getprojidbypsmid = currentMove.ProjId;
                // 9. AUTHORISE CURRENT USER ON THIS MOVEMENT
                var latst = _dbContext.ProjStakeHolderMov
                    .Where(r => r.PsmId == psmid &&
                                r.ToUnitId == Logins.unitid &&
                                r.IsComplete == false &&
                                r.IsComment == false)
                    .FirstOrDefault();

                if (latst == null)
                    return Json(-4);

                // Ensure the encrypted project belongs to the authorized movement.
                if (psmove.ProjId != getprojidbypsmid)
                    return Json(-4);
                // 7. EXISTING WHITELIST UPDATE LOGIC
                if (psmove.StatusActionsMappingId == (int)StatusActionsMappingEnum.WhitelistingCompletedDDGIT_ApprovedOrCompleted)
                {
                    var projname =
                        _dbContext.Projects.Find(psmove.ProjId);

                    if (projname == null)
                        return Json(-999);

                    var Whitelist = _dbContext.trnWhiteListed
                        .FirstOrDefault(
                            x => x.ProjName == projname.ProjName);

                    if (Whitelist != null)
                    {
                        Whitelist.CertNo =
                            Convert.ToString(DateTime.Now);

                        Whitelist.IsWhiteListed = true;

                        Whitelist.ValidUpto = DateTime.Now;

                        _dbContext.trnWhiteListed
                            .UpdateRange(Whitelist);

                        _dbContext.SaveChanges();
                    }
                }
                else if (psmove.StatusActionsMappingId == (int)StatusActionsMappingEnum.RemoteTestACG_ApprovedOrCompleted)
                {
                    var projname =
                        _dbContext.Projects.Find(psmove.ProjId);

                    if (projname == null)
                        return Json(-999);

                    var Whitelist = _dbContext.trnWhiteListed
                        .FirstOrDefault(
                            x => x.ProjName == projname.ProjName);

                    if (Whitelist != null)
                    {
                        Whitelist.Clearence = DateTime.Now;

                        _dbContext.trnWhiteListed
                            .UpdateRange(Whitelist);

                        _dbContext.SaveChanges();
                    }
                }
                // 11. EXISTING FORWARDING LOGIC
                if (!toUnitAlsoInCc)
                {
                    // Get legacy approval
                    var legacy_approval = _dbContext.LegacyHistory
                        .Where(x => x.ProjectId == getprojidbypsmid)
                        .OrderByDescending(x => x.HistoryId)
                        .FirstOrDefault();

                    psmove.ProjId = getprojidbypsmid;

                    psmove.FromUnitId = Logins.unitid ?? 0;
                    // Mark old movement complete
                    var updateiscomplete =
                        await _projectsRepository
                            .GettXNByPsmIdAsync(currentPsmId);

                    if (updateiscomplete == null)
                        return Json(-4);

                    updateiscomplete.IsComplete = true;

                    await _projectsRepository
                        .UpdateTxnAsync(updateiscomplete);

                    psmove.UserDetails =
                        Helper.LoginDetails(Logins);

                    psmove.UpdatedByUserId =
                        Logins.UserIntId;
                    // Legacy approval date handling
                    if (legacy_approval?.ActionType ==
                        ActionTypeEnum.Approved)
                    {
                        psmove.DateTimeOfUpdate =
                            psmove.TimeStamp;

                        psmove.EditDeleteDate =
                            DateTime.Now;

                        // TimeStamp remains from decrypted model
                    }
                    else
                    {
                        psmove.DateTimeOfUpdate =
                            DateTime.Now;

                        psmove.EditDeleteDate =
                            DateTime.Now;

                        psmove.TimeStamp =
                            DateTime.Now;
                    }
                    // Set movement properties
                    psmove.IsActive = true;

                    psmove.EditDeleteBy =
                        Logins.UserIntId;

                    psmove.IsComplete = false;

                    psmove.IsComment = false;

                    psmove.IsPullBack = false;

                    if (psmove.FromUnitId == psmove.ToUnitId)
                        psmove.IsRead = true;

                    if (psmove.CcId != null &&
                        psmove.CcId.Length > 0)
                    {
                        psmove.IsCc = true;
                    }

                    _dbContext.SaveChanges();
                    // Mark reminders as read
                    var remainders =
                        await _dbContext.TrnRemainders
                            .Where(r =>
                                r.Projid == getprojidbypsmid &&
                                r.ReadDate == null &&
                                r.ToUserDetails == null &&
                                r.Tounitid == Logins.unitid)
                            .ToListAsync();

                    if (remainders.Count > 0)
                    {
                        await _Remainder.UpdateReaminderRead(
                            getprojidbypsmid, 0);
                    }
                    // Reset read status of project comments
                    var projectMovements =
                        await _dbContext.ProjStakeHolderMov
                            .Where(x =>
                                x.ProjId == getprojidbypsmid &&
                                x.IsRead == true &&
                                x.IsComment == true)
                            .ToListAsync();

                    foreach (var item in projectMovements)
                    {
                        item.IsRead = false;
                    }

                    _dbContext.ProjStakeHolderMov
                        .UpdateRange(projectMovements);

                    await _dbContext.SaveChangesAsync();
                    // Add new project movement
                    var Ret =
                        await _psmRepository.AddWithReturn(psmove);

                    if (Ret == null)
                        return Json(nmum.NotSave);

                    var latestpsmid =
                        _projStakeHolderMovRepository
                            .GetLastRecProjectMov(getprojidbypsmid);
                    // Save attachments
                    var errors = new List<int>();

                    if (psmove.Attachments != null &&
                        psmove.Attachments.Count > 0)
                    {
                        foreach (var attachment in psmove.Attachments)
                        {
                            if (attachment?.File == null ||
                                attachment.File.Length == 0)
                            {
                                continue;
                            }

                            // Uses attachment remarks restored
                            // from the encrypted payload.
                            var saveResult = await SaveAttachmentAsync(
                                attachment.File,
                                attachment.Remarks,
                                latestpsmid,
                                Logins,
                                psmove.TimeStamp);

                            if (saveResult is JsonResult jsonResult)
                            {
                                var resultValue =
                                    jsonResult.Value as int?;

                                if (resultValue != 1)
                                {
                                    errors.Add(
                                        resultValue.GetValueOrDefault());
                                }
                            }
                        }
                    }

                    if (errors.Any())
                        return Json(errors);
                    // Save CC movement records
                    if (psmove.CcId != null &&
                        psmove.CcId.Length > 0)
                    {
                        foreach (int ccId in psmove.CcId)
                        {
                            await _projStakeHolderCcMovRepository
                                .AddWithReturn(
                                    new tbl_ProjStakeHolderCcMov
                                    {
                                        PsmId = Ret.PsmId,

                                        ProjId = getprojidbypsmid,

                                        ToCcUnitId = ccId,

                                        IsActive = true,

                                        IsDeleted = false,

                                        IsRead = false,

                                        UserDetails = "",

                                        ReadDate = DateTime.Now
                                    });
                        }
                    }

                    // Success response
                    return Json(Ret);
                }
                else
                {
                    // ToUnit cannot also be a CC unit
                    return Json(nmum.TounitEqualsCCUnitID);
                }
            }
            catch (Exception ex)
            {
                // Exception handling
                _logger.LogError(
                    ex, "Error occurred in FwdToProject.");

                return Json(new
                {
                    type = 500,
                    message = "Something went wrong."
                });
            }
        }


        // ── File signature validation ─────────────────────────────────────────────   

        private async Task<bool> HasValidFileSignatureAsync(IFormFile file, string extension)
        {
            if (file == null || file.Length == 0) return false;

            var signatures = new Dictionary<string, byte[]>
            {
                { ".pdf", new byte[] { 0x25, 0x50, 0x44, 0x46 } }   // %PDF
            };

            if (!signatures.TryGetValue(extension, out byte[]? expected) || expected == null)
                return true; // unknown type → allow

            using var stream = file.OpenReadStream();
            var header = new byte[expected.Length];
            int bytesRead = await stream.ReadAsync(header, 0, expected.Length);

            return bytesRead == expected.Length && header.SequenceEqual(expected);
        }

        // ── Save attachment (reusable) ────────────────────────────────────────────

        public async Task<IActionResult> SaveAttachmentAsync(IFormFile attdata,string remarks,int psmid, Login Logins,DateTime? TimeStamp)
        {
            const long MaxFileSizeBytes = 10 * 1024 * 1024;

            if (attdata == null || attdata.Length == 0) return Json(-10);
            if (attdata.Length > MaxFileSizeBytes) return Json(-3);

            var ext = Path.GetExtension(attdata.FileName?.Trim() ?? "").ToLowerInvariant();
            if (ext != ".pdf") return Json(-2);
            if (psmid <= 0) return Json(-1);

            var uploadsDir = Path.Combine(_environment.ContentRootPath, "wwwroot/Uploads/");
            Directory.CreateDirectory(uploadsDir);

            var uniqueFileName = $"Swas_{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadsDir, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                await attdata.CopyToAsync(stream);

            var atthis = new tbl_AttHistory
            {
                ActionId = 0,
                AttPath = uniqueFileName,
                Reamarks = remarks ?? string.Empty,
                PsmId = psmid,
                UpdatedByUserId = Logins?.unitid,
                IsDeleted = false,
                IsActive = true,
                EditDeleteBy = Logins?.unitid,
                EditDeleteDate = DateTime.Now,
                TimeStamp = TimeStamp,
                ActFileName = attdata.FileName?.Trim() ?? ""
            };

            await _attHistoryRepository.AddAttHistoryAsync(atthis);
            _dbContext.SaveChanges();
            return Json(1);
        }

        // ── Project movement history ──────────────────────────────────────────────


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProjectMovHistory(string ProjectId)
        {
            // Validate encrypted ProjectId
            if (string.IsNullOrWhiteSpace(ProjectId))
            {
                _logger.LogWarning(
                    "ProjectMovHistory called with empty ProjectId");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request data."
                });
            }

            // Validate session
            var Logins = GetSessionLogin();

            if (Logins == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session expired."
                });
            }

            // Validate encryption key
            var cryptoKey = Logins.CryptoKey;

            if (string.IsNullOrWhiteSpace(cryptoKey))
            {
                _logger.LogError("Session crypto key is missing.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to process the request."
                });
            }

            int projectId;

            try
            {
                // NEW: Reject plaintext or invalid encrypted format
                if (!CryptoHelper.IsCryptoJs(ProjectId))
                {
                    throw new CryptographicException(
                        "Invalid encrypted request format.");
                }

                // Decrypt encrypted ProjectId
                string decrypted = CryptoHelper.SafeDecrypt(
                    ProjectId, cryptoKey);

                // Validate decrypted value
                if (string.IsNullOrWhiteSpace(decrypted))
                {
                    throw new CryptographicException(
                        "Invalid decrypted data.");
                }

                decrypted = decrypted.Trim().Trim('"');

                // Validate ProjectId
                if (!int.TryParse(decrypted, out projectId) ||
                    projectId <= 0)
                {
                    // NEW: Do not log decrypted input
                    _logger.LogWarning(
                        "Invalid ProjectId received in ProjectMovHistory.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }
            }
            catch (CryptographicException ex)
            {
                // Handle decryption failure
                _logger.LogWarning(ex,
                    "Invalid encrypted request in ProjectMovHistory.");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request data."
                });
            }
            catch (FormatException ex)
            {
                // NEW: Handle invalid Base64 format
                _logger.LogWarning(ex,
                    "Invalid request format in ProjectMovHistory.");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request data."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unexpected error in ProjectMovHistory.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to process the request."
                });
            }

            try
            {
                // IMPORTANT:
                // Verify that the logged-in user is authorized
                // to access this project before fetching history.

                var result = await _psmRepository
                    .ProjectMovHistory(projectId);

                return Json(new
                {
                    success = true,
                    data = result
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Database error while fetching ProjectMovHistory.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to fetch data."
                });
            }
        }


        // ── Undo project ──────────────────────────────────────────────────────────

        public async Task<IActionResult> UndoProject(int ProjectId, int PsmId, string Remarks, int StageId)
        {
            try
            {
                if (StageId == (int)ProjectStageEnum.InitialStage)
                    return Json(nmum.NotSave);

                var movent = await _psmRepository.GetByByte(PsmId);
                movent.IsRead = false;
                movent.UndoRemarks = Remarks;
                movent.IsComplete = true;
                movent.IsPullBack = true;
                await _psmRepository.UpdateWithReturn(movent);

                var Logins = GetSessionLogin();

                var psmidold = await _psmRepository.GetLastRecProjectMovForUnod(ProjectId, Logins?.unitid);
                var movent1 = await _psmRepository.GetByByte(psmidold);
                movent1.Remarks = "";
                movent1.IsComplete = false;
                movent1.IsRead = false;
                await _psmRepository.UpdateWithReturn(movent1);

                return Json(nmum.Update);
            }
            catch (Exception ex)
            {
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "UndoProject");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while UndoProject in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(nmum.Exception);
            }
        }

        #endregion

        // ═════════════════════════════════════════════════════════════════════════
        // PULLBACK
        // ═════════════════════════════════════════════════════════════════════════

        #region PullBack

        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PullBAckProject(string encrypted_data)
        {
            var Logins = GetSessionLogin();
            if (Logins == null)
                return Unauthorized(new { success = false, message = "Session expired." });

            var cryptoKey = Logins.CryptoKey;

            var result = DecryptionHelper.DecryptRequest(encrypted_data, cryptoKey, _logger);
            if (!result.Success)
                return BadRequest(new { success = false, message = result.ErrorMessage });

            var data = result.Data as DecryptedRequest;
            if (data == null)
                return BadRequest(new { success = false, message = "Invalid decrypted data." });

            int projid = data.ProjectId;
            int psmId = data.PsmId;
            int stageId = data.StageId;
            string remarks = data.Remarks ?? "";

            try
            {
                var httpContext = _httpContextAccessor.HttpContext;
                if (httpContext?.Session == null)
                    return Unauthorized(new { success = false, message = "Session expired." });

                var movent = new tbl_ProjStakeHolderMov();

                var remainders = await _dbContext.TrnRemainders
                    .Where(r => r.Projid == projid && r.ReadDate == null && r.ToUserDetails == null)
                    .ToListAsync();

                if (remainders.Count > 0)
                    await _Remainder.UpdateReaminderRead(projid, 1);

                await _dbContext.SaveChangesAsync();

                int psmData = _psmRepository.GetLastRecProjectMov(projid);
                if (psmData == 0) return Json(nmum.NotSave);

                movent = await _psmRepository.GetByByte(psmData);
                movent.IsRead = true;
                movent.UndoRemarks = remarks;
                movent.IsComplete = true;
                movent.DateTimeOfUpdate = DateTime.Now;
                await _psmRepository.UpdateWithReturn(movent);

                UnitDtl? unitDetail = null;

                if (psmData != psmId)
                {
                    movent = await _psmRepository.GetByByte(psmData);
                    unitDetail = await _unitRepository.GetUnitDtl(movent.ToUnitId);
                }
                else
                {
                    unitDetail = await _unitRepository.GetUnitDtl(movent.ToUnitId);
                }

                if (unitDetail != null)
                {
                    var userdet = await _projectsRepository.GetUserByUnitId(unitDetail.unitid);
                    if (userdet != null)
                    {
                        var rankName = _dbContext.mRank.FirstOrDefault(x => x.Id == userdet.Rank);
                        movent.UserDetails = $"{rankName?.RankName ?? ""} {userdet.Offr_Name?.Trim() ?? ""} / {userdet.UserName?.Trim() ?? ""}";
                    }
                    else
                    {
                        movent.UserDetails = "";
                    }
                }

                if (psmData != psmId)
                {
                    movent = await _psmRepository.GetByByte(psmData);
                    movent.FromUnitId = movent.ToUnitId;
                }
                else
                {
                    movent.FromUnitId = movent.ToUnitId;
                }

                movent.PsmId = 0;
                movent.ToUnitId = Convert.ToInt32(Logins.unitid);
                movent.IsComplete = false;
                movent.IsRead = false;
                movent.IsPullBack = true;
                movent.UndoRemarks = null;
                movent.Remarks = Helper.LoginDetails(Logins) + "(" + (Logins.Unit ?? "") + ") 𝐑𝐞𝐦𝐚𝐫𝐤𝐬: " + remarks;
                movent.UpdatedByUserId = Logins.UserIntId;
                movent.DateTimeOfUpdate = DateTime.Now;
                movent.EditDeleteDate = DateTime.Now;
                movent.EditDeleteBy = Logins.UserIntId;
                movent.TimeStamp = DateTime.Now;
                movent.IsComment = false;
                movent.IsCc = false;

                await _psmRepository.AddWithReturn(movent);
                return Json(nmum.Update);
            }
            catch (Exception ex)
            {
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "PullBAckProject");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while Pull Back Project in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(nmum.Exception);
            }
        }

        #endregion

        // ═════════════════════════════════════════════════════════════════════════
        // PROJECT COMMENTS
        // ═════════════════════════════════════════════════════════════════════════

        #region ProjComments
        [AuthorizePermission("StakeholderComments")]
        public async Task<IActionResult> ProjComments()

        {

            var projectTypes = await _projectsRepository.GetProjectSearchTypesAsync();

            var Projoptions = projectTypes
.Select(x => new SelectListItem
{
    Text = x.ProjectSearchTypeName,
    Value = x.ProjectSearchTypeId.ToString(),
    Selected = x.ProjectSearchTypeCode == "ALL"
})
.ToList();

            Projoptions.Insert(0, new SelectListItem
            {
                Text = "--Select--",
                Value = "",
                Disabled = true,
                Selected = false
            });

            ViewBag.ProjectTypeOptions = Projoptions;
            return View();
        } 

        public async Task<IActionResult> GetProjCommentsByUnitId(int StatusId)
        {
            try
            {
                var Logins = GetSessionLogin();
                return Json(await _projComments.GetAllStkForComment(Convert.ToInt32(Logins?.unitid), StatusId));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetProjCommentsByUnitId");
                return Json(nmum.Exception);
            }
        }

        [HttpPost]
        [RequestFormLimits(MultipartBodyLengthLimit = 26_214_400)]
        public async Task<IActionResult> SendCommentonProject(IFormFile uploadfile, string Comments,string StkStatusId, string ProjectId,string psmid,string CommentDate)
        {
            var Logins = GetSessionLogin();
            if (Logins == null)
            {
                _logger.LogWarning("Session expired in SendCommentonProject");
                return Json(-401);
            }

            var cryptoKey = Logins.CryptoKey;

            try
            {
                Comments = string.IsNullOrEmpty(Comments) ? "" : CryptoHelper.SafeDecrypt(Comments, cryptoKey);
                StkStatusId = string.IsNullOrEmpty(StkStatusId) ? "0" : CryptoHelper.SafeDecrypt(StkStatusId, cryptoKey);
                ProjectId = string.IsNullOrEmpty(ProjectId) ? "0" : CryptoHelper.SafeDecrypt(ProjectId, cryptoKey);
                psmid = string.IsNullOrEmpty(psmid) ? "0" : CryptoHelper.SafeDecrypt(psmid, cryptoKey);
                CommentDate = string.IsNullOrEmpty(CommentDate) ? DateTime.Now.ToString() : CryptoHelper.SafeDecrypt(CommentDate, cryptoKey);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Decryption failed in SendCommentonProject");
                return Json(-500);
            }


            if (!int.TryParse(StkStatusId.Trim('"'), out int stkStatusId) ||
                !int.TryParse(ProjectId.Trim('"'), out int projectId) ||
                !int.TryParse(psmid.Trim('"'), out int psmIdInt) ||
                !DateTime.TryParse(CommentDate.Trim('"'), out DateTime commentDateTime))
            {
                _logger.LogWarning("Invalid decrypted input values in SendCommentonProject");
                return Json(-400);
            }

            try
            {
                
                var result = await _projectsRepository.ProcessProjectCommentAsync(uploadfile, Comments.Trim('"'), stkStatusId, projectId, psmIdInt, commentDateTime, Helper.LoginDetails(Logins));
                return Json(result);
            }
            catch (Exception ex)
            {
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "SendCommentonProject");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while Send Comment on Project in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(nmum.Exception);
            }
        }

        public async Task<IActionResult> GetAllCommentBypsmId_UnitId(string encrypted_ids)
        {
            var Logins = GetSessionLogin();
            if (Logins == null)
                return Unauthorized(new { success = false, message = "Session expired." });

            var cryptoKey = Logins.CryptoKey;
            var result = DecryptionHelper.DecryptRequest(encrypted_ids, cryptoKey, _logger);

            if (!result.Success)
                return BadRequest(new { success = false, message = result.ErrorMessage });

            if (result.Data == null)
                return BadRequest(new { success = false, message = "Invalid decrypted data." });

            int projid = result.Data.ProjId;
            int psmId = result.Data.PsmId;

            try
            {
                var stkComment = new StkComment { ProjId = projid, PsmId = psmId };
                var ret = await _stkCommentRepository.GetAllCommentBypsmId_UnitId(stkComment);
                return Json(ret);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetAllCommentBypsmId_UnitId");
                return StatusCode(500, new { success = false, message = "Something went wrong." });
            }
        }

        public async Task<IActionResult> GetCommentStatus(int UnitId)
        {
            var ret = await _projComments.GetCommentStatus(UnitId);
            return Json(ret);
        }

        #endregion

        // ═════════════════════════════════════════════════════════════════════════
        // PROJECT HISTORY
        // ═════════════════════════════════════════════════════════════════════════

        #region Project History

        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> ProjHistory(string userid,int? dataProjId,int? dtaProjID,string? AttPath,int? psmid,string? Projpin,string? EncyID,EncryModel? encryModel,string Type)
        {
            Response.Headers.CacheControl = "private, no-store, must-revalidate";
            Response.Headers.Pragma = "no-cache";
            Response.Headers.Expires = "0";

            try
            {
                var Logins = SessionHelper.GetObjectFromJson<Login>(
                    _httpContextAccessor.HttpContext.Session,
                    "User");

                ViewBag.logins = Logins;

                string actufilename = "";
                string AttDocuDescs = "";

                if (EncyID != null)
                {
                    ViewBag.SubmitCde = true;
                    ViewBag.EncyID = EncyID;
                    ViewBag.Type = Type;
                }

                if (userid == null &&
                    dataProjId == null &&
                    dtaProjID == null &&
                    AttPath == null &&
                    psmid == null &&
                    EncyID == null)
                {
                    EncyID = ViewBag.EncyID;

                    if (TempData.ContainsKey("Psmiiddel") &&
                        TempData["Psmiiddel"] is int tempPsmId)
                    {
                        psmid = tempPsmId;
                        TempData.Remove("Psmiiddel");

                        dataProjId = null;
                        userid = Logins.UserName;
                        ViewBag.SubmitCde = true;
                    }
                }

                if (encryModel?.EncryItem != null)
                {
                    var unprotectedValue =
                        _dataProtector.Unprotect(encryModel.EncryItem.ToString() ?? "");

                    var originalData =
                        JsonConvert.DeserializeObject<MyRequestModel>(unprotectedValue);

                    if (originalData == null)
                    {
                        TempData["FailureMessage"] = "Invalid project link.";
                        return RedirectToAction("Index", "Home");
                    }

                    dtaProjID = originalData.DtaProjID;

                    if (dtaProjID == 0)
                    {
                        dtaProjID = null;
                    }

                    AttPath = originalData.AttPath;
                    Projpin = originalData.Projpin;
                    psmid = originalData.PsmId;
                    actufilename = originalData.ActFileName ?? "";
                    AttDocuDescs = originalData.AttDocuDesc ?? "";

                    ViewBag.SubmitCde = true;
                    encryModel.EncryItem = null;
                }
                else
                {
                    ViewBag.SubmitCde = false;
                }

                // ADDED: Decrypt EncyID before checking project access.
                if (!string.IsNullOrWhiteSpace(EncyID))
                {
                    try
                    {
                        string decryptedValue = _dataProtector.Unprotect(EncyID);

                        if (!int.TryParse(decryptedValue, out int decryptedProjId))
                        {
                            // ADDED: Stop if the encrypted project ID is invalid.
                            TempData["FailureMessage"] = "Invalid project link.";
                            return RedirectToAction("Index", "Home");
                        }

                        dataProjId = decryptedProjId;
                    }
                    catch (Exception ex)
                    {
                        swas.BAL.Utility.Error.ExceptionHandle(ex.Message);

                        // ADDED: Stop if EncyID cannot be decrypted.
                        TempData["FailureMessage"] = "Invalid project link.";
                        return RedirectToAction("Index", "Home");
                    }
                }

                // ADDED: Resolve the project ID requested by this URL.
                int? accessProjectId = dtaProjID ?? dataProjId;
                int? psmProjectId = null;

                // ADDED: Find the project associated with the supplied PSM ID.
                if (psmid.HasValue && psmid.Value > 0)
                {
                    psmProjectId = await _dbContext.ProjStakeHolderMov
                        .Where(x => x.PsmId == psmid.Value)
                        .Select(x => (int?)x.ProjId)
                        .FirstOrDefaultAsync();

                    if (!accessProjectId.HasValue)
                    {
                        accessProjectId = psmProjectId;
                    }
                }

                // ADDED: Only run this check for requests identifying a specific project.
                bool requestedSpecificProject =
                    dataProjId.HasValue ||
                    dtaProjID.HasValue ||
                    !string.IsNullOrWhiteSpace(EncyID) ||
                    (psmid.HasValue && psmid.Value > 0);

                if (requestedSpecificProject)
                {
                    // ADDED: Do not allow a URL to combine one project's ID
                    // with a PSM ID belonging to another project.
                    bool psmBelongsToProject =
                        !psmid.HasValue ||
                        psmid.Value <= 0 ||
                        (psmProjectId.HasValue &&
                         accessProjectId.HasValue &&
                         psmProjectId.Value == accessProjectId.Value);

                    // ADDED: The logged-in unit must appear as FromUnitId or ToUnitId
                    // in at least one movement record for this project.
                    bool unitCanAccessProject =
                        psmBelongsToProject &&
                        accessProjectId.HasValue &&
                        await _dbContext.ProjStakeHolderMov.AnyAsync(x =>
                            x.ProjId == accessProjectId.Value &&
                            (x.FromUnitId == Logins.unitid ||
                             x.ToUnitId == Logins.unitid));

                    if (!unitCanAccessProject)
                    {
                        // ADDED: Set the message and stop before loading project details.
                        TempData["FailureMessage"] =
                            "You are not authorized to view this project's movement history.";

                        return RedirectToAction("Index", "Home");
                    }
                }

                // Existing EncyID behavior, performed after access is confirmed.
                if (!string.IsNullOrWhiteSpace(EncyID))
                {
                    var update =
                        await _Remainder.UpdateReaminderRead(dataProjId, 0);

                    ViewBag.IsCommentPsmiId =
                        await _projectsRepository.GetIsCommentPsmiId(
                            dataProjId,
                            Logins.unitid);

                    TempData["EncyID"] = EncyID;
                }

                var ipAddress =
                    HttpContext.Connection.RemoteIpAddress?
                        .MapToIPv4()
                        .ToString() ?? "";

                var currentDatetime = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");
                var watermarkText = $" {ipAddress}\n  {currentDatetime}";
                TempData["ipadd"] = watermarkText;

                int statgeIDMAx =
                    await _stkholdmove.GetlaststageId(dataProjId);

                ViewBag.stageid = statgeIDMAx;

                var projdetails =
                    await _projectsRepository.GetProjectByIdAsync1(dataProjId);

                var dto3 =
                    await _commentRepository.GetCommentByPsmIdAsync(
                        projdetails.CurrentPslmId);

                ViewBag.CommentByStakeholderList = dto3;

                var ProjMovementHist =
                    await _projStakeHolderMovRepository.ProjectMovHistory(dataProjId);

                ViewBag.ProjMovementHist =
                    ProjMovementHist.DTOProjectMovHistorypsmlst;

                ViewBag.ProjMovementHistcomd =
                    ProjMovementHist.DTOProjectMovHistorycmdlst;

                ViewBag.Projid = dataProjId;

                bool isprocess = _dbContext.Projects
                    .FirstOrDefault(x => x.ProjId == dataProjId)
                    .IsProcess;

                ViewBag.Isprocess = isprocess;

                var latestpsmid =
                    _projStakeHolderMovRepository.GetLastRecProjectMov(dataProjId);

                ViewBag.lasttounit = _dbContext.ProjStakeHolderMov
                    .FirstOrDefault(x => x.PsmId == latestpsmid)
                    ?.ToUnitId;

                var getcurrentpsmid =
                    _dbContext.Projects.Find(dataProjId).CurrentPslmId;

                ViewBag.documenttype = _dbContext.AttHistory
                    .Any(x =>
                        x.PsmId == getcurrentpsmid &&
                        x.DocumentTypeId == 3);

                ViewBag.PsmId = psmid ?? 0;
                ViewBag.PjIR = Projpin;

                List<tbl_AttHistory> atthis = new List<tbl_AttHistory>();

                if (dtaProjID != null)
                {
                    List<ProjHistory> prohis =
                        await _projectsRepository.GetProjectHistorybyID(dtaProjID);

                    tbl_Projects projects =
                        await _projectsRepository.GetProjectByIdAsync(dtaProjID ?? 0);

                    if (prohis != null && prohis.Count > 0)
                    {
                        prohis[0].Attachments = AttPath;
                        prohis[0].ActFileName = actufilename;
                        prohis[0].DocumentDesc = AttDocuDescs;

                        atthis =
                            await _attHistoryRepository.GetAttHistoryByIdAsync(
                                psmid ?? 0);

                        prohis[0].Atthistory = atthis;
                        prohis[0].ProjectDetl.Add(projects);
                    }

                    return View(prohis);
                }

                ViewBag.DataProjId = dataProjId;

                List<ProjHistory> projHistory =
                    await _projectsRepository.GetProjectHistorybyID(Logins.unitid);

                if (dataProjId == null && userid != null)
                {
                    // ADDED: Handle null or empty history without dereferencing it.
                    if (projHistory == null || projHistory.Count == 0)
                    {
                        return View(new List<ProjHistory>());
                    }

                    ViewBag.DataProjId = projHistory
                        .Select(a => a.ProjId)
                        .FirstOrDefault();

                    // ADDED: Return a result when this branch has history.
                    return View(projHistory);
                }
                else if (psmid > 0)
                {
                    int psmId = psmid ?? 0;

                    tbl_ProjStakeHolderMov psmove =
                        await _psmRepository.GetProjStakeHolderMovByIdAsync(psmId);

                    List<ProjHistory> projHist =
                        await _projectsRepository.GetProjectHistorybyID(psmove.ProjId);

                    tbl_Projects projects =
                        await _projectsRepository.GetProjectByIdAsync(psmove.ProjId);

                    // ADDED: Handle a missing project history list.
                    if (projHist == null || projHist.Count == 0)
                    {
                        return View(new List<ProjHistory>());
                    }

                    projHist[0].ProjectDetl.Add(projects);

                    ViewBag.DataProjId = projHist
                        .Select(a => a.ProjId)
                        .FirstOrDefault();

                    projHist[0].Attachments = AttPath;
                    projHist[0].ActFileName = actufilename;
                    projHist[0].DocumentDesc = AttDocuDescs;

                    atthis =
                        await _attHistoryRepository.GetAttHistoryByIdAsync(psmove.PsmId);

                    projHist[0].Atthistory = atthis;

                    return View(projHist);
                }
                else if (dataProjId > 0)
                {
                    List<ProjHistory> projHist =
                        await _projectsRepository.GetProjectHistorybyID(dataProjId);

                    tbl_Projects projects =
                        await _projectsRepository.GetProjectByIdAsync(dataProjId ?? 0);

                    // ADDED: Handle a missing project history list.
                    if (projHist == null || projHist.Count == 0)
                    {
                        return View(new List<ProjHistory>());
                    }

                    projHist[0].ProjectDetl.Add(projects);

                    var stholder =
                        await _psmRepository.GetProjStakeHolderMovByIdAsync(
                            projects.CurrentPslmId);

                    ViewBag.DataProjId = projHist
                        .Select(a => a.ProjId)
                        .FirstOrDefault();

                    return View(projHist);
                }
                else
                {
                    List<ProjHistory> projHist =
                        await _projectsRepository.GetProjectHistorybyID(dataProjId);

                    // ADDED: Handle a missing project history list.
                    if (projHist == null || projHist.Count == 0)
                    {
                        return View(new List<ProjHistory>());
                    }

                    tbl_Projects projects =
                        await _projectsRepository.GetProjectByIdAsync(
                            projHist[0].ProjId);

                    projHist[0].ProjectDetl.Add(projects);

                    ViewBag.DataProjId = projHist
                        .Select(a => a.ProjId)
                        .FirstOrDefault();

                    projHist[0].Attachments = AttPath;
                    projHist[0].ActFileName = actufilename;
                    projHist[0].DocumentDesc = AttDocuDescs;

                    return View(projHist);
                }
            }
            catch (Exception ex)
            {
                swas.BAL.Utility.Error.ExceptionHandle(ex.Message);
                return Redirect("/Home/Error");
            }
        }
        #endregion

        // ═════════════════════════════════════════════════════════════════════════
        // ATTACHMENT DOCUMENT PARTIALS
        // ═════════════════════════════════════════════════════════════════════════

        #region Attachment Document

        public async Task<IActionResult> AttDetails(string id)
        {
            try
            {
                // Validate encrypted payload
                if (string.IsNullOrWhiteSpace(id))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request."
                    });
                }

                // Validate user session
                var Logins = GetSessionLogin();

                if (Logins == null)
                {
                    return Redirect("/Identity/Account/login");
                }

                // Get session encryption key
                var cryptoKey = Logins.CryptoKey;

                if (string.IsNullOrWhiteSpace(cryptoKey))
                {
                    _logger.LogError("CryptoKey is missing for AttDetails.");

                    return StatusCode(500, new
                    {
                        success = false,
                        message = "Something went wrong. Please try again later."
                    });
                }

                int Id;

                try
                {
                    // Decrypt encrypted payload
                    string decrypted = CryptoHelper.SafeDecrypt(
                        id, cryptoKey);

                    if (string.IsNullOrWhiteSpace(decrypted))
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid request data."
                        });
                    }



                    string cleanValue = JsonConvert.DeserializeObject<string>(decrypted);

                    // Convert JSON string into JObject
                    var obj = JObject.Parse(cleanValue);

                    // Extract and validate Id
                    if (!int.TryParse(obj["Id"]?.ToString(), out Id) || Id <= 0)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid identifier."
                        });
                    }


                }
                catch (CryptographicException ex)
                {
                    _logger.LogWarning(
                        ex, "Invalid encrypted payload in AttDetails.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid encrypted data."
                    });
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(
                        ex, "Invalid JSON payload in AttDetails.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // Existing repository functionality
                var atthis = await _attHistoryRepository
                    .GetAttHistoryByIdAsync(Id);

                return PartialView("_attachmetsview", atthis);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unhandled exception in ProjectsController.AttDetails.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Something went wrong. Please try again later."
                });
            }
        }

        public async Task<IActionResult> AttDetailsRead(int Id)
        {
            var Logins = GetSessionLogin();
            if (Logins == null) return Redirect("/Identity/Account/login");

            var atthis = await _attHistoryRepository.GetAttHistoryByIdAsync(Id);
            return PartialView("_attachmetsread", atthis);
        }

        #endregion

        // ═════════════════════════════════════════════════════════════════════════
        // WATERMARKED PDF DOWNLOAD
        // ═════════════════════════════════════════════════════════════════════════

        #region Watermark PDF for attachment

        // NOTE: filepathpdf is only used by OnTimer. Kept as instance field per original design.
        private string filepathpdf = "";

        public IActionResult WatermarkWithPdf(string id)
        {
            var Logins = GetSessionLogin();
            if (Logins == null) return Redirect("/Identity/Account/login");

            try
            {
                var ip = _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress?.ToString() ?? "unknown";
                var filePath = Path.Combine(_environment.WebRootPath, "Uploads", id);

                if (!System.IO.File.Exists(filePath))
                    return Content("PDF IS NOT IN FOLDER");

                var pdfBytes = generate2(filePath, ip);
                if (pdfBytes == null)
                    return Content("Error generating watermarked PDF.");

                var randomName = $"{new Random().Next(1, 1000)}.pdf";
                Response.Headers["Content-Disposition"] = $"inline; filename={randomName}";
                return File(pdfBytes, "application/pdf");
            }
            catch (Exception ex)
            {
                Error.ExceptionHandle(ex.Message);
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "WatermarkWithPdf");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while Watermark With Pdf in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(0);
            }
        }

        public void OnTimer(Object source, ElapsedEventArgs e)
        {
            try
            {
                var filePath1 = Path.Combine(
                    _environment.ContentRootPath, "wwwroot", "DownloadFile", filepathpdf + ".pdf");

                if (System.IO.File.Exists(filePath1))
                    System.IO.File.Delete(filePath1);
            }
            catch
            {
                // Timer cleanup — swallow to avoid crashing the timer thread
            }
        }

        #endregion

        // ═════════════════════════════════════════════════════════════════════════
        // IS-UN-READ INBOX / COMMENT
        // ═════════════════════════════════════════════════════════════════════════

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> IsUnReadInbox(int PsmId)
        {
            try
            {
                if (PsmId <= 0)
                    ModelState.AddModelError(nameof(PsmId), "Invalid PsmId.");

                if (!ModelState.IsValid)
                {
                    return Json(new
                    {
                        type = 400,
                        message = "Invalid request data.",
                        errors = ModelState
                            .Where(x => x.Value.Errors.Count > 0)
                            .ToDictionary(
                                x => x.Key,
                                x => x.Value.Errors.Select(e => e.ErrorMessage).ToList())
                    });
                }

                var Logins = GetSessionLogin();
                if (Logins == null)
                    return Json(new { type = 401, message = "Session expired. Please login again." });

                try
                {
                    var psmove = await _projectsRepository.GettXNByPsmIdAsync(PsmId);
                    if (psmove == null)
                        return Json(new { type = 404, message = "Inbox record not found." });

                    psmove.IsRead = false;
                    await _projectsRepository.UpdateTxnAsync(psmove);
                    return Json(PsmId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred in ProjectsController IsUnReadInbox.");
                    return StatusCode(500, new { success = false, message = "An unexpected error occurred. Please try again later." });
                }
            }
            catch (Exception ex)
            {
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "IsUnReadInbox");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while on IsUnReadInbox in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(-1);
            }
        }

        [HttpPost]
        public async Task<IActionResult> IsUnReadComment(int Projid, int PsmId)
        {
            var Logins = GetSessionLogin();
            if (Logins == null) return Redirect("/Identity/Account/login");

            try
            {
                var inboxComments = await _projectsRepository.GetCommentByExcludingPsmId(Projid, Logins.unitid);
                foreach (var comment in inboxComments)
                {
                    comment.IsRead = false;
                    await _projectsRepository.UpdateTxnAsync(comment);
                }
                return Json(Projid);
            }
            catch (Exception ex)
            {
                Error.ExceptionHandle(ex.Message);
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "IsUnReadComment");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while on IsUnReadComment in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(0);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // NOTIFICATION COUNTS
        // ═════════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<JsonResult> GetProjectCommentCount()
        {
            try
            {
                int count = await _projectsRepository.GetNotificationCommentCount();
                return new JsonResult(count);
            }
            catch (Exception ex)
            {
                var errorId = HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N");
                _logger.LogError(ex, "Unhandled exception. ErrorId={ErrorId}", errorId);
                return new JsonResult(new { message = "Something went wrong. Please contact the administrator.", errorId })
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
        }

        [HttpGet]
        public async Task<JsonResult> GetProjectInboxCount()
        {
            try
            {
                int count = await _commentRepository.GetNotificationInboxCount();
                return new JsonResult(count);
            }
            catch (Exception ex)
            {
                var errorId = HttpContext?.TraceIdentifier ?? Guid.NewGuid().ToString("N");
                _logger.LogError(ex, "Unhandled exception. ErrorId={ErrorId}", errorId);
                return new JsonResult(new { message = "Something went wrong. Please contact the administrator.", errorId })
                {
                    StatusCode = StatusCodes.Status500InternalServerError
                };
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // PROJECT MOVEMENT (ADMIN VIEW)
        // ═════════════════════════════════════════════════════════════════════════

        [HttpGet]
        [AuthorizePermission("EditProjectMovement")]
        public async Task<IActionResult> ProjectMovement(string? ProjName) => View();

        public async Task<IActionResult> GetProjectMov(int Id)
        {
            try
            {
                var ret = await _projStakeHolderMovRepository.ProjectMovement(Id);
                return Json(ret);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetProjectMov for Id {Id}", Id);
                return Json(-1);
            }
        }

        public async Task<IActionResult> ProjectMovementUpdate(tbl_ProjStakeHolderMov psmove)
        {
            var Logins = GetSessionLogin();

            var data = await _projectsRepository.GettXNByPsmIdAsync(psmove.PsmId);
            var Entry = new tbl_ProjStakeHolderMov
            {
                ProjId = data.ProjId,
                StatusActionsMappingId = data.StatusActionsMappingId,
                Remarks = data.Remarks,
                ToUnitId = data.ToUnitId,
                EditDeleteBy = data.EditDeleteBy,
                TimeStamp = data.TimeStamp
                
            };
            
            data.ProjId = psmove.ProjId;
            data.StatusActionsMappingId = psmove.StatusActionsMappingId;
            data.Remarks = psmove.Remarks;
            data.ToUnitId = psmove.ToUnitId;
            data.UpdatedByUserId = Logins?.UserIntId;
            data.DateTimeOfUpdate = psmove.TimeStamp;
            data.IsActive = true;
            data.EditDeleteDate = psmove.TimeStamp;
            data.EditDeleteBy = Logins?.UserIntId;
            data.TimeStamp = psmove.TimeStamp;
           
            var Ret = await _psmRepository.UpdateWithReturn(data);
            if (Ret == null) return Json(nmum.NotSave);
            await CreateAuditLogAsync(psmove, Entry);
            var nextPsmMove = await _projectsRepository.GetNextPsmMoveAsync(psmove.ProjId, psmove.PsmId);

            if (nextPsmMove != null)
            {
                var unitDetail = await _unitRepository.GetUnitDtl(psmove.ToUnitId);
                if (unitDetail != null)
                {
                    var userdet = await _userManager.FindByNameAsync(unitDetail.UnitName);
                    if (userdet != null)
                    {
                        var rankName = _dbContext.mRank.FirstOrDefault(x => x.Id == userdet.Rank);
                        if (rankName != null)
                            nextPsmMove.UserDetails = $"{rankName.RankName} {userdet.Offr_Name?.Trim()} / {userdet.UserName?.Trim()}";
                    }
                }

                nextPsmMove.FromUnitId = psmove.ToUnitId;
                await _psmRepository.UpdateWithReturn(nextPsmMove);
            }

            return Json(Ret);
        }

        public async Task CreateAuditLogAsync(tbl_ProjStakeHolderMov entity, tbl_ProjStakeHolderMov entry)
        {
            var login = GetSessionLogin();

            var oldData = new Dictionary<string, object?>();
            var newData = new Dictionary<string, object?>();

            if (entry.StatusActionsMappingId != entity.StatusActionsMappingId)
            {
                oldData["StatusActionsMappingId"] = entry.StatusActionsMappingId;
                newData["StatusActionsMappingId"] = entity.StatusActionsMappingId;

              
            }
            string oldRemarks = CleanText(entry.Remarks);
            string newRemarks = CleanText(entity.Remarks);
            if (oldRemarks != newRemarks)
            {
                oldData["Remarks"] = oldRemarks;
                newData["Remarks"] = newRemarks;
            }
            if (entry.TimeStamp != entity.TimeStamp)
            {
                oldData["TimeStamp"] = entry.TimeStamp?.ToString("yyyy-MM-dd HH:mm:ss.fffffff");
                newData["TimeStamp"] = entity.TimeStamp?.ToString("yyyy-MM-dd HH:mm:ss.fffffff");
            }

            if (entry.ToUnitId != entity.ToUnitId)
            {
                oldData["ToUnitId"] = entry.ToUnitId;
                newData["ToUnitId"] = entity.ToUnitId;
            }

            if (!oldData.Any())
                return;
            _dbContext.AuditLog.Add(new AuditLog
            {
                ProjId = entity.ProjId,
                OldData = System.Text.Json.JsonSerializer.Serialize(oldData),
                NewData = System.Text.Json.JsonSerializer.Serialize(newData),
                ChangedBy = login.UserName,
                ChangedAt = DateTime.UtcNow
            });

            await _dbContext.SaveChangesAsync();
        }
        string CleanText(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            return Regex.Replace(input, @"\s+", " ").Trim();
        }
        // ═════════════════════════════════════════════════════════════════════════
        // SEARCH
        // ═════════════════════════════════════════════════════════════════════════

        public async Task<IActionResult> GetALLByProjectName(string? ProjName)
        {
            var ProjectName = await _projectsRepository.GetALLByProjectName(ProjName);
            return Json(ProjectName);
        }

        // ═════════════════════════════════════════════════════════════════════════
        // PROCESS NOTIFICATION
        // ═════════════════════════════════════════════════════════════════════════

        public async Task<IActionResult> ProcessNotification(int ProjId, int unitid, DateTime FwdDateForComment)
        {
            try
            {
                var Logins = GetSessionLogin();
                if (Logins == null) return Redirect("/Identity/Account/login");

                if (ProjId <= 0) return Json(0);

                var project = await _projectsRepository.GetProjectByIdAsync(ProjId);
                unitid = project.StakeHolderId;

                int[] unitids = unitid == 1
                    ? new[] { 4, 3, 5, 1 }
                    : new[] { 4, 3, 5, 1, unitid };

                foreach (var toUnit in unitids)
                {
                    await _psmRepository.AddNotificationCommentAsync(new Notification
                    {
                        ProjId = ProjId,
                        NotificationFrom = Logins.unitid ?? 0,
                        NotificationTo = toUnit,
                        IsRead = false,
                        ReadDateTime = FwdDateForComment,
                        NotificationType = 1
                    });
                }

                return Json(1);
            }
            catch (Exception ex)
            {
                var eventId = new EventId(DateTime.UtcNow.Ticks.GetHashCode(), "ProcessNotification");
                _logger.Log(LogLevel.Error, eventId,
                    "An error occurred while on Process Notification in ProjectsController.",
                    ex, (s, e) => $"{s} - {e?.Message}");
                return Json(-1);
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // IS-READ COMMENT
        // ═════════════════════════════════════════════════════════════════════════


        [HttpPost]
        public async Task<IActionResult> IsReadComment(string encrypted_payload)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(encrypted_payload))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request."
                    });
                }

                var logins = GetSessionLogin();

                if (logins == null)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Session expired. Please login again."
                    });
                }

                var cryptoKey = logins.CryptoKey;

                if (string.IsNullOrWhiteSpace(cryptoKey))
                {
                    _logger.LogError("CryptoKey is missing for IsReadComment.");

                    return StatusCode(500, new
                    {
                        success = false,
                        message = "Something went wrong. Please try again later."
                    });
                }

                int psmId;

                try
                {
                    string decrypted = CryptoHelper.SafeDecrypt(
                        encrypted_payload, cryptoKey);

                    if (string.IsNullOrWhiteSpace(decrypted))
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid request data."
                        });
                    }

                    var obj = JsonConvert.DeserializeObject<JObject>(
                        decrypted.Trim('"'));

                    if (obj == null ||
                        !int.TryParse(
                            obj["PsmId"]?.ToString(),
                            out psmId) ||
                        psmId <= 0)
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid identifier."
                        });
                    }
                }
                catch (CryptographicException ex)
                {
                    _logger.LogWarning(
                        ex, "Invalid encrypted payload in IsReadComment.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid encrypted data."
                    });
                }
                catch (JsonException ex)
                {
                    _logger.LogWarning(
                        ex, "Invalid JSON payload in IsReadComment.");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                await _dbContext.ProjStakeHolderMov
                    .Where(x => x.PsmId == psmId && !x.IsRead)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.IsRead, true));

                int unreadComments = await _dbContext.ProjStakeHolderMov
                    .CountAsync(x =>
                        x.ToUnitId == logins.unitid &&
                        x.IsRead == false &&
                        x.IsComment == true);

                return Ok(unreadComments);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unhandled exception in ProjectsController.IsReadComment.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Something went wrong. Please try again later."
                });
            }
        }


        // ═════════════════════════════════════════════════════════════════════════
        // SESSION / CALENDAR
        // ═════════════════════════════════════════════════════════════════════════

        [HttpPost]
        public IActionResult SetCalendarModeInSession(int mode)
        {
            HttpContext.Session.SetInt32("CalendarMode", mode);
            return Json(new { success = true, message = "Calendar mode saved in session." });
        }

        // ═════════════════════════════════════════════════════════════════════════
        // DATE APPROVAL / LEGACY HISTORY
        // ═════════════════════════════════════════════════════════════════════════

        [HttpPost("Projects/LogDateApprovalWithRemarks")]
        [ValidateAntiForgeryToken]

       
        public async Task<IActionResult> LogDateApproval(
  [FromForm]  string encrypted_payload)
        {
            // EXISTING: Get session user
            var user = GetSessionLogin();

            // EXISTING: Validate session
            if (user == null)
            {
                ModelState.AddModelError(
                    "User", "Session expired. Please login again.");
            }

            // NEW: Validate encrypted payload
            if (string.IsNullOrWhiteSpace(encrypted_payload))
            {
                ModelState.AddModelError(
                    nameof(encrypted_payload), "Invalid request data.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid input.",

                    errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .ToDictionary(
                            x => x.Key,
                            x => x.Value.Errors
                                .Select(e => e.ErrorMessage)
                                .ToList())
                });
            }

            // NEW: Get session encryption key
            var cryptoKey = user!.CryptoKey;

            // NEW: Validate encryption key
            if (string.IsNullOrWhiteSpace(cryptoKey))
            {
                _logger.LogError(
                    "LogDateApproval: CryptoKey is missing.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to process the request."
                });
            }

            // NEW: Variables for decrypted data
            int ProjId;
            bool UserReq;
            int actiontype;
            string remarks;

            try
            {
                // NEW: Validate encrypted format
                if (!CryptoHelper.IsCryptoJs(encrypted_payload))
                {
                    throw new CryptographicException(
                        "Invalid request data.");
                }

                // NEW: Decrypt complete payload
                string decrypted = CryptoHelper.SafeDecrypt(
                    encrypted_payload,
                    cryptoKey);

                // NEW: Validate decrypted data
                if (string.IsNullOrWhiteSpace(decrypted))
                {
                    throw new CryptographicException(
                        "Invalid request data.");
                }

                // NEW: Parse decrypted JSON
                JToken jsonToken = JToken.Parse(decrypted);

                // NEW: Handle double-serialized JSON
                if (jsonToken.Type == JTokenType.String)
                {
                    jsonToken = JToken.Parse(
                        jsonToken.Value<string>() ?? string.Empty);
                }

                // NEW: Validate JSON object
                if (jsonToken is not JObject data)
                {
                    throw new Newtonsoft.Json.JsonException(
                        "Invalid request data.");
                }

                // NEW: Extract Project ID
                if (!int.TryParse(
                        data["ProjId"]?.ToString(),
                        out ProjId))
                {
                    ModelState.AddModelError(
                        nameof(ProjId), "Invalid Project Id.");
                }

                // NEW: Extract UserReq boolean
                if (!bool.TryParse(
                        data["UserReq"]?.ToString(),
                        out UserReq))
                {
                    ModelState.AddModelError(
                        nameof(UserReq), "Invalid user request.");
                }

                // NEW: Extract action type
                if (!int.TryParse(
                        data["actiontype"]?.ToString(),
                        out actiontype))
                {
                    ModelState.AddModelError(
                        nameof(actiontype), "Invalid action type.");
                }

                // NEW: Extract and validate remarks data type
                var remarksToken = data["remarks"];

                if (remarksToken != null &&
                    remarksToken.Type != JTokenType.String &&
                    remarksToken.Type != JTokenType.Null)
                {
                    throw new Newtonsoft.Json.JsonException(
                        "Invalid remarks format.");
                }

                remarks = remarksToken?.Value<string>() ??
                          string.Empty;
            }
            catch (CryptographicException)
            {
                _logger.LogWarning(
                    "LogDateApproval: Invalid encrypted request.");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request data."
                });
            }
            catch (Newtonsoft.Json.JsonException)
            {
                _logger.LogWarning(
                    "LogDateApproval: Invalid decrypted JSON.");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request data."
                });
            }
            catch (FormatException)
            {
                _logger.LogWarning(
                    "LogDateApproval: Invalid encrypted format.");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request data."
                });
            }

            // =========================================================
            // EXISTING MODEL VALIDATION
            // =========================================================

            if (ProjId <= 0)
            {
                ModelState.AddModelError(
                    nameof(ProjId), "Invalid Project Id.");
            }

            if (actiontype <= 0)
            {
                ModelState.AddModelError(
                    nameof(actiontype), "Invalid action type.");
            }

            if (string.IsNullOrWhiteSpace(remarks))
            {
                ModelState.AddModelError(
                    nameof(remarks), "Remarks is required.");
            }
            else
            {
                // NEW: Apply existing JavaScript validation
                // on server side as well.

                if (remarks.Length < 10)
                {
                    ModelState.AddModelError(
                        nameof(remarks),
                        "Remarks Must be Atleast 10 characters.");
                }

                if (remarks.Length > 200)
                {
                    ModelState.AddModelError(
                        nameof(remarks),
                        "Remarks Must not exceed 200 characters.");
                }
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,

                    message = "Invalid input.",

                    errors = ModelState
                        .Where(x => x.Value.Errors.Count > 0)
                        .ToDictionary(
                            x => x.Key,
                            x => x.Value.Errors
                                .Select(e => e.ErrorMessage)
                                .ToList())
                });
            }

            // =========================================================
            // EXISTING BUSINESS LOGIC - UNCHANGED
            // =========================================================

            try
            {
                // EXISTING: Add date approval record
                _dbContext.DateApproval.Add(new DateApproval
                {
                    ProjId = ProjId,

                    UnitId = user!.unitid,

                    Request_Date = DateTime.Now,

                    UserRequest = UserReq,

                    DDGIT_approval = false,

                    DDGIT_Approval_dat = null,

                    User = Helper1.LoginDetails(user),

                    IsRead = false,

                    RequestType = 1
                });

                await _dbContext.SaveChangesAsync();

                // EXISTING: Add legacy project history
                await _legacyHistoryRepository.AddHistoryAsync(
                    new LegacyHistory
                    {
                        ProjectId = ProjId,

                        UnitId = user.unitid,

                        FromUnit = user.unitid,

                        ActionBy = $"{user.Rank} {user.Offr_Name}",

                        ActionType = (ActionTypeEnum)actiontype,

                        Remarks = remarks,

                        ActionDate = DateTime.Now,

                        Userdetails = Helper1.LoginDetails(user)
                    });

                // EXISTING: Success response
                return Json(new
                {
                    success = true,

                    message = "Request has been forward to admin for legacy project ingestion."
                });
            }
            catch (DbUpdateException ex)
            {
                // Get actual database error
                string errorMessage =
                    ex.InnerException?.Message ?? ex.Message;

                // Place breakpoint here
                _logger.LogError(ex,
                    "Database error: {Error}", errorMessage);

                return StatusCode(500, new
                {
                    success = false,
                    message = "Unable to save date approval."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error logging date approval.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Error logging date approval."
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> ApproveDateRequest(int id, int actiontype, string remarks)
        {
            var user = GetSessionLogin();

            try
            {
                var entry = await _dbContext.DateApproval.FindAsync(id);
                if (entry == null)
                    return Json(new { success = false, message = "Record not found." });

                entry.DDGIT_approval = !(entry.DDGIT_approval ?? false);

                if (actiontype == (int)ProjectActionEnum.Closed)
                {
                    entry.DDGIT_approval = false;
                    entry.UserRequest = false;
                }

                entry.DDGIT_Approval_dat = DateTime.Now;
                await _dbContext.SaveChangesAsync();

                await _legacyHistoryRepository.AddHistoryAsync(new LegacyHistory
                {
                    ProjectId = entry.ProjId ?? 0,
                    UnitId = user?.unitid,
                    FromUnit = user?.unitid,
                    ActionBy = $"{user?.Rank ?? ""} {user?.Offr_Name ?? ""}",
                    ActionType = (ActionTypeEnum)actiontype,
                    Remarks = remarks,
                    ActionDate = DateTime.Now,
                    Userdetails = Helper1.LoginDetails(user)
                });

                string message = entry.DDGIT_approval == true
                    ? "Request approved successfully."
                    : "Request Rejected.";

                return Json(new { success = true, message, currentStatus = entry.DDGIT_approval });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ApproveDateRequest for id {Id}", id);
                return Json(new { success = false, message = "An error occurred while updating." });
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // RE-VETTED PROJECT QUERIES
        // ═════════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> GetRevettedProjects([FromQuery] string searchQuery)
        {
            var query = from p in _dbContext.Projects
                        join stkmov in _dbContext.ProjStakeHolderMov on p.ProjId equals stkmov.ProjId
                        join tsam in _dbContext.TrnStatusActionsMapping on stkmov.StatusActionsMappingId equals tsam.StatusActionsMappingId
                        join ms in _dbContext.mStatus on tsam.StatusId equals ms.StatusId
                        join ma in _dbContext.mActions on tsam.ActionsId equals ma.ActionsId
                        where tsam.StatusActionsMappingId == (int)StatusActionsMappingEnum.WhitelistingCompletedDDGIT_ApprovedOrCompleted
                        select new
                        {
                            p.ProjId,
                            p.ProjName,
                            StatusName = ms.Status,
                            ActionName = ma.Actions
                        };

            if (!string.IsNullOrEmpty(searchQuery))
                query = query.Where(x => x.ProjName.Contains(searchQuery));

            var result = await query.ToListAsync();
            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetProjectDetails([FromQuery] int projId)
        {
            var project = await _dbContext.Projects
                .Where(p => p.ProjId == projId)
                .FirstOrDefaultAsync();

            if (project == null) return NotFound();
            return Ok(project);
        }

        public async Task<string> GetReVettedProjectName(tbl_Projects project)
        {
            string originalName = project.ProjName.Trim();
            string baseName = originalName;
            int currentCount = 0;

            // Support both old "Re-Vetted" and new "Re-WhiteListing"
            var reWhiteListingPattern = new System.Text.RegularExpressions.Regex(
                @"(.*)\sRe-(?:Vetted|WhiteListing)\s(\d+)$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            var match = reWhiteListingPattern.Match(originalName);
            if (match.Success)
            {
                baseName = match.Groups[1].Value.Trim();
                currentCount = int.Parse(match.Groups[2].Value);
            }

            // Count existing projects with either old or new naming
            var count = await _dbContext.Projects
                .Where(i => i.ProjName.Trim().ToUpper().StartsWith(baseName.ToUpper())
                         && (i.ProjName.Contains("Re-Vetted") || i.ProjName.Contains("Re-WhiteListing")))
                .CountAsync();

            int newCount = Math.Max(count, currentCount) + 1;

            // Always return with new naming
            return $"{baseName} Re-WhiteListing {newCount}";
        }

        // ═════════════════════════════════════════════════════════════════════════
        // LEGACY HISTORY
        // ═════════════════════════════════════════════════════════════════════════

        [HttpPost]
        public async Task<IActionResult> GetProjectLegacyHistory(int ProjectId)
        {
            if (ProjectId <= 0)
                return BadRequest(new { success = false, message = "Invalid project ID." });

            var history = await _legacyHistoryRepository.GetHistoryByProjectIdAsync(ProjectId);

            if (history == null || !history.Any())
                return Json(new { success = false, message = "No legacy history found." });

            return Json(history);
        }

        // ═════════════════════════════════════════════════════════════════════════
        // TYPEAHEAD SEARCH
        // ═════════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> GetProjectByKeyup(string searchQuery)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(searchQuery))
                    return Ok(new List<object>());

                searchQuery = searchQuery.Trim();

                if (searchQuery.Length < 2)
                    return Ok(new List<object>());

                if (searchQuery.Length > 100)
                    return BadRequest(new { success = false, message = "Search text is too long." });

                var result = await _dbContext.Projects
                    .AsNoTracking()
                    .Where(x => x.ProjName != null && x.ProjName.Contains(searchQuery))
                    .Select(x => new { x.ProjId, x.ProjName })
                    .Take(20)
                    .ToListAsync();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred in GetProjectByKeyup.");
                return StatusCode(500, new { success = false, message = "Something went wrong." });
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // REMAINDER
        // ═════════════════════════════════════════════════════════════════════════
        [HttpPost]
        public async Task<IActionResult> SendRemainder(string ProjId, string Remarks)
        {
            // =====================================================
            // 1. SESSION VALIDATION
            // =====================================================

            var Logins = GetSessionLogin();

            if (Logins == null)
                return Json(0);

            // =====================================================
            // 2. REQUEST VALIDATION
            // =====================================================

            if (string.IsNullOrWhiteSpace(ProjId))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Project Id is required."
                });
            }

            if (string.IsNullOrWhiteSpace(Remarks))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Remarks are required."
                });
            }

            var cryptoKey = Logins.CryptoKey;

            if (string.IsNullOrWhiteSpace(cryptoKey))
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Invalid encryption key."
                });
            }

            // =====================================================
            // 3. DECRYPT REMARKS
            // =====================================================

            try
            {
                Remarks = CryptoHelper.SafeDecrypt(Remarks, cryptoKey)
                    ?.Trim('"')
                    .Trim();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Error decrypting Remarks in SendRemainder");

                return StatusCode(500, new
                {
                    success = false,
                    message = "Error SendRemainder request."
                });
            }

            // =====================================================
            // 4. VALIDATE DECRYPTED REMARKS
            // =====================================================

            if (string.IsNullOrWhiteSpace(Remarks))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Remarks are required."
                });
            }

            if (Remarks.Length < 10)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Remarks must be at least 10 characters."
                });
            }

            if (Remarks.Length > 500)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Remarks must not exceed 500 characters."
                });
            }

            // =====================================================
            // 5. DECRYPT AND VALIDATE PROJECT ID
            // =====================================================

            int dataProjId;

            try
            {
                string decryptedValue = _dataProtector.Unprotect(ProjId);

                if (!int.TryParse(decryptedValue, out dataProjId) ||
                    dataProjId <= 0)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid Project Id."
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex, "Invalid Project Id in SendRemainder");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid Project Id."
                });
            }

            // =====================================================
            // 6. GET LATEST PROJECT MOVEMENT
            // =====================================================

            var latestpsmid = _projStakeHolderMovRepository
                .GetLastRecProjectMov(dataProjId);

            var latestpsmiddata = _dbContext.ProjStakeHolderMov
                .Find(latestpsmid);

            if (latestpsmiddata == null)
                return Json(0);

            // =====================================================
            // 7. EXISTING READ STATUS UPDATE
            // =====================================================

            latestpsmiddata.IsRead = false;

            _dbContext.ProjStakeHolderMov.Update(latestpsmiddata);

            // =====================================================
            // 8. EXISTING REMINDER DETAILS
            // =====================================================

            int fromUnitId = Logins.unitid ?? 0;

            int toUnitId = latestpsmiddata.ToUnitId;

            string userDetails = Helper1.LoginDetails(Logins);

            // =====================================================
            // 9. EXISTING SAVE REMINDER LOGIC
            // =====================================================

            int result = await _Remainder.AddRemainder(
                dataProjId,
                latestpsmid,
                fromUnitId,
                toUnitId,
                Remarks,
                userDetails);

            return Json(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetProjectRemainderHistory(
      string encrypted_payload)
        {
            try
            {
                // NEW: Validate session
                var loginUser = GetSessionLogin();

                if (loginUser == null)
                    return Unauthorized();

                // NEW: Validate encrypted payload
                if (!CryptoHelper.IsCryptoJs(encrypted_payload) ||
                    string.IsNullOrWhiteSpace(loginUser.CryptoKey))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // NEW: Decrypt complete payload
                var data = JObject.Parse(
                    CryptoHelper.SafeDecrypt(
                        encrypted_payload, loginUser.CryptoKey));

                string ProjectId = data["ProjectId"]?.ToString();

                if (string.IsNullOrWhiteSpace(ProjectId) ||
                    !bool.TryParse(data["Encrypted"]?.ToString(), out bool Encrypted))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // EXISTING BUSINESS LOGIC
                int dataProjId = 0;

                if (Encrypted == true)
                {
                    dataProjId = int.Parse(
                        _dataProtector.Unprotect(ProjectId));
                }
                else
                {
                    dataProjId = int.Parse(ProjectId);
                }

                _logger.LogInformation(
                    "Fetching remainder history for ProjectId: {ProjectId}",
                    dataProjId);

                if (dataProjId <= 0)
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid project ID."
                    });

                var history = await _Remainder
                    .ProjectRemainderMovHistory(dataProjId);

                if (history == null || !history.Any())
                    return Json(new
                    {
                        success = false,
                        message = "No legacy history found."
                    });

                return Json(new
                {
                    success = true,
                    data = history
                });
            }
            catch (Exception ex) when (
                ex is CryptographicException ||
                ex is Newtonsoft.Json.JsonException ||
                ex is FormatException ||
                ex is OverflowException)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request data."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Error fetching project remainder history.");

                return RedirectToAction("Home", "Error");
            }
        }

        [HttpGet]
        public async Task<IActionResult> UpdateRemaRead(int ProjectId)
        {
            try
            {
                await _Remainder.UpdateReaminderRead(ProjectId, 0);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in UpdateRemaRead for ProjectId {ProjectId}", ProjectId);
                return StatusCode(500, new { success = false, message = "An error occurred while Update project remainder history." });
            }
        }

        public async Task<IActionResult> FindProjectForComment(string searchQuery)
        {
            try
            {
                var user = GetSessionLogin();
                var projects = await _projComments.FindForComment(user?.unitid, searchQuery);
                return Json(projects);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in FindProjectForComment");
                return StatusCode(500, new { success = false, message = "An error occurred while Find Project For Comment." });
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // UTILITY ENDPOINTS
        // ═════════════════════════════════════════════════════════════════════════

        [HttpGet]
        public IActionResult GetDate()
        {
            var nowIst = DateTime.Now;
            var dateYmd = nowIst.ToString("yyyy-MM-dd");
            var dateTimeLocal = nowIst.ToString("yyyy-MM-ddTHH:mm:ss");
            var analy = nowIst.TimeOfDay.ToString();
            return Json(new { dateYmd, dateTimeLocal, analy });
        }

        [HttpGet]
        public async Task<IActionResult> GetStkCommentBystkId(int PsmId)
        {
            var psmove = await _stkCommentRepository.GetCommentByPsmid(PsmId);
            return Json(psmove);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStkcomments(int stkcommentid,string comments, int ddlstatus,DateTime? CommentDateFwd)
        {
            if (stkcommentid <= 0)
                return BadRequest("Invalid Comment ID");

            var commentEntity = await _dbContext.StkComment
                .FirstOrDefaultAsync(c => c.StkCommentId == stkcommentid);

            if (commentEntity == null)
                return NotFound("Comment not found");

            commentEntity.Comments = comments;
            commentEntity.StkStatusId = ddlstatus;

            if (CommentDateFwd.HasValue)
                commentEntity.DateTimeOfUpdate = CommentDateFwd.Value;

            await _dbContext.SaveChangesAsync();
            return Json(1);
        }

        // ═════════════════════════════════════════════════════════════════════════
        // CHECK PREVIOUS APPROVALS
        // ═════════════════════════════════════════════════════════════════════════

        [HttpPost]
        public IActionResult CheckPreviousApprovals(string encryptdata)
        {
            if (string.IsNullOrWhiteSpace(encryptdata))
            {
                _logger.LogWarning("CheckPreviousApprovals called with empty encryptdata");
                return BadRequest(new { success = false, message = "Invalid request." });
            }

            int projid = 0, statusId = 0, actionsId = 0;

            var Logins = GetSessionLogin();
            if (Logins == null)
                return Unauthorized(new { success = false, message = "Session expired." });

            var cryptoKey = Logins.CryptoKey;

            try
            {
                string decryptedJson = CryptoHelper.SafeDecrypt(encryptdata, cryptoKey);
                if (string.IsNullOrWhiteSpace(decryptedJson))
                {
                    _logger.LogWarning("Decryption returned empty result in CheckPreviousApprovals");
                    return BadRequest(new { success = false, message = "Invalid request data." });
                }

                var obj = JsonConvert.DeserializeObject<dynamic>(decryptedJson.Trim('"'));
                if (obj == null
                    || !int.TryParse((string?)obj.ProjId, out projid)
                    || !int.TryParse((string?)obj.StatusId, out statusId)
                    || !int.TryParse((string?)obj.Actionsid, out actionsId))
                {
                    _logger.LogWarning("Invalid decrypted values in CheckPreviousApprovals: {Value}", decryptedJson);
                    return BadRequest(new { success = false, message = "Invalid identifier." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error decrypting encryptdata in CheckPreviousApprovals");
                return StatusCode(500, new { success = false, message = "Error processing request." });
            }

            try
            {
                var notapproved = _projStakeHolderMovRepository
                    .CheckPreviousApprovals(statusId, projid, actionsId);
                return Json(new { message = notapproved });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in CheckPreviousApprovals repository call");
                return StatusCode(500, new { success = false, message = "Error processing request." });
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // PARKED PROJECTS
        // ═════════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> GetActParkedProject()
        {
            try
            {
                var list = await _projectsRepository.GetActParkedItemsAsync();
                return Json(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in GetActParkedProject");
                return StatusCode(500, new { success = false, message = "An error occurred." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ParkedProject(string psmid)
        {
            if (string.IsNullOrWhiteSpace(psmid))
            {
                _logger.LogWarning("ParkedProject called with empty psmid");
                return BadRequest(new { success = false, message = "Invalid request." });
            }

            var Logins = GetSessionLogin();
            if (Logins == null)
                return Unauthorized(new { success = false, message = "Session expired." });

            var cryptoKey = Logins.CryptoKey;
            int parsedPsmId;

            try
            {
                string decrypted = CryptoHelper.SafeDecrypt(psmid, cryptoKey);
                if (string.IsNullOrWhiteSpace(decrypted))
                {
                    _logger.LogWarning("Decryption returned empty result in ParkedProject");
                    return BadRequest(new { success = false, message = "Invalid request data." });
                }

                decrypted = decrypted.Trim('"');
                if (!int.TryParse(decrypted, out parsedPsmId))
                {
                    _logger.LogWarning("Invalid decrypted psmid: {Value}", decrypted);
                    return BadRequest(new { success = false, message = "Invalid identifier." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error decrypting psmid in ParkedProject");
                return StatusCode(500, new { success = false, message = "Error processing request." });
            }

            try
            {
                var project = await _dbContext.ProjStakeHolderMov
                    .FirstOrDefaultAsync(x => x.PsmId == parsedPsmId);

                if (project == null)
                {
                    _logger.LogInformation("Project not found for PsmId: {PsmId}", parsedPsmId);
                    return NotFound(new { success = false, message = "Project not found." });
                }

                project.IsParked = !project.IsParked;
                _dbContext.ProjStakeHolderMov.Update(project);
                await _dbContext.SaveChangesAsync();

                string message = project.IsParked
                    ? "Project successfully parked"
                    : "Project successfully unparked";

                return Ok(new { success = true, message });
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError(dbEx, "Database error while updating project {PsmId}", parsedPsmId);
                return StatusCode(500, new { success = false, message = "Database error occurred. Please try again." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error in ParkedProject for PsmId {PsmId}", parsedPsmId);
                return StatusCode(500, new { success = false, message = "Something went wrong. Please contact support." });
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // DOCUMENT TYPES
        // ═════════════════════════════════════════════════════════════════════════ 

        [HttpGet]
        public async Task<IActionResult> GetDocumentTypes()
        {
            var docs = await _dbContext.DocumentTypes
                .Where(x => x.IsActive)
                .OrderBy(x => x.Id)
                .Select(x => new { id = x.Id, name = x.Name, isRequired = x.IsRequired })
                .ToListAsync();

            return Json(docs);
        }
        [HttpGet]
        public async Task<IActionResult> GetUploadedDocument(
        string projid, string DocumentTypeId)
        {
            try
            {
                // Get logged-in user from session
                Login Logins = SessionHelper.GetObjectFromJson<Login>(
                    _httpContextAccessor.HttpContext.Session, "User");

                if (Logins == null)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Session expired. Please login again."
                    });
                }

                var cryptoKey = Logins.CryptoKey;

                // Validate encrypted arguments
                if (string.IsNullOrWhiteSpace(projid) ||
                    string.IsNullOrWhiteSpace(DocumentTypeId))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // Decrypt both arguments
                var decryptedProjId = CryptoHelper.SafeDecrypt(
                    projid, cryptoKey);

                var decryptedDocumentTypeId = CryptoHelper.SafeDecrypt(
                    DocumentTypeId, cryptoKey);

                // Validate decrypted arguments
                if (string.IsNullOrWhiteSpace(decryptedProjId) ||
                    string.IsNullOrWhiteSpace(decryptedDocumentTypeId))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid decrypted data."
                    });
                }

                // ADDED: Convert decrypted Project ID from string to int
                int projectId = 0;

                if (!int.TryParse(decryptedProjId, out projectId) ||
                    projectId <= 0)
                {
                    _logger.LogWarning(
                        "Invalid Project ID in GetUploadedDocument");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid Project ID."
                    });
                }

                // MODIFIED: Pass integer Project ID instead of string
                var currentpsmid = (await _dbContext.Projects
                    .FindAsync(projectId))?.CurrentPslmId;

                if (currentpsmid == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Project not found."
                    });
                }

                // Fetch latest uploaded document
                var doc = await _dbContext.AttHistory
                    .Where(x => x.PsmId == currentpsmid &&
                        x.DocumentTypeId == Convert.ToInt32(decryptedDocumentTypeId))
                    .OrderByDescending(x => x.TimeStamp)
                    .FirstOrDefaultAsync();

                if (doc == null)
                {
                    return Json(new
                    {
                        success = false,
                        message = "Document not found."
                    });
                }

                return Json(new
                {
                    success = true,
                    filePath = doc.AttPath
                });
            }
            catch (JsonReaderException ex)
            {
                _logger.LogError(ex,
                    "JSON parsing failed in GetUploadedDocument");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid data format."
                });
            }
            catch (System.Security.Cryptography.CryptographicException ex)
            {
                _logger.LogWarning(ex,
                    "Decryption failed in GetUploadedDocument");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid encrypted request data."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error while getting uploaded document.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while fetching data."
                });
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // FORECLOSE ITEMS
        // ═════════════════════════════════════════════════════════════════════════
        #region start
        [HttpGet]
        public async Task<IActionResult> GetForecloseitems(string Type)
        {
            try
            {
                Login Logins = SessionHelper.GetObjectFromJson<Login>(
                    _httpContextAccessor.HttpContext.Session, "User");

                if (Logins == null)
                {
                    return Unauthorized(new
                    {
                        success = false,
                        message = "Session expired. Please login again."
                    });
                }

                var cryptoKey = Logins.CryptoKey;

                var decryptedJson = CryptoHelper.SafeDecrypt(Type, cryptoKey);

                if (string.IsNullOrWhiteSpace(decryptedJson))
                {
                    _logger.LogWarning("Decryption returned empty result");
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                int closetype = 0;

               
                if (!int.TryParse(decryptedJson?.ToString(), out closetype))
                {
                    _logger.LogWarning("Invalid decrypted payload: {Payload}", decryptedJson);
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid identifier."
                    });
                }

                var proj = await _projectsRepository.GetForecloseitems(closetype);

                    return Json(new
                {
                    success = true,
                    data = proj
                });
            }
            catch (JsonReaderException ex)
            {
                _logger.LogError(ex, "JSON parsing failed in GetForecloseitems");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid data format."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting foreclose items.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred while fetching data."
                });
            }
        }
        [AuthorizePermission("ForeclosedPermission")]
        [HttpPost]
        public async Task<IActionResult> SendForecloseToInbox(int Psmid, int projid)
        {
            var login = GetSessionLogin();
            if (login == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session expired. Please login again."
                });
            }

            if (login.unitid != 1)
            {
                return Forbid();
            }

            try
            {
                var result = await _projectsRepository.SendForecloseToInbox(Psmid, projid);

                return Json(new
                {
                    success = result,
                    message = result
                        ? "Project sent to Inbox successfully."
                        : "Unable to send project to Inbox."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while sending foreclosed project to inbox.");

                return StatusCode(500, new
                {
                    success = false,
                    message = "An error occurred."
                });
            }
        }
        [AuthorizePermission("ForeclosedPermission")]
        [HttpPost]
        public async Task<IActionResult> CloseProjectAgain(int psmId, int projid)
        {
            var login = GetSessionLogin();
            if (login == null)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Session expired. Please login again."
                });
            }

            if (login.unitid != 1)
            {
                return Forbid();
            }

            var result = await _projectsRepository.CloseProjectAgain(psmId, projid);

            return Json(new
            {
                success = result,
                message = result
                    ? "Project closed again successfully."
                    : "Unable to close project again."
            });
        }


        [HttpPost]
        public async Task<IActionResult> CheckFordatevalidation(string timestamp, string projid)
        {
            var logins = GetSessionLogin();
            var cryptoKey = logins?.CryptoKey;

            if (string.IsNullOrWhiteSpace(cryptoKey))
            {
                _logger.LogError("Crypto key not configured");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Server configuration error."
                });
            }

            int projectId;
            DateTime timeStamp;

            try
            {
                // Decrypt
                string decryptedTimestamp = CryptoHelper.SafeDecrypt(timestamp, cryptoKey).Trim('"');
                string decryptedProjId = CryptoHelper.SafeDecrypt(projid, cryptoKey).Trim('"');

                // Validate decrypted values
                if (string.IsNullOrWhiteSpace(decryptedTimestamp) ||
                    string.IsNullOrWhiteSpace(decryptedProjId))
                {
                    _logger.LogWarning("Decryption returned empty result");

                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // Convert
                timeStamp = DateTime.Parse(decryptedTimestamp);
                projectId = Convert.ToInt32(decryptedProjId);
            }
            catch (FormatException ex)
            {
                _logger.LogError(ex, "Date or number conversion failed");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid data format."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Decryption failed");

                return BadRequest(new
                {
                    success = false,
                    message = "Invalid request."
                });
            }

            var project = await _projectsRepository.GetProjectByIdAsync(projectId);

            if (project == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Project not found."
                });
            }

            // Compare DateTime with DateTime
            bool isValid = timeStamp >= project.InitiatedDate;

            return Json(new
            {
                success = isValid,
                message = isValid
                    ? "Date is valid."
                    : "You cannot select a forward date earlier than the initiated date."
            });
        }
        #endregion



        /// <summary>
        /// Provides data for the UpdateFieldInSTC operation.
        /// <param name="projId">The value used by the operation.</param>
        /// <param name="fieldInSTC">The value used by the operation.</param>
        /// <returns>The result produced by the operation.</returns>
        /// </summary>

        [HttpPost]
        public async Task<IActionResult> UpdateFieldInSTC(string projId, bool fieldInSTC)
        {
            string decryptedValue = _dataProtector.Unprotect(projId);
            int proji = int.Parse(decryptedValue);

            var result = await _projectsRepository.UpdateFieldInSTCAsync(proji, fieldInSTC);

            return Json(new
            {
                success = result,
                message = result ? "Updated successfully." : "Unable to update."
            });
        }


        // NEW: Bulk "Not Applicable" endpoint
        //[Authorize(Policy = "StakeHolders")]
        /// <summary>
        /// Provides data for the SendBulkNotApplicable operation.
        /// <param name="items">The value used by the operation.</param>
        /// <returns>The result produced by the operation.</returns>
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SendBulkNotApplicable([FromBody] List<NotApplicableItemDto> items)
        {
            if (items == null || items.Count == 0)
                return Json(new { status = 400, message = "No projects selected." });

            var results = new List<object>();
            Login Logins = SessionHelper.GetObjectFromJson<Login>(_httpContextAccessor.HttpContext.Session, "User");

            foreach (var item in items)
            {
                try
                {
                    var result = await _projectsRepository.ProcessProjectCommentAsync(
                        uploadfile: null,
                        Comments: "Not Applicable",
                        StkStatusId: (int)StakeStatusEnum.NotApplicable,
                        ProjectId: item.ProjectId,
                        psmid: item.PsmId,
                        CommentDate: DateTime.Now, Helper.LoginDetails(Logins)
                    );

                    results.Add(new { projectId = item.ProjectId, response = result });
                }
                catch (Exception ex)
                {
                    int dynamicEventId = DateTime.UtcNow.Ticks.GetHashCode();
                    var eventId = new EventId(dynamicEventId, "SendBulkNotApplicable");
                    _logger.Log(LogLevel.Error, eventId, "Error marking project as Not Applicable.", ex, (s, e) => $"{s} - {e?.Message}");

                    results.Add(new { projectId = item.ProjectId, response = new { status = 500, message = "Failed" } });
                }
            }

            return Json(results);
        }


        [HttpGet]
        public async Task<IActionResult> GetTabData(string type)
        {
            switch (type)
            {
                case "tabinbox":
                    var inbox = await _projectsRepository.GetActInboxAsync();
                    return Json(new { response = inbox });

                case "tabsent":
                    var sent = await _projectsRepository.GetActSendItemsAsync();

                    return Json(new { response = sent });

                case "tabcompleted":
                    var completed = await _projectsRepository.GetActComplettemsAsync();

                    return Json(new { response = completed });

                case "tabRemainder":
                    var reminder = await _Remainder.GetAllAsync();
                    return Json(new { response = reminder });

                case "tabCc":
                    var CarbonCopy = await _projectsRepository.GetActCcItemsAsync();
                    return Json(CarbonCopy);
                default:
                    return BadRequest();
            }
        }

    }
}