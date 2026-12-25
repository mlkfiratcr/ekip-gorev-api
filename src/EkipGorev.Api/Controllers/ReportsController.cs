using EkipGorev.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EkipGorev.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController(WorkloadReportService reportService) : ControllerBase
{
    [HttpGet("workload")]
    public Task<List<WorkloadRow>> Workload() => reportService.GetAsync();
}
