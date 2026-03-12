using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.DTOs;
using TaskManager.Application.Features.Tasks;
using TaskManager.Application.Validators;

namespace TaskManager.API.Controllers;

/// <summary>
/// Controller for handling task management operations
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TasksController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<TasksController> _logger;

    /// <summary>
    /// Initializes a new instance of the TasksController class
    /// </summary>
    public TasksController(IMediator mediator, ILogger<TasksController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Retrieves all tasks with pagination and filtering
    /// </summary>
    /// <param name="pageNumber">Page number (1-based)</param>
    /// <param name="pageSize">Number of items per page</param>
    /// <param name="searchTerm">Search term for filtering</param>
    /// <param name="status">Filter by task status</param>
    /// <param name="priority">Filter by task priority</param>
    /// <param name="assignedUserId">Filter by assigned user</param>
    /// <returns>Paginated list of tasks</returns>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PaginatedResponse<TaskResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAllTasks(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? searchTerm = null,
        [FromQuery] int? status = null,
        [FromQuery] int? priority = null,
        [FromQuery] Guid? assignedUserId = null)
    {
        _logger.LogInformation("Retrieving tasks with filters - Page: {Page}, Size: {Size}", pageNumber, pageSize);

        var query = new GetAllTasksQuery
        {
            PageNumber = pageNumber,
            PageSize = pageSize,
            SearchTerm = searchTerm,
            Status = status.HasValue ? (Domain.Enums.TaskStatus)status.Value : null,
            Priority = priority.HasValue ? (Domain.Enums.TaskPriority)priority.Value : null,
            AssignedUserId = assignedUserId
        };

        var result = await _mediator.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// Retrieves a specific task by ID
    /// </summary>
    /// <param name="id">The ID of the task to retrieve</param>
    /// <returns>The task details</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<TaskResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTaskById([FromRoute] Guid id)
    {
        _logger.LogInformation("Retrieving task with ID: {TaskId}", id);

        var query = new GetTaskByIdQuery { Id = id };
        var result = await _mediator.Send(query);

        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Creates a new task
    /// </summary>
    /// <param name="request">Task creation details</param>
    /// <returns>The newly created task</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<TaskResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskCommand request)
    {
        _logger.LogInformation("Creating new task with title: {Title}", request.Title);

        var result = await _mediator.Send(request);

        if (!result.Success)
        {
            return BadRequest(result);
        }

        return CreatedAtAction(nameof(GetTaskById), new { id = result.Data?.Id }, result);
    }

    /// <summary>
    /// Updates an existing task
    /// </summary>
    /// <param name="id">The ID of the task to update</param>
    /// <param name="request">Updated task details</param>
    /// <returns>The updated task</returns>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<TaskResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateTask([FromRoute] Guid id, [FromBody] UpdateTaskCommand request)
    {
        if (id != request.Id)
        {
            var response = ApiResponse<TaskResponseDto>.FailureResponse("Task ID mismatch");
            return BadRequest(response);
        }

        _logger.LogInformation("Updating task with ID: {TaskId}", id);

        var result = await _mediator.Send(request);

        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Deletes a task (soft delete)
    /// </summary>
    /// <param name="id">The ID of the task to delete</param>
    /// <returns>Success message</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTask([FromRoute] Guid id)
    {
        _logger.LogInformation("Deleting task with ID: {TaskId}", id);

        var command = new DeleteTaskCommand { Id = id };
        var result = await _mediator.Send(command);

        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Assigns a task to a user
    /// </summary>
    /// <param name="taskId">The ID of the task to assign</param>
    /// <param name="request">Assignment details</param>
    /// <returns>The updated task</returns>
    [HttpPut("{taskId}/assign")]
    [ProducesResponseType(typeof(ApiResponse<TaskResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AssignTask([FromRoute] Guid taskId, [FromBody] AssignTaskRequest request)
    {
        _logger.LogInformation("Assigning task {TaskId} to user {UserId}", taskId, request.AssignedUserId);

        var command = new AssignTaskCommand
        {
            TaskId = taskId,
            AssignedUserId = request.AssignedUserId
        };

        var result = await _mediator.Send(command);

        if (!result.Success)
        {
            return NotFound(result);
        }

        return Ok(result);
    }
}

/// <summary>
/// Request model for assigning a task
/// </summary>
public class AssignTaskRequest
{
    /// <summary>ID of the user to assign the task to (null to unassign)</summary>
    public Guid? AssignedUserId { get; set; }
}
