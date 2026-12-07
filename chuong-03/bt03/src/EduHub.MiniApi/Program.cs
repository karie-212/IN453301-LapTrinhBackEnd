using EduHub.MiniApi;
using EduHub.MiniApi.Caching;
using EduHub.MiniApi.Data;
using EduHub.MiniApi.Rules;

var builder = WebApplication.CreateBuilder(args);

// ---- Database (given) ---------------------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
builder.Services.AddNpgsqlDataSource(connectionString);
builder.Services.AddScoped<IEduHubRepository, NpgsqlEduHubRepository>();

// ---- Cache ----------------------------------------------------------------------------------------
// TODO(bt03-1.2): replace the in-memory cache with Redis:
//   builder.Services.AddStackExchangeRedisCache(o =>
//   {
//       o.Configuration = builder.Configuration.GetConnectionString("Redis");
//       o.InstanceName = "eduhub:";
//   });
builder.Services.AddDistributedMemoryCache();
builder.Services.AddScoped<CourseService>();

// TODO(bt03-2.1): AddCors with a policy that only allows http://localhost:5173
//                 (methods GET, POST, PATCH; header Content-Type; expose X-Cache).

// TODO(bt03-2.2): AddRateLimiter with a fixed window policy "writes" (for example 5 requests / 60 s),
//                 RejectionStatusCode = 429 and an OnRejected that writes Problem Details.

builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// TODO(bt03-2.3): outside Development turn on UseHsts() and UseHttpsRedirection().
// TODO(bt03-2.1): app.UseCors(...)       (before the rate limiter)
// TODO(bt03-2.2): app.UseRateLimiter()

var api = app.MapGroup("/api/v1");

// GET /api/v1/courses  ->  200 + header X-Cache: HIT | MISS
api.MapGet("/courses", (HttpContext http) =>
{
    // TODO(bt03-1.2): inject CourseService, call GetCoursesAsync, then set
    //                 http.Response.Headers["X-Cache"] = result.FromCache ? "HIT" : "MISS"
    //                 and return Results.Ok(result.Courses).
    return Results.StatusCode(StatusCodes.Status501NotImplemented);
});

// POST /api/v1/courses/{courseId}/registrations  ->  201 | 400 | 404 | 409   (given, from BT02)
api.MapPost("/courses/{courseId:int}/registrations", async (int courseId, CreateRegistrationRequest body,
    IEduHubRepository repo, CancellationToken ct) =>
{
    if (body.MemberId <= 0)
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["memberId"] = ["memberId must be a positive integer."],
        });

    var seats = await repo.GetSeatsAsync(courseId, ct);
    if (seats is null)
        return NotFound($"Course {courseId} does not exist.");
    if (!await repo.MemberExistsAsync(body.MemberId, ct))
        return NotFound($"Member {body.MemberId} does not exist.");
    if (!RegistrationRules.HasSeat(seats.Capacity, seats.Active))
        return Conflict("Course is full", $"Course {courseId} has no seats left.");

    var created = await repo.CreateRegistrationAsync(body.MemberId, courseId, ct);
    if (created is null)
        return Conflict("Duplicate registration",
            $"Member {body.MemberId} has already registered for course {courseId}.");

    // TODO(bt03-1.3): the database changed -> remove the cached course list (CourseService.InvalidateAsync).
    return Results.Created($"/api/v1/registrations/{created.Id}", created);
});
// TODO(bt03-2.2): add .RequireRateLimiting("writes") to the POST above and the PATCH below.

// PATCH /api/v1/registrations/{id}  body {"status":"confirmed"|"cancelled"}  ->  200 | 400 | 404 | 409   (given)
api.MapPatch("/registrations/{id:int}", async (int id, UpdateStatusRequest body,
    IEduHubRepository repo, CancellationToken ct) =>
{
    if (!RegistrationRules.IsValidTargetStatus(body.Status))
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["status"] = ["status must be 'confirmed' or 'cancelled'."],
        });

    var current = await repo.GetRegistrationAsync(id, ct);
    if (current is null)
        return NotFound($"Registration {id} does not exist.");
    if (!RegistrationRules.CanChangeStatus(current.Status, body.Status!))
        return Conflict("Invalid status change", $"Registration {id} cannot change from '{current.Status}' to '{body.Status}'.");

    await repo.UpdateStatusAsync(id, body.Status!, ct);
    // TODO(bt03-1.3): seat counts changed -> remove the cached course list.
    return Results.Ok(current with { Status = body.Status! });
});

app.Run();

static IResult NotFound(string detail) =>
    Results.Problem(title: "Not Found", detail: detail, statusCode: StatusCodes.Status404NotFound,
        type: "https://tools.ietf.org/html/rfc9110#section-15.5.5");

static IResult Conflict(string title, string detail) =>
    Results.Problem(title: title, detail: detail, statusCode: StatusCodes.Status409Conflict,
        type: "https://tools.ietf.org/html/rfc9110#section-15.5.10");

// Lets the test project use WebApplicationFactory<Program>.
public partial class Program { }
