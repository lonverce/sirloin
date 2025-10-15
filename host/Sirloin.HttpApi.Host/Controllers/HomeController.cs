using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Volo.Abp.AspNetCore.Mvc;

namespace Sirloin.Controllers;

public class HomeController : AbpController
{
    public ActionResult Index(IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            return Redirect("~/swagger");
        }

        return Ok("Sirloin");
    }

    [HttpGet("/health")]
    public ActionResult HealthCheck()
    {
        return Ok("Sirloin");
    }
}
