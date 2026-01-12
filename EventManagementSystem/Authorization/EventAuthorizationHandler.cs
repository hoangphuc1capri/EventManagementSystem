using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using EventManagementSystem.Models;

namespace EventManagementSystem.Authorization
{
    /// <summary>
    /// Handler để kiểm tra quyền sở hữu Event (Resource-Based Authorization)
    /// Admin có thể edit/delete tất cả events
    /// EventManager chỉ có thể edit/delete event của chính mình
    /// </summary>
    public class EventAuthorizationHandler 
        : AuthorizationHandler<OperationAuthorizationRequirement, Event>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            OperationAuthorizationRequirement requirement,
            Event resource)
        {
            // Admin có thể làm mọi thứ
            if (context.User.IsInRole("Admin"))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            // EventManager chỉ có thể edit/delete event của mình
            if (context.User.IsInRole("EventManager"))
            {
                var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                
                // Edit/Delete: Chỉ được nếu là creator
                if (requirement.Name == Operations.Update.Name || 
                    requirement.Name == Operations.Delete.Name)
                {
                    if (resource.CreatorId == userId)
                    {
                        context.Succeed(requirement);
                    }
                }
                // Create/Read: Cho phép
                else if (requirement.Name == Operations.Create.Name || 
                         requirement.Name == Operations.Read.Name)
                {
                    context.Succeed(requirement);
                }
            }

            return Task.CompletedTask;
        }
    }
}

