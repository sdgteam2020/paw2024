using System.Configuration;
using System.Security.Claims;
using System.Security.Cryptography;
using iText.Commons.Actions.Contexts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using swas.BAL.Constants;
using swas.BAL.DTO;
using swas.BAL.Helpers;
using swas.BAL.Interfaces;
using swas.BAL.Repository;
using swas.DAL;
using swas.DAL.Models;

namespace swas.UI.Controllers
{
    [Authorize]
    public class NotificationController : Controller
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly INotificationRepository _notificationRepository;
        private readonly IProjectsRepository _projectsRepository;
        private readonly ITrnChatMsgRepository _trnChatMsg;
        private readonly ILogger<NotificationController> _logger;
        private readonly ApplicationDbContext _dbContext;
        private readonly IConfiguration _configuration;
        public NotificationController(IHttpContextAccessor httpContextAccessor, INotificationRepository notificationRepository, IProjectsRepository projectsRepository,
              ITrnChatMsgRepository trnChatMsg, ILogger<NotificationController> logger, IConfiguration configuration, ApplicationDbContext dbContext)
        {
            _httpContextAccessor = httpContextAccessor;
            _notificationRepository = notificationRepository;
            _projectsRepository = projectsRepository;
            _trnChatMsg = trnChatMsg;
            _logger = logger;
            _dbContext = dbContext;
            _configuration = configuration;
        }
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<JsonResult> GetNotificationCount(int type)
        {
            int count = 0;
            try
            {
                var loginUser = SessionHelper.GetObjectFromJson<Login>(_httpContextAccessor.HttpContext.Session, "User");
                count = await _notificationRepository.GetNotificationCountByType(type, loginUser.unitid);
                return new JsonResult(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception occurred in NotificationController GetNotificationCount function.");

                return new JsonResult(new
                {
                    message = "An unexpected error occurred. Please try again later."
                })
                {
                    StatusCode = 500
                };
            }

        }

        public async Task<IActionResult> AddNotification(int type, int ProjId, int unitid)
        {

            try
            {
                Login Logins = SessionHelper.GetObjectFromJson<Login>(_httpContextAccessor.HttpContext.Session, "User");
                if (Logins != null)
                {

                    if (ProjId != null)
                    {

                        if (type == 1)
                        {
                            var project = await _projectsRepository.GetProjectByIdAsync(ProjId);

                            unitid = project.StakeHolderId;
                            if (unitid == (int)UnitTypeEnum.DDGIT || unitid == (int)UnitTypeEnum.ACG || unitid == (int)UnitTypeEnum.ASDC || unitid == (int)UnitTypeEnum.AHCC)
                            {
                                int[] stausid = { 26, 31, 37, 21 };
                                int[] unitids = { (int)UnitTypeEnum.ASDC, (int)UnitTypeEnum.ACG, (int)UnitTypeEnum.AHCC, (int)UnitTypeEnum.DDGIT };
                                for (int i = 0; i < stausid.Length; i++)
                                {
                                    Notification notify = new Notification();

                                    notify.ProjId = ProjId;
                                    notify.NotificationFrom = Logins.unitid ?? 0;
                                    notify.NotificationTo = unitids[i];
                                    notify.IsRead = false;
                                    notify.ReadDateTime = DateTime.Now;
                                    notify.NotificationType = 1;

                                    await _notificationRepository.AddNotification(notify);

                                }
                            }
                            else
                            {
                                int[] stausid = { 26, 31, 37, 21, 21 };
                                int[] unitids = { 4, 3, 5, 1, unitid };
                                for (int i = 0; i < stausid.Length; i++)
                                {
                                    Notification notify = new Notification();

                                    notify.ProjId = ProjId;
                                    notify.NotificationFrom = Logins.unitid ?? 0;
                                    notify.NotificationTo = unitids[i];
                                    notify.IsRead = false;
                                    notify.ReadDateTime = DateTime.Now;
                                    notify.NotificationType = 1;

                                    await _notificationRepository.AddNotification(notify);

                                }
                            }

                            return Json(1);
                        }
                        else
                        {
                            Notification notify = new Notification();
                            notify.ProjId = ProjId;
                            notify.NotificationFrom = Logins.unitid ?? 0;
                            notify.NotificationTo = unitid;
                            notify.IsRead = false;
                            notify.ReadDateTime = DateTime.Now;
                            notify.NotificationType = 2;
                            await _notificationRepository.AddNotification(notify);
                            return Json(1);

                        }
                    }
                    else
                    {
                        return Json(0);
                    }

                }
                else
                {
                    return Redirect("/Identity/Account/login");
                }
            }
            catch (Exception ex)
            {
                swas.BAL.Utility.Error.ExceptionHandle("Add Notification:-" + ex.Message);
                int dynamicEventId = DateTime.UtcNow.Ticks.GetHashCode();
                var eventId = new EventId(dynamicEventId, "AddNotification");
                _logger.Log(LogLevel.Error, eventId, "An error occurred while on Get All AddNotification in NotificationController.", ex, (s, e) => $"{s} - {e?.Message}");
                return RedirectToAction("Error", "Home");
            }
        }

        [HttpPost]
        public async Task<IActionResult> IsReadNotification(int ProjId, int type)
        {
            var loginUser = SessionHelper.GetObjectFromJson<Login>(_httpContextAccessor.HttpContext.Session, "User");
            if (loginUser != null)
            {
                try
                {
                    if (ProjId != null)
                    {

                        if (type == 1)
                        {
                            var notify = await _notificationRepository.GetNotifByToUnitAndType(type, loginUser.unitid, ProjId);

                            if (notify != null)
                            {
                                notify.ReadDateTime = DateTime.Now;
                                notify.IsRead = true;

                                var updateResult = await _notificationRepository.UpdateNotification(notify);
                                if (updateResult)
                                {
                                    return Json(ProjId);
                                }
                            }
                        }

                        else if (type == 2)
                        {
                            var notify = await _notificationRepository.GetNotifByToUnitAndType(type, loginUser.unitid, ProjId);

                            if (notify != null)
                            {
                                notify.ReadDateTime = DateTime.Now;
                                notify.IsRead = true;

                                var updateResult = await _notificationRepository.UpdateNotification(notify);
                                if (updateResult)
                                {
                                    return Json(ProjId);
                                }
                            }
                        }
                    }

                    return Json(0);
                }
                catch (Exception ex)
                {
                    swas.BAL.Utility.Error.ExceptionHandle(ex.Message);
                    int dynamicEventId = DateTime.UtcNow.Ticks.GetHashCode();
                    var eventId = new EventId(dynamicEventId, "IsReadNotification");
                    _logger.Log(LogLevel.Error, eventId, "An error occurred while on IsReadNotification in NotificationController.", ex, (s, e) => $"{s} - {e?.Message}");
                    return RedirectToAction("Error", "Home");
                }
            }
            else
            {
                return Redirect("/Identity/Account/login");
            }
        }

        [HttpPost]
        public async Task<IActionResult> UnReadNotification(string encrypted_payload)

        {




            if (string.IsNullOrWhiteSpace(encrypted_payload))
            {

                return BadRequest(new { success = false, message = "Invalid request." });
            }

            
            int ProjId = 0;
            int type = 0;
            Login Logins = SessionHelper.GetObjectFromJson<Login>(
                _httpContextAccessor.HttpContext.Session, "User");
            var cryptoKey = Logins.CryptoKey;

            if (string.IsNullOrWhiteSpace(cryptoKey))
            {

                return StatusCode(500, new { success = false, message = "Server configuration error." });
            }

            try
            {
                string decrypted = CryptoHelper.SafeDecrypt(encrypted_payload, cryptoKey);

                if (string.IsNullOrWhiteSpace(decrypted))
                {

                    return BadRequest(new { success = false, message = "Invalid request data." });
                }

                var obj = JsonConvert.DeserializeObject<dynamic>(decrypted.Trim('"'));
                if (obj == null || !int.TryParse((string?)obj.ProjId, out ProjId) || !int.TryParse((string?)obj.type, out type))
                {

                    return BadRequest(new { success = false, message = "Invalid identifier." });
                }
            }
            catch (CryptographicException ex)
            {

                return BadRequest(new { success = false, message = "Invalid encrypted data." });
            }
            catch (Exception ex)
            {

                return StatusCode(500, new { success = false, message = "Internal server error." });
            }


            var loginUser = SessionHelper.GetObjectFromJson<Login>(_httpContextAccessor.HttpContext.Session, "User");
            if (loginUser != null)
            {
                try
                {
                    if (ProjId != null)
                    {

                        if (type == 1)
                        {
                            var notifications = await _notificationRepository.GetNotifExcludingToUnit(loginUser.unitid, ProjId);
                            if (notifications != null && notifications.Any())
                            {
                                foreach (var notify in notifications)
                                {
                                    notify.ReadDateTime = DateTime.Now;
                                    notify.IsRead = false;
                                    var updateResult = await _notificationRepository.UpdateNotification(notify);
                                    if (!updateResult)
                                    {
                                        return Json(new { success = false, message = "Failed to update notification." });
                                    }
                                }
                                return Json(new { success = true, projId = ProjId });
                            }
                            else
                            {
                                return Json(new { success = false, message = "No notifications found." });
                            }
                        }
                        if (type == 2)
                        {
                            var notifications = await _notificationRepository.GetNotifExcludingToUnit(loginUser.unitid, ProjId);
                            if (notifications != null && notifications.Any())
                            {
                                foreach (var notify in notifications)
                                {
                                    if (notify.NotificationType == 2) continue;
                                    notify.ReadDateTime = DateTime.Now;
                                    notify.IsRead = false;
                                    var updateResult = await _notificationRepository.UpdateNotification(notify);
                                    if (!updateResult)
                                    {
                                        return Json(new { success = false, message = "Failed to update notification." });
                                    }
                                }
                                return Json(new { success = true, projId = ProjId });
                            }
                            else
                            {
                                return Json(new { success = false, message = "No notifications found." });
                            }
                        }

                    }

                    return Json(0);
                }
                catch (Exception ex)
                {
                    swas.BAL.Utility.Error.ExceptionHandle(ex.Message);
                    int dynamicEventId = DateTime.UtcNow.Ticks.GetHashCode();
                    var eventId = new EventId(dynamicEventId, "UnReadNotification");
                    _logger.Log(LogLevel.Error, eventId, "An error occurred while on UnRead Notification in NotificationController.", ex, (s, e) => $"{s} - {e?.Message}");
                    return RedirectToAction("Error", "Home");
                }
            }
            else
            {
                return Redirect("/Identity/Account/login");
            }
        }

        [HttpPost]
        public async Task<IActionResult> UndoNotification(
       string encrypted_payload)
        {
            var loginUser = SessionHelper.GetObjectFromJson<Login>(
                _httpContextAccessor.HttpContext.Session, "User");

            if (loginUser != null)
            {
                int ProjId, type, ToUnitId;

                // NEW: Decrypt and validate payload
                try
                {
                    if (!CryptoHelper.IsCryptoJs(encrypted_payload) ||
                        string.IsNullOrWhiteSpace(loginUser.CryptoKey))
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid request data."
                        });
                    }

                    var data = JObject.Parse(
                        CryptoHelper.SafeDecrypt(
                            encrypted_payload, loginUser.CryptoKey));

                    if (!int.TryParse(data["ProjId"]?.ToString(), out ProjId) ||
                        !int.TryParse(data["type"]?.ToString(), out type) ||
                        !int.TryParse(data["ToUnitId"]?.ToString(), out ToUnitId))
                    {
                        return BadRequest(new
                        {
                            success = false,
                            message = "Invalid request data."
                        });
                    }
                }
                catch (Exception ex) when (
                    ex is CryptographicException ||
                    ex is Newtonsoft.Json.JsonException ||
                    ex is FormatException)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Invalid request data."
                    });
                }

                // EXISTING BUSINESS LOGIC
                try
                {
                    if (type == 2)
                    {
                        var notify = await _notificationRepository
                            .GetNotifByToAndFormId(
                                type, ToUnitId, ProjId, loginUser.unitid);

                        if (notify != null)
                        {
                            notify.ReadDateTime = DateTime.Now;
                            notify.IsRead = true;

                            var updateResult = await _notificationRepository
                                .UpdateNotification(notify);

                            if (updateResult)
                            {
                                return Json(ProjId);
                            }
                        }
                    }

                    return Json(0);
                }
                catch (Exception ex)
                {
                    swas.BAL.Utility.Error.ExceptionHandle(ex.Message);

                    int dynamicEventId = DateTime.UtcNow.Ticks.GetHashCode();

                    var eventId = new EventId(
                        dynamicEventId, "UndoNotification");

                    _logger.Log(LogLevel.Error, eventId,
                        "An error occurred while on Undo Notification in NotificationController.",
                        ex, (s, e) => $"{s} - {e?.Message}");

                    return RedirectToAction("Error", "Home");
                }
            }
            else
            {
                return Redirect("/Identity/Account/login");
            }
        }

        [HttpGet]
        public async Task<JsonResult> GetNotificationCountForChat()
        {
            int count = 0;
            try
            {
                string id = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
                var data = await _trnChatMsg.GetIsChat(id);
                if (data != null && data.Count > 0)
                {
                    count = data.Count;
                }
                return new JsonResult(count);
            }
            catch (Exception ex)
            {
                int dynamicEventId = DateTime.UtcNow.Ticks.GetHashCode();
                var eventId = new EventId(dynamicEventId, "GetNotificationCountForChat");

                _logger.LogError(eventId, ex,
                    "An error occurred while executing GetNotificationCountForChat in NotificationController.");

                return new JsonResult(new
                {
                    message = "Unable to retrieve notification count. Please try again later."
                })
                {
                    StatusCode = 500
                };
            }


        }
        [HttpGet]

        public IActionResult GetUnreadProjectCommentsCount()
        {
            int count = _dbContext.DateApproval.Count(x => x.IsRead == false);
            return Json(new { count });
        }

        [HttpPost]
        public IActionResult GetUnreadProjectCommentsCount(int id)
        {
            var record = _dbContext.DateApproval.FirstOrDefault(x => x.Id == id);

            if (record != null)
            {
                record.IsRead = true;
                _dbContext.SaveChanges();
            }
            int count = _dbContext.DateApproval.Count(x => x.IsRead == false);
            return Json(new { success = true, message = "Marked as read", count });
        }

        [HttpGet]
 
        public async Task<IActionResult> GetInboxUnreadCount()
        {
            var inboxList = await _projectsRepository.GetActInboxAsync();
            int unreadCount = inboxList.Count(x => x.IsRead == false);

            return Json(unreadCount);
        }



    }
}
