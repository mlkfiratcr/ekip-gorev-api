using EkipGorev.Api.Contracts;
using EkipGorev.Api.Infrastructure;
using EkipGorev.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace EkipGorev.Api.Controllers;

[ApiController]
[Route("api/tasks")]
public class TasksController(TaskService taskService) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<TaskResponse>> List([FromQuery] TaskListQuery query) => taskService.ListAsync(query);

    [HttpGet("{id:int}")]
    public Task<TaskResponse> Get(int id) => taskService.GetAsync(id);

    [HttpPost]
    public async Task<ActionResult<TaskResponse>> Create(SaveTaskRequest request)
    {
        var task = await taskService.CreateAsync(request);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpPut("{id:int}")]
    public Task<TaskResponse> Update(int id, SaveTaskRequest request) => taskService.UpdateAsync(id, request);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await taskService.DeleteAsync(id);
        return NoContent();
    }

    [HttpPut("{id:int}/status")]
    public Task<TaskResponse> ChangeStatus(int id, ChangeStatusRequest request) =>
        taskService.ChangeStatusAsync(id, request.Status!.Value, CurrentUserMiddleware.GetCurrentUser(HttpContext));

    [HttpGet("{id:int}/history")]
    public Task<List<StatusChangeResponse>> History(int id) => taskService.GetHistoryAsync(id);

    [HttpPost("{id:int}/subtasks")]
    public async Task<ActionResult<SubTaskResponse>> AddSubTask(int id, AddSubTaskRequest request)
    {
        var subTask = await taskService.AddSubTaskAsync(id, request);
        return CreatedAtAction(nameof(Get), new { id }, subTask);
    }

    [HttpPut("{id:int}/subtasks/{subTaskId:int}/complete")]
    public Task<SubTaskResponse> CompleteSubTask(int id, int subTaskId) =>
        taskService.CompleteSubTaskAsync(id, subTaskId);
}
