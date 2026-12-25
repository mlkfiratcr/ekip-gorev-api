using EkipGorev.Api.Data;
using EkipGorev.Api.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EkipGorev.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<List<User>> GetAll() => db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
}
