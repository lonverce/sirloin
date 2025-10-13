using System.Threading;
using System.Threading.Tasks;

namespace Sirloin;

public interface IWorkScheduleAppService
{
    Task<UploadWorkScheduleResponse> UploadAsync(UploadWorkScheduleRequest request, CancellationToken cancellationToken = default);
}