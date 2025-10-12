using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sirloin.Sessions;

namespace Sirloin.Controllers;

[Authorize(Roles = SirloinSessionConst.UserRole)]
[Route("/user-api/schedules")]
public class WorkScheduleController(IWorkScheduleAppService appService): SirloinController
{
    [HttpPost]
    public async Task CreateAsync(UploadWorkScheduleRequest request, CancellationToken cancellationToken = default)
    {
        await appService.UploadAsync(request, cancellationToken);
    }
}