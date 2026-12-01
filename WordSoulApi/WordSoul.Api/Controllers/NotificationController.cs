using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WordSoul.Api.Extensions;
using WordSoul.Application.DTOs.Notification;
using WordSoul.Application.Interfaces.Services;

namespace WordSoul.Api.Controllers
{
    [Route("api/notifications")]
    [ApiController]
    [Authorize(Roles = "User")]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        //------------------------------ GET -----------------------------------

        //GET: api/notifications: Lấy danh sách thông báo của người dùng 
        [HttpGet]
        public async Task<ActionResult<List<NotificationDto>>> GetUserNotifications()
        {
            var userId = User.GetUserId();
            var notifications = await _notificationService.GetUserNotificationsAsync(userId);
            return Ok(notifications);
        }

        //------------------------------ PATCH -----------------------------------
        //PATCH: api/notifications/{id}/read: Đánh dấu thông báo đã đọc cho thông báo chỉ định
        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            await _notificationService.MarkAsReadNotificationAsync(id);
            return NoContent();
        }

        //PATCH: api/notifications/read-all: Đánh dấu thông báo đã đọc cho tất cả thông báo của người dùng
        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = User.GetUserId();
            await _notificationService.MarkAllAsReadAsync(userId);
            return NoContent();
        }

        //------------------------------ DELETE -----------------------------------
        //DELETE: api/notifications/{id}: Xóa thông báo chỉ định của người dùng
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteNotification(int id)
        {
            var userId = User.GetUserId();
            try
            {
                await _notificationService.DeleteNotificationAsync(id, userId);
                return NoContent();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch
            {
                return NotFound();
            }
        }

    }
}
