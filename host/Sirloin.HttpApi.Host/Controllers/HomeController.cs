using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace Sirloin.Controllers;

public class HomeController : AbpController
{
    public ActionResult Index()
    {
        return Redirect("~/swagger");
    }

    [HttpGet("/health")]
    public ActionResult HealthCheck()
    {
        return Ok("Sirloin");
    }
}
